using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>What guards see and hear (R5 P4), against the round's tables.</summary>
public sealed class GuardSenseTests
{
    /// <summary>A guard at x = 5 facing east down the hall, and the player standing still so many metres in front of him.</summary>
    private static GameSim Facing(float metres, Vector3? ambient = null, Action<LevelBuilder>? extras = null, GuardTuning? tuning = null)
    {
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
            extras?.Invoke(b);
        }, ambient);
        return Start(level, new Vector3(5f + metres, 0f, 5f), tuning: tuning);
    }

    private static float SecondsToSpot(GameSim sim, float atMost = 12f, PlayerCommand? command = null) =>
        RunUntil(sim, () => sim.Guards.All[0].HasSpotted, atMost, command);

    [Fact]
    public void TheNoticeTable_IsOneSmoothCurve()
    {
        Guards guards = Facing(20f).Guards;

        Assert.Equal(0.25f, guards.NoticeSecondsAt(1f));
        Assert.Equal(0.25f, guards.NoticeSecondsAt(3f));
        Assert.Equal(0.7f, guards.NoticeSecondsAt(8f), 3);
        Assert.Equal(1.4f, guards.NoticeSecondsAt(15f), 3);
        Assert.Equal(2.5f, guards.NoticeSecondsAt(25f), 3);
        Assert.InRange(guards.NoticeSecondsAt(11.5f), 1f, 1.1f);
    }

    [Theory]
    [InlineData(3f, 0.25f)]
    [InlineData(8f, 0.7f)]
    [InlineData(15f, 1.4f)]
    [InlineData(25f, 2.5f)]
    public void LitAndStanding_YouAreSpottedInTheTimeTheTableGives(float metres, float seconds)
    {
        GameSim sim = Facing(metres);

        // A twentieth of a second over for the three rays to come round the first time.
        Assert.InRange(SecondsToSpot(sim), seconds - 0.03f, seconds + 0.12f);
    }

    [Fact]
    public void BeyondThirtyMetres_YouAreNeverNoticed()
    {
        GameSim sim = Facing(32f);

        Run(sim, 10f);

        Assert.Equal(0f, sim.Guards.All[0].Notice);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
    }

    [Fact]
    public void InTheDark_HeSeesAQuarterAsFar_AndTakesFourTimesAsLong()
    {
        // Three metres: a quarter of a second lit, a whole one in the dark.
        GameSim near = Facing(3f, Dark);
        Assert.Equal(1f, near.Guards.PlayerDarkness, 2);
        Assert.InRange(SecondsToSpot(near), 1f - 0.05f, 1f + 0.2f);

        // Eight metres is well inside his sight by day and outside it in the dark (Gavin: "guards generally
        // spot you even if you take out lights", when it was fifteen).
        GameSim far = Facing(8f, Dark);
        Run(far, 10f);
        Assert.Equal(0f, far.Guards.All[0].Notice);
        Assert.True(SecondsToSpot(Facing(8f)) > 0f);
    }

    [Fact]
    public void ARoomWithItsLampsOut_IsDark_AtTheGlowRoomsHaveByDefault()
    {
        // 0.2 is what a room gives off with no lamp working, unless it says otherwise.
        GameSim sim = Facing(8f, new RoomDef { Id = string.Empty, Outline = [], Look = new RoomLook(string.Empty, string.Empty, string.Empty) }.Ambient with { Z = 0.2f });

        Assert.Equal(1f, sim.Guards.PlayerDarkness, 2);
    }

    [Fact]
    public void HalfLight_IsHalfTheHelp_NotASwitch()
    {
        // Light of 0.325 is half-way between what counts as dark (0.2) and as lit (0.45): sight and notice
        // are scaled by 0.625, half-way between full (1) and the dark's quarter.
        GameSim sim = Facing(8f, new Vector3(0.325f, 0.325f, 0.325f));

        Assert.InRange(sim.Guards.PlayerDarkness, 0.4f, 0.6f);
        Assert.InRange(SecondsToSpot(sim), 0.7f / 0.625f - 0.05f, 0.7f / 0.625f + 0.2f);
    }

    [Fact]
    public void Crouching_BuysTime()
    {
        GameSim sim = Facing(8f);
        PlayerCommand crouch = PlayerCommand.Idle with { Buttons = CommandButtons.Crouch };

        float seconds = SecondsToSpot(sim, command: crouch);

        // 1.6 times as long, and a little more: crouched, less of you shows over nothing here, so all three
        // rays still land. The crouch itself takes a moment to get down into.
        Assert.InRange(seconds, 0.7f * 1.6f - 0.25f, 0.7f * 1.6f + 0.15f);
    }

    [Fact]
    public void BehindHim_OrOutToHisSideBeyondTheEdge_YouAreNotSeen()
    {
        // He faces east; the player is 6 m to his west.
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(12f, 0f, 5f), -90f, Soldier()));
        GameSim behind = Start(level, new Vector3(6f, 0f, 5f));
        Run(behind, 8f);
        Assert.Equal(0f, behind.Guards.All[0].Notice);

        // Level with his shoulder and a little behind it: 100° round, past the 80° edge of his vision.
        GameSim beside = Start(level, new Vector3(11.3f, 0f, 9f));
        Run(beside, 8f);
        Assert.Equal(0f, beside.Guards.All[0].Notice);
    }

    [Fact]
    public void AtTheEdgeOfHisVision_ItTakesTwiceAsLong()
    {
        // He faces east; the player is 6 m away, 60° round to his right.
        float angle = 60f * MathF.PI / 180f;
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(12f, 0f, 3f), -90f, Soldier()));
        GameSim sim = Start(level, new Vector3(12f + 6f * MathF.Cos(angle), 0f, 3f + 6f * MathF.Sin(angle)));

        // Measured up to the moment he gets curious, because then he turns to look, and you are no longer
        // at the edge of anything.
        float curiousAt = sim.Guards.Tuning.CuriousAt;
        float expected = sim.Guards.NoticeSecondsAt(6f) * 2f * curiousAt;
        float seconds = RunUntil(sim, () => sim.Guards.All[0].Notice >= curiousAt, 5f);
        Assert.InRange(seconds, expected - 0.03f, expected + 0.1f);

        Run(sim, 0.3f);
        Assert.True(MathF.Abs(MathF.IEEERemainder(Body(sim, 0).Yaw - (-MathF.PI / 2f - angle), MathF.Tau)) < 0.3f, "he should have turned to face the player");
    }

    [Fact]
    public void AWallOrAShutDoor_BlocksHisSight_AndAnOpenDoorwayDoesNot()
    {
        Level shut = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b => b.Guard("g", "west", new Vector3(6f, 0f, 5f), -90f, Soldier()));
        GameSim behindDoor = Start(shut, new Vector3(16f, 0f, 5f));
        Run(behindDoor, 6f);
        Assert.Equal(0f, behindDoor.Guards.All[0].Notice);

        // The same line with the wall in the way instead of the door.
        GameSim behindWall = Start(shut, new Vector3(16f, 0f, 8.5f));
        behindWall.Guards.Face(0, new Vector3(16f, 0f, 8.5f));
        Run(behindWall, 6f);
        Assert.Equal(0f, behindWall.Guards.All[0].Notice);

        Level open = TwoHalls(null, b => b.Guard("g", "west", new Vector3(6f, 0f, 5f), -90f, Soldier()));
        GameSim throughDoorway = Start(open, new Vector3(16f, 0f, 5f));
        Assert.True(SecondsToSpot(throughDoorway) > 0f);
    }

    [Fact]
    public void WithOnlyYourHeadShowing_ItTakesThreeTimesAsLong()
    {
        // A crate 1.4 m high right in front of the player hides chest and legs; the head shows over it.
        GameSim sim = Facing(8f, extras: b => b.Prop("crate", "hall", new Vector3(12.2f, 0f, 4f), new Vector3(12.6f, 1.4f, 6f), "crate_wood"));

        float seconds = SecondsToSpot(sim);

        Assert.Equal(1f / 3f, sim.Guards.All[0].Exposure, 2);
        Assert.InRange(seconds, 0.7f * 3f - 0.1f, 0.7f * 3f + 0.25f);
    }

    [Fact]
    public void HisNotice_DrainsWhenYouStepOutOfSight()
    {
        // A screen that runs north to south between him and the south side of the hall, but not across the middle.
        GameSim sim = Facing(15f, extras: b => b.Prop("screen", "hall", new Vector3(18.5f, 0f, 6.5f), new Vector3(18.9f, 2.6f, 10f), "crate_wood"));
        Run(sim, 0.5f);
        float seen = sim.Guards.All[0].Notice;
        Assert.InRange(seen, 0.25f, 0.45f);

        // Turn south and walk behind the screen.
        sim.Step(new PlayerCommand(Vector2.Zero, MathF.PI / 2f, 0f, CommandButtons.None), Step);
        Run(sim, 1.3f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));
        Assert.True(sim.Player.Position.Z > 7.2f);

        // He saw a little more of you on the way; at 0.22 a second it has all drained off within a few seconds.
        Run(sim, 5f);

        Assert.False(sim.Guards.All[0].SeesPlayer);
        Assert.Equal(0f, sim.Guards.All[0].Notice);
    }

    [Fact]
    public void RunningBehindHim_IsHeard_ButWalkingFiveMetresOffAndCreepingUpAreNot()
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(20f, 0f, 5f), -90f, Soldier()));

        // Running west to east towards his back from 7 m: inside the 8 m a run carries.
        GameSim running = Start(level, new Vector3(13f, 0f, 5f), yawDegrees: -90f);
        Run(running, 0.8f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Assert.True(running.Guards.All[0].Notice >= running.Guards.Tuning.CuriousAt, $"notice was {running.Guards.All[0].Notice:0.00}");
        Assert.NotEqual(GuardMind.Post, running.Guards.All[0].Mind);

        // Walking up and down 5 m behind him: a walk carries 3 m.
        GameSim walking = Start(level, new Vector3(15f, 0f, 2f), yawDegrees: -90f);
        Run(walking, 2f, new PlayerCommand(new Vector2(1f, 0f), 0f, 0f, CommandButtons.Walk));
        Assert.True(walking.Player.Position.Z > 5f, "the player should have walked across behind him");
        Assert.Equal(0f, walking.Guards.All[0].Notice);

        // Creeping right up behind him, crouched: silent all the way.
        GameSim creeping = Start(level, new Vector3(17f, 0f, 5f), yawDegrees: -90f);
        Run(creeping, 2.5f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Crouch));
        Assert.True(PlanDistance(creeping.Player.Position, Body(creeping, 0).Position) < 1.2f, "the player should have reached his back");
        Assert.Equal(0f, creeping.Guards.All[0].Notice);
    }

    [Fact]
    public void ASilencedShotNextDoor_GoesUnheard_AndARifleDoesNot_AndHeGoesToWhereTheSoundWas()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b => b.Guard("g", "east", new Vector3(18f, 0f, 5f), 0f, Soldier()));

        // The player is in the west room, facing the far wall, with the door shut between them.
        GameSim silenced = Start(level, new Vector3(8f, 0f, 5f), yawDegrees: 90f, gunAway: false);
        silenced.Step(PlayerCommand.Idle with { SelectWeapon = 2 }, Step);
        Run(silenced, 1.5f);
        silenced.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Run(silenced, 1f);
        Assert.False(silenced.Guards.All[0].Alert);
        Assert.Equal(GuardMind.Post, silenced.Guards.All[0].Mind);

        GameSim rifle = Start(level, new Vector3(8f, 0f, 5f), yawDegrees: 90f, gunAway: false);
        rifle.Step(PlayerCommand.Idle with { SelectWeapon = 3 }, Step);
        Run(rifle, 1.5f);
        Vector3 firedFrom = rifle.Player.Position;
        rifle.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Assert.True(rifle.Guards.All[0].Alert);
        Assert.Equal(GuardMind.Investigate, rifle.Guards.All[0].Mind);
        Assert.Contains(rifle.Guards.Spoken, line => GuardLines.Gunfire.Contains(line.Text));

        // The player slips away to the corner; he still goes to where the shot was fired.
        Run(rifle, 0.2f, PlayerCommand.Idle with { Buttons = CommandButtons.Holster });
        Assert.True(PlanDistance(rifle.Guards.All[0].Path.Goal, firedFrom) < 0.5f);
    }

    [Fact]
    public void OfThoseWhoHearAShot_TheNearestThreeGo_AndTheRestStayAlertAtTheirPosts()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b =>
        {
            for (int i = 0; i < 5; i++)
            {
                b.Guard($"g{i}", "east", new Vector3(14f + i * 2f, 0f, 2f + i), 0f, Soldier());
            }
        });
        GameSim sim = Start(level, new Vector3(8f, 0f, 5f), yawDegrees: 90f, gunAway: false);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 3 }, Step);
        Run(sim, 1.5f);

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);

        Assert.All(sim.Guards.All, guard => Assert.True(guard.Alert));
        Assert.Equal(3, sim.Guards.All.Count(guard => guard.Mind == GuardMind.Investigate));
        Assert.Equal(2, sim.Guards.All.Count(guard => guard.Mind == GuardMind.Post));

        // The three who go are the three nearest the door.
        Assert.Equal([GuardMind.Investigate, GuardMind.Investigate, GuardMind.Investigate], sim.Guards.All.Take(3).Select(guard => guard.Mind));

        // A second shot sends nobody else while those three are still out.
        Run(sim, 0.5f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Assert.Equal(2, sim.Guards.All.Count(guard => guard.Mind == GuardMind.Post));
    }

    [Fact]
    public void AGuardWhoSeesNothing_HearsNothing_AndADummyNeverNotices()
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, new GuardDef(GuardKind.Soldier, Dummy: true)));

        // Right in front of him, running about and firing down the hall away from him.
        GameSim sim = Start(level, new Vector3(9f, 0f, 5f), yawDegrees: -90f, gunAway: false);

        Run(sim, 3f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Fire));

        Assert.Equal(0f, sim.Guards.All[0].Notice);
        Assert.False(sim.Guards.All[0].Alert);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
    }

    [Fact]
    public void ASearchlight_OnYouInTheDark_GivesYouAway()
    {
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
            b.MovingLight(new MovingLightDef
            {
                Id = "lamp",
                Room = "hall",
                Position = new Vector3(13f, 3.8f, 5f),
                Kind = MovingLightKind.Sweep,
                Colour = new Vector3(2f, 2f, 2f),
                Range = 12f,
                ConeDegrees = 50f,
                YawDegrees = 0f,
                PitchDegrees = -89f,
                SweepDegrees = 0f,
            });
        }, Dark);
        GameSim sim = Start(level, new Vector3(13f, 0f, 5f));

        Run(sim, 0.3f);

        Assert.True(sim.Guards.PlayerDarkness < 0.2f, $"darkness under the beam is {sim.Guards.PlayerDarkness:0.00}");
    }
}
