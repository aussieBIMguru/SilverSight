using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// Somebody who knows the guards' rounds, and crosses a floor crouched without coming into anybody's view. Before each leg it finds out
/// where everybody will be (the same game played again up to now, and then on with nobody touching the controls), looks for a way that is
/// out of sight of them all, and walks it with the commands a person would send. It keeps to ways that are still out of sight if it is
/// <see cref="SlackSeconds"/> early or late, so that what it can do, a person who has watched the rounds can.
/// </summary>
/// <param name="make">Makes the game afresh, the same every time.</param>
/// <param name="floorY">The floor it is on.</param>
/// <param name="low">The least X and Z it may go to.</param>
/// <param name="high">The most.</param>
internal sealed class UnseenWalker(Func<GameSim> make, float floorY, Vector2 low, Vector2 high)
{
    /// <summary>The side of a square, and the time to the next one: a little under the pace of a crouched player.</summary>
    private const float Cell = 0.4f, SlotSeconds = 16f / 60f;

    private const int SlotSteps = 16, Slack = 2;

    /// <summary>How early or late it may be anywhere on its way and still not be seen.</summary>
    public const float SlackSeconds = Slack * SlotSeconds;

    /// <summary>How far ahead it looks, in seconds: as long as anybody would wait for a chance.</summary>
    private const float HorizonSeconds = 120f;

    private const float Step = 1f / 60f, BodyMetres = 0.33f, HeadHeight = 0.92f, LegHeight = 0.3f;

    private static readonly (int X, int Z)[] Ways = [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)];

    private readonly List<PlayerCommand> _sent = [];
    private readonly int _wide = (int)((high.X - low.X) / Cell) + 1, _deep = (int)((high.Y - low.Y) / Cell) + 1;
    private readonly Dictionary<int, bool> _stand = [];

    /// <summary>The nearest it could get to where it was going, and how many squares it could be in at all: for when there is no way.</summary>
    private Vector2 _furthest;

    private int _reached;

    private readonly record struct Watcher(int Figure, Vector3 Eye, float Yaw, int Room);

    /// <summary>Where everybody was to be on the leg it is on, where it was itself to be, and the first who was not where he should be.</summary>
    private List<Watcher>[] _ahead = [];

    private Vector2 _due;
    private string _strayed = string.Empty;

    /// <summary>The game it is playing.</summary>
    public GameSim Sim { get; } = make();

    /// <summary>Whether anybody has made it out, in all this time.</summary>
    public bool Seen { get; private set; }

    /// <summary>Why it gave up, if it did.</summary>
    public string Trouble { get; private set; } = string.Empty;

    /// <summary>Sends one command, and keeps it to play again.</summary>
    public void Tick(PlayerCommand command)
    {
        _sent.Add(command);
        Advance(Sim, command);
        Seen |= Sim.Guards.All.Any(guard => guard.HasSpotted && MathF.Abs(Sim.Figures.States[guard.Figure].Position.Y - floorY) < 1f);
        if (FirstNoticed.Length == 0 && Sim.Guards.All.FirstOrDefault(guard => guard.Notice > 0.02f && !Sim.Figures.States[guard.Figure].IsDown) is { } who)
        {
            Vector3 him = Sim.Figures.States[who.Figure].Position;
            FirstNoticed = $"yaw {Sim.Figures.States[who.Figure].Yaw * 180f / MathF.PI:0}, due {_due.X:0.0},{_due.Y:0.0}{_strayed}; first noticed {(who.SeesPlayer ? "by eye" : "by ear")} by {Sim.Level.Figures[who.Figure].Def.Id} at {him.X:0.0},{him.Z:0.0} ({who.Mind}) from {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0} at {Sim.Seconds:0} s";
        }
    }

    /// <summary>The first time anybody had the least idea, and how: for when it goes wrong.</summary>
    public string FirstNoticed { get; private set; } = string.Empty;

    private static void Advance(GameSim sim, in PlayerCommand command)
    {
        sim.Step(command, Step);
        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Guards.Spoken.Clear();
    }

    /// <summary>Stays where it is, down low.</summary>
    public void Wait(float seconds)
    {
        for (int i = 0; i < seconds / Step; i++)
        {
            Tick(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch });
        }
    }

    /// <summary>Goes to a place, out of sight all the way and for a while after it is there.</summary>
    public bool GoTo(float x, float z, float staysSeconds)
    {
        if (Find(new Vector2(x, z), (int)(staysSeconds / SlotSeconds) + 1) is not { } way)
        {
            Trouble = $"no way to {x},{z} (got to {_furthest.X:0.0},{_furthest.Y:0.0} of {_reached} squares) from {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0} at {Sim.Seconds:0} s";
            return false;
        }

        for (int i = 0; i < (way.Count - 1) * SlotSteps + 30 && !Seen && !Sim.PlayerDead; i++)
        {
            // Where it should be a quarter of a second from now.
            float at = MathF.Min(way.Count - 1, (i + 15) / (float)SlotSteps);
            int from = (int)at;
            if (i % SlotSteps == 0 && i / SlotSteps < _ahead.Length && _strayed.Length == 0)
            {
                foreach (Watcher who in _ahead[i / SlotSteps])
                {
                    FigureState him = Sim.Figures.States[who.Figure];
                    if (!him.IsDown && Vector3.Distance(him.Position + Vector3.UnitY * Sim.Guards.Tuning.EyeHeight, who.Eye) > 0.3f)
                    {
                        _strayed = $"; {Sim.Level.Figures[who.Figure].Def.Id} strayed at {Sim.Seconds:0.0} s to {him.Position.X:0.0},{him.Position.Z:0.0} from {who.Eye.X:0.0},{who.Eye.Z:0.0} ({Sim.Guards.All.First(guard => guard.Figure == who.Figure).Mind})";
                    }
                }
            }

            Walk(Vector2.Lerp(way[from], way[Math.Min(from + 1, way.Count - 1)], at - from));
        }

        Vector2 here = new(Sim.Player.Position.X, Sim.Player.Position.Z);
        if (!Seen && Vector2.Distance(here, way[^1]) > 0.5f)
        {
            Trouble = $"held up at {here.X:0.0},{here.Y:0.0} on the way to {x},{z}";
        }

        return Trouble.Length == 0 && !Seen && !Sim.PlayerDead;
    }

    /// <summary>Where it points its gun as it goes, in radians: at the floor. A gun held on somebody's back is a hold-up, and then nobody is where they should be.</summary>
    private const float LooksDown = -0.6f;

    private void Walk(Vector2 target)
    {
        _due = target;
        Vector2 to = target - new Vector2(Sim.Player.Position.X, Sim.Player.Position.Z);
        CommandButtons buttons = CommandButtons.Crouch;
        int door = Sim.Doors.FindUsable(Sim.Player.Eye, Sim.Player.Yaw, Sim.Player.Room, Sim.Player.Tuning.UseReach, Sim.Player.Tuning.UseConeCosine);
        if (door >= 0 && Sim.Doors.Phase(door) == DoorPhase.Closed && _sent.Count % 10 == 0)
        {
            buttons |= CommandButtons.Use;
        }

        float off = to.Length() < 0.06f ? 0f : MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - Sim.Player.Yaw, MathF.Tau);
        Tick(new PlayerCommand(to.Length() > 0.1f && MathF.Abs(off) < 0.6f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), Math.Clamp(LooksDown - Sim.Player.Pitch, -0.1f, 0.1f), buttons));
    }

    /// <summary>Faces something and holds a button until a thing is so.</summary>
    public bool At(Func<Vector3> thing, CommandButtons press, float seconds, Func<bool> until)
    {
        for (int i = 0; i < seconds / Step && !Seen && !until(); i++)
        {
            Vector3 to = thing() - Sim.ViewEye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) - Sim.Player.Pitch;
            bool on = MathF.Abs(yaw) < 0.02f && MathF.Abs(pitch) < 0.02f;
            Tick(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.2f, 0.2f), Math.Clamp(pitch, -0.2f, 0.2f), CommandButtons.Crouch | (on && (press == CommandButtons.Use || i % 15 == 0) ? press : CommandButtons.None)));
        }

        if (!Seen && !until())
        {
            Trouble = $"could not do it at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}";
        }

        return !Seen && until();
    }

    private Vector2 Middle(int cell) => low + new Vector2(cell % _wide, cell / _wide) * Cell;

    /// <summary>Whether nothing solid is between two places, with any door near the second of them open: it opens each as it comes to it.</summary>
    private bool Clear(Vector3 from, Vector3 to, int room = -1)
    {
        int near = -1;
        for (int i = 0; i < Sim.Level.Doors.Count; i++)
        {
            Portal door = Sim.Level.Portals[Sim.Level.Doors[i]];
            near = MathF.Abs(door.Sill - floorY) < 1f && Vector2.Distance((door.A + door.B) / 2f, new Vector2(to.X, to.Z)) < DoorMetres ? i : near;
        }

        if (!_doors.TryGetValue(near, out LevelState? state))
        {
            state = _doors[near] = new LevelState(Sim.Level);
            if (near >= 0)
            {
                state.DoorOpen[near] = 1f;
            }
        }

        return Sim.Level.HasClearSight(state, from, to, room);
    }

    /// <summary>How far off its line it may be, in metres, and still be out of sight.</summary>
    private const float SideMetres = 0.2f;

    /// <summary>How near a door is when it may be standing open because of whoever is there.</summary>
    private const float DoorMetres = 1.9f;

    private readonly Dictionary<int, LevelState> _doors = [];

    private bool NearDoorway(Vector2 at) => Sim.Level.Portals.Any(portal => MathF.Abs(portal.Sill - floorY) < 1f && Vector2.Distance((portal.A + portal.B) / 2f, at) < 0.45f);

    /// <summary>Whether a body fits here.</summary>
    private bool Stands(int cell)
    {
        if (_stand.TryGetValue(cell, out bool known))
        {
            return known;
        }

        Vector2 at = Middle(cell);
        Vector3 waist = new(at.X, floorY + 0.5f, at.Y);
        int room = Sim.Level.FindRoom(waist);

        // From above as well: a line that starts inside a crate does not find it. (There is no above in a doorway, and nothing stands in one.)
        Vector3 above = waist + Vector3.UnitY * 1.9f;
        bool fits = room >= 0 && (NearDoorway(at) || Clear(above, waist - Vector3.UnitY * 0.1f, room));
        for (int i = 0; i < 12 && fits; i++)
        {
            float turn = i * MathF.Tau / 12f;
            fits = Clear(waist, waist + new Vector3(MathF.Cos(turn), 0f, MathF.Sin(turn)) * BodyMetres, room);
        }

        return _stand[cell] = fits;
    }

    /// <summary>Where everybody will be, at the start of each slot from now on.</summary>
    private List<Watcher>[] Ahead()
    {
        GameSim later = make();
        foreach (PlayerCommand command in _sent)
        {
            Advance(later, command);
        }

        List<Watcher>[] all = new List<Watcher>[(int)(HorizonSeconds / SlotSeconds)];
        for (int slot = 0; slot < all.Length; slot++)
        {
            all[slot] = [.. later.Guards.All.Where(guard => guard.Mind != GuardMind.Reserve).Select(guard => (guard.Figure, Body: later.Figures.States[guard.Figure]))
                .Where(one => !one.Body.Absent && !one.Body.IsDown && MathF.Abs(one.Body.Position.Y - floorY) < 1f)
                .Select(one => new Watcher(one.Figure, one.Body.Position + Vector3.UnitY * later.Guards.Tuning.EyeHeight, one.Body.Yaw, one.Body.Room))];
            for (int i = 0; i < SlotSteps; i++)
            {
                Advance(later, PlayerCommand.Idle with { Buttons = CommandButtons.Crouch });
            }
        }

        return all;
    }

    private List<Vector2>? Find(Vector2 goal, int stays)
    {
        List<Watcher>[] ahead = _ahead = Ahead();
        int slots = ahead.Length, cells = _wide * _deep;
        sbyte[] seen = new sbyte[slots * cells];
        int[] from = new int[slots * cells];
        Array.Fill(from, -1);
        float reach = Sim.Guards.Tuning.SightMetres * Sim.Guards.Tuning.SenseRangeScale, cone = MathF.Cos((Sim.Guards.Tuning.EdgeDegrees + 4f) * MathF.PI / 180f);

        bool InView(int slot, int cell)
        {
            ref sbyte known = ref seen[slot * cells + cell];
            if (known == 0)
            {
                Vector2 at = Middle(cell);
                known = ahead[slot].Any(who =>
                {
                    Vector2 flat = at - new Vector2(who.Eye.X, who.Eye.Z);
                    float far = flat.Length();

                    // Nobody goes so close behind a man that he walks into them.
                    if (far >= reach || (far >= 1.2f && Vector2.Dot(flat / far, new Vector2(-MathF.Sin(who.Yaw), -MathF.Cos(who.Yaw))) <= cone))
                    {
                        return false;
                    }

                    // To either side of where it means to be as well: nobody keeps to a line to the inch.
                    Vector2 side = new Vector2(-flat.Y, flat.X) / MathF.Max(far, 0.01f) * SideMetres;
                    return Clear(who.Eye, new Vector3(at.X, floorY + LegHeight, at.Y), who.Room)
                        || Clear(who.Eye, new Vector3(at.X + side.X, floorY + HeadHeight, at.Y + side.Y), who.Room)
                        || Clear(who.Eye, new Vector3(at.X - side.X, floorY + HeadHeight, at.Y - side.Y), who.Room);
                }) ? (sbyte)1 : (sbyte)-1;
            }

            return known > 0;
        }

        bool Hidden(int slot, int cell)
        {
            for (int s = Math.Max(0, slot - Slack); s <= Math.Min(slots - 1, slot + Slack); s++)
            {
                if (InView(s, cell))
                {
                    return false;
                }
            }

            return true;
        }

        Vector2 here = new(Sim.Player.Position.X, Sim.Player.Position.Z);
        int start = Enumerable.Range(0, cells).Where(Stands).MinBy(cell => Vector2.Distance(Middle(cell), here));
        int end = Enumerable.Range(0, cells).Where(Stands).MinBy(cell => Vector2.Distance(Middle(cell), goal));
        List<int> edge = [start];
        for (int slot = 0; slot + 1 < slots && edge.Count > 0; slot++)
        {
            if (edge.Contains(end) && slot + stays < slots && Enumerable.Range(slot, stays).All(s => Hidden(s, end)))
            {
                List<Vector2> way = [];
                for (int s = slot, cell = end; s >= 0; s--)
                {
                    way.Insert(0, Middle(cell));
                    cell = s > 0 ? from[s * cells + cell] : cell;
                }

                return way;
            }

            List<int> next = [];
            foreach (int cell in edge)
            {
                foreach ((int dx, int dz) in Ways)
                {
                    int x = cell % _wide + dx, z = cell / _wide + dz, to = z * _wide + x;
                    if (x < 0 || z < 0 || x >= _wide || z >= _deep || from[(slot + 1) * cells + to] >= 0 || !Stands(to) || (slot + 1 > Slack && !Hidden(slot + 1, to)))
                    {
                        continue;
                    }

                    Vector2 a = Middle(cell), b = Middle(to);
                    if (cell == to || Clear(new Vector3(a.X, floorY + 0.5f, a.Y), new Vector3(b.X, floorY + 0.5f, b.Y)))
                    {
                        from[(slot + 1) * cells + to] = cell;
                        next.Add(to);
                    }
                }
            }

            edge = next;
        }

        int[] been = [.. Enumerable.Range(0, cells).Where(cell => Enumerable.Range(0, slots).Any(slot => from[slot * cells + cell] >= 0))];
        _reached = been.Length;
        _furthest = been.Length == 0 ? here : Middle(been.MinBy(cell => Vector2.Distance(Middle(cell), goal)));
        return null;
    }
}
