using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Moving somebody who is down (R63, D-653), in all three acts: hold Use beside them to take them up, and use again to put them down
// or into a locker. They were dragged by the heels at first; now they are out of sight over the player's shoulder until they are put
// down (Gavin, 1 Jan 2027: "ideally itd just hide when carrying vs drag about"). Every number here is a first guess.
public sealed partial class GameSim
{
    /// <summary>How long Use is held to take up a body, in seconds.</summary>
    public const float CarryTakeSeconds = 0.5f;

    /// <summary>How near the player must be to some part of a body to take it up, in metres.</summary>
    public const float CarryReachMetres = 1.3f;

    /// <summary>How far in front of the player a body is put down, where there is room, in metres.</summary>
    public const float CarryPutDownMetres = 0.75f;

    /// <summary>The share of their usual speed the player has with somebody on their shoulder. It comes back the moment they are put down.</summary>
    public const float CarrySpeedScale = 0.45f;

    /// <summary>How near a locker the player must be to put a body in it, in metres.</summary>
    public const float LockerReachMetres = 1.2f;

    /// <summary>A locker or wardrobe shorter than this holds nobody, in metres.</summary>
    public const float LockerLeastHeight = 1.7f;

    /// <summary>Height of somebody lying down, in metres.</summary>
    private const float LyingHeight = 0.4f;

    private static readonly BodyShape LyingShape = new(Figures.BodyRadius, LyingHeight, 0.35f);

    private readonly BodyCollider _carryCollider = new();
    private readonly Matrix4x4[] _carryParts = new Matrix4x4[Skeleton.PartCount];
    private readonly HashSet<int> _lockersUsed = [];
    private int[]? _lockers;
    private float _carryTaking;
    private bool _carryWaiting;
    private bool _carryPutGunAway;

    /// <summary>The figure the player is carrying, or −1.</summary>
    public int Carrying { get; private set; } = -1;

    /// <summary>What Use would do for a body, or for the one on the player's shoulder.</summary>
    public UsePrompt CarryPrompt { get; private set; } = UsePrompt.None;

    /// <summary>Both hands are on a body: reaching for a weapon, or jumping, puts it down.</summary>
    private PlayerCommand WhileCarrying(in PlayerCommand acted)
    {
        const CommandButtons PutsDown = CommandButtons.Fire | CommandButtons.Aim | CommandButtons.Melee | CommandButtons.Holster | CommandButtons.Jump
            | CommandButtons.NextWeapon | CommandButtons.PreviousWeapon | CommandButtons.Gadget;
        if (Carrying < 0)
        {
            return acted;
        }

        if ((acted.Buttons & PutsDown) == 0 && acted.SelectWeapon == 0)
        {
            Player.SpeedScale *= CarrySpeedScale;
            return acted;
        }

        PutBodyDown();

        // The press that put it down does nothing else: the gun is on its way up again by itself.
        return acted with { Buttons = acted.Buttons & ~PutsDown };
    }

    /// <summary>
    /// A step of taking up a body, carrying it, and putting it down. Doors come first, in hand or not, so a body can be taken
    /// through one.
    /// </summary>
    /// <param name="pressed">Use was pressed this step and nothing else had a use for it.</param>
    /// <param name="held">Use is down.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    /// <returns>True if the press was about a body.</returns>
    private bool StepCarry(bool pressed, bool held, float stepSeconds)
    {
        CarryPrompt = UsePrompt.None;
        if (Carrying >= 0)
        {
            return StepCarrying(pressed);
        }

        int near = PlayerDead || Boarded || InScene || Captive || Player.OnLadder || Player.Swimming || Devices.Mode != ScreenMode.None ? -1 : BodyInReach();

        // Only a press that found nothing else to do begins it: the hold on a door or a reader never goes on to take a body.
        _carryWaiting = near >= 0 && held && (_carryWaiting || pressed);
        _carryTaking = _carryWaiting ? _carryTaking + stepSeconds : 0f;
        if (near < 0)
        {
            return false;
        }

        CarryPrompt = new UsePrompt("CARRY BODY", MathF.Min(1f, _carryTaking / CarryTakeSeconds), true);
        if (_carryTaking >= CarryTakeSeconds)
        {
            Carrying = near;
            _carryWaiting = false;
            _carryTaking = 0f;
            _carryPutGunAway = Weapons.PutAway();

            // Out of sight, and out of everybody's way, as if in a locker, until it is put down.
            FigureState body = Figures.States[near];
            body.Moved = body.Stowed = true;
            ForgetMachinesMetBy(near);
            Events.Add(new SimEvent(SimEventKind.BodyTaken, near, body.Position));
        }

        return pressed;
    }

    private bool StepCarrying(bool pressed)
    {
        // Used again by a pursuit, or the player went down, or up a ladder, or into deep water, or was taken out of their own hands.
        FigureState body = Figures.States[Carrying];
        if (!body.IsDown || body.Absent || PlayerDead || Boarded || InScene || Captive || Player.OnLadder || Player.Swimming)
        {
            PutBodyDown();
            return false;
        }

        int locker = LockerInReach();
        CarryPrompt = new UsePrompt(locker >= 0 ? "HIDE BODY" : BeltToLayOn(AheadToPutDown()) is not null ? "PUT BODY ON BELT" : "PUT DOWN BODY", 0f, true);
        if (!pressed)
        {
            return false;
        }

        if (locker >= 0)
        {
            _lockersUsed.Add(locker);
            Messages.Add("BODY HIDDEN");
        }

        PutBodyDown(inLocker: locker >= 0);
        return true;
    }

    /// <summary>Whoever is carried is put on the floor in front of the player, or left out of sight in a locker. The gun comes back, and so does the player's speed.</summary>
    private void PutBodyDown(bool inLocker = false)
    {
        int figure = Carrying;
        FigureState body = Figures.States[figure];
        Carrying = -1;
        if (_carryPutGunAway && !PlayerDead)
        {
            Weapons.BringBack();
        }

        _carryPutGunAway = false;

        // Made whole again and sent somewhere else meanwhile: not the player's to put anywhere.
        if (!body.IsDown || body.Absent)
        {
            body.Stowed = false;
            return;
        }

        (Vector3 at, int room) = PlaceToPutDown();
        Figures.Place(figure, at, Player.Yaw + MathF.PI / 2f, room);
        Figures.RememberPlace(figure);
        body.Stowed = inLocker;
        Events.Add(new SimEvent(inLocker ? SimEventKind.BodyStowed : SimEventKind.BodyDropped, figure, at));
    }

    private Vector3 AheadToPutDown() => Player.Position + new Vector3(-MathF.Sin(Player.Yaw), 0f, -MathF.Cos(Player.Yaw)) * CarryPutDownMetres;

    /// <summary>The floor in front of the player, held off walls and furniture as anybody is; their own feet where there is none.</summary>
    private (Vector3 At, int Room) PlaceToPutDown()
    {
        Vector2 mine = new(Player.Position.X, Player.Position.Z), ahead = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        Vector2 plan = mine + ahead * CarryPutDownMetres, unused = Vector2.Zero;
        float feet = Player.Position.Y;

        // From the floor beside a belt, or on it: laid along the middle of it, to go where it goes (GameSim.BeltBodies.cs).
        if (BeltToLayOn(AheadToPutDown()) is (Vector3 on, int beltRoom))
        {
            return (on, beltRoom);
        }

        Vector3 waist = Player.Position + Vector3.UnitY * LyingHeight;
        int room = Level.FindRoom(new Vector3(plan.X, waist.Y, plan.Y), Player.Room);
        if (room >= 0)
        {
            _carryCollider.Gather(Level, State, plan, feet, LyingShape, room, LyingShape.Radius + 0.3f);
            plan = _carryCollider.PushOut(Level, plan, feet, LyingShape, ref unused);
            room = Level.FindRoom(new Vector3(plan.X, waist.Y, plan.Y), room);
        }

        if (room < 0 || !Level.HasLineOfSight(State, waist, new Vector3(plan.X, waist.Y, plan.Y), Player.Room))
        {
            (plan, room) = (mine, Player.Room);
        }

        _carryCollider.Gather(Level, State, plan, feet, LyingShape, room, LyingShape.Radius + 0.3f);
        return (new Vector3(plan.X, _carryCollider.SupportHeight(Level, plan, feet, LyingShape, Level.Rooms[room].FloorAt(plan)), plan.Y), room);
    }

    /// <summary>The nearest body lying on the floor that the player faces, can see and can reach, or −1.</summary>
    private int BodyInReach()
    {
        int nearest = -1;
        float best = CarryReachMetres;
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

            Figures.PlaceParts(i, Seconds, _carryParts);
            Vector3 chest = _carryParts[(int)BodyPart.Torso].Translation;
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
