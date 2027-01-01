using System.Numerics;
using System.Text;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>CARRIER in one life, from the boat to the air. It sends only the commands a person would.</summary>
internal sealed class CarrierWholeRun
{
    private const float Step = 1f / 60f;

    /// <summary>How near somebody must be before it puts a dart in them, in metres.</summary>
    private const float DartMetres = 15f;

    /// <summary>Seconds it waits for somebody to look the other way before it goes anyway.</summary>
    private const float MostPatience = 20f;

    internal static readonly Level Built = Bays.BuildRig(Carrier.Bay, RigTime.Night, -1, []);

    private readonly LairFighter _dart, _rifle;
    private readonly bool _frozen;
    private readonly int _rank;
    private readonly StringBuilder _log = new();
    private string _stage = "the boat";

    public CarrierWholeRun(string clearance, string skill, uint seed, bool frozen = false, float waits = 6.5f)
    {
        Sim = Bays.NewSim(Built, Carrier.Bay, Difficulty.Find(clearance), seed: seed * 97u + 3u);
        _frozen = frozen;
        _rank = Mission.RankOf(clearance);
        Waits = waits;
        BotSkill one = BotSkill.All.Single(known => known.Name == skill) with { Strafes = false };

        // A dart wants nobody's head: anywhere will do.
        _dart = new LairFighter(Sim, one with { HeadShots = false, BurstShots = 0 }, seed)
        {
            AfterStep = After, SidestepsWhenStuck = true, Gait = CommandButtons.Crouch, EngageMetres = DartMetres, AimsAfreshSeconds = 0.3f, LeavesAlone = NotWorthOne, FightsWhen = WorthADart, AlsoFights = KnockOut,
        };
        _rifle = new LairFighter(Sim, one, seed + 50u, weapon: 3)
        {
            AfterStep = After, SidestepsWhenStuck = true, EngageMetres = skill == "average" ? 24f : 40f, AimsAfreshSeconds = 0.5f, LeavesAlone = guard => !Carrier.Meridian.Contains(guard.Id), HoldsFireWhen = CrewInTheWay, FightsWhen = () => !_dashing,
        };
    }

    /// <summary>True while it goes for cover without stopping to shoot.</summary>
    private bool _dashing;

    /// <summary>Where it last began to shoot from, and how many darts it had then.</summary>
    private Vector3 _shotFrom;
    private int _dartsThere;

    /// <summary>Whether somebody it would put a dart in is in reach of one. It goes crouched whenever nobody is, so this can't be true merely because it has darts.</summary>
    private bool WorthADart()
    {
        if (_frozen || Sim.Player.OnLadder || Sim.Weapons.Slots[0] is not ({ Magazine: > 0 } or { Reserve: > 0 }))
        {
            return false;
        }

        // Three from one place and still somebody to shoot at: something is in the way of them, and it goes on, as anybody would.
        int darts = Sim.Weapons.Slots[0].Magazine + Sim.Weapons.Slots[0].Reserve;
        if (Vector3.Distance(Sim.Player.Position, _shotFrom) > 1f || darts > _dartsThere)
        {
            (_shotFrom, _dartsThere) = (Sim.Player.Position, darts);
        }
        else if (_dartsThere - darts >= 3)
        {
            return false;
        }

        foreach (GuardState guard in Sim.Guards.All)
        {
            FigureState body = Sim.Figures.States[guard.Figure];
            Vector3 chest =body.Position + Vector3.UnitY * 1.15f;
            if (!body.Absent && !body.IsDown && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve) && !NotWorthOne(guard)
                && Vector3.Distance(chest, Sim.ViewEye) <= DartMetres && InTheOpen(chest))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>With five darts to begin with, nobody spends one on a man who has his back to them and knows nothing: those are crept past.</summary>
    private bool NotWorthOne(GuardState guard)
    {
        const float noticing = 0.2f;
        return Harmless(guard) || (guard.Mind is GuardMind.Post or GuardMind.Patrol && guard.Notice < noticing && !LooksThisWay(guard));
    }

    /// <summary>Whom it is trying to reach with the butt of the gun, and since when: not for ever, since somebody may be on the far side of a table.</summary>
    private int _reachingFor = -1;
    private double _reachingSince;

    /// <summary>With no darts left, it goes up to whoever has seen it and hits them with the gun, as anybody would: a sailor with nothing in his hands stands where he is and would have Quill's lead out every time it was put back.</summary>
    private PlayerCommand? KnockOut()
    {
        const float unarmedMetres = 7f, armedMetres = 2.5f, behindMetres = 5f, strikeMetres = 1.2f, mostSeconds = 6f;
        if (_frozen || Sim.Player.OnLadder)
        {
            return null;
        }

        bool hasDarts = Sim.Weapons.Slots[0].Magazine + Sim.Weapons.Slots[0].Reserve > 0;

        foreach (GuardState guard in Sim.Guards.All)
        {
            FigureState body = Sim.Figures.States[guard.Figure];
            Vector3 to = body.Position - Sim.Player.Position;
            float metres = new Vector2(to.X, to.Z).Length();

            // Crept up on from behind, anybody goes down at one blow, and it costs no dart.
            bool frombehind = NotWorthOne(guard);
            if (body.Absent || body.IsDown || guard.Mind is GuardMind.Down or GuardMind.Reserve || (!frombehind && (hasDarts || !guard.SeesPlayer)) || Harmless(guard)
                || metres > (frombehind ? behindMetres : guard.Def.Unarmed ? unarmedMetres : armedMetres) || !InTheOpen(body.Position + Vector3.UnitY * 1.15f))
            {
                continue;
            }

            if (_reachingFor != guard.Figure)
            {
                (_reachingFor, _reachingSince) = (guard.Figure, Sim.Seconds);
            }
            else if (Sim.Seconds - _reachingSince > mostSeconds)
            {
                continue;
            }

            float turn = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau);
            bool strikes = metres < strikeMetres && MathF.Abs(turn) < 0.2f && Sim.Tick % 30 == 0;
            return PlayerCommand.Idle with { Move = metres > strikeMetres * 0.8f ? Vector2.UnitY : Vector2.Zero, LookYaw = Math.Clamp(turn, -0.2f, 0.2f), Buttons = (strikes ? CommandButtons.Melee : CommandButtons.None) | (frombehind ? CommandButtons.Crouch : CommandButtons.None) };
        }

        return null;
    }

    /// <summary>Whether it sees the width of a man there, and not a sliver of him past the corner of something, which it would go on hitting instead.</summary>
    private bool InTheOpen(Vector3 chest)
    {
        const float halfWide = 0.25f;
        Vector3 to = chest - Sim.ViewEye;
        Vector3 across = Vector3.Normalize(new Vector3(-to.Z, 0f, to.X)) * halfWide;

        // A clear way for a dart, and not only for the eye: it once put all eighteen into the corner of a windlass.
        return Built.HasClearSight(Sim.State, Sim.ViewEye, chest - across, Sim.Player.Room) && Built.HasClearSight(Sim.State, Sim.ViewEye, chest + across, Sim.Player.Room);
    }

    /// <summary>Has Quill silence the alarms when somebody is on the way to a button: what that favour is for. One ask at a time, on the wheel, as a person does it.</summary>
    private void StopTheRunner()
    {
        Favour[] kinds = Built.Def.Mission!.Favours!.Kinds;
        int which = Array.IndexOf(kinds, Favour.Alarm);
        if (_asking || _frozen || which < 0 || Sim.FavoursLeft <= 0 || Sim.FavourWait > 0f || Sim.Guards.AlarmsQuiet || Sim.Guards.AlarmOn || Sim.Seconds < _askAgainAt
            || !Sim.Guards.All.Any(guard => guard.AlarmButton >= 0 && !Sim.Figures.States[guard.Figure].IsDown))
        {
            return;
        }

        _asking = true;
        _askAgainAt = Sim.Seconds + 3.0;
        float angle = MathF.Tau * which / kinds.Length;
        PlayerCommand held = PlayerCommand.Idle with { Buttons = CommandButtons.Favour };
        Send(held with { LookYaw = -MathF.Sin(angle) * GameSim.FavourPointsTo, LookPitch = MathF.Cos(angle) * GameSim.FavourPointsTo });
        Until(held, GameSim.FavourTapSeconds + 0.1f, () => false);
        Send(PlayerCommand.Idle);
        _asking = false;
    }

    private bool _asking;
    private double _askAgainAt;

    public GameSim Sim { get; }

    /// <summary>Seconds it sits in the boat before it starts to climb.</summary>
    public float Waits { get; init; }

    /// <summary>Everything put on the screen, in order; the radio's lines are among them.</summary>
    public List<string> Shown { get; } = [];

    /// <summary>When each stage was begun, in seconds.</summary>
    public Dictionary<string, float> Began { get; } = [];

    /// <summary>Who first knew the player for what they are below, where and when; empty if nobody did.</summary>
    public string SeenBy { get; private set; } = string.Empty;

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = TheClimb() && TheEngines() && TheQuarters() && TheComputers() && TheWayUp() && TheDeck() && TheDoors() && TheJet() ? "won"
            : Sim.PlayerDead ? $"died in {_stage} ({Sim.CauseOfDeath}), {State()}," : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : $"stuck in {_stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Y:0.0},{Sim.Player.Position.Z:0.0}{_log} | {SeenBy}";
    }

    private string State() => $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}, plug {Sim.PlugStage} {Sim.PlugProgress:0.00}, near by {StillUp()}";

    private string StillUp() => string.Join(", ", Sim.Guards.All.Select(guard => (Guard: guard, Body: Sim.Figures.States[guard.Figure]))
        .Where(one => !one.Body.IsDown && !one.Body.Absent && Vector3.Distance(one.Body.Position, Sim.Player.Position) < 25f)
        .Select(one => $"{one.Guard.Id} {one.Guard.Mind} at {one.Body.Position.X:0.0},{one.Body.Position.Z:0.0}"));

    /// <summary>Whether somebody is turned towards the player, more or less.</summary>
    private bool LooksThisWay(GuardState guard)
    {
        const float sideways = 0.1f;
        FigureState body = Sim.Figures.States[guard.Figure];
        Vector2 to = new(Sim.Player.Position.X - body.Position.X, Sim.Player.Position.Z - body.Position.Z);
        return to.Length() < 0.1f || Vector2.Dot(Vector2.Normalize(to), new Vector2(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw))) > sideways;
    }

    /// <summary>Those it walks past: asleep, or sitting at a table with their back to it, and anybody on the floor below or above.</summary>
    private bool Harmless(GuardState guard) => _stage == "the boat" || guard.Id == "crew.lookout" || (guard.Mind == GuardMind.Post && guard.Def.Unarmed && (guard.Def.Asleep || (guard.Def.Seated && !LooksThisWay(guard)))) || MathF.Abs(Sim.Figures.States[guard.Figure].Position.Y - Sim.Player.Position.Y) > 2f;

    /// <summary>Whether one of the ship's own stands near the line it is aiming along.</summary>
    private bool CrewInTheWay()
    {
        Vector3 aim = Sim.Aim.Direction(Sim.Player.Yaw, Sim.Player.Pitch);
        foreach (GuardState guard in Sim.Guards.All)
        {
            FigureState body = Sim.Figures.States[guard.Figure];
            Vector3 to = body.Position + Vector3.UnitY - Sim.ViewEye;
            float along = Vector3.Dot(to, aim);
            if (!body.Absent && !body.IsDown && !Carrier.Meridian.Contains(guard.Id) && along is > 0f and < 70f && (to - aim * along).Length() < 1.1f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Looks on after every step, if given.</summary>
    public Action? Watch { get; set; }

    private void After()
    {
        Watch?.Invoke();
        Shown.AddRange(Sim.Messages);
        if (SeenBy.Length == 0 && Sim.Mission.StateOf("deck") != ObjectiveState.Done && Sim.Guards.All.FirstOrDefault(guard => guard.HasSpotted) is GuardState first)
        {
            Vector3 him = Sim.Figures.States[first.Figure].Position;
            SeenBy = $"seen in {_stage} at {Sim.Seconds:0} s, {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}, by {first.Id} from {him.X:0.0},{him.Z:0.0}";
        }

        if (!_rang && Sim.Guards.AlarmOn && Sim.Mission.StateOf("deck") != ObjectiveState.Done)
        {
            _rang = true;
            _log.Append($" | ALARM in {_stage} {Sim.Seconds:0}s with the player at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}, by {(_runner.Length > 0 ? _runner : "no runner")}");
        }

        foreach (GuardState guard in Sim.Guards.All)
        {
            if (guard.AlarmButton >= 0)
            {
                Vector3 at = Sim.Figures.States[guard.Figure].Position;
                _runner = $"{guard.Id} at {at.X:0.0},{at.Z:0.0}";
            }
        }

        Sim.Events.Clear();
        Sim.Messages.Clear();
        Sim.Guards.Spoken.Clear();
        StopTheRunner();
    }

    private bool _rang;
    private string _runner = string.Empty;

    private void Next(string stage)
    {
        Began[stage] = (float)Sim.Seconds;
        _log.Append($" | {_stage} {Sim.Seconds:0}s {Sim.Vitals.Health:0}+{Sim.Vitals.Armour:0} d{Sim.Weapons.Slots[0].Magazine + Sim.Weapons.Slots[0].Reserve} f{Sim.FavoursLeft}");
        _stage = stage;
    }

    private bool Done(string objective) => Sim.Mission.StateOf(objective) == ObjectiveState.Done;

    private void Send(PlayerCommand command)
    {
        Sim.Step(command, Step);
        After();
    }

    private bool Go(LairFighter bot, float floor, params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            // Before each move it looks where it is going, and waits while anybody further off than a dart goes is looking there, as a person would. Not for ever.
            Vector3 to = new(x, floor, z);
            if (!_frozen && ReferenceEquals(bot, _dart) && Watched(to))
            {
                _ = bot.Hold(MostPatience, () => !Watched(to) || Sim.Guards.All.Any(guard => guard.Notice > 0.3f && guard.SeesPlayer));
            }

            if (!bot.GoTo(x, z, 60f, floor))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether anybody awake looks towards a place it means to go to, or half-way there, with nothing between.</summary>
    private bool Watched(Vector3 to)
    {
        const float far = 30f, halfView = 0.45f;
        Vector3 from = Sim.Player.Position;
        foreach (GuardState guard in Sim.Guards.All)
        {
            FigureState body = Sim.Figures.States[guard.Figure];
            if (body.Absent || body.IsDown || guard.Def.Asleep || guard.Mind is GuardMind.Reserve or GuardMind.Down || Vector3.Distance(body.Position, to) > far)
            {
                continue;
            }

            Vector2 facing = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
            Vector3 eye = body.Position + Vector3.UnitY * 1.6f;
            foreach (Vector3 at in (Vector3[])[to + Vector3.UnitY * 0.8f, (from + to) / 2f + Vector3.UnitY * 0.8f])
            {
                Vector2 flat = new(at.X - eye.X, at.Z - eye.Z);
                if (flat.Length() > 0.1f && Vector2.Dot(Vector2.Normalize(flat), facing) > halfView && Built.HasLineOfSight(Sim.State, eye, at, body.Room))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Up the chain hand over hand, and in at the top of it.</summary>
    public bool TheClimb()
    {
        Sim.Guards.Frozen = _frozen;
        for (int i = 0; i < Waits * 60f; i++)
        {
            Send(PlayerCommand.Idle);
        }

        for (int i = 0; i < 60 * 40 && !Done("aboard") && !Sim.PlayerDead && Sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            float turn = MathF.IEEERemainder(MathF.PI - Sim.Player.Yaw, MathF.Tau);
            Send(PlayerCommand.Idle with { Move = StopsForTheLight && TheLightIsComing() ? Vector2.Zero : Vector2.UnitY, LookYaw = Math.Clamp(turn, -0.1f, 0.1f), LookPitch = Math.Clamp(0.5f - Sim.Player.Pitch, -0.05f, 0.05f) });
        }

        return Done("aboard");
    }

    /// <summary>Whether it stops on the chain for the light, as it is told to, or climbs as if there were none.</summary>
    public bool StopsForTheLight { get; init; } = true;

    /// <summary>Whether to climb on would be to climb into the light, and to stay is to be out of it: what anybody can see who has watched it swing once.</summary>
    private bool TheLightIsComing()
    {
        const float ahead = 5f;
        MovingLightDef light = Built.Def.MovingLights.Single(one => one.Id == Carrier.Searchlight);
        bool Lit(float seconds, float climbed)
        {
            LightBeam beam = MovingLights.BeamAt(light, Sim.Seconds + seconds);
            return MovingLights.Strength(beam, Sim.Player.Position + Vector3.UnitY * (climbed + 0.4f)) > 0.02f || MovingLights.Strength(beam, Sim.Player.Position + Vector3.UnitY * (climbed + 1.5f)) > 0.02f;
        }

        bool climbingIsLit = false, stayingIsLit = false;
        for (float t = 0f; t < ahead; t += 0.1f)
        {
            climbingIsLit |= Lit(t, t * Sim.Player.Tuning.LadderSpeed * Carrier.ChainSpeed);
            stayingIsLit |= Lit(t, 0f);
        }

        return climbingIsLit && !stayingIsLit;
    }

    /// <summary>Over the catwalk; down to the stores first, where there is something to fetch.</summary>
    private bool TheEngines()
    {
        Next("the chain room");
        if (!Go(_dart, Carrier.LowY, (0f, -245f), (-1.6f, -237f), (-2f, -232f)))
        {
            return false;
        }

        Next("the engines");
        if (_rank >= 1 && !(Go(_dart, Carrier.EngineY, (12.3f, -229f), (11.4f, -221f), (12f, -218.4f), (14.5f, -218.4f), (14.6f, -222f), (15.8f, -224.7f), (16.4f, -224.5f), (17.6f, -224.6f)) && Take("list", Carrier.ShippingList)
            && Go(_dart, Carrier.EngineY, (14.6f, -222f), (14.6f, -218.4f), (12f, -218.4f), (12.3f, -208f)) && Go(_dart, Carrier.LowY, (0f, -206.5f))))
        {
            return false;
        }

        return (_rank >= 1 || Go(_dart, Carrier.LowY, (-7f, -230f), (-10.6f, -226f), (-10.6f, -211f), (-8f, -206f))) && Go(_dart, Carrier.LowY, (-8f, -204.4f));
    }

    /// <summary>Through the berths, the washroom and the laundry; and, for the contract, out to the cabin and back.</summary>
    private bool TheQuarters()
    {
        Next("the quarters");
        if (!Go(_dart, Carrier.LowY, (-8f, -201f), (-12.7f, -197f), (-12.8f, -185f), (-12.8f, -182f)))
        {
            return false;
        }

        // The gun left in the washroom is for whoever has been free with theirs.
        if (!_frozen && Sim.Weapons.Slots[0].Magazine + Sim.Weapons.Slots[0].Reserve < 10 && !Go(_dart, Carrier.LowY, (-5.4f, -181.8f)))
        {
            return false;
        }

        if (!Go(_dart, Carrier.LowY, (-9f, -175.4f), (-6.4f, -174.6f), (-6.4f, -172.4f), (-13.6f, -169.4f), (-13.8f, -166f), (-5.6f, -164.6f), (-6.6f, -161.4f), (-12f, -161f), (-12f, -158.4f)))
        {
            return false;
        }

        return _rank < 2 || (Go(_dart, Carrier.LowY, (0f, -158.4f), (0f, -166f), (3f, -166f), (7.1f, -164.2f)) && Take("contract", Carrier.Contract) && Go(_dart, Carrier.LowY, (3f, -166f), (0f, -166f), (0f, -158.4f), (-12f, -158.4f)));
    }

    /// <summary>In by the duct, the lead put in, and then out of sight between two rows until it is done.</summary>
    private bool TheComputers()
    {
        Next("the computers");
        if (!Go(_dart, Carrier.LowY, (-12.5f, -158f)) || !Crawl(-12.5f, -149.3f))
        {
            return false;
        }

        Vector3 port = Built.Def.Devices.Single(one => one.Id == Carrier.Port).Position;
        for (int tries = 0; tries < 4 && !Done("hack"); tries++)
        {
            if (!Go(_dart, Carrier.LowY, (-16.5f, -142f)) || !_dart.Use(port.X, port.Z, port.Y - Sim.Player.Position.Y, 12f, () => Sim.PlugStage == PlugStage.Running))
            {
                return false;
            }

            _ = Go(_dart, Carrier.LowY, (-16.4f, -147.6f));
            _ = _dart.Hold(70f, () => Done("hack") || Sim.PlugStage == PlugStage.Pulled);
        }

        return Done("hack");
    }

    /// <summary>On its knees to a place in a straight line, as in the duct, which nobody can plan a way through.</summary>
    private bool Crawl(float x, float z)
    {
        for (int i = 0; i < 60 * 20 && Vector2.Distance(new Vector2(x, z), new Vector2(Sim.Player.Position.X, Sim.Player.Position.Z)) > 0.3f; i++)
        {
            float turn = MathF.IEEERemainder(MathF.Atan2(Sim.Player.Position.X - x, Sim.Player.Position.Z - z) - Sim.Player.Yaw, MathF.Tau);
            Send(PlayerCommand.Idle with { Move = MathF.Abs(turn) < 0.3f ? Vector2.UnitY : Vector2.Zero, LookYaw = Math.Clamp(turn, -0.1f, 0.1f), Buttons = CommandButtons.Crouch });
        }

        return Vector2.Distance(new Vector2(x, z), new Vector2(Sim.Player.Position.X, Sim.Player.Position.Z)) <= 0.3f;
    }

    /// <summary>The papers in the flag office, past the camera while it looks the other way, and up to Eagle.</summary>
    private bool TheWayUp()
    {
        const int enough = 4;
        Next("the way up");
        if (!Go(_dart, Carrier.LowY, (-2.8f, -136f)) || !Go(_dart, Carrier.LowY, (0f, -134f), (0f, -129.4f)))
        {
            return false;
        }

        // The pilots' room is across the passage, and there are darts on its table.
        if (!_frozen && Sim.Weapons.Slots[0].Magazine + Sim.Weapons.Slots[0].Reserve < enough)
        {
            _ = Go(_dart, Carrier.LowY, (-7.4f, -127.4f)) && Go(_dart, Carrier.LowY, (0f, -129.4f));
        }

        return Go(_dart, Carrier.LowY, (3f, -129.4f), (6.8f, -131.6f)) && Take("papers", Carrier.JetPapers)
            && Go(_dart, Carrier.LowY, (3f, -129.4f), (0f, -129.4f), (0f, -121f), (0f, -118.7f), (12f, -118.7f)) && Go(_dart, 0f, (21.5f, -118.7f), (19f, -114f)) && _dart.Hold(20f, () => Done("deck") && Sim.Weapons.SlotOf("krieg") >= 0);
    }

    private bool Take(string objective, string item)
    {
        Vector3 at = Built.Def.Items.Single(one => one.Id == item).Position;
        return _dart.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, 6f, () => Done(objective));
    }

    private bool TheDeck()
    {
        Next("the deck");
        Sim.Guards.Frozen = false;
        _ = _rifle.GoTo(15.2f, -112.5f, 20f, 0f) && _rifle.Hold(6f, () => false);
        (float X, float Z)[] covers = [(10f, -113f), (9.4f, -104f), (-9f, -94f), (8.6f, -88f), (-8f, -78.6f), (9.6f, -70f), (-9.4f, -62f), (7.6f, -48f), (-8f, -41f), (9f, -34.4f), (6.7f, -15f)];
        foreach ((float x, float z) in covers)
        {
            if (!_rifle.GoTo(x, z, 60f, 0f))
            {
                return false;
            }

            // Behind something: whoever is about is dealt with before it goes on.
            _ = _rifle.Hold(4f, () => false);
        }

        return Done("aft");
    }

    private bool TheDoors()
    {
        Next("the doors");

        // Behind the pallets, with them between it and the deck: round the end of them without stopping to shoot, which is where it was hit.
        _dashing = true;
        bool there = _rifle.GoTo(6.7f, -11.4f, 30f, 0f);
        _dashing = false;
        return there && _rifle.Hold(240f, () => Done("doors"));
    }

    private bool TheJet()
    {
        Next("the jet");
        _ = _rifle.Hold(6f, () => false);
        if (!_rifle.GoTo(-4.4f, 4f, 60f, 0f))
        {
            return false;
        }

        for (int i = 0; i < 60 * 40 && Sim.JetPrompt.Text.Length == 0 && !Sim.PlayerDead; i++)
        {
            Vector3 to = Sim.JetPoint(GameSim.JetEye) - Sim.Player.Position;
            float turn = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau);
            Send(PlayerCommand.Idle with { Move = Vector2.UnitY, LookYaw = Math.Clamp(turn, -0.2f, 0.2f) });
        }

        Press(CommandButtons.Use);
        Until(PlayerCommand.Idle, 5f, () => Sim.JetStage == JetStage.Seated);
        Send(PlayerCommand.Idle);
        Press(CommandButtons.Use);
        Until(PlayerCommand.Idle, 5f, () => Sim.JetStage == JetStage.Rolling);
        Until(PlayerCommand.Idle with { Move = Vector2.UnitY }, 40f, () => Sim.JetWillFly);
        Until(PlayerCommand.Idle, 0.3f, () => false);
        Send(PlayerCommand.Idle with { Move = -Vector2.UnitY });
        Until(PlayerCommand.Idle, 12f, () => Sim.Mission.Outcome != MissionOutcome.Playing);
        return Sim.Mission.Outcome == MissionOutcome.Complete;
    }

    private void Press(CommandButtons button) => Send(PlayerCommand.Idle with { Buttons = button });

    private void Until(PlayerCommand command, float seconds, Func<bool> done)
    {
        for (int i = 0; i < seconds * 60f && !done() && !Sim.PlayerDead; i++)
        {
            Send(command);
        }
    }
}

/// <summary>The whole of CARRIER: the climb alone, then with nobody below awake to it, then with everybody.</summary>
public sealed class CarrierWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        CarrierWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);
    }

    /// <summary>The light is got past by whoever stops on the chain for it, whenever they start, and by luck alone by whoever doesn't.</summary>
    [Fact]
    public void TheClimb_IsForWhoeverStopsForTheLight()
    {
        const int starts = 18;
        string[] stopping = new string[starts], not = new string[starts];
        float[] seconds = new float[starts];
        Parallel.For(0, starts * 2, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            int i = n / 2;
            bool stops = n % 2 == 0;
            CarrierWholeRun run = new("covert", "near-perfect", 1u, waits: i * 0.5f) { StopsForTheLight = stops };
            (stops ? stopping : not)[i] = (run.TheClimb() ? "up " : "not up ") + run.SeenBy;
            seconds[i] = stops ? (float)run.Sim.Seconds - run.Waits : seconds[i];
        });
        output.WriteLine(string.Join("\n", stopping.Select((how, i) => $"{i * 0.5f:0.0} s: stopping, {seconds[i]:0.0} s, {how} | not: {not[i]}")));
        Assert.True(stopping.Count(one => one == "up ") >= 14, "stopping");
        Assert.True(not.Count(one => one != "up ") >= 7, "not stopping");

        // About the half minute that was asked for, with the wait in the boat and a look round at the top.
        Assert.InRange(seconds.Average(), 13f, 30f);
    }

    [Theory]
    [InlineData("agent", "average", 12, 6)]
    [InlineData("secret", "good", 12, 6)]
    [InlineData("covert", "near-perfect", 12, 5)]
    public void TheWholeWay_CanBeDoneInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new CarrierWholeRun(clearance, player, (uint)n + 1u).Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
