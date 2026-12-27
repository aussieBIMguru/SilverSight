using System.Numerics;
using SilverSight.Engine.Rendering;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Game.Debug;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>RAID as it is seen and heard: what is said and by whom, the fair clue and the mark, and when the theme lets go.</summary>
public sealed class RaidLookTests
{
    private static readonly LevelDef Def = Raid.Build();

    [Fact]
    public void EverythingSaidHasItsClip_InTheRightVoice_AndIsHeardOverTheRadio()
    {
        MissionDef mission = Def.Mission!;
        string folder = Voices.FindFolder()!;
        IReadOnlyList<VoiceLine> clips = Voices.AllLines();
        string[] quills =
        [
            .. mission.Objectives.Select(objective => objective.Radio).OfType<string>(), .. mission.Cues.Where(cue => !cue.Seen && cue.Voice is null).Select(cue => cue.Line),
            .. mission.Lift!.Stops.SelectMany(stop => (string[])[stop.WarningRadio, stop.LeavingRadio]).Where(line => line.Length > 0),
            mission.Beams!.OffRadio, mission.Beams.AgainRadio, mission.Beams.WarnRadio, mission.Beams.LostRadio,
        ];
        Assert.True(quills.Length > 12);
        Assert.Equal(quills.Length, quills.Select(Voices.KeyOf).Distinct().Count());

        // Played by the same lookup the game uses, from what is on the disk.
        bool OnDisk(string name) => File.Exists(Path.Combine(folder, name + ".wav"));
        Assert.All(quills, line => Assert.Equal(Voices.Name(Voices.QuillRadio, line), Voices.RadioClip(mission, line.ToUpperInvariant(), OnDisk)));
        Assert.All(quills, line => Assert.True(OnDisk(Voices.Name(Voices.QuillRadio, line)), $"No clip for: {line}"));
        Assert.All(quills, line => Assert.Contains(clips, clip => clip.Voice == Voices.QuillRadio && clip.Text == line));

        // The last word is the handler's, in the voice he has always had, though the mission's radio is Quill's.
        string his = Assert.Single(mission.Cues, cue => cue.Voice is not null).Line;
        Assert.Equal(Voices.Name(Voices.Radio, his), Voices.RadioClip(mission, his.ToUpperInvariant(), OnDisk));
        Assert.True(OnDisk(Voices.Name(Voices.Radio, his)));

        // And any man below may be the one who calls.
        Assert.All(Voices.Guards, voice => Assert.All(Raid.CallLines, line => Assert.True(OnDisk(Voices.Name(voice, line)), $"{voice}: {line}")));

        // Quill sounds as in WORKSHOP, by way of a radio.
        Assert.Equal(Voices.CastOf("d"), Voices.CastOf(Voices.QuillRadio));
        short[] clip = [.. Enumerable.Range(0, 4000).Select(i => (short)(3000 * Math.Sin(i * 0.2)))];
        Assert.True(VoiceEffects.For(Voices.Name(Voices.QuillRadio, quills[0]), clip, Voices.ClipRate).Length > clip.Length);
    }

    [Fact]
    public void ALineNobodyHasAClipOf_IsAskedForInTheMissionsOwnVoice()
    {
        Assert.Equal(Voices.Name(Voices.QuillRadio, "No such line"), Voices.RadioClip(Def.Mission, "No such line", _ => false));
    }

    [Fact]
    public void TheGuestList_AndTheEtchedMark_AreWhereTheyMustBePassed()
    {
        // On the table in the vault, face up; and in the glass beside the way to it, at eye height.
        PropDef list = Def.Props.Single(prop => prop.Id == Raid.GuestList), mark = Def.Props.Single(prop => prop.Id == Raid.EtchedMark);
        Assert.Equal((Raid.Vault, "guest_list"), (list.Room, list.Texture));
        Assert.Equal((Raid.VaultLobby, "symbol_scratched"), (mark.Room, mark.Texture));
        Assert.InRange((mark.Min.Y + mark.Max.Y) / 2f - Raid.FloorY(Raid.VaultFloor), 1.2f, 1.9f);
    }

    [Fact]
    public void ItHasAThemeOfItsOwn_AndTheObjectiveThatLetsItGoIsOneOfItsOwn()
    {
        Assert.Equal((Music.RaidCalm, Music.RaidTense), Music.ThemeOf(Def.Id));
        Assert.Contains(Def.Mission!.Objectives, objective => objective.Id == Def.Mission.FullMusicFrom);
    }

    [Fact]
    public void EveryViewMeasured_IsInARoomOfTheLevel()
    {
        Assert.Same(BenchRun.RaidViews, BenchRun.ViewsOf(Raid.Bay));
        Level level = RaidRun.Build();
        Assert.All(BenchRun.RaidViews, view => Assert.True(level.FindRoom(new Vector3(view.Eye.X, view.Eye.Y, view.Eye.Z), -1) >= 0, view.Name));
    }

    /// <summary>The bench found the city cut as fine as a lit floor: five times the budget of flat triangles, for walls no lamp reaches.</summary>
    [Fact]
    public void TheCityFromTheRoof_IsNotCutFineForLampsThatNeverReachIt() =>
        Assert.True(RaidRun.Build().Def.Rooms.Single(room => room.Id == Raid.RoofMain).SceneryCell >= 12f);
}
