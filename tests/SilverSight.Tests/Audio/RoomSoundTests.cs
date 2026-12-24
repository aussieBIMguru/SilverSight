using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;
using N = System.Numerics;

namespace SilverSight.Tests.Audio;

/// <summary>The sound of places (R9 P4): footsteps by what is underfoot, each room's echo, and the background loops.</summary>
public sealed class RoomSoundTests
{
    private static Level OneRoom(float width, float depth, string wall = "concrete_wall", string floor = "floor_tiles", bool openSky = false, float echo = -1f)
    {
        LevelBuilder b = new("sound-room");
        b.Box("room", 0f, 0f, width, depth, 0f, 3f, new RoomLook(wall, floor, "ceiling_panels"), r => r with { OpenSky = openSky, Echo = echo });
        return World.TestLevels.Built(b);
    }

    [Fact]
    public void ABigHardRoomRings_ASmallOneLess_AWoodenOneHalf_AndTheOpenAirNotAtAll()
    {
        float hall = RoomSound.EchoOf(OneRoom(20f, 12f).Rooms[0]);
        float office = RoomSound.EchoOf(OneRoom(4f, 3f).Rooms[0]);
        float cabin = RoomSound.EchoOf(OneRoom(20f, 12f, wall: "crate_wood").Rooms[0]);

        Assert.Equal(1f, hall);
        Assert.InRange(office, RoomSound.LeastEcho, 0.4f);
        Assert.Equal(hall / 2f, cabin, 3);
        Assert.Equal(0f, RoomSound.EchoOf(OneRoom(20f, 12f, openSky: true).Rooms[0]));

        // A level can say for itself.
        Assert.Equal(0.3f, RoomSound.EchoOf(OneRoom(20f, 12f, echo: 0.3f).Rooms[0]));
        Assert.Equal(12f, RoomSound.Area(OneRoom(4f, 3f).Rooms[0].Def), 3);
    }

    [Fact]
    public void AnEchoComesBackLaterAndLouder_TheMoreTheRoomRings_AndTheSecondIsFainter()
    {
        (float soon, float quiet) = SoundDirector.EchoOf(0.2f, 0);
        (float late, float loud) = SoundDirector.EchoOf(1f, 0);
        (float later, float fainter) = SoundDirector.EchoOf(1f, 1);

        Assert.True(late > soon && loud > quiet);
        Assert.True(later > late && fainter < loud);
        Assert.Equal(0f, SoundDirector.EchoOf(0f, 0).Volume);
        Assert.InRange(late, 0.1f, 0.25f);
    }

    [Theory]
    [InlineData("floor_tiles", SurfaceKind.Concrete)]
    [InlineData("deck_plate", SurfaceKind.Metal)]
    [InlineData("floor_wood", SurfaceKind.Wood)]
    public void YourFootsteps_AreReportedOnceAStride_ByWhatTheFloorIsMadeOf(string floor, SurfaceKind expected)
    {
        GameSim sim = new(OneRoom(40f, 10f, floor: floor), new N.Vector3(35f, 0f, 5f), MathF.PI / 2f);
        Run(sim, 0.5f);
        sim.Events.Clear();

        // Three seconds at a run covers some seventeen metres: a dozen strides or so.
        Run(sim, 3f, new PlayerCommand(new N.Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        List<SimEvent> steps = [.. sim.Events.Where(e => e.Kind == SimEventKind.Footstep)];

        Assert.InRange(steps.Count, 9, 15);
        Assert.All(steps, step => Assert.Equal((int)expected, step.Detail));
        Assert.True(steps[^1].Amount > 0.9f);
        Assert.Equal(Sounds.Footstep(expected), "step_" + expected.ToString().ToLowerInvariant());
    }

    [Fact]
    public void AWalkIsQuieterAndCloserStepped_AndACrouchMakesNoFootfallAtAll()
    {
        static List<SimEvent> StepsWhile(CommandButtons how)
        {
            GameSim sim = new(OneRoom(40f, 10f), new N.Vector3(35f, 0f, 5f), MathF.PI / 2f);
            Run(sim, 0.5f);
            sim.Events.Clear();
            Run(sim, 3f, new PlayerCommand(new N.Vector2(0f, 1f), 0f, 0f, how));
            return [.. sim.Events.Where(e => e.Kind == SimEventKind.Footstep)];
        }

        List<SimEvent> walking = StepsWhile(CommandButtons.Walk);
        Assert.InRange(walking.Count, 5, 9);
        Assert.InRange(walking[^1].Amount, 0.2f, 0.5f);
        Assert.Empty(StepsWhile(CommandButtons.Crouch));
    }

    [Fact]
    public void TheOpenAir_IsHeardOnDeck_FaintlyOneDoorIn_AndNotDeepInside()
    {
        Level rig = Level.Build(HalcyonRig.Build(out _, RigGuards.None));
        int deck = Enumerable.Range(0, rig.Rooms.Count).First(i => rig.Rooms[i].Def.OpenSky);
        int inside = Enumerable.Range(0, rig.Rooms.Count).First(i => SoundDirector.OpenAir(rig, i) == 0f);

        Assert.Equal(1f, SoundDirector.OpenAir(rig, deck));
        Assert.Contains(Enumerable.Range(0, rig.Rooms.Count), i => SoundDirector.OpenAir(rig, i) == SoundDirector.OutdoorsNextDoor);
        Assert.False(rig.Rooms[inside].Def.OpenSky);
        Assert.Equal(0f, SoundDirector.OpenAir(rig, -1));

        // The wing's generator room hums; most rooms don't.
        Assert.Equal(1f, rig.Rooms[rig.RoomIndex("wing.plant")].Def.Hum);
        Assert.Equal(0f, rig.Rooms[rig.RoomIndex("move.hall")].Def.Hum);
    }

    [Fact]
    public void EveryLoop_IsAudible_NotClipped_AndMeetsItsOwnStartWithoutAClick()
    {
        Assert.Equal(3, Sounds.Loops.Count);
        foreach (LoopPreset loop in Sounds.Loops)
        {
            short[] samples = LoopSynth.Render(loop);

            Assert.InRange(samples.Length / (double)Synth.DefaultSampleRate, 1.5, 8.0);
            int peak = samples.Max(s => Math.Abs((int)s));
            Assert.InRange(peak, 2000, short.MaxValue - 1);

            // The step from the last sample back to the first is no bigger than the steps inside the loop.
            int seam = Math.Abs(samples[0] - samples[^1]);
            int biggestInside = 0;
            for (int i = 1; i < samples.Length; i++)
            {
                biggestInside = Math.Max(biggestInside, Math.Abs(samples[i] - samples[i - 1]));
            }

            Assert.True(seam <= biggestInside, $"{loop.Name}: seam {seam}, biggest step inside {biggestInside}");

            // The same every time.
            Assert.Equal(samples, LoopSynth.Render(loop));
        }
    }

    [Fact]
    public void AGrenadeInTheHand_IsDrawnBackFast_ThenCreepsFurtherTheLongerItCooks()
    {
        Assert.Equal(0f, WeaponView.CookAmount(0f));
        Assert.InRange(WeaponView.CookAmount(0.3f), 0.7f, 0.75f);
        Assert.True(WeaponView.CookAmount(2f) > WeaponView.CookAmount(1f));
        Assert.Equal(1f, WeaponView.CookAmount(3.5f));
    }
}
