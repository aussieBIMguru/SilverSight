using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Support;

/// <summary>How a rig bot goes about it.</summary>
internal enum RigStyle
{
    /// <summary>Upright, at a run, rifle in hand: it shoots whoever it sees and doesn't care who hears.</summary>
    Loud,
    /// <summary>Crouched, so its feet make no sound, with the silenced pistol: it shoots only to stay unseen.</summary>
    Quiet,
}

/// <summary>How a run of the whole rig ended.</summary>
/// <param name="Finished">True if it stood on the helipad with every job done.</param>
/// <param name="Died">True if it was killed.</param>
/// <param name="AlarmRaised">True if the alarm rang at any moment.</param>
/// <param name="LastJob">The job it was on when the run ended: where a failed run got stuck.</param>
/// <param name="Seconds">Sim time the run took.</param>
/// <param name="Health">Health at the end.</param>
/// <param name="GuardsDown">Guards dead or knocked out at the end.</param>
/// <param name="Armour">Armour at the end.</param>
/// <param name="MissionComplete">True if the rig's mission was completed: every objective at its difficulty, and the helipad.</param>
/// <param name="Failed">The ids of the objectives that failed, joined by commas; empty if none did.</param>
/// <param name="CrewSaved">How many of the crew reached the helipad.</param>
internal readonly record struct RigRun(
    bool Finished, bool Died, bool AlarmRaised, string LastJob, float Seconds, float Health, int GuardsDown, float Armour,
    bool MissionComplete = false, string Failed = "", int CrewSaved = 0);

/// <summary>
/// A player who clears the rig (R10): from the boat landing, up through the block, across the drill hall to
/// the secure wing for the files, the ledger and the generator, and out over the deck to the helipad. It
/// sends only the commands a person could: look, move, Use, fire. It finds its way with the rooms and
/// portals, as guards do.
/// </summary>
/// <remarks>
/// It proves the route can be done, with every door, card, terminal, safe and charge on it, in the middle of
/// the garrison. It can't say whether the route is fair or fun.
/// </remarks>
/// <remarks>Freeing the crew and waiting for them on the helipad (R12) are in <c>RigBot.Crew.cs</c>.</remarks>
internal sealed partial class RigBot
{
    public const float Step = 1f / 60f;

    /// <summary>How near a point on its path counts as there, and how near the end of a walk.</summary>
    private const float PointMetres = 0.22f;
    private const float ArriveMetres = 0.35f;

    /// <summary>How far from a device it stands to use it, and how squarely it must face it first, in radians.</summary>
    private const float StandOffMetres = 0.85f;
    private const float FacingRadians = 0.12f;

    /// <summary>Seconds of getting nowhere before it plans again, and how many times it will before giving a walk up.</summary>
    private const float StuckSeconds = 1.5f;
    private const int MostReplans = 12;

    private readonly GameSim sim;
    private readonly RigStyle _styleAtStart;
    private RigStyle style;
    private readonly BotSkill skill;
    private readonly FighterBot _fighter;
    private readonly RoutePath _path = new();
    private float _seconds;
    private bool _alarm;
    private long _steps;
    private string _job = "start";

    /// <summary>Creates a bot for one run.</summary>
    public RigBot(GameSim sim, RigStyle style, BotSkill skill, uint seed)
    {
        this.sim = sim;
        this.style = style;
        _styleAtStart = style;
        this.skill = skill;
        _fighter = new FighterBot(sim, skill, seed, weapon: style == RigStyle.Quiet ? 2 : 3);
    }

    /// <summary>Seconds the run may take in all before it is called off.</summary>
    public float MostSeconds { get; init; } = 900f;

    /// <summary>Called after every step of the sim, for a test that watches the whole run.</summary>
    public Action? AfterStep { get; init; }

    private bool Over => sim.PlayerDead || _seconds >= MostSeconds;

    private CommandButtons Stance => style == RigStyle.Quiet ? CommandButtons.Crouch : CommandButtons.None;

    private Vector2 Plan => new(sim.Player.Position.X, sim.Player.Position.Z);

    /// <summary>Plays the whole rig, landing to helipad, and says how it went.</summary>
    public RigRun Infiltrate()
    {
        bool done = Play();
        int down = sim.Guards.All.Count(guard => guard.Mind == GuardMind.Down);
        bool onThePad = sim.Player.Room == sim.Level.RoomIndex(HalcyonRig.HelipadRoom);
        string failed = string.Join(",", Enumerable.Range(0, sim.Mission.Objectives.Count)
            .Where(i => sim.Mission.StateOf(i) == SilverSight.Sim.Missions.ObjectiveState.Failed).Select(i => sim.Mission.Objectives[i].Id));
        return new RigRun(
            done && onThePad && !sim.PlayerDead, sim.PlayerDead, _alarm, _job, _seconds, sim.Vitals.Health, down, sim.Vitals.Armour,
            sim.Mission.Outcome == SilverSight.Sim.Missions.MissionOutcome.Complete, failed, sim.People.HostagesSafe);
    }

    private bool Play()
    {
        // Gun out first; the fighter picks its own on its first step.
        for (int i = 0; i < 70; i++)
        {
            Tick(_fighter.Next() with { Buttons = Stance });
        }

        return Job("up from the landing", () => WalkTo("corridor", new Vector3(3f, 0f, -1f)))
            && Job("the kit in the drill hall", () => Collect("wing.kit.charge") && Collect("wing.kit.copier") && Collect("wing.kit.bug") && Collect("wing.kit.tracker"))
            && Job("the lobby camera", ShootTheLobbyCamera)
            && Job("the blue card", () => Collect("wing.jammer") && Collect("wing.card.blue"))
            && Job("into the office", () => Use("wing.reader.office", () => Status("wing.reader.office").Opened))
            && Job("what the office holds", () => Collect("wing.decoder") && Collect("wing.key.closet") && Collect("wing.card.amber"))
            && Job("the terminal", UseTheTerminal)
            && Job("the closet and the combination", TryForTheCombination)
            && Job("into the vault", () => Use("wing.reader.vault", () => Status("wing.reader.vault").Opened) && Collect("wing.card.red"))
            && Job("the safe", OpenTheSafe)
            && Job("the charge on the generator", PlantTheCharge)
            && (!PlaysTheMission || Job("the crew in the mess", FreeTheCrew))
            && Job("out to the helipad", () => WalkTo(HalcyonRig.HelipadRoom, new Vector3(35.5f, 1.2f, -4f)))
            && (!PlaysTheMission || Job("waiting for the crew", WaitForTheCrew));
    }

    private bool Job(string name, Func<bool> work)
    {
        _job = name;
        return !Over && work() && !Over;
    }

    private DeviceStatus Status(string id) => sim.Devices.Status[Device(id)];

    private int Device(string id)
    {
        for (int i = 0; i < sim.Level.Def.Devices.Count; i++)
        {
            if (sim.Level.Def.Devices[i].Id == id)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"The rig has no device '{id}'.");
    }

    /// <summary>One step of the sim with a command, noting what the run needs to know.</summary>
    private void Tick(in PlayerCommand command)
    {
        sim.Step(command, Step);
        _alarm |= sim.Guards.AlarmOn;
        _seconds += Step;
        _steps++;

        // The one thing the bot listens for: the heavier click of a safe's dial coming onto its number.
        for (int i = 0; i < sim.Events.Count; i++)
        {
            _heavyClick |= sim.Events[i].Kind == SimEventKind.SafeTick && sim.Events[i].Detail == 1;
        }

        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Guards.Spoken.Clear();
        AfterStep?.Invoke();
    }

    /// <summary>
    /// While someone who could fight is in sight, deals with him and nothing else. Returns true if a step
    /// was spent on it.
    /// </summary>
    private bool Fight()
    {
        if (sim.Devices.Mode != ScreenMode.None)
        {
            return false;
        }

        if (_fighter.SeesSomeone)
        {
            PlayerCommand fight = _fighter.Next();
            Tick(fight with { Buttons = fight.Buttons | Stance });
            return true;
        }

        return DealWithAPrisoner();
    }

    /// <summary>
    /// A guard with his hands up, close by: walk up and knock him out. Left standing he is in the way, and
    /// runs for the alarm the moment nobody is watching him.
    /// </summary>
    private bool DealWithAPrisoner()
    {
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            Vector3 his = sim.Figures.States[guard.Figure].Position;
            Vector3 chest = his + Vector3.UnitY * 1.2f;
            float distance = Vector2.Distance(Plan, new Vector2(his.X, his.Z));
            if (guard.Mind != GuardMind.HandsUp || distance > PrisonerMetres || MathF.Abs(his.Y - sim.Player.Position.Y) > 1f
                || !sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room))
            {
                continue;
            }

            (float yaw, float pitch, float off) = TurnTo(YawTowards(Plan, new Vector2(his.X, his.Z)));
            bool inReach = distance < GameSim.MeleeReach - 0.2f;
            Vector2 move = !inReach && off < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero;
            bool swing = inReach && off < 0.3f && _steps % 40 == 0;
            Tick(new PlayerCommand(move, yaw, pitch, Stance | (swing ? CommandButtons.Melee : CommandButtons.None)));
            return true;
        }

        return false;
    }

    /// <summary>How near a guard with his hands up must be for the bot to go and deal with him, in metres.</summary>
    private const float PrisonerMetres = 6f;

    /// <summary>How fast the bot turns a safe's dial while listening for the click, in marks a second, and how long it then holds still.</summary>
    private const float DialMarksPerSecond = 10f;
    private const float DialRestSeconds = 0.7f;

    private bool _heavyClick;

    /// <summary>
    /// The closet holds the safe's combination, behind an old lock. Worth having, but not needed: if a stray
    /// round has jammed the lock, the safe can still be opened by ear.
    /// </summary>
    private bool TryForTheCombination()
    {
        if (!Use("wing.lock.closet", () => Status("wing.lock.closet").Opened) || !Collect("wing.code.safe"))
        {
            _job = "the closet and the combination";
        }

        return true;
    }

    /// <summary>
    /// The safe: with the combination in hand, at once; without it, by ear. The bot turns the dial steadily,
    /// and stops dead on each heavier click until the number sets.
    /// </summary>
    private bool OpenTheSafe()
    {
        const string ledger = "wing.ledger";
        bool Have() => sim.Devices.Quest.Contains(ledger);
        if (sim.Devices.Keys.Contains("wing.code.safe"))
        {
            return Use("wing.safe", Have);
        }

        float turn = -(DialMarksPerSecond / Devices.DialMarksPerRadian) * Step;
        for (int attempt = 0; attempt < 6 && !Over && !Have(); attempt++)
        {
            if (!Use("wing.safe", () => sim.Devices.Mode == ScreenMode.Safe || Have()))
            {
                return false;
            }

            Tap(PlayerCommand.Idle);
            for (int i = 0; i < 60 * 30 && !Over && sim.Devices.Mode == ScreenMode.Safe && !Have(); i++)
            {
                _heavyClick = false;
                Tick(new PlayerCommand(Vector2.Zero, turn, 0f, CommandButtons.None));
                for (int rest = 0; _heavyClick && rest < (int)(DialRestSeconds / Step) && sim.Devices.Mode == ScreenMode.Safe; rest++)
                {
                    Tick(PlayerCommand.Idle);
                }
            }
        }

        return Have();
    }

    /// <summary>The look needed this step to turn towards a yaw and level the view, no faster than the bot can turn.</summary>
    private (float Yaw, float Pitch, float Off) TurnTo(float wantYaw, float wantPitch = 0f)
    {
        float most = skill.TurnDegreesPerSecond * MathF.PI / 180f * Step;
        float yaw = MathF.IEEERemainder(wantYaw - sim.Player.Yaw, MathF.Tau);
        float pitch = wantPitch - sim.Player.Pitch;
        return (Math.Clamp(yaw, -most, most), Math.Clamp(pitch, -most, most), MathF.Sqrt(yaw * yaw + pitch * pitch));
    }

    private static float YawTowards(Vector2 from, Vector2 to) => MathF.Atan2(-(to.X - from.X), -(to.Y - from.Y));

    /// <summary>Walks to a place in a named room, fighting as it goes. Returns true if it got there.</summary>
    private bool WalkTo(string room, Vector3 target)
    {
        int targetRoom = sim.Level.RoomIndex(room);
        Vector2 end = new(target.X, target.Z);
        int replans = 0;
        while (!Over && replans <= MostReplans)
        {
            if (Vector2.Distance(Plan, end) < ArriveMetres && sim.Player.Room == targetRoom)
            {
                return true;
            }

            if (sim.Player.Room < 0 || !sim.Guards.Planner.Plan(sim.Player.Position, sim.Player.Room, target, targetRoom, _path))
            {
                // No way just now (a door a guard is standing in, a body in a doorway): wait a moment.
                replans++;
                for (int i = 0; i < 30 && !Over; i++)
                {
                    if (!Fight())
                    {
                        Tick(PlayerCommand.Idle with { Buttons = Stance });
                    }
                }

                continue;
            }

            replans += FollowPath(end) ? 0 : 1;
        }

        return false;
    }

    /// <summary>Follows the planned path to its end. Returns false if it stopped making progress and should plan again.</summary>
    private bool FollowPath(Vector2 end)
    {
        Vector2 lastPlace = Plan;
        float still = 0f;
        _path.Next = 0;
        while (!Over && !_path.Done)
        {
            if (Fight())
            {
                still = 0f;
                continue;
            }

            Vector3 point = _path.Point(_path.Next);
            Vector2 to = new Vector2(point.X, point.Z) - Plan;
            bool last = _path.Next == _path.Count - 1;
            if (to.Length() < (last ? ArriveMetres : PointMetres))
            {
                _path.Next++;
                continue;
            }

            (float yaw, float pitch, float off) = TurnTo(YawTowards(Plan, new Vector2(point.X, point.Z)));
            Vector2 move = off < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero;
            CommandButtons buttons = Stance;

            // A shut door on the way: Use, now and then, until it moves.
            int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
            if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
            {
                buttons |= CommandButtons.Use;
            }

            // Getting nowhere: a hop may clear a lip; failing that, plan again from here.
            still = Vector2.Distance(Plan, lastPlace) > 0.25f ? 0f : still + Step;
            if (still == 0f)
            {
                lastPlace = Plan;
            }
            else if (still > StuckSeconds)
            {
                Tick(new PlayerCommand(move, yaw, pitch, buttons | CommandButtons.Jump));
                return false;
            }

            Tick(new PlayerCommand(move, yaw, pitch, buttons));
        }

        return !Over && Vector2.Distance(Plan, end) < ArriveMetres * 2f;
    }

    /// <summary>Walks over an item to take it.</summary>
    private bool Collect(string itemId)
    {
        for (int i = 0; i < sim.Level.Def.Items.Count; i++)
        {
            ItemDef item = sim.Level.Def.Items[i];
            if (item.Id == itemId)
            {
                return sim.Devices.ItemTaken[i] || (WalkTo(item.Room, item.Position) && sim.Devices.ItemTaken[i]);
            }
        }

        throw new InvalidOperationException($"The rig has no item '{itemId}'.");
    }

    /// <summary>Where to stand to use a device: a pace out from it, towards the middle of its room.</summary>
    private Vector3 StandAt(DeviceDef device)
    {
        Room room = sim.Level.Rooms[sim.Level.RoomIndex(device.Room)];
        Vector2 at = new(device.Position.X, device.Position.Z);
        Vector2 inward = room.Centre - at;
        inward = inward.LengthSquared() > 1e-4f ? Vector2.Normalize(inward) : Vector2.UnitX;
        Vector2 stand = at + inward * StandOffMetres;
        return new Vector3(stand.X, room.FloorAt(stand), stand.Y);
    }

    /// <summary>Goes to a device, faces it, and holds Use until its work is done.</summary>
    private bool Use(string deviceId, Func<bool> done, float holdSeconds = 12f)
    {
        DeviceDef device = sim.Level.Def.Devices[Device(deviceId)];
        Vector2 at = new(device.Position.X, device.Position.Z);
        for (int attempt = 0; attempt < 4 && !Over && !done(); attempt++)
        {
            if (sim.Devices.Status[Device(deviceId)].State == DeviceState.Broken)
            {
                // A stray round has done for it. That is the game's rule, not the bot's failing: say so.
                _job += $": {deviceId} was shot";
                return false;
            }

            if (!WalkTo(device.Room, StandAt(device)))
            {
                _job += $": no way to {deviceId}";
                return false;
            }

            float held = 0f;
            while (!Over && !done() && held < holdSeconds)
            {
                if (Fight())
                {
                    continue;
                }

                // Facing it first; then Use, held. Let go for a step now and then: one hold does one job.
                (float yaw, float pitch, float off) = TurnTo(YawTowards(Plan, at));
                bool hold = off < FacingRadians && _steps % 90 != 0;
                Tick(new PlayerCommand(Vector2.Zero, yaw, pitch, Stance | (hold ? CommandButtons.Use : CommandButtons.None)));
                held += Step;
            }
        }

        return done();
    }

    /// <summary>
    /// The lobby's camera would raise the alarm in a second. From the doorway, before going in, one round
    /// puts it out. (The jammer would leave no trace; a bot that can shoot straight doesn't need it.)
    /// </summary>
    private bool ShootTheLobbyCamera()
    {
        int camera = Device("wing.camera");
        DeviceDef device = sim.Level.Def.Devices[camera];

        // Up to the wing's outer door, on the drill hall side, and through it far enough to see the camera.
        if (!WalkTo("move.hall", new Vector3(-3f, 0f, 4.4f)))
        {
            return false;
        }

        for (int i = 0; i < 60 * 25 && !Over && sim.Devices.Status[camera].State != DeviceState.Broken; i++)
        {
            if (Fight())
            {
                continue;
            }

            // Walk at the door, opening it, until the camera is in plain sight; then stand and shoot it.
            Vector3 eye = sim.ViewEye;
            Vector3 to = device.Position - eye;
            bool inSight = sim.Level.HasLineOfSight(sim.State, eye, device.Position - Vector3.Normalize(to) * 0.15f, sim.Player.Room);
            float wantYaw = MathF.Atan2(-to.X, -to.Z);
            float wantPitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z));
            (float yaw, float pitch, float off) = TurnTo(wantYaw, inSight ? wantPitch : 0f);
            CommandButtons buttons = Stance;
            int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
            if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
            {
                buttons |= CommandButtons.Use;
            }

            if (inSight && off < 0.012f && _steps % 12 == 0)
            {
                buttons |= CommandButtons.Fire;
            }

            Vector2 move = inSight || off > 0.5f ? Vector2.Zero : new Vector2(0f, 1f);
            Tick(new PlayerCommand(move, yaw, pitch, buttons));
        }

        return sim.Devices.Status[camera].State == DeviceState.Broken;
    }

    /// <summary>At the office terminal: the laser grid off, then the files, held until they are copied.</summary>
    private bool UseTheTerminal()
    {
        const string files = "wing.files";
        int terminal = Device("wing.terminal");
        PlayerCommand down = new(new Vector2(0f, -1f), 0f, 0f, CommandButtons.None);
        PlayerCommand choose = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
        for (int attempt = 0; attempt < 5 && !Over && !sim.Devices.Quest.Contains(files); attempt++)
        {
            if (!Use("wing.terminal", () => sim.Devices.Mode == ScreenMode.Terminal && sim.Devices.Active == terminal))
            {
                return false;
            }

            // Sat down with Use still held: let go, then work the menu. A hit at any point throws the
            // bot out, and it sits down again.
            Tap(PlayerCommand.Idle);
            MenuTo(2, down);
            if (!sim.Devices.LaserIsOff(0))
            {
                Tap(choose);
            }

            MenuTo(4, down);
            for (int i = 0; i < 60 * 14 && !Over && sim.Devices.Mode == ScreenMode.Terminal && !sim.Devices.Quest.Contains(files); i++)
            {
                Tick(choose);
            }

            Tap(PlayerCommand.Idle);
            Tap(PlayerCommand.Idle with { Buttons = CommandButtons.Jump });
            Tap(PlayerCommand.Idle);
        }

        return sim.Devices.Quest.Contains(files) && sim.Devices.LaserIsOff(0);
    }

    /// <summary>Pushes the stick down until the menu's pick is on a line.</summary>
    private void MenuTo(int line, in PlayerCommand down)
    {
        for (int i = 0; i < 12 && sim.Devices.Mode == ScreenMode.Terminal && sim.Devices.Selected != line; i++)
        {
            Tap(down);
        }
    }

    /// <summary>One press: a step with it, then a step without.</summary>
    private void Tap(in PlayerCommand command)
    {
        Tick(command);
        Tick(PlayerCommand.Idle);
    }

    /// <summary>The charge on the generator, on its six-second fuse; then out of the room and well away.</summary>
    private bool PlantTheCharge()
    {
        int generator = Device("wing.generator");
        if (!Use("wing.spot.charge", () => Status("wing.spot.charge").Planted))
        {
            return false;
        }

        // No creeping now: it is about to be very loud anyway. Out through the lobby and round the corner
        // into the drill hall, still shooting whoever turns up: tried without, the bot was shot in the back
        // by the men the noise brings.
        style = RigStyle.Loud;
        bool away = WalkTo("move.hall", new Vector3(-9f, 0f, 2f));
        for (int i = 0; i < 60 * 10 && !Over && sim.Devices.Status[generator].State != DeviceState.Broken; i++)
        {
            if (!Fight())
            {
                Tick(PlayerCommand.Idle);
            }
        }

        style = _styleAtStart;
        return away && sim.Devices.Status[generator].State == DeviceState.Broken;
    }
}
