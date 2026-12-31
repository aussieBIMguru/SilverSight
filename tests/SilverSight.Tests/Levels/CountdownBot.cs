using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>How one bot's go at COUNTDOWN against the live garrison ended.</summary>
/// <param name="Done">True if it stepped onto the boat with the mission complete.</param>
/// <param name="Died">True if it was killed.</param>
/// <param name="Job">What it was doing when the run ended.</param>
/// <param name="Seconds">Sim seconds the run took.</param>
/// <param name="StoppedAt">Sim seconds at which the count was stopped; 0 if it never was.</param>
/// <param name="LeastLeft">The least the launch count ever showed while it ran.</param>
/// <param name="LeftAtStop">What the count stood at when it was stopped.</param>
/// <param name="Health">Health at the end.</param>
/// <param name="Kills">How many of the garrison it killed.</param>
/// <param name="Why">Why the mission failed, if it did.</param>
/// <param name="Marks">Each job done: when, what the count then showed, and health and armour together.</param>
/// <param name="GuidanceAt">Sim seconds at which guidance was shut down; 0 if never.</param>
/// <param name="FuelAt">Sim seconds at which the fuel was shut off; 0 if never.</param>
internal readonly record struct SiloRun(
    bool Done, bool Died, string Job, float Seconds, float StoppedAt, float LeastLeft, float LeftAtStop, float Health, int Kills, string Why, string Marks = "",
    float GuidanceAt = 0f, float FuelAt = 0f)
{
    /// <summary>What the base's own destruction had left when the run ended; −1 if it never began (R36).</summary>
    public float LeftAtBoat { get; init; }

    /// <summary>The last time a board, the screen or the base's voice disagreed with the clock; empty if none ever did.</summary>
    public string? WrongCount { get; init; }

    /// <summary>How many times the base said a count aloud.</summary>
    public int CountsSaid { get; init; }
}

/// <summary>
/// A player who fights COUNTDOWN from the lift to the boat (R34): it walks the one way down, stops and
/// shoots whoever it can see, works each terminal when nobody is in sight, cuts the four boxes, stands
/// clear while the guns turn on Varrick, and runs the trench. It sends only what a person could. It shows whether
/// the fight and the clock are fair by the numbers; it cannot say whether they are fun.
/// </summary>
internal sealed class CountdownBot
{
    private const float Step = FighterBot.Step;
    private const float RunsPastMetres = 22f;
    private const float Arrived = 0.35f, MaxTurn = 0.22f, StuckSeconds = 24f;

    private readonly GameSim sim;
    private readonly FighterBot _fighter;
    private readonly bool _corvane, _secret;
    private float _least = float.MaxValue, _stoppedAt, _leftAtStop;
    private string _job = "start";
    private long _steps;

    /// <summary>Creates a bot for one run.</summary>
    public CountdownBot(GameSim sim, BotSkill skill, uint seed, string bay)
    {
        this.sim = sim;
        _fighter = new FighterBot(sim, skill, seed, weapon: 1) { LeavesAlone = StandsBeforeTheFuel };
        _corvane = Silo.GiftsOf(bay).CorvaneSpared;
        _secret = sim.Mission.Rank >= 1;
    }

    /// <summary>Seconds the whole run may take before it is called off.</summary>
    public float MostSeconds { get; init; } = 1500f;

    private bool Over => sim.PlayerDead || sim.Seconds >= MostSeconds || sim.Mission.FailedBecause is not null;

    /// <summary>Plays the mission and says how it went.</summary>
    public SiloRun Play()
    {
        bool done = Jobs();
        if (!done && (!sim.PlayerDead || sim.ClockDeaths > 0))
        {
            _job += sim.ClockDeaths > 0 ? " (the base went up)" : string.Empty;

            // Where it stood, with what in hand, and who it could see: why a run that neither won nor died stopped.
            _job += $" at ({sim.Player.Position.X:0.0}, {sim.Player.Position.Y:0.0}, {sim.Player.Position.Z:0.0}), {sim.Weapons.Current?.Definition.Id} {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve}, "
                + $"sees {(_fighter.SeesSomeone ? "someone" : "nobody")}, standing: {string.Join(",", sim.Guards.All.Where(guard => guard.Mind is not (SilverSight.Sim.Actors.GuardMind.Down or SilverSight.Sim.Actors.GuardMind.Reserve)).Select(guard => guard.Id))}";
        }

        if (sim.PlayerDead)
        {
            _job += $" of {sim.CauseOfDeath} at {sim.Player.Position:0.0}";
        }

        return new SiloRun(done && sim.Mission.Outcome == MissionOutcome.Complete, sim.PlayerDead, _job, (float)sim.Seconds, _stoppedAt,
            _least == float.MaxValue ? 0f : _least, _leftAtStop, sim.Vitals.Health, sim.Mission.Stats.Kills, sim.Mission.FailedBecause ?? string.Empty,
            string.Join("; ", _marks), _guidanceAt, _fuelAt)
        {
            LeftAtBoat = sim.ClockPhaseOf(Silo.LairClock) == GameSim.ClockPhase.Waiting ? -1f : sim.ClockLeft(Silo.LairClock), WrongCount = _wrong, CountsSaid = _said,
        };
    }

    private bool _onShotgun;
    private readonly List<string> _marks = [];
    private float _guidanceAt, _fuelAt;

    private bool Jobs()
    {
        return Job("out of the lift", () => Walk(CountdownPlayTests.OutOfTheLift))
            && (!_secret || Job("the wipe", () => Walk(CountdownPlayTests.ToTheHall) && Use(Silo.WipeAt, () => sim.Mission.StateOf("wipe") == ObjectiveState.Done) && Walk(CountdownPlayTests.BackFromTheHall)))
            && Job("to guidance", () => Walk(CountdownPlayTests.ToGuidance))
            && Job("guidance", () => Use(Silo.TerminalAt(3), () => sim.Mission.StateOf("guidance") == ObjectiveState.Done))
            && Job("to the fuel", () => Walk(CountdownPlayTests.ToFuel))
            && Job("the fuel", () => Use(Silo.TerminalAt(2), () => sim.Mission.StateOf("fuel") == ObjectiveState.Done))
            && Job("down the west stair", () => Walk(CountdownPlayTests.DownTheWestStair) && Walk(_corvane ? CountdownPlayTests.ByCorvanesDoor : CountdownPlayTests.RoundByThePumps))
            && Job("to the clamps", () => Walk(CountdownPlayTests.ToTheClamps))
            && Job("the clamps", () => Use(Silo.TerminalAt(1), () => sim.Mission.StateOf("stop") == ObjectiveState.Done))
            && Job("down to the pit", () => Walk(CountdownPlayTests.DownToThePit))
            && Job("the boxes", Boxes)
            && Job("waiting for his end", () => Hold(60f, () => sim.Mission.StateOf("varrick") == ObjectiveState.Done))
            && Job("to the slab", () => Walk(CountdownPlayTests.ToTheSlab))
            && Job("over the slab", () => Walk(jump: true, CountdownPlayTests.OverTheSlab))
            && Job("through the duct", () => Walk(CountdownPlayTests.OutToTheBoat[..5]))
            && Job("past the fire", () => Walk(CountdownPlayTests.OutToTheBoat[5..10]))
            && Job("down the ramp", () => Walk(CountdownPlayTests.OutToTheBoat[10..14]))
            && Job("out to the boat", () => Walk(CountdownPlayTests.OutToTheBoat[14..]) && Hold(1f, () => sim.Mission.Outcome != MissionOutcome.Playing));
    }

    private bool Job(string name, Func<bool> work)
    {
        _job = name;
        if (Over || !work() || sim.PlayerDead)
        {
            return false;
        }

        _marks.Add($"{name} {sim.Seconds:0}s/{(sim.ClockShown?.Seconds ?? sim.ClockLeft(Silo.LaunchClock)):0}/{sim.Vitals.Health + sim.Vitals.Armour:0}");
        _guidanceAt = name == "guidance" ? (float)sim.Seconds : _guidanceAt;
        _fuelAt = name == "the fuel" ? (float)sim.Seconds : _fuelAt;
        return true;
    }

    private bool Boxes()
    {
        foreach (((float X, float Z)[] way, int box) in CountdownPlayTests.RoundTheBoxes)
        {
            int device = CavesRun.Device(sim.Level, Silo.Boxes[box]);
            bool Out() => sim.Devices.Status[device].State != DeviceState.Working;
            if (Out())
            {
                continue;
            }

            if (!Walk(way) || !Use(Silo.BoxesAt[box].At, Out))
            {
                return false;
            }
        }

        // Clear of the shutter's side of the pit while he telephones.
        return Walk((3f, 7.6f), (1.2f, 8f));
    }

    private void Tick(in PlayerCommand command)
    {
        sim.Step(command, Step);
        _steps++;
        CheckTheCounts();
        if (sim.ClockPhaseOf(Silo.LaunchClock) == GameSim.ClockPhase.Running)
        {
            _least = MathF.Min(_least, sim.ClockLeft(Silo.LaunchClock));
        }
        else if (_stoppedAt == 0f && sim.ClockPhaseOf(Silo.LaunchClock) == GameSim.ClockPhase.Stopped)
        {
            _stoppedAt = (float)sim.Seconds;
            _leftAtStop = sim.ClockLeft(Silo.LaunchClock);
        }

        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Guards.Spoken.Clear();
    }

    private readonly SilverSight.Game.Hud.HudDirector _hud = new();
    private int _said;
    private string _wrong = string.Empty;

    /// <summary>
    /// Holds everything that shows or says the count against the clock itself, all the way through a
    /// run (R36): every board on the walls, the number on the screen, and each time the base says one.
    /// </summary>
    private void CheckTheCounts()
    {
        if (sim.ClockShown is not SilverSight.Sim.Countdown clock)
        {
            return;
        }

        for (int board = 0; board < sim.Level.Def.Mission!.Boards.Length; board++)
        {
            BoardReading reading = sim.BoardShows(board);
            if (reading.Whole != clock.Whole || !reading.Running || reading.ToString() != $"{clock.Whole / 60:00}:{clock.Whole % 60:00}")
            {
                _wrong = $"board {board} read {reading} at {clock.Seconds:0.00} s";
            }
        }

        if (_steps % 20 == 0)
        {
            SilverSight.Game.Hud.HudState hud = _hud.Build(sim, Vector2.Zero, scoped: false);
            if (hud.Waiting != clock.Label || SilverSight.Sim.Countdown.WholeOf(hud.WaitingSeconds) != clock.Whole)
            {
                _wrong = $"the screen read {hud.Waiting} {hud.WaitingSeconds:0.00} at {clock.Label} {clock.Seconds:0.00} s";
            }
        }

        foreach (string message in sim.Messages)
        {
            int at = message.StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal) ? message.LastIndexOf(" IN ", StringComparison.Ordinal) : -1;
            if (at >= 0)
            {
                _said++;
                if (Math.Abs(ClockWords.SecondsIn(message[(at + 4)..].Split('.')[0]) - clock.Whole) > 1)
                {
                    _wrong = $"'{message}' was said at {clock.Seconds:0.00} s";
                }
            }
        }
    }

    /// <summary>
    /// Whether a round that missed a man would go into the fuel, or near it: one of those is the end of everybody, and the radio says so
    /// at the door. It walks on until he stands somewhere else, as anybody would who had been told.
    /// </summary>
    private bool StandsBeforeTheFuel(GuardState guard)
    {
        // As far to each side as its own aim and a rifle fired from the hip go wide between them: about five degrees.
        const float spread = 0.09f, half = spread / 2f;
        Vector3 to = Vector3.Normalize(sim.Figures.States[guard.Figure].Position + Vector3.UnitY * 1.15f - sim.ViewEye);
        Vector3 side = Vector3.Normalize(Vector3.Cross(to, Vector3.UnitY)), up = Vector3.Cross(side, to);
        foreach (Vector3 way in (ReadOnlySpan<Vector3>)[to, to + side * spread, to - side * spread, to + up * spread, to - up * spread, to + side * half, to - side * half, to + up * half, to - up * half])
        {
            if (sim.Level.RayCast(sim.State, sim.ViewEye, Vector3.Normalize(way), 80f, sim.Player.Room, out RayHit hit) && hit.Kind == RayHitKind.Prop
                && Silo.FuelOnGantryTwo.Contains(sim.Level.Props[hit.Index].Def.Id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Deals with whoever is in sight. True if a step was spent on it.</summary>
    private bool Fight()
    {
        // The rifle run dry: the shotgun, as anyone would.
        if (!_onShotgun && sim.Weapons.Current is { Magazine: 0, Reserve: 0 } && sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready)
        {
            _onShotgun = true;
            Tick(PlayerCommand.Idle with { SelectWeapon = 2 });
            return true;
        }

        // R35: what is issued is the Krieg, which is a poor thing down the length of a gantry or the
        // trench. The first dead man's rifle is taken up and used from then on, as anyone would: with
        // the Krieg alone this bot died on its third go, at the jetty and on the way to the fuel.
        int dropped = sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.KoltVarga74.Id);
        if (!_onShotgun && dropped >= 0 && sim.Weapons.CurrentIndex != dropped && sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready)
        {
            Tick(PlayerCommand.Idle with { SelectWeapon = dropped + 1 });
            return true;
        }

        // And back to it when a dead man's magazine has been walked over.
        int rifle = dropped >= 0 ? dropped : sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.Krieg.Id);
        if (_onShotgun && rifle >= 0 && sim.Weapons.Slots[rifle].Reserve > 0)
        {
            _onShotgun = false;
            Tick(PlayerCommand.Idle with { SelectWeapon = rifle + 1 });
            return true;
        }

        if (!_fighter.SeesSomeone)
        {
            return false;
        }

        // On the way out it is running for its life: it stops for whoever is near enough to stop it, and
        // not to trade shots down seventy metres of trench. And nobody stands to fight with nothing to fire.
        if ((sim.DestructRunning && _fighter.NearestMetres > RunsPastMetres) || sim.Weapons.Slots.All(gun => gun.Magazine + gun.Reserve == 0))
        {
            return false;
        }

        Tick(_fighter.Next());
        return true;
    }

    private bool Walk(params (float X, float Z)[] points) => Walk(jump: false, points);

    private bool Walk(bool jump, params (float X, float Z)[] points)
    {
        foreach ((float x, float z) in points)
        {
            Vector2 target = new(x, z);
            float stuck = 0f, best = float.MaxValue;
            while (true)
            {
                if (Over)
                {
                    return false;
                }

                if (Fight())
                {
                    continue;
                }

                Vector2 to = target - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
                float away = to.Length();
                if (away < Arrived)
                {
                    break;
                }

                // Getting nowhere: something is in the way that a walk straight at the point will not pass.
                stuck = away < best - 0.05f ? 0f : stuck + Step;
                best = MathF.Min(best, away);
                if (stuck > StuckSeconds)
                {
                    _job += $" (stuck at {sim.Player.Position.X:0.0}, {sim.Player.Position.Z:0.0} going to {x:0.0}, {z:0.0})";
                    return false;
                }

                float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
                float pitch = Math.Clamp(-sim.Player.Pitch, -MaxTurn, MaxTurn);
                CommandButtons buttons = CommandButtons.None;
                int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
                if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
                {
                    buttons |= CommandButtons.Use;
                }

                if (jump && _steps % 45 < 2)
                {
                    buttons |= CommandButtons.Jump;
                }

                Tick(new PlayerCommand(MathF.Abs(off) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(off, -MaxTurn, MaxTurn), pitch, buttons));
            }
        }

        return true;
    }

    /// <summary>Faces a thing on a wall at hand height and holds Use on it, breaking off to fight.</summary>
    private bool Use(Vector2 at, Func<bool> until)
    {
        float spent = 0f;
        while (!until())
        {
            if (Over || spent > 90f)
            {
                return false;
            }

            if (Fight())
            {
                continue;
            }

            Vector3 to = Vector3.Normalize(new Vector3(at.X, sim.Player.Position.Y + 1.3f, at.Y) - sim.ViewEye);
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            float pitch = MathF.Asin(Math.Clamp(to.Y, -1f, 1f)) - sim.Player.Pitch;
            bool facing = MathF.Abs(yaw) < 0.01f && MathF.Abs(pitch) < 0.01f;
            Tick(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -MaxTurn, MaxTurn), Math.Clamp(pitch, -MaxTurn, MaxTurn), facing ? CommandButtons.Use : CommandButtons.None));
            spent += Step;
        }

        Tick(PlayerCommand.Idle);
        return true;
    }

    private bool Hold(float seconds, Func<bool> until)
    {
        for (float spent = 0f; spent < seconds && !until(); spent += Step)
        {
            if (Over)
            {
                return false;
            }

            if (!Fight())
            {
                Tick(PlayerCommand.Idle);
            }
        }

        return until();
    }
}
