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
/// LAIR (R30): the level is sound and is what was settled with Gavin: three stretches beside the
/// monorail, a card's blast door ending each, the red one opening the platform, and then the crater, the
/// dining room and the lift, in one line with nothing that skips a stage.
/// </summary>
public sealed class LairTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Lair.Bay, RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = -MathF.PI / 2f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Lair.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Lair.Bay, Difficulty.Find(difficulty));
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
        LevelDef def = Lair.Build(out IReadOnlyList<string> problems);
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
        // Nothing is out of reach. (The car that rides alongside is only looked into, and is not counted.)
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Lair.StartPad));

        GameSim sim = Bays.NewSim(level, Lair.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures, {def.Lamps.Count} lamps.");
    }

    /// <summary>Whether one room can be walked to from another by the level's openings, with some doors shut for good.</summary>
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
                float step = MathF.Abs(level.Rooms[room].FloorAt((portal.A + portal.B) / 2f) - level.Rooms[other].FloorAt((portal.A + portal.B) / 2f));

                // Nobody climbs out of the lava, or up onto a gallery from the floor under it.
                if (!portal.Def.Fence && step < 1f && !shut(portal) && seen.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }

        return false;
    }

    [Fact]
    public void TheWayIsOneLine_EveryGateIsACut_AndTheRailIsNoWayRoundOne()
    {
        // Gavin, 24 Dec 2026: "the levels tend to feel a bit too broad/open so you can bypass a lot of
        // them". Shut any one of the gates and nothing beyond it can be reached: not by the monorail's
        // bed, not by a side room.
        Level level = Build();
        int start = level.RoomIndex(Lair.BackDoor), end = level.RoomIndex(Lair.Lift);
        Assert.True(start >= 0 && end >= 0);
        Assert.True(Reaches(level, start, end, _ => false), "There is no way from the back door to the lift at all.");

        static bool At(Portal portal, Vector2 point) => Vector2.Distance((portal.A + portal.B) / 2f, point) < 0.6f;
        (string Name, Vector2 Door, string Beyond)[] gates =
        [
            ("the blue door", Lair.BlueGate, Lair.WorksLobby), ("the amber door", Lair.AmberGate, Lair.QuartersLobby), ("the red door", Lair.RedGate, Lair.RidePlatform),
            ("the car's far door", Lair.CarDoorOut, Lair.RideArrive), ("the lift's door", Lair.LiftDoor, Lair.Lift),
        ];
        foreach ((string name, Vector2 door, string beyond) in gates)
        {
            Assert.Contains(level.Portals, portal => portal.Door >= 0 && At(portal, door));
            Assert.False(Reaches(level, start, level.RoomIndex(beyond), portal => portal.Door >= 0 && At(portal, door)), $"There is a way round {name}.");
            Assert.False(Reaches(level, start, end, portal => portal.Door >= 0 && At(portal, door)), $"The lift can be reached without {name}.");
        }

        // Each gate is locked, wants its own card, and has its reader in a steel case on the near side.
        (string Reader, CardLevel Card, Vector2 Door)[] readers = [(Lair.BlueReader, CardLevel.Blue, Lair.BlueGate), (Lair.AmberReader, CardLevel.Amber, Lair.AmberGate), (Lair.RedReader, CardLevel.Red, Lair.RedGate)];
        foreach ((string reader, CardLevel card, Vector2 door) in readers)
        {
            DeviceDef device = level.Def.Devices.Single(candidate => candidate.Id == reader);
            Assert.Equal((DeviceKind.CardReader, card, true, true), (device.Kind, device.Card, device.Armoured, device.Needed));
            Assert.True(device.Position.X < door.X, $"'{reader}' is on the far side of its door.");
            Portal gate = level.Portals.Single(portal => portal.Door >= 0 && At(portal, door));
            Assert.True(gate.Def.Door!.Locked && !gate.Def.Door.Window);
        }

        // Whoever has each stretch carries its card, and stands in that stretch.
        (string Who, CardLevel Card, float X0, float X1)[] holders =
        [
            (Lair.CardHolders[0], CardLevel.Blue, 0f, Lair.BlueX), (Lair.CardHolders[1], CardLevel.Amber, Lair.BlueX, Lair.AmberX), (Lair.CardHolders[2], CardLevel.Red, Lair.AmberX, Lair.RedX),
        ];
        foreach ((string who, CardLevel card, float x0, float x1) in holders)
        {
            FigureDef holder = level.Def.Figures.Single(figure => figure.Id == who);
            Assert.Equal(card, holder.Guard!.Carries);
            Assert.InRange(holder.Position.X, x0, x1);
        }

        // The monorail's bed is three lengths, each shut off from the next by the rock its gate is in.
        string[] rails = [Lair.RailTubes, Lair.RailWorks, Lair.RailQuarters];
        foreach (string rail in rails)
        {
            Room bed = level.Rooms[level.RoomIndex(rail)];
            Assert.All(bed.Portals, index => Assert.DoesNotContain(level.Rooms[level.Portals[index].Other(bed.Index)].Def.Id, rails));
        }

        // Lava is stepped into from a slab and from nowhere else, and nothing leads on out of it.
        foreach (string lava in Lair.LavaRooms)
        {
            Room room = level.Rooms[level.RoomIndex(lava)];
            Assert.Equal(Lair.LavaY, room.FloorMin, 0.01f);
            Assert.All(room.Portals, index => Assert.True(
                level.Portals[index].Def.Fence || level.Rooms[level.Portals[index].Other(room.Index)].Def.Id is Lair.SlabWest or Lair.SlabEast, $"'{lava}' can be walked into from somewhere that is not a slab."));
        }
    }

    [Fact]
    public void TheGarrison_IsVarricksOwn_AboutForty_InPairsWhenTheyCome_AndLeavesTheStartAlone()
    {
        Level level = Build();
        MissionDef mission = level.Def.Mission!;
        // (The house guard who come in to the duel's rounds are counted by themselves, below: R36.)
        int[] roundWaves = [.. Lair.RoundWaves, .. Lair.RoundWavesSecret, .. Lair.RoundWavesCovert];
        FigureDef[] helpers = [.. level.Def.Figures.Where(figure => figure.Guard is not null && roundWaves.Contains(figure.Guard.Wave))];
        FigureDef[] guards = [.. level.Def.Figures.Where(figure => figure.Guard is not null && figure.Id != Lair.Corvane).Except(helpers)];
        FigureDef[] onDuty = [.. guards.Where(guard => guard.Guard!.Wave == 0)];

        // The duel's rounds: a pair a round on Agent, three on Secret Agent, three, four and four on
        // Covert Agent, all of the house guard, all nowhere until their round.
        Assert.Equal([2, 2, 2], Lair.RoundWaves.Select(wave => helpers.Count(helper => helper.Guard!.Wave == wave)).ToArray());
        Assert.Equal([1, 1, 1], Lair.RoundWavesSecret.Select(wave => helpers.Count(helper => helper.Guard!.Wave == wave)).ToArray());
        Assert.Equal([0, 1, 1], Lair.RoundWavesCovert.Select(wave => helpers.Count(helper => helper.Guard!.Wave == wave)).ToArray());
        Assert.All(helpers, helper => Assert.True(helper.Guard!.Hidden && helper.Outfit.StartsWith("house_guard", StringComparison.Ordinal), helper.Id));

        // Gavin, 25 Dec 2026: "about forty on duty is plenty for a long level and fifty was too many".
        // R34: eight in the tubes, not ten (they all come to the first shot), and eleven in the works, not
        // thirteen (two parties come there too). Forty in all with the parties.
        Assert.Equal(32, onDuty.Length);
        Assert.Equal(8, onDuty.Count(guard => guard.Position.X < Lair.BlueX));
        Assert.Equal(11, onDuty.Count(guard => guard.Position.X > Lair.BlueX && guard.Position.X < Lair.AmberX));
        Assert.Equal(13, onDuty.Count(guard => guard.Position.X > Lair.AmberX));

        // Grey boiler suits and hard hats in the tubes and the works; stewards and a house guard in the
        // quarters, and the house guard in the lair's own teal and open helmets, men and women (LOOKS.md).
        Assert.All(guards.Where(guard => guard.Position.X < Lair.AmberX), guard => Assert.StartsWith("lair_", guard.Outfit));
        Assert.All(guards.Where(guard => guard.Position.X > Lair.AmberX), guard => Assert.Contains(guard.Outfit, (string[])["house_guard", "house_guard_woman", "steward"]));
        Assert.Equal(3, guards.Count(guard => guard.Outfit == "steward"));
        Assert.Equal(3, guards.Count(guard => guard.Outfit == "house_guard_woman"));
        Assert.Equal(("boiler_grey", "hat_hard"), (SilverSight.Sim.Bodies.Outfit.Find("lair_worker").Chest, SilverSight.Sim.Bodies.Outfit.Find("lair_worker").Hat));
        SilverSight.Sim.Bodies.Outfit teal = SilverSight.Sim.Bodies.Outfit.Find("house_guard"), tealWoman = SilverSight.Sim.Bodies.Outfit.Find("house_guard_woman");
        Assert.Equal(("uniform_teal", "helmet_lair", "cloth_lair_teal"), (teal.Chest, teal.Hat, teal.Cloth));
        Assert.Equal((SilverSight.Sim.Bodies.BodyBuild.Woman, "uniform_teal"), (tealWoman.Build, tealWoman.Chest));
        Assert.Equal("corvane", level.Def.Figures.Single(figure => figure.Id == Lair.Corvane).Outfit);

        // The parties come in pairs ("maybe pairs would make more sense generally"), one wave each.
        Assert.Equal(4, mission.Parties.Length);
        Assert.All(mission.Parties, party => Assert.Equal(2, guards.Count(guard => guard.Guard!.Wave == party.Wave && guard.Guard.Hidden)));
        Assert.Equal(onDuty.Length + 8, guards.Length);

        // There is no alarm here to ring, and no camera: what answers you is the parties.
        Assert.Empty(level.Def.Buttons);
        Assert.DoesNotContain(level.Def.Devices, device => device.Kind == DeviceKind.Camera);

        // Live, for three minutes, with the player stood where the mission starts: nobody sees them,
        // nobody sets out, and neither the car nor the lava takes anyone on a round.
        GameSim sim = Bays.NewSim(level, Lair.Bay, Difficulty.SecretAgent);
        IReadOnlyList<GuardState> all = sim.Guards.All;
        Dictionary<(int Guard, int Post), float> nearest = [];
        for (int step = 0; step < 180 * 60; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int g = 0; g < all.Count && step % 6 == 0; g++)
            {
                string[] route = all[g].Def.Route ?? [];
                for (int post = 0; post < route.Length; post++)
                {
                    float distance = Vector3.Distance(level.FindPad(route[post])!.Position, sim.Figures.States[all[g].Figure].Position);
                    nearest[(g, post)] = MathF.Min(distance, nearest.GetValueOrDefault((g, post), float.MaxValue));
                }
            }
        }

        foreach (((int guard, int post), float distance) in nearest)
        {
            Assert.True(distance < 1.6f, $"'{all[guard].Id}' never came within {distance:0.0} m of his post '{all[guard].Def.Route![post]}'.");
        }

        Assert.False(sim.Mission.Stats.Seen, "Somebody saw the player stood at the back door: " + string.Join(", ", all.Where(guard => guard.HasSpotted || guard.Notice > 0.3f).Select(guard => guard.Id)));
        Assert.Equal(0, sim.PartiesOut);
        Assert.Equal(0, sim.RailCarStruck);
        Assert.Equal(0, sim.DeadlyFloorDeaths);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Equal(RideStage.Waiting, sim.Ride);
        Assert.False(sim.DuelBegun);
    }

    [Fact]
    public void TheMission_ItsKit_ItsWords_AndItsTheme_AreItsOwn()
    {
        Level level = Build();
        MissionDef mission = level.Def.Mission!;
        GameSim sim = Bays.NewSim(level, Lair.Bay, Difficulty.Agent);

        // Agent: a red card, and Corvane; then the lift. Secret adds the technicians, Covert the pumps.
        Assert.Equal(["red", "corvane", "lift"], sim.Mission.Objectives.Select(objective => objective.Id).ToArray());
        Assert.Equal(["red", "technicians", "corvane", "lift"], Bays.NewSim(level, Lair.Bay, Difficulty.SecretAgent).Mission.Objectives.Select(objective => objective.Id).ToArray());
        Assert.Equal(["red", "technicians", "pumps", "corvane", "lift"], Bays.NewSim(level, Lair.Bay, Difficulty.CovertAgent).Mission.Objectives.Select(objective => objective.Id).ToArray());
        Assert.Equal(ObjectiveKind.Duel, mission.Objectives.Single(objective => objective.Id == "corvane").Kind);

        // What is issued: three guns and grenades, four charges on a long clock, and no detonator
        // (the Gadget button is the Tie Clip's).
        Assert.Equal(Lair.ChargesIssued, sim.Devices.Charges);
        Assert.True(sim.Weapons.SlotOf(SilverSight.Sim.Weapons.Arsenal.Detonator.Id) < 0);
        Assert.Equal(4, sim.Weapons.Slots.Count);
        Assert.Equal(1, sim.BypassLeft);
        Assert.All(Lair.PumpCharges, id => Assert.True(level.Def.Devices.Single(device => device.Id == id).FuseSeconds > 3600f));
        Assert.Contains(level.Def.Items, item => item.Id == Lair.Letter && item.Kind == ItemKind.Quest);
        // Five vests (R34: there were two, the first of them 118 m in): behind the back door, through the
        // blue door, in the pump hall, in the armoury, and on the landing outside the dining room. None
        // of them is there on Covert Agent.
        Assert.Equal(5, level.Def.Items.Count(item => item.Kind == ItemKind.Armour));
        Assert.Contains(level.Def.Items, item => item.Kind == ItemKind.Armour && item.Room == Lair.RideArrive);
        Assert.Contains(level.Def.Items, item => item.Kind == ItemKind.Armour && item.Room == Lair.BackDoor);
        Assert.Contains(level.Def.Items, item => item.Kind == ItemKind.Armour && item.Room == Lair.WorksLobby);
        Assert.DoesNotContain(BadgeKind.NeverSeen, Badges.OnOffer(level.Def));

        // Varrick's plates are on his table, twelve of them (STORY: the symbol's sighting here).
        Assert.Equal(12, level.Def.Props.Count(prop => prop.Texture == "dinner_plate"));

        // Every line the radio says fits its ninety letters and has a clip in the usual voice; and
        // everything Corvane says has one in his own.
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> clips = SilverSight.Game.Audio.Voices.AllLines();
        string[] radio = [.. mission.Objectives.Select(objective => objective.Radio).OfType<string>(), .. mission.Cues.Select(cue => cue.Line)];
        Assert.Equal(10, radio.Length);
        Assert.Null(mission.RadioVoice);
        foreach (string line in radio)
        {
            Assert.True(line.Length <= 90, $"Too long for the radio: '{line}' ({line.Length}).");
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.Radio && clip.Text == line);
        }

        string[] corvane = [.. Lair.Offer.Select(line => line.Text), Lair.OfferShot, Lair.DuelBegins, Lair.DuelBeaten, Lair.DuelSpared];
        foreach (string line in corvane)
        {
            Assert.Contains(clips, clip => clip.Voice == SilverSight.Game.Audio.Voices.CorvaneVoice && clip.Text == line);
        }

        int riding = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Lair.CorvaneRiding);
        Assert.Equal(SilverSight.Game.Audio.Voices.CorvaneVoice, SilverSight.Game.Audio.Voices.OfSpeaker(level, sim.Guards.All, People.SpeakerOf(riding)));
        Assert.Equal(SilverSight.Game.Audio.Voices.CorvaneVoice, SilverSight.Game.Audio.Voices.OfSpeaker(level, sim.Guards.All, LairRun.Guard(sim, Lair.Corvane)));

        // Its own theme: seven beats in the bar, and not the same thing twice.
        Assert.Equal((SilverSight.Game.Audio.Music.LairCalm, SilverSight.Game.Audio.Music.LairTense), SilverSight.Game.Audio.Music.ThemeOf(Lair.Bay));
        Assert.Equal(0, SilverSight.Game.Audio.Music.LairBeats % 7);
        short[] calm = SilverSight.Game.Audio.Music.RenderLairCalm(), tense = SilverSight.Game.Audio.Music.RenderLairTense();
        foreach (short[] theme in (short[][])[calm, tense])
        {
            float seconds = theme.Length / (float)SilverSight.Engine.Audio.Synth.DefaultSampleRate;
            Assert.InRange(seconds, 48f, 49f);
            Assert.True(theme.Max(sample => Math.Abs((int)sample)) > 6000, "The theme is all but silent.");
            Assert.True(theme.Max(sample => Math.Abs((int)sample)) < 32700, "The theme clips.");
        }

        Assert.NotEqual(calm, tense);

        // The bays that start part-way along are the same level; the one in the car leaves at once.
        Assert.All(Lair.StageBays, bay => Assert.NotNull(Bays.BuildRig(bay, RigTime.Night, -1, []).FindPad("bay." + bay)));
        GameSim inTheCar = Bays.NewSim(level, Lair.StageBays[2], Difficulty.Agent);
        Run(inTheCar, 0.2f);
        Assert.Equal(RideStage.Riding, inTheCar.Ride);
    }

    [Fact]
    public void AScriptedPlayer_WalksFromTheBackDoor_ToTheRidesPlatform_WithEveryGateOpen()
    {
        // The place itself: nobody in it, the three gates opened for the walker, the car put away.
        Level level = Build();
        GameSim sim = Quiet(level);
        LairRun run = new(sim);
        run.SendSoldiersAway();
        foreach (Vector2 gate in (Vector2[])[Lair.BlueGate, Lair.AmberGate, Lair.RedGate])
        {
            sim.State.DoorLocked[SilverSight.Sim.Gear.Devices.DoorNear(level, gate)] = false;
        }

        // The tubes: the ledge, the first slab, the side cave, the passage, the second slab, the platform.
        run.Walk((8f, 5.4f), (19f, 5.6f), (22.3f, 7f), (22.3f, 13.5f), (27.4f, 18.6f), (36f, 15f), (45.8f, 15f), (45.8f, 6.5f), (50f, 3.9f), (64f, 5.6f), (70f, 7.5f), (74f, 5.5f));
        Assert.Equal(Lair.TubeEast, run.Room);
        run.Walk((80f, 6.5f), (86f, 6.6f));
        Assert.Equal(Lair.PumpHall, run.Room);

        // The works: across the hall, the control room, the corridor.
        run.Walk((94f, 6.2f), (118f, 14f), (124f, 14f), (138f, 11.5f), (146.6f, 13.4f), (149f, 13.4f), (154f, 11.5f), (160f, 11.5f));
        Assert.Equal(Lair.QuartersLobby, run.Room);

        // The quarters: the corridor, the mess, the cinema, the landing.
        run.Walk((184f, 11.5f), (188f, 11.5f), (196f, 11.8f), (204.5f, 12f), (208f, 11f), (221f, 11f), (225f, 11f), (227f, 9f), (234f, 9f));
        Assert.Equal(Lair.RidePlatform, run.Room);
        Assert.Equal(100f, sim.Vitals.Health);
        output.WriteLine($"Walked to the platform in {sim.Seconds:0} s.");
    }
}
