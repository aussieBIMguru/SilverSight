using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>
/// COUNTDOWN (R31): the level is sound and is what was settled with Gavin: the control room, three
/// gantries round the missile each with its terminal, the pit, and the flame trench to the boat, one
/// way down, with nothing that skips a stage.
/// </summary>
public sealed class CountdownTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build(string bay = Silo.Bay) => Bays.BuildRig(bay, SilverSight.Sim.Levels.RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks: for trying the place and its rules.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", string bay = Silo.Bay)
    {
        GameSim sim = Bays.NewSim(level, bay, Difficulty.Find(difficulty));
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

    [Theory]
    [InlineData(Silo.Bay)]
    [InlineData(Silo.ElleryBay)]
    [InlineData(Silo.CorvaneBay)]
    [InlineData(Silo.BothBay)]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker_WithAndWithoutEachGift(string bay)
    {
        LevelDef def = Silo.Build(out IReadOnlyList<string> problems, bay);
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
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Silo.StartPad));
        GameSim sim = Bays.NewSim(level, bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        Assert.NotNull(level.FindPad("bay." + bay));
        Assert.Equal(Silo.Lift, level.Rooms[sim.Player.Room].Def.Id);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures, {def.Lamps.Count} lamps.");
    }

    /// <summary>Whether one room can be walked to from another by the level's openings, with some rooms shut off.</summary>
    internal static bool Reaches(Level level, string from, string to, Func<Room, bool> shut)
    {
        int start = level.RoomIndex(from), end = level.RoomIndex(to);
        Assert.True(start >= 0 && end >= 0, $"No room '{from}' or no room '{to}'.");
        HashSet<int> seen = [start];
        Queue<int> next = new([start]);
        while (next.Count > 0)
        {
            int room = next.Dequeue();
            if (room == end)
            {
                return true;
            }

            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int other = portal.Other(room);
                if (!portal.Def.Fence && other >= 0 && !shut(level.Rooms[other]) && seen.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }

        return false;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWayIsOneWayDown_NoGantryCanBeSkipped_AndEachGateIsShutUntilItsTerminalIsWorked(bool corvaneSpared)
    {
        // Gavin, 24 Dec 2026: "the levels tend to feel a bit too broad/open so you can bypass a lot of
        // them". Every stage here is a cut in the way: shut any one and the boat cannot be reached.
        Level level = Build(corvaneSpared ? Silo.CorvaneBay : Silo.Bay);
        Assert.True(Reaches(level, Silo.Lift, Silo.Boat, _ => false), "There is no way from the lift to the boat at all.");

        static bool Ring(Room room, int gantry) => room.Def.Id.StartsWith($"g{gantry}.", StringComparison.Ordinal);
        (string Name, Func<Room, bool> Is)[] cuts =
        [
            ("the control room", room => room.Def.Id == Silo.Control),
            ("the stair from the control room", room => room.Def.Id == Silo.ControlStairFoot),
            ("gantry three", room => Ring(room, 3)),
            ("the east stair", room => room.Def.Id == Silo.EastStairFoot),
            ("gantry two", room => Ring(room, 2)),
            ("the west stair", room => room.Def.Id == Silo.WestStairFoot),
            ("gantry one", room => Ring(room, 1)),
            ("the pit's stair", room => room.Def.Id == Silo.PitStairFoot),
            ("the pit", room => room.Def.Id.StartsWith("p.", StringComparison.Ordinal)),
            ("the flame trench", room => room.Def.Id == Silo.Trench[0]),
            ("the duct round the fall", room => room.Def.Id == Silo.Duct),
            ("the trench beyond it", room => room.Def.Id == Silo.Trench[1]),
            ("the jetty", room => room.Def.Id == Silo.Jetty),
        ];
        foreach ((string name, Func<Room, bool> isCut) in cuts)
        {
            Assert.Contains(level.Rooms, room => isCut(room));
            Assert.False(Reaches(level, Silo.Lift, Silo.Boat, isCut), $"There is a way round {name}.");
        }

        // Nobody walks in the shaft but at the bottom of it: every gantry's side of it is fenced.
        for (int gantry = 1; gantry <= 3; gantry++)
        {
            Room shaft = level.Rooms[level.RoomIndex(Silo.ShaftOf(gantry))];
            Assert.Equal(4, shaft.Portals.Count);
            Assert.All(shaft.Portals, index => Assert.True(level.Portals[index].Def.Fence));
        }

        // Each gantry is left by one door, and that door is locked as the level starts. The doors a gate
        // is: the three on the gantries, the booth's shutter, the trench's.
        GameSim sim = Quiet(level);
        (Vector2 At, float Y)[] gates = [(Silo.GateThree, Silo.GantryThreeY), (Silo.GateTwo, Silo.GantryTwoY), (Silo.GateOne, Silo.GantryOneY), (Silo.ShutterDoor, Silo.PitY), (Silo.TrenchDoor, Silo.PitY)];
        int[] doors = [.. gates.Select(gate => SilverSight.Sim.Gear.Devices.DoorNear(level, gate.At, gate.Y + 1f))];
        Assert.Equal(doors.Length, doors.Distinct().Count());
        Assert.All(doors, door => Assert.True(door >= 0 && sim.State.DoorLocked[door]));
        Assert.Equal(doors.Length, level.Def.Mission!.Unlocks.Length);

        // With the gates shut, nothing below gantry three can be walked to; and each gate is the only
        // way off its gantry: with it taken out, the next stair is not reached.
        HashSet<int> gateRooms = [.. doors.SelectMany(door => new[] { level.Portals[level.Doors[door]].RoomA, level.Portals[level.Doors[door]].RoomB })];
        Assert.False(Reaches(level, Silo.Lift, Silo.EastStairTop, room => gateRooms.Contains(room.Index)));
        Assert.True(Reaches(level, Silo.Lift, Silo.Side(3, "e"), room => gateRooms.Contains(room.Index)));
        Assert.False(Reaches(level, Silo.Lift, Silo.Side(2, "n"), room => gateRooms.Contains(room.Index)));

        // Corvane's door: a way through if he was spared, a wall if not; the way round is there either way.
        bool Blocked(Room room) => room.Def.Id is Silo.Pump or Silo.Bypass;
        Assert.Equal(corvaneSpared, Reaches(level, Silo.WestStairFoot, Silo.Side(1, "n"), Blocked));
        Assert.True(Reaches(level, Silo.WestStairFoot, Silo.Side(1, "n"), _ => false));
        Assert.Equal(corvaneSpared, level.Def.Props.Any(prop => prop.Id == Silo.Hat));
    }

    [Fact]
    public void TheFloorsAreOneOverAnother_TheMissileIsInEveryShaftRoom_AndThereAreAboutThirtyOnDuty()
    {
        Level level = Build();
        LevelDef def = level.Def;

        // The gantries are the same ring at three heights, and the pit is under them.
        foreach ((int gantry, float y) in new[] { (1, Silo.GantryOneY), (2, Silo.GantryTwoY), (3, Silo.GantryThreeY) })
        {
            foreach (string side in (string[])["n", "e", "s", "w"])
            {
                Assert.Equal(y, level.Rooms[level.RoomIndex(Silo.Side(gantry, side))].FloorMin);
            }

            // Its terminal is on that gantry, and steel-cased: a stray round cannot fail the mission.
            DeviceDef terminal = def.Devices.Single(device => device.Id == Silo.Terminal(gantry));
            Assert.StartsWith($"g{gantry}.", terminal.Room);
            Assert.True(terminal.Armoured);
            Assert.False(SilverSight.Sim.Gear.Devices.BulletBreaks(terminal.Kind));
        }

        // The missile: a piece of it in each of the shaft's five rooms, so it is in view from every gantry,
        // the control room and the pit; and every piece is one the count can take away.
        string[] gone = def.Mission!.Clocks.Single(clock => clock.Id == Silo.LaunchClock).Gone;
        foreach (string shaft in (string[])[Silo.PitShaft, Silo.ShaftOf(1), Silo.ShaftOf(2), Silo.ShaftOf(3), Silo.TopShaft])
        {
            PropDef[] pieces = [.. def.Props.Where(prop => prop.Room == shaft && prop.Id.StartsWith("missile.", StringComparison.Ordinal))];
            Assert.True(pieces.Length >= 2, $"No missile in '{shaft}'.");
            Assert.All(pieces, piece => Assert.Contains(piece.Id, gone));
            Assert.All(pieces, piece => Assert.True(PropShape.Turned(piece), $"'{piece.Id}' is built into its room and could not be taken away."));
        }

        Assert.True(def.Props.Where(prop => prop.Id.StartsWith("missile.", StringComparison.Ordinal)).Max(prop => prop.Max.Y) > Silo.ControlY + 1f, "The nose does not reach the control room's window.");

        // Who is here (Gavin, 25 Dec 2026: "about forty on duty is plenty for a long level"; this one is
        // short and against a clock): thirty-two in all, seven of them there from the start.
        FigureDef[] guards = [.. def.Figures.Where(figure => figure.Guard is not null)];
        Assert.All(guards, guard => Assert.Contains(guard.Outfit, new[] { SilverSight.Sim.Levels.Countdown.SoldierOutfit, SilverSight.Sim.Levels.Countdown.OfficerOutfit }));
        Assert.Equal(7, guards.Count(guard => guard.Guard!.Wave == 0));

        // R34: forty-one, with the pairs who come as the gates go up and as the junction boxes go. R36:
        // forty-four, three more of them in a trench twice as long.
        Assert.Equal(44, guards.Length);
        Assert.Equal(7, guards.Count(guard => guard.Guard!.Wave == Silo.WaveTrench));
        Assert.Equal(7, def.Mission.Parties.Length);
        Assert.Equal(6 + 2 * 4, guards.Count(guard => guard.Guard!.Wave is Silo.WavePit or Silo.PartyPit or Silo.PartyReadyOne or Silo.PartyReadyTwo or Silo.PartyReadyThree));
        Assert.All(def.Mission.Parties, party => Assert.Equal(2, guards.Count(guard => guard.Guard!.Wave == party.Wave)));
        Assert.All(guards.Where(guard => guard.Guard!.Wave > 0), guard => Assert.True(guard.Guard!.Hidden));

        // Varrick is not one of them: he has no gun and nobody's eyes.
        FigureDef varrick = def.Figures.Single(figure => figure.Id == Silo.Varrick);
        Assert.Null(varrick.Guard);
        Assert.Equal(Silo.Booth, varrick.Room);
        Assert.Equal((SilverSight.Game.Audio.Music.CountdownCalm, SilverSight.Game.Audio.Music.CountdownTense), SilverSight.Game.Audio.Music.ThemeOf(def.Id));
    }

    [Fact]
    public void EveryLineOfTheRadio_FitsTheScreen_AndVarrickHasPlentyToSay()
    {
        MissionDef mission = Build(Silo.BothBay).Def.Mission!;
        string[] radio = [.. mission.Objectives.Select(objective => objective.Radio).OfType<string>(), .. mission.Cues.Select(cue => cue.Line), Silo.ElleryLine];
        Assert.True(radio.Length >= 12);
        Assert.All(radio, line => Assert.True(line.Length <= 90, $"Too long for the radio ({line.Length}): '{line}'."));
        Assert.EndsWith("Come home.", Silo.ElleryLine);

        // "Varrick is never quiet": enough lines to last each stage at one every fourteen seconds or so,
        // none said twice in a set, and the last set goes round for as long as the fight in the pit does.
        TannoyDef tannoy = mission.Tannoy!;
        Assert.Equal(Silo.Varrick, tannoy.Who);
        Assert.Equal(4, tannoy.Sets.Length);
        Assert.True(tannoy.Sets[^1].Loop);
        Assert.All(tannoy.Sets, set => Assert.True(set.Lines.Length >= 4 && set.Lines.Distinct().Count() == set.Lines.Length));
        Assert.All(tannoy.Sets.SelectMany(set => set.Lines).Concat(mission.Reckoning!.Lines.Select(line => line.Text)), line => Assert.True(line.Length <= 110, $"Too long to read: '{line}'."));
        Assert.True(mission.Reckoning!.Lines[^1].AtSeconds + 4f < mission.Reckoning.TurnSeconds, "The guns turn on him before he has finished his last line.");
        Assert.True(mission.Reckoning.TurnSeconds < mission.Reckoning.FireSeconds && mission.Reckoning.FireSeconds < mission.Reckoning.DeadSeconds);
    }

    [Fact]
    public void EverythingSaid_HasAClip_VarrickInAVoiceOfHisOwn_AndEllerysCodeInHers()
    {
        // R34. R31 made no clips: thirty-odd lines were subtitles in silence, and Varrick would have
        // spoken in whichever guard's voice his number gave him.
        Level level = Build(Silo.BothBay);
        MissionDef mission = level.Def.Mission!;
        IReadOnlyList<SilverSight.Game.Audio.VoiceLine> lines = SilverSight.Game.Audio.Voices.AllLines();
        string? folder = SilverSight.Game.Audio.Voices.FindFolder();
        Assert.NotNull(folder);
        void Has(string voice, string text)
        {
            Assert.Contains(lines, line => line.Voice == voice && line.Text == text);
            Assert.True(File.Exists(Path.Combine(folder, SilverSight.Game.Audio.Voices.Name(voice, text) + ".wav")), $"No clip of '{text}' in the voice '{voice}'.");
        }

        // (A line that is noticed and not said, RadioCueDef.Seen, has none: R36 has two, in the trench.)
        string[] radio = [.. mission.Objectives.Select(objective => objective.Radio).OfType<string>(), .. mission.Cues.Where(cue => !cue.Seen).Select(cue => cue.Line)];
        Assert.Equal(12, radio.Length);
        Assert.Equal(2, mission.Cues.Count(cue => cue.Seen));
        Assert.Equal(SilverSight.Game.Audio.Voices.Radio, SilverSight.Game.Audio.Voices.RadioOf(mission));
        Assert.All(radio, line => Has(SilverSight.Game.Audio.Voices.Radio, line));

        // Varrick: every line of the loudspeakers and of the telephone, in his own voice, which is no
        // guard's and is treated as a loudspeaker's would be.
        int varrick = CavesRun.Figure(level, Silo.Varrick);
        string his = SilverSight.Game.Audio.Voices.OfSpeaker(level, [], People.SpeakerOf(varrick));
        Assert.Equal(SilverSight.Game.Audio.Voices.VarrickVoice, his);
        Assert.DoesNotContain(his, SilverSight.Game.Audio.Voices.Guards);
        Assert.True(SilverSight.Game.Audio.Voices.IsRadio(his));
        string[] said = [.. mission.Tannoy!.Sets.SelectMany(set => set.Lines), .. mission.Reckoning!.Lines.Select(line => line.Text)];
        Assert.Equal(25, said.Length);
        Assert.All(said, line => Has(his, line));

        // R36: what the base itself says of its two counts, at every clearance, in its own voice; and the
        // radio's line for the other way Varrick may end, so that taking it needs no new clip.
        string[] counts = [.. mission.Clocks.SelectMany(clock => clock.SpokenLines()).Distinct()];
        Assert.Equal(3 + 3 + 3, counts.Length);

        // Each by a name of its own: names are cut short, and two counts under one name is a voice that
        // says eighty when the clock says seventy.
        Assert.Equal(counts.Length, counts.Select(line => SilverSight.Game.Audio.Voices.Name(SilverSight.Game.Audio.Voices.BaseVoice, line)).Distinct().Count());
        Assert.All(counts, line => Has(SilverSight.Game.Audio.Voices.BaseVoice, line));
        Assert.True(SilverSight.Game.Audio.Voices.IsRadio(SilverSight.Game.Audio.Voices.BaseVoice));
        Assert.All(Enum.GetValues<ReckoningMeans>(), means =>
        {
            string line = Silo.VarrickEnds(means).Radio;
            Has(SilverSight.Game.Audio.Voices.Radio, line);

            // And is over before the base's own voice begins: two voices at once are neither of them heard.
            Assert.True(SilverSight.Engine.Audio.WavFile.TryRead(Path.Combine(folder, SilverSight.Game.Audio.Voices.Name(SilverSight.Game.Audio.Voices.Radio, line) + ".wav"), out short[] samples, out int rate, out string why), why);
            Assert.True(samples.Length / (float)rate <= Silo.DestructAfterSeconds, $"The radio's line on his end is {samples.Length / (float)rate:0.0} s, and the base speaks {Silo.DestructAfterSeconds:0} s after it begins.");
        });

        // Ellery's code is sent as a radio line on a mission whose radio is not hers. There is no clip
        // of it in the usual voice, and there is one in hers: that is the one that is played.
        Assert.False(File.Exists(Path.Combine(folder, SilverSight.Game.Audio.Voices.Name(SilverSight.Game.Audio.Voices.Radio, Silo.ElleryLine) + ".wav")));
        Has(SilverSight.Game.Audio.Voices.ChiefRadio, Silo.ElleryLine);
    }

    [Fact]
    public void Varrick_StandsAtHisMicrophone_AndTheClipsOfHisLastSceneAreTheirOwn()
    {
        // He was one still pose from the lift to his end (R31). The three clips are found by
        // name, are not the idle clip, and differ from one another in the arm that holds the receiver.
        string[] names = ["at_microphone", "telephone", "telephone_dead"];
        SilverSight.Sim.Bodies.PoseClip idle = SilverSight.Sim.Bodies.Poses.Find("idle");
        Assert.Same(idle, SilverSight.Sim.Bodies.Poses.Find("no_such_clip"));
        Assert.All(names, name => Assert.Equal(name, SilverSight.Sim.Bodies.Poses.Find(name).Name));
        Assert.Equal(names.Length, names.Select(name => SilverSight.Sim.Bodies.Poses.Find(name)).Distinct().Count());

        Level level = Build();
        Assert.Equal("at_microphone", level.Def.Mission!.Tannoy!.Clip);
        Assert.Equal(["telephone", "", "", "telephone_dead"], level.Def.Mission.Reckoning!.Lines.Select(line => line.Clip));
        GameSim sim = Quiet(level);
        int varrick = CavesRun.Figure(level, Silo.Varrick);
        Run(sim, level.Def.Mission.Tannoy.FirstSeconds + 0.5f);
        Assert.Equal("at_microphone", sim.Figures.States[varrick].ClipName);

        // The telephone is red, big enough to see through the glass, and its dial is the symbol.
        PropDef phone = level.Def.Props.Single(prop => prop.Id == Silo.BoothPhone);
        Assert.Equal("meridian_phone", phone.Texture);
        Assert.True(phone.Max.X - phone.Min.X >= 0.5f);
    }

    [Theory]
    [InlineData(Silo.Bay)]
    [InlineData(Silo.BothBay)]
    public void NothingFloats_AndNothingSolidPlugsAWay(string bay)
    {
        // The rules every built level is held to (FloatingThingsTests, SolidThingsTests), held here
        // so that the shared lists need not be touched before the merge.
        Level level = Build(bay);
        List<string> floating = SilverSight.Tests.Support.Floating.Things(level), plugs = SilverSight.Tests.Support.WalkFlood.Plugs(level);
        foreach (string thing in floating.Concat(plugs))
        {
            output.WriteLine(thing);
        }

        Assert.Empty(floating);
        Assert.Empty(plugs);
    }

    [Fact]
    public void EveryMan_StandsClearOfTheFurniture_AndNobodySeesThePlayerInTheLift()
    {
        // Live, for twenty seconds, with the player stood where the mission starts: the lift's doors
        // are open, and the two at the desks have their backs to it.
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Silo.Bay, Difficulty.SecretAgent);
        Run(sim, 20f);
        Assert.False(sim.Mission.Stats.Seen, "Somebody saw the player stood in the lift: " + string.Join(", ", sim.Guards.All.Where(guard => guard.HasSpotted).Select(guard => guard.Id)));
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Equal(0, sim.PartiesOut);

        foreach (FigureDef figure in level.Def.Figures)
        {
            Vector2 at = new(figure.Position.X, figure.Position.Z);
            foreach (PropDef prop in level.Def.Props.Where(prop => prop.Room == figure.Room && !prop.Scenery))
            {
                (Vector2 min, Vector2 max) = PropShape.Bounds(prop);
                bool inside = at.X > min.X - 0.3f && at.X < max.X + 0.3f && at.Y > min.Y - 0.3f && at.Y < max.Y + 0.3f
                    && figure.Position.Y < prop.Max.Y && figure.Position.Y + 1.8f > prop.Min.Y;
                Assert.False(inside, $"'{figure.Id}' stands in '{prop.Id}'.");
            }
        }
    }
}
