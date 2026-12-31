using System.Numerics;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>
/// A duel with somebody who is not trying to win it (R50): a scene first, shots that land where the player has
/// just been, helpers down ropes, and nobody beaten at the end of it who can be spared or shot.
/// </summary>
public sealed class DuelPullTests
{
    private const string Who = "rival", Begins = "Sorry, kid.", Beaten = "Stop him!";
    private const int Second = 6, Third = 7;
    private const float Scene = 6f;

    /// <summary>
    /// A lobby; an arena whose near side (x 0 to 16) is parted by an eight-metre drop from its far side (x 24
    /// to 40), where there are three tall blocks to stand beside; and an alcove at each end of the far side.
    /// </summary>
    private static Level Arena()
    {
        LevelBuilder b = new("pull-hall");
        RoomDef Bright(RoomDef r) => r with { Ambient = Lit };
        b.Box("lobby", -8f, 6f, 0f, 14f, 0f, 4f, Look, Bright);
        b.Box("near", 0f, 0f, 16f, 20f, 0f, 9f, Look, Bright);
        b.Box("drop", 16f, 0f, 24f, 20f, -30f, 9f, Look, Bright);
        b.Box("far", 24f, 0f, 40f, 20f, 0f, 9f, Look, Bright);
        b.Box("alcove.n", 32f, -5f, 40f, 0f, 0f, 4f, Look, Bright);
        b.Box("alcove.s", 32f, 20f, 40f, 25f, 0f, 4f, Look, Bright);
        b.Link("lobby", "near");
        b.Link("near", "drop");
        b.Link("drop", "far");
        b.Link("far", "alcove.n");
        b.Link("far", "alcove.s");
        string[] covers = new string[3], backs = new string[3];
        for (int i = 0; i < 3; i++)
        {
            float z = 4f + i * 6f;
            b.Prop($"block.{i}", "far", new Vector3(27f, 0f, z - 1f), new Vector3(28.2f, 2.4f, z + 1f), "concrete_wall");
            b.Pad(covers[i] = $"cover.{i}", "far", new Vector3(27.6f, 0f, z + 1.7f), 90f);
            b.Pad(backs[i] = $"back.{i}", "far", new Vector3(28.9f, 0f, z), 90f);
        }

        b.Pad("way.n", "alcove.n", new Vector3(39f, 0f, -3.5f), 90f);
        b.Pad("way.s", "alcove.s", new Vector3(39f, 0f, 23.5f), 90f);
        b.Pad("enters", "far", new Vector3(26f, 0f, 10f), 90f);
        b.Pad("land.0", "far", new Vector3(34f, 0f, 6f), 90f);
        b.Pad("land.1", "far", new Vector3(34f, 0f, 14f), 90f);
        b.Guard(Who, "far", new Vector3(38.5f, 0f, 10f), 90f, new GuardDef(GuardKind.Officer, Wave: 3, Hidden: true));
        for (int i = 0; i < 4; i++)
        {
            b.Guard($"help.{i}", "alcove.n", new Vector3(33f + i, 0f, -4f), 90f, new GuardDef(GuardKind.Soldier, Wave: i < 2 ? Second : Third, Hidden: true));
        }

        DropDef Ropes(int wave) => new(wave, [new DropLine("land.0", 8.6f), new DropLine("land.1", 8.6f)]);
        b.Mission = new MissionDef("Test")
        {
            Drops = [Ropes(Second), Ropes(Third)],
            Duel = new DuelDef(Who)
            {
                Rooms = ["near"], Covers = covers, Backs = backs, Ways = ["way.n", "way.s"], EntersBy = "enters", SceneSeconds = Scene,
                PullsShots = true, Withdraws = true, HitScale = 0.04f, OutAfterSeconds = 8f, BeginLine = Begins, BeatenLine = Beaten,
                Rounds = [new DuelRoundDef("ONE"), new DuelRoundDef("TWO") { Waves = [new DuelWaveDef(Second)] }, new DuelRoundDef("THREE") { Waves = [new DuelWaveDef(Third)] }],
            },
            Objectives = [new ObjectiveDef("rival", ObjectiveKind.Duel, "Beat them") { Targets = [Who] }],
        };
        return TestLevels.Built(b);
    }

    private static GameSim Begun(uint seed = 1, GuardTuning? tuning = null) =>
        new(Arena(), new Vector3(-4f, 0f, 10f), -MathF.PI / 2f, seed: seed, loadout: [Arsenal.Longacre], guardTuning: tuning ?? (GuardTuning.Default with { RifleDamage = 0.01f, PistolDamage = 0.01f }));

    private static FigureState Rival(GameSim sim) => Body(sim, 0);

    private static void Enter(GameSim sim) => sim.Player.Place(sim.Level, new Vector3(6f, 0f, 10f), -MathF.PI / 2f);

    private static void Wound(GameSim sim, float share) => sim.Figures.Hurt(sim.Guards.All[0].Figure, sim.Guards.DuellistFull * share, sim.Seconds, sim.Events);

    /// <summary>Waits until the rival is out, and takes the round off them.</summary>
    private static void WinRound(GameSim sim, int round)
    {
        Assert.True(RunUntil(sim, () => sim.DuelRound == round && sim.DuelStage == DuelStage.Out, 40f) >= 0f, $"round {round}: {sim.DuelRound}, {sim.DuelStage}");
        Wound(sim, 0.5f);
        Run(sim, 0.1f);
    }

    [Fact]
    public void NobodyIsThere_UntilYouAre_ThenTheyStepOut_AndTheFightWaitsForTheScene()
    {
        GameSim sim = Begun();
        Run(sim, 5f);
        Assert.True(Rival(sim).Absent);
        Assert.False(sim.DuelScene);
        Enter(sim);
        Run(sim, 0.1f);
        Assert.False(Rival(sim).Absent);
        Assert.True(sim.DuelScene);

        // Shot at while others talk: it changes nothing, and they keep their gun.
        for (int i = 0; i < 8; i++)
        {
            Run(sim, 0.6f);
            sim.Guards.OnShot(sim.Guards.All[0].Figure, new FigureHit(sim.Guards.All[0].Figure, HitZone.Limb, 5f, false), BodyPart.LowerArmRight, Vector3.Zero, Vector3.UnitX, sim.Player.Eye, 20f, sim.Events);
            Wound(sim, 0.4f);
        }

        Assert.False(sim.DuelBegun);
        Assert.InRange(Vector3.Distance(Rival(sim).Position, new Vector3(26f, 0f, 10f)), 0f, 1.5f);
        Assert.InRange(RunUntil(sim, () => sim.DuelBegun, 5f), 0.5f, 2f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Begins);
        Run(sim, 0.1f);
        Assert.Equal(DuelStage.Out, sim.DuelStage);
        Assert.Equal(sim.Guards.DuellistFull, sim.Guards.DuellistLeft, 0);
        Assert.True(sim.Guards.All[0].Armed);
    }

    [Theory]
    [InlineData(1u, true)]
    [InlineData(2u, false)]
    public void TheirShotsLandWhereYouHaveJustBeen_AndHardlyEverOnYou(uint seed, bool moving)
    {
        GameSim sim = Begun(seed);
        Enter(sim);
        Assert.True(RunUntil(sim, () => sim.DuelBegun, 10f) > 0f);
        sim.Events.Clear();
        int fired = 0, struck = 0, behind = 0;
        for (int i = 0; i < 60 * 90; i++)
        {
            // To and fro along the near side, four metres a second.
            float phase = i * Step * 4f % 24f, z = 4f + (phase < 12f ? phase : 24f - phase);
            float going = phase < 12f ? 1f : -1f;
            sim.Player.Place(sim.Level, new Vector3(6f, 0f, moving ? z : 10f), -MathF.PI / 2f);
            sim.Step(PlayerCommand.Idle, Step);
            foreach (SimEvent e in sim.Events)
            {
                if (e.Kind == SimEventKind.GuardFired && e.Subject == sim.Guards.All[0].Figure)
                {
                    // Where the round crosses the line the player walks along.
                    float at = e.Position.Z + e.Direction.Z * ((6f - e.Position.X) / e.Direction.X);
                    fired++;
                    behind += MathF.Sign(at - z) == -going ? 1 : 0;
                }

                struck += e.Kind == SimEventKind.BulletHit && e.Subject == -1 && e.Detail == (int)SurfaceKind.Flesh ? 1 : 0;
            }

            sim.Events.Clear();
        }

        Assert.True(fired >= 20, $"Only {fired} rounds in ninety seconds.");
        Assert.True(struck <= fired * 0.1f, $"{struck} of {fired} hit.");
        if (moving)
        {
            Assert.True(behind >= fired * 0.8f, $"{behind} of {fired} went behind.");
        }
    }

    [Fact]
    public void ThreeRounds_HelpersDownRopes_AndThenTheyAreGone_AliveArmedAndNobodysToSpare()
    {
        GameSim sim = Begun();
        Enter(sim);
        WinRound(sim, 1);
        Assert.Equal(0, sim.DropsBegun);
        Assert.True(RunUntil(sim, () => sim.DropsBegun == 1, 10f) >= 0f);
        Assert.True(RunUntil(sim, () => sim.Guards.All[1].Drop == DropStage.Down && sim.Guards.All[2].Drop is DropStage.Down or DropStage.None, 8f) > 0f);

        // They are out again before their helpers are dealt with, and the helpers are on their side.
        WinRound(sim, 2);
        Assert.True(sim.DuelHelpersUp == 2);
        Assert.All(new[] { 1, 2 }, g => Assert.True(Body(sim, g).Position.X > 24f));
        Assert.False(sim.DuelBeaten);
        WinRound(sim, 3);
        Assert.True(sim.DuelBeaten);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("rival"));
        Assert.Contains(sim.Guards.Spoken, line => line.Text == Beaten);
        Assert.True(sim.Guards.DuellistGone);

        // Whatever is done to them as they go, they go; nobody else lays down a gun.
        Wound(sim, 2f);
        sim.Guards.OnStruck(sim.Guards.All[0].Figure, sim.Player.Position, sim.Seconds, sim.Events, certain: true);
        Assert.True(RunUntil(sim, () => Rival(sim).Absent, 20f) > 0f);
        Run(sim, 30f);
        Assert.True(Rival(sim).Absent && Rival(sim).IsAlive && !Rival(sim).KnockedOut);
        Assert.True(sim.Guards.All[0].Armed);
        Assert.Equal(4, sim.DuelHelpersUp);

        // Nothing to spare, and nothing for the story to remember: that choice is about somebody else.
        Assert.False(sim.DuelLetGo);
        Assert.Empty(StoryChoices.Made(sim));
    }
}
