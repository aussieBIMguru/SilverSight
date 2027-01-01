using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Moving somebody who is down (R63, D-653), in all three acts: hold Use beside them, drag them by the heels with no gun up,
// and leave them in the dark or in a locker. Every number here is a first guess.
public sealed partial class GameSim
{
    /// <summary>How long Use is held to take hold of a body, in seconds.</summary>
    public const float DragTakeSeconds = 0.5f;

    /// <summary>How near the player must be to some part of a body to take hold of it, in metres.</summary>
    public const float DragReachMetres = 1.3f;

    /// <summary>How far behind the player a body trails, in metres.</summary>
    public const float DragTrailMetres = 0.75f;

    /// <summary>A body caught on something this far off is let go of, in metres.</summary>
    public const float DragLostMetres = 1.9f;

    /// <summary>The share of their usual speed the player drags at.</summary>
    public const float DragSpeedScale = 0.45f;

    /// <summary>How near a locker the player must be to put a body in it, in metres.</summary>
    public const float LockerReachMetres = 1.2f;

    /// <summary>A locker or wardrobe shorter than this holds nobody, in metres.</summary>
    public const float LockerLeastHeight = 1.7f;

    /// <summary>How fast a body swings round to trail by its heels, in radians a second.</summary>
    private const float DragTurnPerSecond = 5f;

    /// <summary>Height of what trails: somebody lying down, in metres.</summary>
    private const float LyingHeight = 0.4f;

    private static readonly BodyShape LyingShape = new(Figures.BodyRadius, LyingHeight, 0.35f);

    private readonly BodyCollider _dragCollider = new();
    private readonly Matrix4x4[] _dragParts = new Matrix4x4[Skeleton.PartCount];
    private readonly HashSet<int> _lockersUsed = [];
    private int[]? _lockers;
    private float _dragTaking;
    private bool _dragWaiting;
    private bool _dragPutGunAway;

    /// <summary>The figure the player is dragging, or −1.</summary>
    public int Dragging { get; private set; } = -1;

    /// <summary>What Use would do for a body, or for the one in hand.</summary>
    public UsePrompt DragPrompt { get; private set; } = UsePrompt.None;

    /// <summary>Both hands are on a body: reaching for a weapon, or jumping, lets go of it.</summary>
    private PlayerCommand WhileDragging(in PlayerCommand acted)
    {
        const CommandButtons LetsGo = CommandButtons.Fire | CommandButtons.Aim | CommandButtons.Melee | CommandButtons.Holster | CommandButtons.Jump
            | CommandButtons.NextWeapon | CommandButtons.PreviousWeapon | CommandButtons.Gadget;
        if (Dragging < 0)
        {
            return acted;
        }

        if ((acted.Buttons & LetsGo) == 0 && acted.SelectWeapon == 0)
        {
            Player.SpeedScale *= DragSpeedScale;
            return acted;
        }

        LetGoOfBody();

        // The press that let go does nothing else: the gun is on its way up again by itself.
        return acted with { Buttons = acted.Buttons & ~LetsGo };
    }

    /// <summary>
    /// A step of taking hold of a body, dragging it, and letting go. Doors come first, in hand or not, so a body can be taken
    /// through one.
    /// </summary>
    /// <param name="pressed">Use was pressed this step and nothing else had a use for it.</param>
    /// <param name="held">Use is down.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    /// <returns>True if the press was about a body.</returns>
    private bool StepDrag(bool pressed, bool held, float stepSeconds)
    {
        DragPrompt = UsePrompt.None;
        if (Dragging >= 0)
        {
            return StepDragging(pressed);
        }

        int near = PlayerDead || Boarded || InScene || Captive || Player.OnLadder || Devices.Mode != ScreenMode.None ? -1 : BodyInReach();

        // Only a press that found nothing else to do begins it: the hold on a door or a reader never goes on to take a body.
        _dragWaiting = near >= 0 && held && (_dragWaiting || pressed);
        _dragTaking = _dragWaiting ? _dragTaking + stepSeconds : 0f;
        if (near < 0)
        {
            return false;
        }

        DragPrompt = new UsePrompt("DRAG BODY", MathF.Min(1f, _dragTaking / DragTakeSeconds), true);
        if (_dragTaking >= DragTakeSeconds)
        {
            Dragging = near;
            _dragWaiting = false;
            _dragTaking = 0f;
            _dragPutGunAway = Weapons.PutAway();
            Figures.States[near].Moved = true;
            Events.Add(new SimEvent(SimEventKind.BodyTaken, near, Figures.States[near].Position));
        }

        return pressed;
    }

    private bool StepDragging(bool pressed)
    {
        // Used again by a pursuit, or the player went down, or up a ladder, or was taken out of their own hands.
        FigureState body = Figures.States[Dragging];
        if (!body.IsDown || body.Absent || PlayerDead || Boarded || InScene || Captive || Player.OnLadder)
        {
            LetGoOfBody();
            return false;
        }

        if (Vector3.Distance(body.Position, Player.Position) > DragLostMetres)
        {
            LetGoOfBody();
            return false;
        }

        int locker = LockerInReach();
        DragPrompt = new UsePrompt(locker >= 0 ? "HIDE BODY" : "LET GO", 0f, true);
        if (!pressed)
        {
            return false;
        }

        if (locker >= 0)
        {
            _lockersUsed.Add(locker);
            body.Stowed = true;
            Events.Add(new SimEvent(SimEventKind.BodyStowed, Dragging, body.Position));
            Messages.Add("BODY HIDDEN");
        }

        LetGoOfBody();
        return true;
    }

    /// <summary>
    /// The body follows as if on a short rope, and walls and furniture hold it as they hold anybody. After the guards' step,
    /// which notes where every man was: moved before it, he would be drawn in jerks.
    /// </summary>
    private void TrailBody(float stepSeconds)
    {
        if (Dragging < 0)
        {
            return;
        }

        FigureState body = Figures.States[Dragging];
        Figures.RememberPlace(Dragging);
        Vector2 mine = new(Player.Position.X, Player.Position.Z), from = new(body.Position.X, body.Position.Z);
        Vector2 away = from - mine;
        float apart = away.Length();
        Vector2 direction = apart > 1e-3f ? away / apart : new Vector2(MathF.Sin(Player.Yaw), MathF.Cos(Player.Yaw));
        Vector2 plan = apart > DragTrailMetres ? mine + direction * DragTrailMetres : from;
        Vector2 unused = Vector2.Zero;
        _dragCollider.Gather(Level, State, plan, body.Position.Y, LyingShape, body.Room, LyingShape.Radius + 0.3f);
        plan = _dragCollider.PushOut(Level, plan, body.Position.Y, LyingShape, ref unused);
        int room = Level.FindRoom(new Vector3(plan.X, body.Position.Y + LyingHeight, plan.Y), body.Room);
        if (room < 0)
        {
            plan = from;
            room = body.Room;
        }

        float y = _dragCollider.SupportHeight(Level, plan, body.Position.Y, LyingShape, Level.Rooms[room].FloorAt(plan));

        // By the heels: whichever way he fell, his head goes round to the far side from the player.
        Figures.PlaceParts(Dragging, Seconds, _dragParts);
        Vector3 head = _dragParts[(int)BodyPart.Head].Translation - body.Position;
        float turn = new Vector2(head.X, head.Z).LengthSquared() > 0.04f
            ? MathF.IEEERemainder(MathF.Atan2(direction.X, direction.Y) - MathF.Atan2(head.X, head.Z), MathF.Tau) : 0f;
        float most = DragTurnPerSecond * stepSeconds;
        Figures.Place(Dragging, new Vector3(plan.X, y, plan.Y), body.Yaw + Math.Clamp(turn, -most, most), room);
    }

    private void LetGoOfBody()
    {
        int figure = Dragging;
        Dragging = -1;
        Figures.RememberPlace(figure);
        if (_dragPutGunAway && !PlayerDead)
        {
            Weapons.BringBack();
        }

        _dragPutGunAway = false;
        if (!Figures.States[figure].Stowed)
        {
            Events.Add(new SimEvent(SimEventKind.BodyDropped, figure, Figures.States[figure].Position));
        }
    }

    /// <summary>The nearest body lying on the floor that the player faces, can see and can reach, or −1.</summary>
    private int BodyInReach()
    {
        int nearest = -1;
        float best = DragReachMetres;
        Vector2 facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        for (int i = 0; i < Figures.States.Count; i++)
        {
            // Still falling, slumped in a seat, or nowhere near: not yet, or not at all.
            FigureState body = Figures.States[i];
            if (!body.IsDown || !body.Settled || body.Stowed || body.Absent || body.DownClip is not null
                || Vector3.DistanceSquared(body.Position, Player.Position) > 9f)
            {
                continue;
            }

            Figures.PlaceParts(i, Seconds, _dragParts);
            Vector3 chest = _dragParts[(int)BodyPart.Torso].Translation;
            foreach (Vector3 point in (ReadOnlySpan<Vector3>)[body.Position, chest])
            {
                Vector2 to = new(point.X - Player.Position.X, point.Z - Player.Position.Z);
                float distance = to.Length();
                bool ahead = distance < 0.4f || Vector2.Dot(to / distance, facing) > 0.5f;
                if (distance < best && ahead && MathF.Abs(point.Y - Player.Position.Y) < 1f
                    && Level.HasLineOfSight(State, Player.Eye, point + Vector3.UnitY * 0.3f, Player.Room))
                {
                    best = distance;
                    nearest = i;
                }
            }
        }

        return nearest;
    }

    /// <summary>An empty locker or wardrobe the player faces and can reach, as a prop's place in the level's list, or −1. Each holds one.</summary>
    private int LockerInReach()
    {
        _lockers ??= [.. Enumerable.Range(0, Level.Props.Count).Where(i => IsLocker(Level.Props[i].Def))];
        Vector2 mine = new(Player.Position.X, Player.Position.Z), facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        foreach (int prop in _lockers)
        {
            PropDef def = Level.Props[prop].Def;
            Vector2 nearest = Vector2.Clamp(mine, new Vector2(def.Min.X, def.Min.Z), new Vector2(def.Max.X, def.Max.Z));
            float distance = Vector2.Distance(nearest, mine);
            if (!State.PropGone[prop] && !_lockersUsed.Contains(prop) && distance < LockerReachMetres
                && MathF.Abs(def.Min.Y - Player.Position.Y) < 0.6f
                && (distance < 0.05f || Vector2.Dot((nearest - mine) / distance, facing) > 0.5f)
                && Level.Rooms[Player.Room].Def.Id == def.Room)
            {
                return prop;
            }
        }

        return -1;
    }

    /// <summary>Whether something in a level is a locker or a wardrobe tall enough for a body: by its name or its look, so the older levels' serve too.</summary>
    public static bool IsLocker(PropDef prop) =>
        prop.Max.Y - prop.Min.Y >= LockerLeastHeight
        && (prop.Id.Contains("locker", StringComparison.Ordinal) || prop.Id.Contains("wardrobe", StringComparison.Ordinal)
            || prop.Texture.StartsWith("locker", StringComparison.Ordinal));
}
