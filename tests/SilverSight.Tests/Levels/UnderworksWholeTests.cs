using System.Numerics;
using System.Text;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>UNDERWORKS in one life, from the stair to the wood, with everything its clearance asks done on the way. From the first hostile review's own bot.</summary>
internal sealed class UnderworksWholeRun
{
    private const float Step = 1f / 60f;
    private readonly GameSim _sim;
    private readonly LairFighter _bot;
    private readonly BotSkill _skill;
    private readonly bool _covert, _secret;
    private readonly uint _seed;
    private readonly StringBuilder _log = new();
    private string _stage = "the first cavern";

    public UnderworksWholeRun(string clearance, string skill, uint seed)
    {
        _sim = Bays.NewSim(UnderworksBots.Built, Underworks.Bay, Difficulty.Find(clearance), seed: seed * 97u + 3u);
        _skill = BotSkill.All.Single(one => one.Name == skill) with { Strafes = false };
        (_covert, _secret, _seed) = (clearance == "covert", clearance != "agent", seed);
        _bot = new LairFighter(_sim, _skill, seed, 2) { PullsTheTrigger = true, LeavesAlone = guard => guard.Id == Underworks.Sparrow, AfterStep = After };
    }

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = All() ? "won" : _sim.PlayerDead ? $"died in {_stage}" : Dry ? $"ran dry in {_stage}" : $"stuck in {_stage}, {State()},";
        return$"{end} after {_sim.Seconds:0} s at {_sim.Player.Position.X:0},{_sim.Player.Position.Z:0}{_log}";
    }

    /// <summary>Not a round left in any gun: it has lost, as it neither uses a knife nor goes looking for what the dead have dropped.</summary>
    private bool Dry => _sim.Weapons.Slots.All(slot => slot.Definition.Kind != SilverSight.Sim.Weapons.WeaponKind.Gun || slot.Magazine + slot.Reserve == 0);

    /// <summary>What it had to go on when it stuck: rounds, the copier, and whoever is still up near it.</summary>
    private string State() =>
        $"{string.Join("+", _sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}, copier {(_sim.Devices.HasCopier ? "held" : "placed")}, card {_sim.Devices.Card}, {Holder()}, "
        + string.Join("; ", _sim.Guards.All.Where(guard => !_sim.Figures.States[guard.Figure].IsDown && !_sim.Figures.States[guard.Figure].Absent && Vector3.Distance(_sim.Figures.States[guard.Figure].Position, _sim.Player.Position) < 45f)
            .Select(guard => $"{guard.Id} {guard.Mind} {guard.Drop} {_sim.Figures.States[guard.Figure].Position:0.0}"));

    /// <summary>Where whoever has the card is, and how they are.</summary>
    private string Holder()
    {
        GuardState holder = _sim.Guards.All.Single(guard => guard.Id == Underworks.CardHolder);
        FigureState body = _sim.Figures.States[holder.Figure];
        return $"holder {holder.Mind}{(body.IsDown ? " down" : string.Empty)}{(body.Absent ? " absent" : string.Empty)} at {body.Position:0.0}, card lies {string.Join(",", _sim.Devices.LooseCards.Select(card => card.Position.ToString("0.00", null)))}";
    }

    private void After()
    {
        _sim.Events.Clear();
        _sim.Messages.Clear();
        _sim.Guards.Spoken.Clear();
    }

    private void Next(string stage)
    {
        _log.Append($" | {_sim.Seconds:0}s {_sim.Vitals.Health:0}+{_sim.Vitals.Armour:0}");
        _stage = stage;
    }

    private bool Go(params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 90f));

    private bool Use(string id, float height, Func<bool> until)
    {
        Vector3 at = _sim.Level.Def.Devices.Single(device => device.Id == id).Position;
        return _bot.Use(at.X, at.Z, height, 40f, until);
    }

    private bool Free(int which, Vector3 at)
    {
        int figure = LairRun.Figure(_sim.Level, Underworks.Prisoners[which]);
        return _bot.Use(at.X, at.Z, 0.9f, 30f, () => _sim.People.PersonOf(figure)!.State is PersonState.Leaving or PersonState.Safe or PersonState.Cowering);
    }

    private bool Off(string relay) => _sim.Devices.Status[LairRun.Device(_sim.Level, relay)].State != DeviceState.Working;

    private bool Open(Vector2 door) => !_sim.State.DoorLocked[Devices.DoorNear(_sim.Level, door)];

    /// <summary>Stands and looks out until a door is far enough open to go through.</summary>
    private bool WaitFor(Vector2 door, float most)
    {
        bool Through() => _sim.State.DoorOpen[Devices.DoorNear(_sim.Level, door)] >= DoorRules.BlocksBodiesBelow;
        _bot.Hold(most + 2f, Through);
        return !_sim.PlayerDead && Through();
    }

    private bool All()
    {
        if (!Go((5f, 2.5f), (15f, 3f)) ||!Go(UnderworksBots.Find("the first cavern").Way[2..]))
        {
            return false;
        }

        Next("the shelter");
        if (!Go((62.4f, 7f), (70.6f, 7.4f), (71f, 14f), (66f, 13.9f), (62f, 13.9f))
            || (_covert && !(Go((70f, 18f), (71.4f, 19.2f)) && Free(0, new Vector3(72.6f, 0f, 19.9f))))
            || !Go((62.4f, 18f), (58.3f, 18f), (58.3f, 26f))
            || (_secret && !(Go((51f, 26f)) && Use(Underworks.Relays[0], 1.3f, () => Off(Underworks.Relays[0])) && Go((58.3f, 26f))))
            || !Go((58.3f, 29.5f), (64f, 29f), (75f, 27.6f), (80f, 27f)))
        {
            return false;
        }

        Next("the ravine");
        if (!Go((86f, 27f), (97.4f, 27.4f), (106f, 27f), (114.6f, 27f)))
        {
            return false;
        }

        Next("the cells");
        if (!Go((120.4f, 25.5f), (126.5f, 26.4f), (126.5f, 30f), (130.4f, 33.6f)) || (_covert && !TheCell()) || !Go((126.5f, 30f), (126.5f, 26.4f), (136f, 25.5f), (141f, 25f))
            || (_covert && !(Go((148.2f, 21.6f)) && Free(2, Underworks.LabSeat))) || !Go((146f, 29f), (146f, 34f)))
        {
            return false;
        }

        Next("the pumps");
        if (!Go((146f, 55f), (149f, 58f), (158.8f, 65f), (166f, 65f), (173f, 64.5f), (178f, 64.5f)))
        {
            return false;
        }

        Next("the great cavern");
        if (!Go((186f, 62.6f), (190.6f, 61.8f), (196f, 61.8f), (202.6f, 62f), (202.6f, 70.6f), (206f, 70.8f), (212f, 70.8f), (217.4f, 70.8f))
            || (_sim.Devices.Card != CardLevel.Amber && !_bot.GoToBody(Underworks.CardHolder)) || !Go((222.8f, 67.5f)) || !Use("server.reader", 1.3f, () => Open(Underworks.ServerBlockDoor)))
        {
            return false;
        }

        Next("the server rooms");
        if (!Go((222.6f, 66f), (227f, 66f), (234.6f, 72.6f))
            || (_secret && !(Go((230f, 60f), (230f, 50.2f)) && Use(Underworks.Relays[1], 1.3f, () => Off(Underworks.Relays[1])) && Go((230f, 60f))))
            || !Go((234.6f, 70f), (239f, 70f), (250f, 60f), (255f, 60f), (260.8f, 66f)) || !Use(Underworks.Server, 1.1f, () => !_sim.Devices.HasCopier))
        {
            return false;
        }

        _bot.Hold(Underworks.CopySeconds + 1f, () => false);
        if (_sim.PlayerDead || !Go((260.8f, 66f)) || !Use(Underworks.Server, 1.1f, () => _sim.Mission.StateOf("plans") == ObjectiveState.Done))
        {
            return false;
        }

        _bot.Hold(Underworks.ReadyDoorSeconds + 3f, () => Open(Underworks.ReadyDoor));
        Next("the ready room");
        return Go((266f, 66f), (270.5f, 66f), (272.6f, 62f), (274.4f, 62f), (276f, 62f), (276f, 66f)) && WaitFor(Underworks.ArenaDoor, Underworks.ArenaDoorSeconds) && Sparrow() && Out();
    }

    /// <summary>The key off whoever has it, the lock, and the prisoner behind it.</summary>
    private bool TheCell() =>
        _bot.GoToBody(Underworks.CellKeeper) && Go((126.5f, 30f), (126.5f, 26.4f), (125.5f, 24.1f)) && Use(Underworks.CellLock, 1.2f, () => Open(Underworks.CellDoor))
        && Go((124.5f, 24.2f), (124.4f, 20.4f)) && Free(1, new Vector3(124.4f, 0f, 18.9f)) && Go((124.5f, 24.4f), (126.5f, 26.4f), (126.5f, 30f));

    private bool Sparrow()
    {
        Next("the arena");
        if (!Go((281f, 66f), (290f, 68f)))
        {
            return false;
        }

        LairDuelBot duel = new(_sim, _skill, _seed, LairRun.Guard(_sim, Underworks.Sparrow));
        for (int i = 0; i < 60 * 300 && !_sim.DuelBeaten && !_sim.PlayerDead; i++)
        {
            _sim.Step(_sim.DuelBegun ? duel.Next() : PlayerCommand.Idle, Step);
            After();
        }

        return _sim.DuelBeaten;
    }

    private bool Out()
    {
        Next("the way out");
        if (!Go((286f, 80f), (288f, 83f)))
        {
            return false;
        }

        if (!WaitFor(Underworks.SecretDoor, Underworks.DoorSeconds + Underworks.SecretSlideSeconds))
        {
            return false;
        }

        WalkerBot walker = new(_sim);
        walker.WalkTo(288f, 90f, seconds: 10f);
        walker.WalkTo(288f, 105f, seconds: 10f);
        walker.WalkTo(288f, 119.6f, seconds: 10f);
        walker.WalkTo(288f, 125f, seconds: 15f);
        _sim.Step(PlayerCommand.Idle, Step);
        return _sim.Mission.Outcome == MissionOutcome.Complete;
    }
}

/// <summary>The whole of it, by bots that fire from the open and never take cover: a person who does will do better. It is meant to be a bit hard (Gavin).</summary>
public sealed class UnderworksWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent", "average", 48, 10)]
    [InlineData("secret", "good", 48, 12)]
    [InlineData("covert", "near-perfect", 12, 8)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => ends[n] = new UnderworksWholeRun(clearance, player, (uint)n + 1u).Play());
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        output.WriteLine($"{clearance}/{player}: {won} of {runs}\n  {string.Join("\n  ", ends)}");
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));
        Assert.True(won >= atLeast, $"{clearance}, {player}: won {won} times in {runs}; {atLeast} were asked.\n  {string.Join("\n  ", ends)}");
    }
}
