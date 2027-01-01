using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A player who fights their way along LAIR (R34): it walks a list of places, finding its way by the
/// rooms and portals as the garrison do, and whenever somebody who could fight is in plain sight it
/// stops and deals with him (<see cref="FighterBot"/>). It stands in the open to shoot, which nobody
/// should: a stretch it wins, a person wins.
/// </summary>
internal sealed class LairFighter(GameSim sim, BotSkill skill, uint seed, int weapon = 1)
{
    private const float Step = FighterBot.Step, PointMetres = 0.25f, ArriveMetres = 0.4f, StuckSeconds = 1.5f;
    /// <summary>It lets go of Use this often, for things that want a fresh press; long enough to untie somebody (90 steps) in between.</summary>
    private const int UseHoldSteps = 240;

    /// <summary>Steps between one pull of the trigger and the next with a gun that wants one a round: four a second, an easy pace.</summary>
    private const int TriggerSteps = 15;

    private FighterBot? _made;

    private FighterBot _fighter => _made ??= new(sim, skill, seed, weapon) { LeavesAlone = LeavesAlone, AimsAfreshSeconds = AimsAfreshSeconds };

    /// <inheritdoc cref="FighterBot.AimsAfreshSeconds"/>
    public float AimsAfreshSeconds { get; init; } = float.MaxValue;

    private readonly RoutePath _path = new();
    private long _steps;

    /// <summary>Seconds this bot has spent with somebody in view.</summary>
    public float FightSeconds { get; private set; }

    private Vector2 Plan => new(sim.Player.Position.X, sim.Player.Position.Z);

    /// <summary>Held on every step, in a fight or out of one: Crouch, for somebody who never stands up.</summary>
    public CommandButtons Always { get; init; }

    /// <summary>If given, it gives up as soon as this is so.</summary>
    public Func<bool>? Stop { get; init; }

    private bool Over => Stop?.Invoke() == true || sim.PlayerDead || sim.Mission.Outcome is not SilverSight.Sim.Missions.MissionOutcome.Playing;

    private void Tick(in PlayerCommand command)
    {
        sim.Step(command with { Buttons = command.Buttons | Always }, Step);
        _steps++;
        AfterStep?.Invoke();
    }

    /// <summary>Held all the way between fights: nothing to run, Walk or Crouch to go quietly. Let go while <see cref="FightsWhen"/> says there is a fight.</summary>
    public CommandButtons Gait { get; init; }

    /// <summary>If given, it fights only while this is so: somebody sneaking leaves a man alone who has not noticed them.</summary>
    public Func<bool>? FightsWhen { get; init; }

    /// <summary>Whether it steps aside when something it can't see round (an open door's leaf) is in its way, as anybody would. The older missions' numbers were measured without.</summary>
    public bool SidestepsWhenStuck { get; init; }

    /// <summary>Called after every step it takes, for a test that wants to watch.</summary>
    public Action? AfterStep { get; init; }

    /// <summary>
    /// How near somebody in view must be before the bot stops to shoot: further off, a poor shot is
    /// wasting rounds, and a person would close up or keep going. A first guess for each skill.
    /// </summary>
    public float EngageMetres { get; init; } = skill.AimErrorDegrees > 3f ? 11f : skill.AimErrorDegrees > 1f ? 18f : 45f;

    /// <summary>What to do about something that is not a guard and has to be fought (QUARRY's helicopters): a command, or null to carry on.</summary>
    public Func<PlayerCommand?>? AlsoFights { get; init; }

    /// <summary>One step spent on whoever is in view and near enough to be worth it. False if nobody is.</summary>
    private bool Fight()
    {
        if (!_fighter.SeesSomeone || NearestInView() > EngageMetres || FightsWhen?.Invoke() == false)
        {
            // Nobody on the ground: whatever else the mission has that shoots.
            if (AlsoFights?.Invoke() is not PlayerCommand other)
            {
                return false;
            }

            Tick(other);
            FightSeconds += Step;
            return true;
        }

        // A launcher is not for men.
        if (sim.Weapons.Current is { Definition.Rocket: true })
        {
            Tick(PlayerCommand.Idle with { SelectWeapon = weapon });
            return true;
        }

        // Dry: the next gun. (The rifle, then the shotgun, then the pistol.)
        if (sim.Weapons.Current is { Magazine: 0, Reserve: 0 } && sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready)
        {
            for (int slot = 0; slot < sim.Weapons.Slots.Count; slot++)
            {
                int index = (slot + 2) % sim.Weapons.Slots.Count;
                if (sim.Weapons.Slots[index] is { Definition: { Kind: SilverSight.Sim.Weapons.WeaponKind.Gun, Rocket: false } } gun && gun.Magazine + gun.Reserve > 0)
                {
                    Tick(PlayerCommand.Idle with { SelectWeapon = index + 1 });
                    return true;
                }
            }
        }

        PlayerCommand next = _fighter.Next();
        if (MindsBystanders && SomebodyInTheWay())
        {
            HeldFireSeconds += Step;
            next = next with { Buttons = next.Buttons & ~CommandButtons.Fire };
        }

        if (HoldsFireWhen?.Invoke() == true)
        {
            HeldFireSeconds += Step;
            next = next with { Buttons = next.Buttons & ~CommandButtons.Fire };
        }

        if (PullsTheTrigger && _steps % TriggerSteps != 0 && sim.Weapons.Current is { Definition.Mode: not SilverSight.Sim.Weapons.FireMode.Automatic })
        {
            next = next with { Buttons = next.Buttons & ~CommandButtons.Fire };
        }

        Tick(next);
        FightSeconds += Step;
        return true;
    }

    /// <summary>Whether it lets go of the trigger between rounds, as a pistol wants. The older missions' numbers were measured without.</summary>
    public bool PullsTheTrigger { get; init; }

    /// <summary>Anybody it is not to shoot at yet, whatever they do.</summary>
    public Func<GuardState, bool>? LeavesAlone { get; init; }

    /// <summary>Whether it holds its fire while a bystander is near the line it is aiming along.</summary>
    public bool MindsBystanders { get; init; }

    /// <summary>If given, it does not pull the trigger while this is so: something behind him that must not be hit (FORTRESS's tanks).</summary>
    public Func<bool>? HoldsFireWhen { get; init; }

    /// <summary>Seconds it has held its fire for one.</summary>
    public float HeldFireSeconds { get; private set; }

    private bool SomebodyInTheWay()
    {
        const float clear = 0.9f, far = 60f;
        Vector3 aim = sim.Aim.Direction(sim.Player.Yaw, sim.Player.Pitch);
        foreach (Person person in sim.People.All)
        {
            FigureState body = sim.Figures.States[person.Figure];
            Vector3 chest = body.Position + Vector3.UnitY * 1f, to = chest - sim.ViewEye;
            float along = Vector3.Dot(to, aim);
            if (!body.Absent && !body.IsDown && along > 0f && along < far && (to - aim * along).Length() < clear
                && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Takes out the detonator, fires it, and takes its gun back.</summary>
    public bool Detonate()
    {
        int slot = sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.Detonator.Id);
        for (int i = 0; i < 300 && !Over && sim.Devices.ChargesWaiting > 0; i++)
        {
            bool ready = sim.Weapons.CurrentIndex == slot && sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready;
            Tick(ready ? PlayerCommand.Idle with { Buttons = i % 2 == 0 ? CommandButtons.Fire : CommandButtons.None }
                : sim.Weapons.CurrentIndex != slot && i % 30 == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle);
        }

        for (int i = 0; i < 60 && !Over; i++)
        {
            Tick(i == 0 ? PlayerCommand.Idle with { SelectWeapon = weapon } : PlayerCommand.Idle);
        }

        return sim.Devices.ChargesWaiting == 0;
    }

    private float NearestInView()
    {
        float best = float.MaxValue;
        foreach (GuardState guard in sim.Guards.All)
        {
            FigureState body = sim.Figures.States[guard.Figure];
            Vector3 chest = body.Position + Vector3.UnitY * 1.15f;
            if (!guard.Tailing && LeavesAlone?.Invoke(guard) != true && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve) && Vector3.Distance(chest, sim.ViewEye) < best
                && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room))
            {
                best = Vector3.Distance(chest, sim.ViewEye);
            }
        }

        return best;
    }

    /// <summary>Stands and fights whoever shows until a thing is so or time runs out.</summary>
    public bool Hold(float seconds, Func<bool> until)
    {
        for (int i = 0; i < seconds * 60f && !Over && !until(); i++)
        {
            if (!Fight())
            {
                Tick(_steps == 0 ? _fighter.Next() : PlayerCommand.Idle);
            }
        }

        return until();
    }

    /// <summary>Goes through each place in turn, fighting on the way. False if it died or stuck.</summary>
    public bool Go(params (float X, float Z)[] places)
    {
        foreach ((float x, float z) in places)
        {
            if (!GoTo(x, z))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Goes to a place on the floor it is on, or at a height if one is given, fighting on the way.</summary>
    public bool GoTo(float x, float z, float seconds = 240f, float? floorY = null)
    {
        Vector2 end = new(x, z);
        float left = seconds;
        bool OnFloor() => floorY is not float y || MathF.Abs(sim.Player.Position.Y - y) < 0.5f;
        for (int plans = 0; plans < 40 && !Over && left > 0f; plans++)
        {
            if (Vector2.Distance(Plan, end) < ArriveMetres && OnFloor())
            {
                return true;
            }

            Vector3 target = new(x, floorY ?? sim.Player.Position.Y, z);
            int room = sim.Level.FindRoom(target + Vector3.UnitY * 0.5f, sim.Player.Room);
            if (room < 0 || sim.Player.Room < 0 || !sim.Guards.Planner.Plan(sim.Player.Position, sim.Player.Room, target, room, _path))
            {
                // No way just now (a body in a doorway, a shut door): fight or wait a moment.
                for (int i = 0; i < 30 && !Over; i++, left -= Step)
                {
                    if (!Fight())
                    {
                        // Too near a thing for a way to begin there, perhaps: a step back, as anybody would.
                        Tick(SidestepsWhenStuck ? PlayerCommand.Idle with { Move = plans % 2 == 0 ? -Vector2.UnitY : Vector2.UnitX } : PlayerCommand.Idle);
                    }
                }

                continue;
            }

            Vector2 last = Plan;
            float still = 0f;
            _path.Next = 0;
            while (!Over && !_path.Done && left > 0f)
            {
                left -= Step;
                if (Fight())
                {
                    still = 0f;
                    continue;
                }

                Vector3 point = _path.Point(_path.Next);
                Vector2 to = new Vector2(point.X, point.Z) - Plan;
                if (to.Length() < (_path.Next == _path.Count - 1 ? ArriveMetres : PointMetres))
                {
                    _path.Next++;
                    continue;
                }

                float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
                CommandButtons buttons = CommandButtons.None;
                int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
                if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
                {
                    buttons |= CommandButtons.Use;
                }

                still = Vector2.Distance(Plan, last) > 0.25f ? 0f : still + Step;
                if (still == 0f)
                {
                    last = Plan;
                }
                else if (still > StuckSeconds)
                {
                    Tick(new PlayerCommand(new Vector2(0f, 1f), Math.Clamp(off, -0.2f, 0.2f), -sim.Player.Pitch, buttons | CommandButtons.Jump));
                    // Further each time, or it goes to and fro in front of something wide for good.
                    for (int i = 0; SidestepsWhenStuck && i < 24 + 10 * plans && !Over; i++, left -= Step)
                    {
                        Tick(new PlayerCommand(new Vector2(plans % 2 == 0 ? 1f : -1f, -0.3f), 0f, 0f, CommandButtons.None));
                    }

                    break;
                }

                Tick(new PlayerCommand(MathF.Abs(off) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), Math.Clamp(-sim.Player.Pitch, -0.1f, 0.1f), buttons | (FightsWhen?.Invoke() == true ? CommandButtons.None : Gait)));
            }
        }

        return !Over && Vector2.Distance(Plan, end) < ArriveMetres * 2f && OnFloor();
    }

    /// <summary>Faces a place at a height and holds Use until a thing is so, fighting if anybody shows.</summary>
    public bool Use(float x, float z, float height, float seconds, Func<bool> until)
    {
        for (int i = 0; i < seconds * 60f && !Over && !until(); i++)
        {
            if (Fight())
            {
                continue;
            }

            Vector3 to = new Vector3(x, sim.Player.Position.Y + height, z) - sim.ViewEye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) - sim.Player.Pitch;
            bool facing = MathF.Abs(yaw) < 0.05f && MathF.Abs(pitch) < 0.05f;
            Tick(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.2f, 0.2f), Math.Clamp(pitch, -0.2f, 0.2f), facing && _steps % UseHoldSteps != 0 ? CommandButtons.Use : CommandButtons.None));
        }

        return until();
    }

    /// <summary>Goes to where somebody fell (for what they carried), once they have.</summary>
    public bool GoToBody(string id, float waitSeconds = 60f)
    {
        int figure = LairRun.Figure(sim.Level, id);
        Hold(waitSeconds, () => sim.Figures.States[figure].IsDown);
        Vector3 at = sim.Figures.States[figure].Position;
        return sim.Figures.States[figure].IsDown && GoTo(at.X, at.Z);
    }
}

