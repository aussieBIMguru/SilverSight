using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where the player's Overloader is, when it is on a wall.</summary>
/// <param name="Position">Its middle.</param>
/// <param name="Normal">Straight out from the wall.</param>
/// <param name="Room">The room it is in.</param>
/// <param name="Spent">True once it has been set off and not yet been taken back.</param>
public readonly record struct OverloaderState(Vector3 Position, Vector3 Normal, int Room, bool Spent);

// What HOTEL does with the wiring (R70): the Overloader, and the switchboards a partner blows. Both put down whoever is set against the
// player and standing beside them, and harm nobody. Every number is a first guess.
public sealed partial class GameSim
{
    /// <summary>How near the wall must be to fix it there, in metres from the eye, and how high it goes, in metres above the floor.</summary>
    public const float OverloaderPlaceMetres = 1.8f, OverloaderHeight = 1.15f;

    /// <summary>From how near it is taken back, in metres across the floor, and how squarely it must be faced, as a cosine.</summary>
    public const float OverloaderTakeMetres = 1.5f, OverloaderTakeCosine = 0.5f;

    /// <summary>How far off a board or the Overloader is heard as it blows, in metres, and for how long anybody wonders at it, in seconds.</summary>
    public const float BoardNoiseMetres = 7f, BoardNoticeSeconds = 0.4f;

    private CommandButtons _previousOverloader;
    private int _shocksUsed;
    private bool _overloaderHinted;
    private bool[]? _boardBlown;
    private int[] _boardProp = [], _boardBlownProp = [];

    private OverloaderDef? OverloaderDef => Level.Def.Mission?.Overloader;

    /// <summary>Whether the player has one, on them or on a wall.</summary>
    public bool HasOverloader => OverloaderDef is OverloaderDef def && Carries(def.Item);
    /// <summary>How many shocks it has left.</summary>
    public int ShocksLeft => OverloaderDef is OverloaderDef def ? Math.Max(0, def.Shocks - _shocksUsed) : 0;

    /// <summary>Where it is, or null while the player has it on them.</summary>
    public OverloaderState? Overloader { get; private set; }

    /// <summary>What Use would do about it.</summary>
    public UsePrompt OverloaderPrompt { get; private set; } = UsePrompt.None;

    /// <summary>Whether the wall looked at would take it: for the line on screen that says so.</summary>
    public bool OverloaderFits => HasOverloader && Overloader is null && ShocksLeft > 0 && !PlayerDead && OverloaderPlace(out _);

    /// <summary>The Gadget button: on the wall, or off it goes.</summary>
    private void StepOverloader(in PlayerCommand input)
    {
        if (OverloaderDef is not OverloaderDef def)
        {
            return;
        }

        bool pressed = input.IsHeld(CommandButtons.Gadget) && (_previousOverloader & CommandButtons.Gadget) == 0;
        _previousOverloader = input.Buttons;
        if (PlayerDead || !HasOverloader)
        {
            return;
        }

        if (!_overloaderHinted)
        {
            _overloaderHinted = true;
            Messages.Add(def.Hint);
        }

        if (!pressed)
        {
            return;
        }

        if (Overloader is OverloaderState set)
        {
            if (set.Spent)
            {
                Refuse(ShocksLeft > 0 ? "COLLECT THE DEVICE FIRST" : "THE OVERLOADER IS SPENT");
                return;
            }

            _shocksUsed++;
            Overloader = set with { Spent = true };
            BlowWiring(set.Position, set.Normal, set.Room, def.ShockMetres);
            Messages.Add(ShocksLeft switch { 0 => "THAT WAS ITS LAST", 1 => "ONE SHOCK LEFT", int left => $"{left} SHOCKS LEFT" });
        }
        else if (ShocksLeft == 0)
        {
            Refuse("THE OVERLOADER IS SPENT");
        }
        else if (!OverloaderPlace(out OverloaderState place))
        {
            Refuse(TripRefusal);
        }
        else
        {
            Overloader = place;
            Messages.Add("OVERLOADER SET");
            Events.Add(new SimEvent(SimEventKind.OverloaderSet, -1, place.Position, 1f));
        }
    }

    private void Refuse(string why)
    {
        Messages.Add(why);
        Events.Add(new SimEvent(SimEventKind.Refused, -1, Player.Eye));
    }

    /// <summary>The wall in front, at the height a switch is, if there is wall there.</summary>
    private bool OverloaderPlace(out OverloaderState place)
    {
        place = default;
        Vector3 eye = ViewEye;
        if (!Level.RayCast(State, eye, Aim.Direction(Player.Yaw, Player.Pitch), OverloaderPlaceMetres, Level.FindRoom(eye, Player.Room), out RayHit hit) || !HoldsABomb(hit))
        {
            return false;
        }

        Vector3 normal = Vector3.Normalize(new Vector3(hit.Normal.X, 0f, hit.Normal.Z));
        Vector3 before = new(hit.Point.X + normal.X * 0.2f, Level.Rooms[hit.Room].FloorAt(new Vector2(hit.Point.X + normal.X * 0.1f, hit.Point.Z + normal.Z * 0.1f)) + OverloaderHeight, hit.Point.Z + normal.Z * 0.2f);
        int room = Level.FindRoom(before, hit.Room);
        if (room < 0 || !Level.RayCast(State, before, -normal, 0.3f, room, out RayHit wall) || !HoldsABomb(wall))
        {
            return false;
        }

        place = new OverloaderState(wall.Point + normal * 0.05f, normal, room, Spent: false);
        return true;
    }

    /// <summary>Use on it takes it back, whether it has gone off or not. Returns true if the press was for it.</summary>
    private bool StepTakeOverloader(bool pressed, bool free)
    {
        OverloaderPrompt = UsePrompt.None;
        if (Overloader is not OverloaderState set || !free || PlayerDead)
        {
            return false;
        }

        Vector2 to = new(set.Position.X - Player.Position.X, set.Position.Z - Player.Position.Z), facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        float distance = to.Length();
        bool inReach = distance < OverloaderTakeMetres && MathF.Abs(set.Position.Y - OverloaderHeight - Player.Position.Y) < 1f
            && (distance < 0.3f || Vector2.Dot(to / distance, facing) > OverloaderTakeCosine)
            && Level.HasLineOfSight(State, Player.Eye, set.Position + set.Normal * 0.1f, Player.Room);
        if (!inReach)
        {
            return false;
        }

        OverloaderPrompt = new UsePrompt("COLLECT DEVICE", 0f, true);
        if (!pressed)
        {
            return false;
        }

        Overloader = null;
        OverloaderPrompt = UsePrompt.None;
        Events.Add(new SimEvent(SimEventKind.OverloaderSet, -1, set.Position, 0f));
        return true;
    }

    /// <summary>The wiring goes: everyone set against the player who stands within reach of it, with nothing between, is put down and not hurt.</summary>
    private void BlowWiring(Vector3 at, Vector3 normal, int room, float metres)
    {
        Vector3 from = at + normal * 0.1f;
        Achievements.Harm before = Blame(new Achievements.Harm(Achievements.HarmKind.Trap));
        int down = 0;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            int figure = Guards.All[g].Figure;
            Vector3 feet = Figures.States[figure].Position, chest = feet + Vector3.UnitY * 1.2f;
            if (IsUp(g) && new Vector2(feet.X - at.X, feet.Z - at.Z).Length() <= metres && MathF.Abs(chest.Y - at.Y) < 1f && Level.HasLineOfSight(State, from, chest, room))
            {
                Mission.NoteStunned(figure, Tick);
                down += Guards.OnStruck(figure, at, Seconds, Events, certain: true) ? 1 : 0;
            }
        }

        Figures.Doing = before;
        DownedByTraps += down;
        Flash(from, 5f);
        Events.Add(new SimEvent(SimEventKind.WiringBlown, down, from, metres, normal));
        Guards.OnNoise(at, room, BoardNoiseMetres, gunshot: false, seconds: BoardNoticeSeconds);
    }

    /// <summary>Whether a switchboard has been blown, by its place in the list.</summary>
    public bool IsBoardBlown(int board) => _boardBlown is not null && board >= 0 && board < _boardBlown.Length && _boardBlown[board];

    /// <summary>The burnt-out boards are not there to begin with. Once, before anything is drawn.</summary>
    private void StepBoardsFirst()
    {
        if (_boardBlown is not null || Level.Def.Mission?.Favours?.Switchboards is not { Length: > 0 } boards)
        {
            return;
        }

        _boardBlown = new bool[boards.Length];
        _boardProp = [.. boards.Select(board => IndexOfProp(board.Id))];
        _boardBlownProp = [.. boards.Select(board => IndexOfProp(board.Id + SwitchboardDef.BlownSuffix))];
        foreach (int prop in _boardBlownProp.Where(prop => prop >= 0))
        {
            State.PropGone[prop] = true;
        }
    }

    /// <summary>The board a favour would be for: the one in the room looked into, or else the one in the player's own. âˆ’1 for none.</summary>
    private int BoardFor(FavoursDef def, int lookedAt)
    {
        int own = -1;
        for (int i = 0; i < def.Switchboards.Length; i++)
        {
            int room = Level.RoomIndex(def.Switchboards[i].Room);
            if (room == lookedAt && room >= 0)
            {
                return i;
            }

            own = room == Player.Room && room >= 0 ? i : own;
        }

        return own;
    }

    private string? SwitchboardRefusal(FavoursDef def, Vector3 eye, Vector3 forward, out int target, out Vector3 at)
    {
        int room = Player.Room >= 0 && Level.RayCast(State, eye, forward, FavourReachMetres, Player.Room, out RayHit hit) ? hit.Room : -1;
        target = BoardFor(def, room);
        at = target >= 0 ? def.Switchboards[target].At : eye;
        return target < 0 ? "THERE'S NO SWITCHBOARD THERE." : IsBoardBlown(target) ? "THAT ONE'S BLOWN ALREADY." : null;
    }

    private bool BlowSwitchboard(int board)
    {
        if (board < 0 || _boardBlown is null || _boardBlown[board])
        {
            return false;
        }

        SwitchboardDef def = Level.Def.Mission!.Favours!.Switchboards[board];
        _boardBlown[board] = true;
        if (_boardBlownProp[board] >= 0 && _boardProp[board] >= 0)
        {
            (State.PropGone[_boardProp[board]], State.PropGone[_boardBlownProp[board]]) = (true, false);
        }

        // Away from whichever wall it is on: towards the middle of its room is near enough.
        int room = Level.RoomIndex(def.Room);
        Vector2 middle = Level.Rooms[room].Centre;
        Vector3 inwards = new(middle.X - def.At.X, 0f, middle.Y - def.At.Z);
        BlowWiring(def.At, MathF.Abs(inwards.X) > MathF.Abs(inwards.Z) ? new Vector3(MathF.Sign(inwards.X), 0f, 0f) : new Vector3(0f, 0f, MathF.Sign(inwards.Z)), room, def.ShockMetres);
        return true;
    }
}
