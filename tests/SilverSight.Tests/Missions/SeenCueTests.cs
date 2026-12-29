using System.Numerics;
using SilverSight.Game.Audio;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>
/// What a briefing used to give away and the place now shows (R35): a line noticed on coming somewhere,
/// put on the screen as it stands, with no radio and no voice.
/// </summary>
public sealed class SeenCueTests
{
    private static GameSim World() => new(
        TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b => b.Mission = new MissionDef("The Gatehouse")
        {
            Cues =
            [
                new RadioCueDef("A key hangs by the door") { Rooms = ["west"], Seen = true },
                new RadioCueDef("That's the west room. Go east.") { Rooms = ["west"] },
            ],
            Objectives = [new ObjectiveDef("leave", ObjectiveKind.Escape, "Leave by the east door") { Targets = ["east"] }],
        }),
        new Vector3(4f, 0f, 5f), 0f, difficulty: Difficulty.Agent);

    [Fact]
    public void SomethingNoticed_IsALineOnTheScreen_NotTheRadio_AndTheRadioStillSpeaksAfterIt()
    {
        GameSim sim = World();
        List<string> shown = [];
        for (int step = 0; step < 60 * 12; step++)
        {
            sim.Step(SilverSight.Sim.Input.PlayerCommand.Idle, Step);
            shown.AddRange(sim.Messages);
            sim.Messages.Clear();
        }

        Assert.Equal(["A KEY HANGS BY THE DOOR", Mission.RadioPrefix + "THAT'S THE WEST ROOM. GO EAST."], shown);
    }

    [Fact]
    public void NothingNoticed_IsGivenAVoice_SoItNeedsNoClip()
    {
        IReadOnlyList<VoiceLine> clips = Voices.AllLines();
        foreach (CaseEntry entry in (CaseEntry[])[.. Cases.Campaign, .. Cases.ActTwo.Where(entry => entry.Built), Cases.Rig])
        {
            foreach (RadioCueDef cue in Cases.MissionOf(entry, null)!.Cues.Where(cue => cue.Seen))
            {
                Assert.DoesNotContain(clips, clip => clip.Text == cue.Line);
            }
        }
    }

    public static TheoryData<string> DeskCases => [.. Cases.Campaign.Concat(Cases.ActTwo.Where(entry => entry.Built)).Select(entry => entry.Id), Cases.RigId];

    [Theory]
    [MemberData(nameof(DeskCases))]
    public void EveryLineNoticed_IsNoticedSomewhereTheLevelHas_AndFitsOneLine(string id)
    {
        CaseEntry entry = Cases.Campaign.Concat(Cases.ActTwo).FirstOrDefault(found => found.Id == id) ?? Cases.Rig;
        LevelDef level = Cases.LevelOf(entry, null)!;
        HashSet<string> rooms = [.. level.Rooms.Select(room => room.Id)];
        foreach (RadioCueDef cue in level.Mission!.Cues.Where(cue => cue.Seen))
        {
            Assert.InRange(cue.Line.Length, 1, RadioCueDef.SeenLetters);
            Assert.DoesNotContain(cue.Line, c => c is '"' or ';');
            // On coming somewhere, or on picking something up that the level has.
            bool held = cue.WhenTaken is string taken && level.Items.Any(item => item.Id == taken);
            Assert.True(cue.Rooms.Length > 0 || cue.Box.Length == 4 || held, $"'{cue.Line}' is noticed nowhere.");
            Assert.All(cue.Rooms, room => Assert.True(rooms.Contains(room), $"'{cue.Line}' is noticed in '{room}', which {entry.Title} does not have."));
        }
    }
}
