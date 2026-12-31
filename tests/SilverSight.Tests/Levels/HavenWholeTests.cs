using System.Numerics;
using System.Text;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>HAVEN in one life, from the doors to the plane. It sends only the commands a person would.</summary>
internal sealed class HavenWholeRun
{
    private const float Step = 1f / 60f;

    internal static readonly Level Built = Bays.BuildRig(Haven.Bay, RigTime.Day, -1, []);

    private readonly LairFighter _bot;
    private readonly StringBuilder _log = new();
    private readonly bool _unhurt;
    private readonly BotSkill _skill;
    private readonly float _phase;
    private string _stage = "the top";
    private float _sparrowLeast = float.MaxValue;

    /// <param name="clearance">The clearance.</param>
    /// <param name="skill">How good a shot it is.</param>
    /// <param name="seed">Which run.</param>
    /// <param name="unhurt">Healed as it goes, to see that everything can be done.</param>
    /// <param name="end">What becomes of Stroud: "shot", or "left" for Sparrow to see to.</param>
    public HavenWholeRun(string clearance, string skill, uint seed, bool unhurt = false, string end = "shot")
    {
        Sim = Bays.NewSim(Built, Haven.Bay, Difficulty.Find(clearance), seed: seed * 97u + 11u);
        (_unhurt, _end, _phase) = (unhurt, end, seed * 1.7f);
        _skill = BotSkill.All.Single(one => one.Name == skill) with { Strafes = false };
        _bot = new LairFighter(Sim, _skill, seed)
        {
            LeavesAlone = IsBehindSomething, PullsTheTrigger = true, SidestepsWhenStuck = true, AimsAfreshSeconds = 2f, AfterStep = After, AlsoFights = AtTheGuns, FightsWhen = () => !Dry, EngageMetres = skill == "near-perfect" ? 40f : skill == "good" ? 28f : 20f,
        };
    }

    private readonly string _end;

    private readonly Matrix4x4[] _parts = new Matrix4x4[SilverSight.Sim.Bodies.Skeleton.PartCount];

    /// <summary>
    /// Whether what the bot would aim at is out of its sight, though he would be seen if he stood up: a man on his knee at the head of a
    /// stair. It shot at the top step for a minute, until the missile came. A person walks on up.
    /// </summary>
    private bool IsBehindSomething(GuardState guard)
    {
        Vector3 at = Sim.Figures.States[guard.Figure].Position;
        if (Vector3.DistanceSquared(at, Sim.Player.Position) > 40f * 40f || !Built.HasLineOfSight(Sim.State, Sim.ViewEye, at + Vector3.UnitY * 1.15f, Sim.Player.Room))
        {
            return false;
        }

        Sim.Figures.PlaceParts(guard.Figure, Sim.Seconds, _parts);
        return !Built.HasLineOfSight(Sim.State, Sim.ViewEye, _parts[(int)SilverSight.Sim.Bodies.BodyPart.Torso].Translation + Vector3.UnitY * 0.25f, Sim.Player.Room);
    }

    public GameSim Sim { get; }

    /// <summary>Everything put on the screen, in order, and when.</summary>
    public List<(double At, string Line)> Shown { get; } = [];

    /// <summary>What anybody in the place has said, and when.</summary>
    public List<(double At, string Line)> Heard { get; } = [];

    /// <summary>Called after every step, for a test that wants to watch.</summary>
    public Action? Watch { get; set; }

    /// <summary>What was left on the first count when it was stopped, and on the second as the plane was reached.</summary>
    public float LaunchLeft { get; private set; }

    /// <inheritdoc cref="LaunchLeft"/>
    public float ImpactLeft { get; private set; }

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        bool through = First() && Second() && Third() && Chamber() && Doors() && Stroud() && Up() && Ramp();
        string end = through && Sim.Mission.Outcome == MissionOutcome.Complete ? "won" : Sim.PlayerDead ? $"died in {_stage} ({Sim.CauseOfDeath})" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : $"stuck in {_stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position:0.0} [launch {LaunchLeft:0} left, impact {ImpactLeft:0} left, sent {Sim.ReinforcementsSent}, Sparrow stopped {Sim.PartnerStops}, brought up {Sim.PartnerBroughtUp}, least {_sparrowLeast:0}]{_log}";
    }

    /// <summary>The least that Sparrow has had left.</summary>
    public float SparrowLeast => _sparrowLeast;

    /// <summary>As far as the end of Stroud, and no further.</summary>
    public bool PlayToStroud() => First() && Second() && Third() && Chamber() && Doors() && Stroud();

    /// <summary>Stands and fights where it is for so long, or until it is over.</summary>
    public void Wait(float seconds) => _bot.Hold(seconds, () => false);

    private string State() => $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, job {Sim.PartnerJob} {Sim.PartnerProgress:0.00} working {Sim.PartnerWorking}, Sparrow {SparrowAt:0.0}, guns {string.Join(' ', Sim.DroneGuns.Select(gun => gun.Stage))}, ramp {Sim.RampStage}, near {string.Join(' ', Sim.Guards.All.Where(guard => Vector3.Distance(Sim.Figures.States[guard.Figure].Position, Sim.Player.Position) < 8f && !Sim.Figures.States[guard.Figure].Absent).Select(guard => $"{Sim.Figures.States[guard.Figure].Position:0.0}{(Sim.Figures.States[guard.Figure].IsDown ? "down" : "up")}"))}, doors {string.Join(' ', Enumerable.Range(0, Built.Doors.Count).Where(door => Vector2.Distance((Built.Portals[Built.Doors[door]].A + Built.Portals[Built.Doors[door]].B) / 2f, new Vector2(Sim.Player.Position.X, Sim.Player.Position.Z)) < 7f).Select(door => $"{Built.Portals[Built.Doors[door]].A:0.0}{Sim.Doors.Phase(door)}{(Sim.State.DoorLocked[door] ? "locked" : "")}"))}, in {Built.Rooms[Sim.Player.Room].Def.Id}, holding {Sim.Weapons.Current?.Definition.Id} {Sim.Weapons.Current?.Magazine} {Sim.Weapons.Phase} {Rounds}, looking {Sim.Player.Yaw:0.00} {Sim.Player.Pitch:0.00}, in view {string.Join(' ', Sim.Guards.All.Where(guard => guard.Mind is not (GuardMind.Down or GuardMind.Reserve) && Built.HasLineOfSight(Sim.State, Sim.ViewEye, Sim.Figures.States[guard.Figure].Position + Vector3.UnitY * 1.15f, Sim.Player.Room)).Select(guard => $"{guard.Def} {Sim.Figures.States[guard.Figure].Position:0.0} {guard.Mind}"))}";

    private Vector3 SparrowAt => Sim.PartnerFigure >= 0 ? Sim.Figures.States[Sim.PartnerFigure].Position : default;

    private void After()
    {
        Watch?.Invoke();
        Shown.AddRange(Sim.Messages.Select(line => (Sim.Seconds, line)));
        Heard.AddRange(Sim.Guards.Spoken.Where(line => line.Story).Select(line => (Sim.Seconds, line.Text)));
        if (Sim.PartnerFigure >= 0)
        {
            _sparrowLeast = MathF.Min(_sparrowLeast, Sim.Figures.States[Sim.PartnerFigure].Health);
        }

        if (_unhurt)
        {
            Sim.Vitals.Heal(100f);
        }

        Sim.Events.Clear();
        Sim.Messages.Clear();
        Sim.Guards.Spoken.Clear();
    }

    private void Next(string stage)
    {
        _log.Append($" | {_stage} {Sim.Seconds:0}s {Sim.Vitals.Health:0}+{Sim.Vitals.Armour:0}{(Sim.PartnerFigure >= 0 ? $" S{Sim.Figures.States[Sim.PartnerFigure].Health:0}" : "")}");
        _stage = stage;
    }

    private bool Done(string objective) => Sim.Mission.StateOf(objective) == ObjectiveState.Done;

    private static bool HasRounds(WeaponSlot slot) => slot.Definition.Kind == WeaponKind.Gun && slot.Magazine + slot.Reserve > 0;

    private bool Dry => !Sim.Weapons.Slots.Any(HasRounds);

    private int Rounds => Sim.Weapons.Slots.Sum(slot => slot.Definition.Kind == WeaponKind.Gun ? slot.Magazine + slot.Reserve : 0);

    /// <summary>The gun with the most in it.</summary>
    private void Arm()
    {
        int slot = -1;
        for (int i = 0; i < Sim.Weapons.Slots.Count; i++)
        {
            WeaponSlot one = Sim.Weapons.Slots[i];
            if (HasRounds(one) && (slot < 0 || one.Magazine + one.Reserve > Sim.Weapons.Slots[slot].Magazine + Sim.Weapons.Slots[slot].Reserve))
            {
                slot = i;
            }
        }

        for (int i = 0; i < 180 && slot >= 0 && !Sim.PlayerDead && !(Sim.Weapons.CurrentIndex == slot && Sim.Weapons.Phase == WeaponPhase.Ready); i++)
        {
            Sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
            After();
        }
    }

    private bool Walk(float floor, params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            Arm();
            if (!_bot.GoTo(x, z, 60f, floor))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Presses a box of cartridges until there are plenty.</summary>
    private void Restock(string button, int upTo = 240)
    {
        ButtonDef box = Built.Def.Buttons.Single(one => one.Id == button);
        for (int press = 0; press < 8 && Rounds < upTo && !Sim.PlayerDead; press++)
        {
            int had = Rounds;
            _bot.Use(box.Position.X, box.Position.Z, box.Position.Y - Sim.Player.Position.Y, 2f, () => Rounds > had);
            _bot.Hold(0.2f, () => false);
        }
    }

    private bool Dose(int hatch, string objective)
    {
        Vector3 at = Built.Def.Devices.Single(one => one.Id == Haven.Hatches[hatch]).Position;
        return _bot.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, 30f, () => Done(objective));
    }

    /// <summary>Down a ladder with the feet: walks one way until it is as low as it should be.</summary>
    private bool Climb(float yaw, float floor)
    {
        for (int i = 0; i < 60 * 20 && !Sim.PlayerDead && Sim.Player.Position.Y > floor + 0.05f; i++)
        {
            float turn = MathF.IEEERemainder(yaw - Sim.Player.Yaw, MathF.Tau);
            Sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, MathF.Abs(turn) < 0.1f ? 1f : 0f), LookYaw = Math.Clamp(turn, -0.08f, 0.08f), LookPitch = Math.Clamp(-Sim.Player.Pitch, -0.05f, 0.05f) }, Step);
            After();
        }

        return !Sim.PlayerDead && Sim.Player.Position.Y <= floor + 0.05f;
    }

    private bool First()
    {
        Arm();
        if (!Walk(0f, (20f, -12f), (15f, -11f), (14.6f, -4.6f), (14.5f, 0.6f)) || !Walk(Haven.First, (14.5f, 13.4f), (14.5f, 25f), (14.5f, 31f), (14f, 42.4f), (9f, 42.6f)))
        {
            return false;
        }

        Restock("cartridges.1");
        Next("New York");
        return Walk(Haven.First, (4.3f, 42f)) && Walk(Haven.Second, (0f, 41f)) && Dose(0, Haven.DoseOne);
    }

    private bool Second()
    {
        Next("the second storey");
        if (!Walk(Haven.Second, (-4.4f, 40.9f), (-14.5f, 41f), (-14.5f, 19f), (-14.5f, 14.5f), (-22.5f, 14.5f), (-22.4f, 7.4f), (-22.5f, 14.4f), (-34f, 14.5f), (-45f, 14.4f), (-45f, 9f)))
        {
            return false;
        }

        Restock("cartridges.2");
        Next("Beijing");
        return Walk(Haven.Second, (-45f, 4.3f), (-49.3f, 4.2f)) && Climb(0f, Haven.Second - 3.5f) && Walk(Haven.Second - 3.5f, (-49.3f, -4.3f)) && Climb(-MathF.PI / 2f, Haven.Third) && Walk(Haven.Third, (-45f, -4.2f)) && Dose(1, Haven.DoseTwo);
    }

    private bool Third()
    {
        Next("the third storey");
        if (!Walk(Haven.Third, (-40.6f, -4.3f), (-37.3f, -5f), (-37.3f, -14.5f), (-19f, -14.4f), (-14.5f, -14.5f), (-14.5f, -30f), (-14.5f, -45f), (-9f, -45f)))
        {
            return false;
        }

        Restock("cartridges.3");
        Next("Singapore");
        return Walk(Haven.Third, (-4.3f, -45f), (0f, -49.3f), (4.3f, -49.3f), (7.4f, -49.2f)) && Walk(Haven.Bottom, (6f, -35.5f), (0f, -41f)) && Dose(2, Haven.DoseThree);
    }

    private bool Chamber()
    {
        Next("the lowest chamber");
        LaunchLeft = Sim.ClockLeft(Haven.LaunchClock);
        return _bot.Hold(14f, () => Sim.Mission.StateOf(Haven.DoseThree) == ObjectiveState.Done && Sim.Seconds > 0 && WayOnIsOpen()) && Walk(Haven.Bottom, (6f, -35.5f), (13f, -35.5f), (14.5f, -18.4f), (14.5f, -10f)) && WalkIn() && _bot.Hold(60f, () => Done(Haven.Freed));
    }

    private static readonly int Third3 = Enumerable.Range(0, Built.Doors.Count).MinBy(door => Vector2.Distance((Built.Portals[Built.Doors[door]].A + Built.Portals[Built.Doors[door]].B) / 2f, Haven.OutOfThree));

    private bool WayOnIsOpen() => Sim.Doors.Phase(Third3) == DoorPhase.Open;

    /// <summary>In at the last door, until the controls are taken away.</summary>
    private bool WalkIn()
    {
        _bot.GoTo(8f, -8f, 8f, Haven.Bottom);
        return Sim.Captive || Sim.CaptureOver;
    }

    private bool Doors()
    {
        // Behind a bed of the garden each time, with the door's guns in sight.
        (string Objective, (float X, float Z) Stand)[] doors = [(Haven.DoorOne, (1.4f, 8.6f)), (Haven.DoorTwo, (-9.2f, 1f)), (Haven.DoorThree, (-3.6f, -5.4f))];
        for (int i = 0; i < doors.Length; i++)
        {
            Next($"door {i + 1}");
            for (int tries = 0; tries < 30 && !Done(doors[i].Objective) && !Sim.PlayerDead && Sim.Mission.Outcome == MissionOutcome.Playing; tries++)
            {
                if (Rounds < 90)
                {
                    Walk(Haven.Bottom, (-10.8f, 3.2f));
                    Restock("cartridges.4");
                }

                Arm();
                _bot.GoTo(doors[i].Stand.X, doors[i].Stand.Z, 20f, Haven.Bottom);
                _bot.Hold(9f, () => Done(doors[i].Objective) || Rounds < 40);
            }

            if (!Done(doors[i].Objective))
            {
                return false;
            }
        }

        return true;
    }

    private bool Stroud()
    {
        Next("Stroud");
        if (_end == "left")
        {
            return _bot.Hold(40f, () => Done(Haven.Finished));
        }

        // Whoever is left first: he is going nowhere.
        _bot.Hold(4f, () => false);
        Walk(Haven.Bottom, (-9.6f, -6.7f));
        return _bot.Hold(30f, () => Done(Haven.Finished));
    }

    private static readonly int Himself = Built.Figures.ToList().FindIndex(one => one.Def.Id == Haven.Stroud);

    private bool Up()
    {
        Next("the way up");
        Restock("cartridges.4", 300);
        if (!_bot.Hold(24f, () => Sim.DestructRunning) || !Walk(Haven.Bottom, (8f, -8f), (14.5f, -9.6f), (14.5f, -14.5f)) || !Walk(Haven.Third, (0f, -14.4f), (-3.6f, -13f), (-12.4f, -13f), (-15.6f, -13.4f), (-26f, -14.2f), (-28.4f, -10.6f), (-26f, -10f)))
        {
            return false;
        }

        Next("the residences");
        return Walk(Haven.Third, (-26f, -5.8f)) && Walk(Haven.Second, (-26f, 6.4f), (-22.5f, 10.6f), (-22.5f, 14.8f), (-18f, 14.6f), (-14.5f, 14f)) && Walk(Haven.First, (1f, 13.4f), (8f, 15f), (14f, 14f)) && Walk(0f, (13f, -1f), (14.2f, -4.6f), (14.8f, -8f), (15f, -12f)) && Board();
    }

    /// <summary>Through the inner doors, until the controls are taken away again.</summary>
    private bool Board()
    {
        _bot.GoTo(20f, -12f, 8f, 0f);
        ImpactLeft = Sim.ClockLeft(Haven.ImpactClock);
        return Sim.RampStage != RampStage.None;
    }

    private bool Ramp()
    {
        Next("the ramp");
        for (int i = 0; i < 60 * 30 && Sim.RampStage == RampStage.Running; i++)
        {
            Sim.Step(PlayerCommand.Idle, Step);
            After();
        }

        Arm();
        _bot.Hold(120f, () => Sim.Mission.Outcome != MissionOutcome.Playing);
        return Sim.Mission.Outcome == MissionOutcome.Complete;
    }

    /// <summary>A drone gun that is out and in view.</summary>
    private PlayerCommand? AtTheGuns()
    {
        if (Dry || Sim.Captive || Sim.RampStage != RampStage.None)
        {
            return null;
        }

        Vector3 chest = Sim.Figures.States[Himself].Position + Vector3.UnitY * 1.2f;
        if (_stage == "Stroud" && _end == "shot" && !Done(Haven.Finished) && Vector3.Distance(chest, Sim.ViewEye) < 7f && Built.HasLineOfSight(Sim.State, Sim.ViewEye, chest, Sim.Player.Room))
        {
            return At(chest, (int)(Sim.Seconds * 60.0));
        }

        int best = -1;
        for (int i = 0; i < Sim.DroneGuns.Count; i++)
        {
            if (Sim.DroneGuns[i].Stage is not (DroneGunStage.Hidden or DroneGunStage.Emerging or DroneGunStage.Broken) && Vector3.Distance(Sim.DroneGunAt(i), Sim.ViewEye) < 24f && Built.HasLineOfSight(Sim.State, Sim.ViewEye, Sim.DroneGunAt(i), Sim.Player.Room)
                && (best < 0 || Vector3.Distance(Sim.DroneGunAt(i), Sim.ViewEye) < Vector3.Distance(Sim.DroneGunAt(best), Sim.ViewEye)))
            {
                best = i;
            }
        }

        return best < 0 ? null : At(Sim.DroneGunAt(best), (int)(Sim.Seconds * 60.0));
    }

    private PlayerCommand At(Vector3 to, int tick)
    {
        if (Sim.Weapons.Current is null || (Sim.Weapons.Phase == WeaponPhase.Ready && !HasRounds(Sim.Weapons.Current)))
        {
            return PlayerCommand.Idle with { SelectWeapon = Enumerable.Range(0, Sim.Weapons.Slots.Count).FirstOrDefault(slot => HasRounds(Sim.Weapons.Slots[slot])) + 1 };
        }

        // Its aim wanders by as much as it does on a man.
        float off = _skill.AimErrorDegrees * MathF.PI / 180f, turn = (float)Sim.Seconds * 1.9f + _phase, most = _skill.TurnDegreesPerSecond * MathF.PI / 180f * Step;
        Vector3 along = Vector3.Normalize(to - Sim.ViewEye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-along.X, -along.Z) + off * MathF.Sin(turn) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Asin(along.Y) + off * MathF.Cos(turn * 1.3f) - Sim.Player.Pitch;
        bool on = MathF.Abs(yaw) < 0.05f && MathF.Abs(pitch) < 0.05f;
        CommandButtons buttons = Sim.Weapons.Current.Magazine == 0 ? CommandButtons.Reload : on && (Sim.Weapons.Current.Definition.Mode == FireMode.Automatic || tick % 15 < 7) ? CommandButtons.Fire : CommandButtons.None;
        return new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -most, most), Math.Clamp(pitch, -most, most), buttons);
    }
}

/// <summary>The whole of HAVEN: that everything in it can be done, and that it can be won.</summary>
public sealed class HavenWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent", "shot")]
    [InlineData("secret", "left")]
    [InlineData("covert", "shot")]
    public void EverythingCanBeDone(string clearance, string end)
    {
        HavenWholeRun run = new(clearance, "near-perfect", 1u, unhurt: true, end);
        string how = run.Play();
        output.WriteLine(how + "\n" + string.Join("\n", run.Shown.Concat(run.Heard.Select(one => (one.At, Line: "   \"" + one.Line + "\""))).OrderBy(one => one.At).Select(one => $"{one.At,5:0} {one.Line}")));
        Assert.True(how.StartsWith("won", StringComparison.Ordinal), how);

        // Nobody talks over the gun: from the first word of the scene to a breath after the last, the radio is quiet.
        double began = run.Heard.First(one => one.Line.StartsWith("That's far enough", StringComparison.Ordinal)).At, over = run.Heard.First(one => one.Line.StartsWith("He's hit", StringComparison.Ordinal)).At;
        Assert.DoesNotContain(run.Shown, one => one.At > began && one.At < over + 2.0 && one.Line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));

        // Below the hardest clearance nothing hurts Sparrow. Left to it, Stroud is seen to all the same.
        Assert.True(clearance == "covert" || run.SparrowLeast >= Haven.SparrowHealth, how);
        Assert.Equal(end == "left", run.Heard.Any(one => one.Line.StartsWith("I've been waiting", StringComparison.Ordinal)));

        // Both of Gavin's halves of what goes wrong are said, in order, whoever killed him.
        int done = run.Shown.FindIndex(one => one.Line.Contains("I'VE DONE IT", StringComparison.Ordinal)), wrong = run.Shown.FindIndex(one => one.Line.Contains("IT'S COMING TO YOU", StringComparison.Ordinal));
        Assert.True(done >= 0 && wrong > done, string.Join("\n", run.Shown));
    }

    /// <summary>
    /// The first count runs out: Hask, and then the man himself putting him right, and only then is it over. Whoever happened to be
    /// speaking as it did: Hask's line used to be lost behind anything on the air, and Stroud corrected a slip nobody had heard.
    /// </summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(1f)]
    [InlineData(4f)]
    public void WhenTheMissilesGo_TheLastWordsAreHeard(float speaksBefore)
    {
        HavenWholeRun run = new("covert", "average", 1u, unhurt: true);
        List<(double At, string Line)> heard = [];
        run.Watch = () => heard.AddRange(run.Sim.Messages.Select(line => (run.Sim.Seconds, line)));
        if (speaksBefore > 0f)
        {
            run.Wait(Haven.LaunchSeconds[2] - speaksBefore);
            Assert.True(run.Sim.WorkForPicture(Haven.DoseOne));
        }

        run.Wait(Haven.LaunchSeconds[2] + 30f);
        Assert.Equal(MissionOutcome.Failed, run.Sim.Mission.Outcome);
        int hask = heard.FindIndex(one => one.Line.Contains("THERE'LL BE A LOT LESS OF US BY MORNING", StringComparison.Ordinal)), fewer = heard.FindIndex(one => one.Line.Contains("'FEWER', MR HASK", StringComparison.Ordinal)), stroud = heard.FindIndex(one => one.Line.Contains("FAREWELL, EAGLET", StringComparison.Ordinal));
        Assert.True(hask >= 0 && fewer > hask && stroud > fewer, string.Join("\n", heard));

        // Each is said out before the next begins, by the clips themselves.
        double Long(string voice, string line) => HavenScriptTests.Seconds(Voices.Name(voice, line));
        Assert.True(heard[fewer].At - heard[hask].At > Long(Voices.RadioOf(HavenWholeRun.Built.Def.Mission),"God save us all. There'll be a lot less of us by morning."), $"{heard[hask].At:0.0} {heard[fewer].At:0.0}");
        Assert.True(heard[stroud].At - heard[fewer].At > Long(Chambers.StroudVoice, "'Fewer', Mr Hask."), $"{heard[fewer].At:0.0} {heard[stroud].At:0.0}");
        Assert.True(run.Sim.Seconds - heard[stroud].At > Long(Chambers.StroudVoice, "Farewell, Eaglet. A valiant effort, but the Meridian is inevitable."),$"it ended {run.Sim.Seconds - heard[stroud].At:0.0} s after he began to speak");
    }

    /// <summary>The second count runs out with the player still at the bottom.</summary>
    [Fact]
    public void WhenTheMissileComesBack_NobodyStillInsideIsLeft()
    {
        HavenWholeRun run = new("agent", "near-perfect", 1u, unhurt: true);
        Assert.True(run.PlayToStroud());
        run.Wait(Haven.ImpactSeconds[0] + 30f);
        Assert.Equal(MissionOutcome.Dead, run.Sim.Mission.Outcome);
        Assert.InRange(run.Sim.ClockLeft(Haven.ImpactClock), -0.1f, 0.1f);
    }

    [Theory]
    [InlineData("agent", "average", 20, 15)]
    [InlineData("secret", "good", 20, 9)]
    [InlineData("covert", "near-perfect", 20, 3)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new HavenWholeRun(clearance, player, (uint)n + 1u, end: n % 4 == 3 ? "left" : "shot").Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
