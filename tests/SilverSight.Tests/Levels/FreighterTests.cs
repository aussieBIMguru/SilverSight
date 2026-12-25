using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// FREIGHTER (R33): the level is sound and is what was settled: a ship gone through one way, bow to
/// bridge, each stage ending at something done in it, with nothing that skips a stage.
/// </summary>
public sealed class FreighterTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Freighter.Bay, RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = -MathF.PI / 2f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Freighter.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Freighter.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        return sim;
    }

    internal static void Run(GameSim sim, float seconds, Func<bool>? until = null, CommandButtons buttons = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Freighter.Build(out IReadOnlyList<string> problems);
        foreach (string problem in problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(problems);
        Level level = Level.Build(def);
        foreach (string problem in level.Problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(level.Problems);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (CheckProblem problem in found)
        {
            output.WriteLine($"{problem.Severity}: {problem.Text}");
        }

        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        IReadOnlyList<string> locked = SilverSight.Sim.Gear.LockCheck.Problems(level, Freighter.StartPad);
        foreach (string problem in locked)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(locked);
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures, {def.Lamps.Count} lamps.");
    }

    [Fact]
    public void NothingHangsInTheAir_AndNothingSolidPlugsAWay()
    {
        // The two rules every built level is held to (FloatingThingsTests, SolidThingsTests), held here
        // for this one until the merge adds its bay to their lists.
        Level level = Build();
        List<string> floating = SilverSight.Tests.Support.Floating.Things(level), plugs = SilverSight.Tests.Support.WalkFlood.Plugs(level);
        foreach (string thing in floating.Concat(plugs))
        {
            output.WriteLine(thing);
        }

        Assert.Empty(floating);
        Assert.Empty(plugs);
    }

    /// <summary>Whether one room can be walked to from another by the level's openings, with some doors and rooms shut.</summary>
    private static bool Reaches(Level level, int from, int to, Func<Portal, bool> shut)
    {
        HashSet<int> seen = [from];
        Queue<int> next = new([from]);
        while (next.Count > 0)
        {
            int room = next.Dequeue();
            if (room == to)
            {
                return true;
            }

            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int other = portal.Other(room);
                if (!portal.Def.Fence && other >= 0 && !shut(portal) && seen.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }

        return false;
    }

    /// <summary>The six doors the stages end at, in the order they are met, each with its name and the height of its floor.</summary>
    internal static readonly (string Name, Vector2 At, float Y)[] Gates =
    [
        ("the companion's door", Freighter.CompanionDoor, Freighter.MainY), ("the hatch", Freighter.HatchAt, Freighter.MainY), ("the gangway's gate", Freighter.GangwayGate, Freighter.UpperY),
        ("the bridge's door", Freighter.BridgeDoor, Freighter.BridgeY), ("the lee door", Freighter.LeeDoor, Freighter.BridgeY), ("the gate to the ladder", Freighter.BoatGate, Freighter.UpperY),
    ];

    [Fact]
    public void TheWayIsOneLine_EveryStageEndsAtAShutDoor_AndNoStageCanBeGotRound()
    {
        // Gavin, 24 Dec 2026: "the levels tend to feel a bit too broad/open so you can bypass a lot of
        // them". Shut any one of the six doors, or any one stage, and the boat cannot be reached.
        Level level = Build();
        GameSim sim = Quiet(level);
        int start = level.RoomIndex(Freighter.Bow), end = level.RoomIndex(Freighter.Boat);
        Assert.Equal(start, sim.Player.Room);
        Assert.True(Reaches(level, start, end, _ => false), "There is no way from her bows to the boat at all.");

        int[] doors = [.. Gates.Select(gate => SilverSight.Sim.Gear.Devices.DoorNear(level, gate.At, gate.Y + 1f))];
        Assert.Equal(Gates.Length, doors.Distinct().Count());
        for (int i = 0; i < Gates.Length; i++)
        {
            // Each is locked as the level starts, and with it shut nothing beyond it can be got to.
            Assert.True(doors[i] >= 0 && sim.State.DoorLocked[doors[i]], $"{Gates[i].Name} is not locked at the start.");
            int door = doors[i];
            Assert.False(Reaches(level, start, end, portal => portal.Door == door), $"There is a way round {Gates[i].Name}.");
        }

        // Nothing but those six is locked: every other door aboard opens to a hand.
        Assert.Equal(Gates.Length, Enumerable.Range(0, level.Doors.Count).Count(door => sim.State.DoorLocked[door]));

        // And the stages come in their order: with a door shut, what was before it can still be reached
        // and what is after it cannot.
        // Each of these is the first place behind its door: the companion's head, the top of the deck
        // cargo, the gallery, the wheelhouse, the boat deck, the boat.
        string[] behind = [Freighter.ForeHead, Freighter.CargoTop, Freighter.Gallery, Freighter.Wheelhouse, Freighter.BoatDeck, Freighter.Boat];
        for (int i = 0; i < Gates.Length; i++)
        {
            int door = doors[i];
            for (int stage = 0; stage < behind.Length; stage++)
            {
                bool reached = Reaches(level, start, level.RoomIndex(behind[stage]), portal => portal.Door == door);
                Assert.True(reached == stage < i, $"With {Gates[i].Name} shut, '{behind[stage]}' is {(reached ? "reached" : "not reached")}.");
            }
        }

        // Each stage is a cut in the way too: take any one of these rooms out and the boat is beyond reach.
        foreach (string cut in (string[])[Freighter.ForeHead, Freighter.HoldOne, Freighter.HoldTwo, Freighter.AftHead, Freighter.CargoRow, Freighter.CargoTop, Freighter.Gangway, Freighter.Gallery, Freighter.Alley,
            Freighter.BridgeHead, Freighter.Passage, Freighter.Wheelhouse, Freighter.Wing, Freighter.BoatDeck, Freighter.LadderHead, Freighter.LadderFoot])
        {
            int room = level.RoomIndex(cut);
            Assert.True(room >= 0, $"There is no room '{cut}'.");
            Assert.False(Reaches(level, start, end, portal => portal.RoomA == room || portal.RoomB == room), $"There is a way round '{cut}'.");
        }

        // The well deck over the holds is looked along and walked by nobody: every opening onto it is a rail.
        Room well = level.Rooms[level.RoomIndex(Freighter.Well)];
        Assert.NotEmpty(well.Portals);
        Assert.All(well.Portals, index => Assert.True(level.Portals[index].Def.Fence));

        // She is gone through at four heights: the weather deck, the holds under it, the cargo's top and
        // her upper deck, and the bridge deck; and the boat is on the water.
        Assert.Equal(Freighter.HoldY, level.Rooms[level.RoomIndex(Freighter.HoldTwo)].FloorMin, 0.01f);
        Assert.Equal(Freighter.UpperY, level.Rooms[level.RoomIndex(Freighter.Gallery)].FloorMin, 0.01f);
        Assert.Equal(Freighter.BridgeY, level.Rooms[level.RoomIndex(Freighter.Wheelhouse)].FloorMin, 0.01f);
        Assert.Equal(Freighter.EngineY, level.Rooms[level.RoomIndex(Freighter.Platform)].FloorMin, 0.01f);

        // The engine room is gone round, not into and out again: in by one casing and out by the other,
        // with the platform at the far end of both.
        int alley = level.RoomIndex(Freighter.Alley), platform = level.RoomIndex(Freighter.Platform);
        foreach (string casing in (string[])[Freighter.EngineIn, Freighter.EngineOut])
        {
            int shut = level.RoomIndex(casing);
            Assert.True(Reaches(level, alley, platform, portal => portal.RoomA == shut || portal.RoomB == shut), $"With '{casing}' shut the platform is cut off: there is one way in, not two.");
        }
        Assert.True(level.Rooms[level.RoomIndex(Freighter.Boat)].FloorMin < Freighter.SeaY + 0.1f);
    }

    [Fact]
    public void TheCrew_KeepTheirPosts_AndNobodySeesThePlayerInHerBows()
    {
        // Live, for a minute and a half, with the player stood where the mission starts.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.SecretAgent);
        IReadOnlyList<GuardState> guards = sim.Guards.All;
        Dictionary<(int Guard, int Post), float> nearest = [];
        for (int step = 0; step < 90 * 60; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int g = 0; g < guards.Count && step % 6 == 0; g++)
            {
                string[] route = guards[g].Def.Route ?? [];
                for (int post = 0; post < route.Length && guards[g].Def.Wave == 0; post++)
                {
                    Vector3 at = level.FindPad(route[post])!.Position;
                    float distance = Vector3.Distance(at, sim.Figures.States[guards[g].Figure].Position);
                    nearest[(g, post)] = MathF.Min(distance, nearest.GetValueOrDefault((g, post), float.MaxValue));
                }
            }
        }

        foreach (((int guard, int post), float distance) in nearest)
        {
            Assert.True(distance < 1.6f, $"'{guards[guard].Id}' never came within {distance:0.0} m of his post '{guards[guard].Def.Route![post]}'.");
        }

        Assert.False(sim.Mission.Stats.Seen, "Somebody saw the player stood in her bows: " + string.Join(", ", guards.Where(guard => guard.HasSpotted || guard.Notice > 0.3f).Select(guard => guard.Id)));
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(0, sim.PartiesOut);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Fact]
    public void WhoIsAboard_WhatIsIssued_TheRadioAndTheTheme_AreAsSettled()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Agent);
        MissionDef mission = level.Def.Mission!;

        // About forty on duty at most, and every party a pair (Gavin, 25 Dec 2026).
        FigureDef[] guards = [.. level.Def.Figures.Where(figure => figure.Guard is not null)];
        int onDuty = guards.Count(guard => guard.Guard!.Wave is 0 or Freighter.BoatDeckWave);
        Assert.InRange(onDuty, 28, 40);
        Assert.Equal(6, mission.Parties.Length);
        Assert.All(mission.Parties, party => Assert.Equal(2, guards.Count(guard => guard.Guard!.Wave == party.Wave)));
        Assert.All(mission.Parties, party => Assert.All(guards.Where(guard => guard.Guard!.Wave == party.Wave), guard => Assert.True(guard.Guard!.Hidden)));
        Assert.All(guards, guard => Assert.Contains(guard.Outfit, (string[])["rain_cape", "crew", Freighter.OfficerOutfit]));
        Assert.Equal(5, guards.Count(guard => guard.Outfit == Freighter.OfficerOutfit));
        output.WriteLine($"{onDuty} on duty, {guards.Length - onDuty} in parties.");

        // What opens each stage is in that stage: the card on the bosun, the key on the master, who is
        // not in his cabin off the alleyway but below, at the far end of the engine room (R34), with
        // two catwalks, the chief and two hands between the casings' doors and him.
        Assert.Equal(CardLevel.Blue, level.Def.Figures.Single(figure => figure.Id == Freighter.Bosun).Guard!.Carries);
        Assert.Equal(Freighter.Master, level.Def.Items.Single(item => item.Id == Freighter.BridgeKey).CarriedBy);
        FigureDef master = level.Def.Figures.Single(figure => figure.Id == Freighter.Master);
        Assert.Equal(Freighter.Platform, master.Room);
        Assert.Equal(Freighter.EngineY, master.Position.Y);
        Assert.True(master.Position.X < Freighter.EngineX + 2f && Freighter.CasingX - master.Position.X > 10f, "The master is not at the far end of the engine room from its doors.");
        Assert.Equal(3, guards.Count(guard => guard.Id.StartsWith("engine.", StringComparison.Ordinal)));
        Assert.Equal(3, Freighter.Vests.Count);
        DeviceDef reader = level.Def.Devices.Single(device => device.Id == Freighter.CompanionReader);
        Assert.True(reader is { Armoured: true, Needed: true, Card: CardLevel.Blue });
        Assert.All(level.Def.Devices.Where(device => device.Needed), device => Assert.True(device.Armoured, $"'{device.Id}' is needed and can be broken."));

        // The radio is Hask's, every line of it has a clip, and none is too long for the screen.
        Assert.Equal("hask", mission.Handler);
        Assert.Null(mission.RadioVoice);
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> clips = SilverSight.Game.Audio.Voices.AllLines();
        string[] said = [.. mission.Objectives.Select(objective => objective.Radio).OfType<string>(), .. mission.Cues.Select(cue => cue.Line)];
        Assert.True(said.Length >= 14);
        foreach (string line in said)
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.Radio && clip.Text == line);
            Assert.True(line.Length <= 90, $"Too long for the radio: '{line}'.");
        }

        // Her own theme, a storm, a sea that goes by, and what is issued.
        Assert.Equal((SilverSight.Game.Audio.Music.FreighterCalm, SilverSight.Game.Audio.Music.FreighterTense), SilverSight.Game.Audio.Music.ThemeOf(Freighter.Bay));
        Assert.NotNull(level.Def.Storm);
        Assert.True(level.Def.Storm!.Rain);
        Assert.Equal(Freighter.SeaSpeed, level.Def.Passing!.Speed);
        Assert.Equal(Freighter.CrestsASide * 4, level.Def.Props.Count(prop => prop.Passing && prop.Id.StartsWith("sea.crest", StringComparison.Ordinal)));
        Assert.Equal(Freighter.RainSightMetres, sim.Guards.Tuning.SightMetres);
        Assert.True(sim.Devices.HasCamera);
        Assert.Equal(1, sim.Devices.Charges);
        // R35: the silenced Krieg in place of the rifle (Gavin: "usually you don't start with" the rifle).
        Assert.Equal(0, sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.KriegQuiet.Id));
        Assert.True(sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.KoltVarga74.Id) < 0);
        Assert.DoesNotContain(BadgeKind.NeverSeen, Badges.OnOffer(level.Def));

        // The bays that start part-way along are the same level.
        Assert.All(Freighter.StageBays, bay => Assert.NotNull(Bays.BuildRig(bay, RigTime.Night, -1, []).FindPad("bay." + bay)));
    }
}
