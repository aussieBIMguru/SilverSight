using System.Numerics;
using System.Text;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A scripted player for a mission that is quiet until it is loud: crouched, with darts for whoever has noticed it, until the one, and with a
/// rifle after. It sends only the commands a person would. CARRIER's (<see cref="CarrierWholeRun"/>) is where it was worked out.
/// </summary>
internal abstract class SparrowRun
{
    protected const float Step = 1f / 60f;

    /// <summary>How near somebody must be before it puts a dart in them, in metres.</summary>
    private const float DartMetres = 15f;

    /// <summary>Seconds it waits for somebody to look the other way before it goes anyway.</summary>
    private const float MostPatience = 20f;

    /// <summary>What one reaches for and how long since.</summary>
    private int _reachingFor = -1, _dartsThere;
    private double _reachingSince, _askAgainAt;
    private Vector3 _shotFrom;
    private bool _asking, _rang;
    private string _runner = string.Empty;
    private readonly StringBuilder _log = new();
    private readonly BotSkill _skill;
    private readonly uint _seed;
    private LairFighter? _rifle;
    private int _rifleSlot = -1;

    protected SparrowRun(Level built, string bay, string clearance, string skill, uint seed, bool frozen)
    {
        Built = built;
        Sim = Bays.NewSim(built, bay, Difficulty.Find(clearance), seed: seed * 97u + 3u);
        Frozen = frozen;
        Rank = Mission.RankOf(clearance);
        _seed = seed;
        _skill = BotSkill.All.Single(known => known.Name == skill) with { Strafes = false };
        Dart = new LairFighter(Sim, _skill with { HeadShots = false, BurstShots = 0 }, seed)
        {
            AfterStep = After, SidestepsWhenStuck = true, Gait = CommandButtons.Crouch, EngageMetres = DartMetres, AimsAfreshSeconds = 0.3f, LeavesAlone = NotWorthOne, FightsWhen = WorthADart, AlsoFights = KnockOut,
        };
    }

    public GameSim Sim { get; }

    /// <summary>Called after every step, for whoever is finding out why a run goes as it does.</summary>
    public Action<GameSim>? Watching { get; init; }

    protected Level Built { get; }

    /// <summary>True where nobody is awake to it until it is loud: only the way is tried.</summary>
    protected bool Frozen { get; }

    /// <summary>The clearance, 0 for Agent.</summary>
    protected int Rank { get; }

    /// <summary>The quiet player.</summary>
    protected LairFighter Dart { get; }

    /// <summary>The loud one, with the best gun it has: made again whenever that is another.</summary>
    protected LairFighter Rifle
    {
        get
        {
            int krieg = Sim.Weapons.SlotOf("krieg"), plain = Sim.Weapons.SlotOf("wren9"), quiet = Sim.Weapons.SlotOf("wren9_s");
            int slot = Loaded(krieg) ? krieg : Loaded(plain) && !Loaded(quiet) ? plain : quiet;
            if (_rifle is null || slot != _rifleSlot)
            {
                _rifleSlot = slot;
                _rifle = new LairFighter(Sim, _skill, _seed + 50u, weapon: slot + 1)
                {
                    AfterStep = After, SidestepsWhenStuck = true, EngageMetres = _skill.Name == "average" ? 24f : 40f, AimsAfreshSeconds = 0.5f, PullsTheTrigger = slot != krieg, LeavesAlone = guard => !IsMeridian(guard.Id), HoldsFireWhen = OthersInTheWay, AlsoFights = AtWhatFlies, FightsWhen = () => !Dashing && HasRounds(),
                };
            }

            return _rifle;
        }
    }

    /// <summary>True while it runs for somewhere to be behind, and shoots at nobody on the way.</summary>
    protected bool Dashing { get; set; }

    /// <summary>What part of it this is, for the account it gives.</summary>
    protected string Stage { get; private set; } = "the start";

    /// <summary>Everything put on the screen, in order.</summary>
    public List<string> Shown { get; } = [];

    /// <summary>When each stage was begun, in seconds.</summary>
    public Dictionary<string, float> Began { get; } = [];

    /// <summary>Who first knew the player for what they are while it was quiet; empty if nobody did.</summary>
    public string SeenBy { get; private set; } = string.Empty;

    /// <summary>Whether it is over with being quiet.</summary>
    protected abstract bool Loud { get; }

    protected abstract bool IsMeridian(string id);

    /// <summary>The whole of it, a stage at a time, for as long as each is managed.</summary>
    protected abstract bool All();

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = All() ? "won" : Sim.PlayerDead ? $"died in {Stage} ({Sim.CauseOfDeath}), {State()}," : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {Stage}: {Sim.Mission.EndedBy}" : $"stuck in {Stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Y:0.0},{Sim.Player.Position.Z:0.0}{_log} | {SeenBy}";
    }

    /// <summary>The same in few words: how it ended, where, and who saw it first.</summary>
    public string InShort => $"~ {(Sim.Mission.Outcome == MissionOutcome.Complete ? "won" : Sim.PlayerDead ? "died" : Sim.Mission.Outcome == MissionOutcome.Failed ? "failed" : "stuck")} in {Stage}, {Sim.Seconds:0} s, {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}{_log} | {SeenBy}{(Loud && Sim.Mission.Outcome != MissionOutcome.Complete ? $" | {string.Join("+", Sim.Weapons.Slots.Skip(3).Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))} near {StillUp()}" :string.Empty)}";

    private string State() => $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}, near by {StillUp()}";

    private string StillUp() => string.Join(", ", Sim.Guards.All.Select(guard => (Guard: guard, Body: Sim.Figures.States[guard.Figure]))
        .Where(one => one.Body.IsAlive && (Loud || (!one.Body.IsDown && !one.Body.Absent)) && (Loud ? IsMeridian(one.Guard.Id) : Vector3.Distance(one.Body.Position, Sim.Player.Position) < 40f))
        .Select(one => $"{one.Guard.Id} {one.Guard.Mind} at {one.Body.Position.X:0.0},{one.Body.Position.Z:0.0}"));

    protected void Next(string stage)
    {
        Began[stage] = (float)Sim.Seconds;
        _log.Append($" | {Stage} {Sim.Seconds:0}s {Sim.Vitals.Health:0}+{Sim.Vitals.Armour:0} d{Darts} f{Sim.FavoursLeft}");
        Stage = stage;
    }

    protected bool Done(string objective) => Sim.Mission.StateOf(objective) == ObjectiveState.Done;

    protected int Darts => Sim.Weapons.Slots[0].Magazine + Sim.Weapons.Slots[0].Reserve;

    protected void Send(PlayerCommand command)
    {
        Sim.Step(command, Step);
        After();
    }

    protected void Press(CommandButtons button)
    {
        Send(PlayerCommand.Idle);
        Send(PlayerCommand.Idle with { Buttons = button });
    }

    protected void Until(Func<PlayerCommand> command, float seconds, Func<bool> done)
    {
        for (int i = 0; i < seconds * 60f && !done() && !Sim.PlayerDead && Sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            Send(command());
        }
    }

    /// <summary>Goes by these places, quietly: before each it looks where it is going, and waits while anybody is looking there. Not for ever.</summary>
    protected bool Creep(params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            Vector3 to = new(x, 0f, z);
            if (!Frozen && Watched(to))
            {
                _ = Dart.Hold(MostPatience, () => !Watched(to) || Sim.Guards.All.Any(guard => guard.Notice > 0.3f && guard.SeesPlayer));
            }

            if (!Dart.GoTo(x, z, 60f, 0f))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Goes by these places with a rifle, and stops at each for as long as there is anybody about.</summary>
    protected bool Fight(float stops, params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            Fetch();
            if (!Rifle.GoTo(x, z, 150f, 0f))
            {
                return false;
            }

            _ = Rifle.Hold(stops, () => !HasRounds());
            Loot();
        }

        return true;
    }

    protected bool HasRounds() => Sim.Weapons.Slots.Any(slot => slot.Definition.Id is "krieg" or "wren9_s" or "wren9" && slot.Magazine + slot.Reserve > 0);

    private bool Loaded(int slot) => slot >= 0 && Sim.Weapons.Slots[slot].Magazine + Sim.Weapons.Slots[slot].Reserve > 0;

    /// <summary>With nothing left to fire, it goes for the nearest rifle lying about: one that is there, or will be again.</summary>
    protected void Fetch()
    {
        for (int tries = 0; tries < 4 && !HasRounds() && !Sim.PlayerDead; tries++)
        {
            ItemDef? nearest = Built.Def.Items.Where((item, i) => item.Weapon == "krieg" && (!Sim.Devices.ItemTaken[i] || item.BackAfterSeconds > 0f)).MinBy(item => Vector3.Distance(item.Position, Sim.Player.Position));
            if (nearest is null || !Rifle.GoTo(nearest.Position.X, nearest.Position.Z, 30f, 0f))
            {
                return;
            }

            _ = Rifle.Hold(nearest.BackAfterSeconds, HasRounds);
        }
    }

    private readonly HashSet<int> _looted = [];

    /// <summary>Goes over to whoever of the Meridian lies near by for their gun and what is in it, while it has less than it would like.</summary>
    protected void Loot()
    {
        const float near = 16f;
        const int enough = 90;
        foreach (GuardState guard in Sim.Guards.All.Where(guard => IsMeridian(guard.Id) && Sim.Figures.States[guard.Figure].IsDown && !_looted.Contains(guard.Figure)).OrderBy(guard => Vector3.Distance(Sim.Figures.States[guard.Figure].Position, Sim.Player.Position)).ToArray())
        {
            int slot = Sim.Weapons.SlotOf("krieg");
            Vector3 at = Sim.Figures.States[guard.Figure].Position;
            if ((slot >= 0 && Sim.Weapons.Slots[slot].Magazine + Sim.Weapons.Slots[slot].Reserve >= enough) || Vector3.Distance(at, Sim.Player.Position) > near)
            {
                return;
            }

            _looted.Add(guard.Figure);
            _ = Rifle.GoTo(at.X, at.Z, 12f, 0f);
        }
    }

    protected bool Take(string objective, string item)
    {
        Vector3 at = Built.Def.Items.Single(one => one.Id == item).Position;
        return Dart.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, 6f, () => Done(objective));
    }

    /// <summary>A command that turns to a place, and holds what it is given once it is on it.</summary>
    protected PlayerCommand AimAt(Vector3 at, CommandButtons then, float within = 0.02f)
    {
        Vector3 to = at - Sim.ViewEye;
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - Sim.Player.Pitch;
        return PlayerCommand.Idle with { LookYaw = Math.Clamp(yaw, -0.12f, 0.12f), LookPitch = Math.Clamp(pitch, -0.12f, 0.12f), Buttons = MathF.Abs(yaw) < within && MathF.Abs(pitch) < within ? then : CommandButtons.None };
    }

    /// <summary>Takes a thing out, by its id, and waits until it is in the hand.</summary>
    protected void TakeOut(string weapon)
    {
        int slot = Sim.Weapons.SlotOf(weapon);
        Until(() => PlayerCommand.Idle with { SelectWeapon = Sim.Tick % 30 == 0 && Sim.Weapons.CurrentIndex != slot ? slot + 1 : 0 }, 4f, () => Sim.Weapons.CurrentIndex == slot && Sim.Weapons.Phase == SilverSight.Sim.Weapons.WeaponPhase.Ready);
    }

    /// <summary>Whether somebody it would put a dart in is in reach of one.</summary>
    private bool WorthADart()
    {
        if (Frozen || Loud || Sim.Player.OnLadder || Darts == 0)
        {
            return false;
        }

        // Three from one place and still somebody to shoot at: something is in the way of them, and it goes on, as anybody would.
        if (Vector3.Distance(Sim.Player.Position, _shotFrom) > 1f || Darts > _dartsThere)
        {
            (_shotFrom, _dartsThere) = (Sim.Player.Position, Darts);
        }
        else if (_dartsThere - Darts >= 3)
        {
            return false;
        }

        foreach (GuardState guard in Sim.Guards.All)
        {
            FigureState body = Sim.Figures.States[guard.Figure];
            Vector3 chest = body.Position + Vector3.UnitY * 1.15f;
            if (!body.Absent && !body.IsDown && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve) && !NotWorthOne(guard) && Vector3.Distance(chest, Sim.ViewEye) <= DartMetres && InTheOpen(chest))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Nobody spends a dart on somebody who has their back to them and knows nothing: those are crept past.</summary>
    private bool NotWorthOne(GuardState guard) => Harmless(guard) || (guard.Mind is GuardMind.Post or GuardMind.Patrol && guard.Notice < 0.2f && !LooksThisWay(guard));

    /// <summary>Those it never touches, whatever they do.</summary>
    protected virtual bool Harmless(GuardState guard) => (guard.Mind == GuardMind.Post && guard.Def.Unarmed && guard.Def.Seated && !LooksThisWay(guard)) || MathF.Abs(Sim.Figures.States[guard.Figure].Position.Y - Sim.Player.Position.Y) > 2f;

    private PlayerCommand? KnockOut()
    {
        const float unarmedMetres = 7f, armedMetres = 2.5f, behindMetres = 5f, strikeMetres = 1.2f, mostSeconds = 6f;
        if (Frozen || Loud || Sim.Player.OnLadder)
        {
            return null;
        }

        foreach (GuardState guard in Sim.Guards.All)
        {
            FigureState body = Sim.Figures.States[guard.Figure];
            Vector3 to = body.Position - Sim.Player.Position;
            float metres = new Vector2(to.X, to.Z).Length();
            bool frombehind = NotWorthOne(guard);
            if (body.Absent || body.IsDown || guard.Mind is GuardMind.Down or GuardMind.Reserve || (!frombehind && (Darts > 0 || !guard.SeesPlayer)) || Harmless(guard)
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

    /// <summary>Whether it sees the width of somebody there, and not a sliver of them past a corner.</summary>
    private bool InTheOpen(Vector3 chest)
    {
        const float halfWide = 0.25f;
        Vector3 to = chest - Sim.ViewEye, across = Vector3.Normalize(new Vector3(-to.Z, 0f, to.X)) * halfWide;
        return Built.HasClearSight(Sim.State, Sim.ViewEye, chest - across, Sim.Player.Room) && Built.HasClearSight(Sim.State, Sim.ViewEye, chest + across, Sim.Player.Room);
    }

    private bool LooksThisWay(GuardState guard)
    {
        const float sideways = 0.1f;
        FigureState body = Sim.Figures.States[guard.Figure];
        Vector2 to = new(Sim.Player.Position.X - body.Position.X, Sim.Player.Position.Z - body.Position.Z);
        return to.Length() < 0.1f || Vector2.Dot(Vector2.Normalize(to), new Vector2(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw))) > sideways;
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

    /// <summary>Whether somebody who is not the Meridian's stands near the line it is aiming along.</summary>
    private bool OthersInTheWay()
    {
        Vector3 aim = Sim.Aim.Direction(Sim.Player.Yaw, Sim.Player.Pitch);
        foreach (GuardState guard in Sim.Guards.All)
        {
            FigureState body = Sim.Figures.States[guard.Figure];
            Vector3 to = body.Position + Vector3.UnitY - Sim.ViewEye;
            float along = Vector3.Dot(to, aim);
            if (!body.Absent && !body.IsDown && !IsMeridian(guard.Id) && along is > 0f and < 70f && (to - aim * along).Length() < 0.9f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The nearer tank of a helicopter that fights, when nobody on the ground is in view.</summary>
    private PlayerCommand? AtWhatFlies()
    {
        for (int i = 0; i < Built.Def.Helicopters.Count; i++)
        {
            if (Sim.HelicopterDoing(i) != HelicopterStage.Attacking || !Sim.HasTanks(i) || Sim.Weapons.Current is not { } gun)
            {
                continue;
            }

            if (gun.Magazine + gun.Reserve == 0)
            {
                // Dry, and something else in the hand by now: whatever has rounds in it again is taken out, as anybody would.
                int better = Array.FindIndex([.. Sim.Weapons.Slots], slot => slot.Definition.Id is "krieg" or "wren9_s" or "wren9" && slot.Magazine + slot.Reserve > 0);
                if (better < 0)
                {
                    continue;
                }

                return PlayerCommand.Idle with { SelectWeapon = Sim.Tick % 30 == 0 ? better + 1 : 0 };
            }

            foreach (float side in (float[])[-1f, 1f])
            {
                Vector3 at = Sim.HelicopterPoint(i, GameSim.TankPlace with { X = GameSim.TankPlace.X * side });
                if (Built.HasLineOfSight(Sim.State, Sim.ViewEye, at, Sim.Player.Room))
                {
                    return gun.Magazine == 0 ? PlayerCommand.Idle with { Buttons = CommandButtons.Reload } : AimAt(at, Sim.Tick % 40 < 24 ? CommandButtons.Fire : CommandButtons.None, 0.03f);
                }
            }
        }

        return null;
    }

    /// <summary>Has the alarms killed when somebody is on the way to a button. One ask at a time, on the wheel, as a person does it.</summary>
    private void StopTheRunner()
    {
        Favour[] kinds = Built.Def.Mission!.Favours?.Kinds ?? [];
        int which = Array.FindIndex(kinds, kind => kind is Favour.Alarm or Favour.DeadAlarms);
        if (_asking || Frozen || Loud || which < 0 || Sim.FavoursLeft <= 0 || Sim.FavourWait > 0f || Sim.Guards.AlarmOn || Sim.Seconds < _askAgainAt || !Sim.Guards.All.Any(guard => guard.AlarmButton >= 0 && !Sim.Figures.States[guard.Figure].IsDown))
        {
            return;
        }

        _asking = true;
        _askAgainAt = Sim.Seconds + 3.0;
        float angle = MathF.Tau * which / kinds.Length;
        PlayerCommand held = PlayerCommand.Idle with { Buttons = CommandButtons.Favour };
        Send(held with { LookYaw = -MathF.Sin(angle) * GameSim.FavourPointsTo, LookPitch = MathF.Cos(angle) * GameSim.FavourPointsTo });
        Until(() => held, GameSim.FavourTapSeconds + 0.1f, () => false);
        Send(PlayerCommand.Idle);
        _asking = false;
    }

    private void After()
    {
        Watching?.Invoke(Sim);
        Shown.AddRange(Sim.Messages);
        if (SeenBy.Length == 0 && !Loud && Sim.Guards.All.FirstOrDefault(guard => guard.HasSpotted) is GuardState first)
        {
            Vector3 them = Sim.Figures.States[first.Figure].Position;
            SeenBy = $"seen in {Stage} at {Sim.Seconds:0} s, {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}, by {first.Id} from {them.X:0.0},{them.Z:0.0}";
        }

        foreach (GuardState guard in Sim.Guards.All)
        {
            if (guard.AlarmButton >= 0)
            {
                Vector3 at = Sim.Figures.States[guard.Figure].Position;
                _runner = $"{guard.Id} at {at.X:0.0},{at.Z:0.0}";
            }
        }

        if (!_rang && Sim.Guards.AlarmOn && !Loud)
        {
            _rang = true;
            _log.Append($" | ALARM in {Stage} {Sim.Seconds:0}s with the player at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}, by {(_runner.Length > 0 ? _runner : "no runner")}");
        }

        Sim.Events.Clear();
        Sim.Messages.Clear();
        Sim.Guards.Spoken.Clear();
        StopTheRunner();
    }
}
