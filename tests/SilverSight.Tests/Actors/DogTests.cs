using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>Dogs that track and are never hurt, wired floors, and a bookcase that opens to a switch in a bust (R49).</summary>
public sealed class DogTests
{
    private static readonly PlayerCommand Ahead = new(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None);

    /// <summary>A lawn 60 m by 20 with a stream across it at x 40 to 43, and a short-sighted handler with a dog who walks from x 8 to x 15.</summary>
    private static GameSim Lawn(Vector3 player, float yaw = -90f, bool gunAway = true, bool two = false)
    {
        LevelBuilder b = new("lawn");
        b.Box("lawn", 0f, 0f, 40f, 20f, 0f, 4f, Look, r => r with { Ambient = Dark, OpenSky = true });
        b.Box("stream", 40f, 0f, 43f, 20f, 0f, 4f, Look, r => r with { Ambient = Dark, OpenSky = true });
        b.Box("far", 43f, 0f, 60f, 20f, 0f, 4f, Look, r => r with { Ambient = Dark, OpenSky = true });
        b.Link("lawn", "stream");
        b.Link("stream", "far");
        b.Pad("west", "lawn", new Vector3(8f, 0f, 10f), 90f);
        b.Pad("east", "lawn", new Vector3(15f, 0f, 10f), 90f);
        b.Guard("handler", "lawn", new Vector3(8f, 0f, 10f), 90f, Soldier("west", "east"));
        if (two)
        {
            b.Guard("second", "lawn", new Vector3(8f, 0f, 14f), 90f, Soldier());
        }

        LevelDef def = b.Build() with { Dogs = [new DogDef("rex", "handler") { Ground = ["lawn", "far"] }, .. two ? (DogDef[])[new DogDef("queenie", "second") { Ground = ["lawn", "far"] }] : []] };
        Assert.Empty(b.Problems);
        GameSim sim = new(Level.Build(def), player, yaw * MathF.PI / 180f, guardTuning: Quiet with { SightMetres = 2f }, loadout: [Arsenal.Krieg, Arsenal.Biscuit, Arsenal.Grenade]);
        if (gunAway)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);
        }

        return sim;
    }

    private static void TurnTo(GameSim sim, Vector3 at)
    {
        Vector3 to = Vector3.Normalize(at - sim.Player.Eye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
        sim.Step(new PlayerCommand(Vector2.Zero, yaw, MathF.Asin(to.Y) - sim.Player.Pitch, CommandButtons.None), Step);
    }

    /// <summary>Throws a biscuit at a place, once it is in the hand.</summary>
    private static void Throw(GameSim sim, Vector3 at)
    {
        int slot = sim.Weapons.SlotOf(Arsenal.Biscuit.Id);
        for (int i = 0; i < 90 && !(sim.Weapons.CurrentIndex == slot && sim.Weapons.Phase == WeaponPhase.Ready); i++)
        {
            sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
        }

        TurnTo(sim, at);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    /// <summary>"scent you out a bit more readily ... they hone right in on you if they catch you": along the trail, up to the player, and there it stands and barks until its handler comes.</summary>
    [Fact]
    public void ItRunsThePlayerDown_StandsOff_AndItsBarkingBringsItsHandler()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 10f));
        Run(sim, 2.5f, Ahead);
        float went = sim.Player.Position.X;
        Assert.True(went > 24f, $"only got to {went}");
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Tracking, 15f) > 0f, "it never had the scent");
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DogBarked);
        Assert.Contains("A DOG HAS YOUR SCENT", sim.Messages);
        Assert.True(RunUntil(sim, () => sim.Dogs[0].HasFound, 8f) > 0f, "it never came");
        Assert.Contains("THE DOG HAS FOUND YOU", sim.Messages);
        for (int i = 0; i < 120; i++)
        {
            Run(sim, Step);
            Assert.True(PlanDistance(sim.Dogs[0].Position, sim.Player.Position) > 1f, "it is on top of the player");
        }

        Assert.True(RunUntil(sim, () => PlanDistance(Body(sim, 0).Position, sim.Player.Position) < 6f, 20f) > 0f, "its handler never came");
    }

    /// <summary>"Maybe dogs run ahead of their owners to scout ahead".</summary>
    [Fact]
    public void WithNobodyThere_ItScoutsAhead_AndSaysNothing()
    {
        GameSim sim = Lawn(new Vector3(38f, 0f, 1f));
        float ahead = 0f;
        for (int i = 0; i < 60 * 12; i++)
        {
            Run(sim, Step);
            Assert.Equal(DogMood.Scouting, sim.Dogs[0].Mood);
            ahead = MathF.Max(ahead, PlanDistance(sim.Dogs[0].Position, Body(sim, 0).Position));
        }

        Assert.InRange(ahead, 3f, GameSim.ScoutMetres + 3f);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.DogBarked);
    }

    /// <summary>It winds somebody who has not moved at all, from further than it smells a footprint.</summary>
    [Fact]
    public void ItWindsSomebodyNearby_WhoHasLeftNoTrail()
    {
        GameSim sim = Lawn(new Vector3(26f, 0f, 10f));
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Tracking, 20f) > 0f, "it never knew");
        Assert.True(PlanDistance(sim.Dogs[0].Position, sim.Player.Position) > GameSim.SniffMetres, "it had to come right up");
    }

    [Fact]
    public void WaterEndsTheTrail()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 10f));
        Assert.True(RunUntil(sim, () => sim.Player.Position.X > 57f, 30f, Ahead) > 0f);
        RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Tracking, 25f);
        Assert.True(sim.Messages.Contains("A DOG HAS YOUR SCENT"), $"{sim.Dogs[0].Mood}: {string.Join(";", sim.Messages)}");
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Scouting, 40f) > 0f, "it never lost it");
        Assert.Contains("THE DOG HAS LOST YOU", sim.Messages);
        Assert.True(sim.Dogs[0].Position.X < 43f, "it crossed the water");
        Run(sim, 5f);
        Assert.Equal(DogMood.Scouting, sim.Dogs[0].Mood);
    }

    /// <summary>"If you throw a biscuit theyll hunt that out first as well ... they become checked out": off the trail, over to the biscuit, and then no use to anybody.</summary>
    [Fact]
    public void ABiscuitComesFirst_EvenOnTheTrail_AndThenItIsOutOfIt()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 10f), gunAway: false);
        Run(sim, 2.5f, Ahead);
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Tracking, 15f) > 0f);
        Vector3 away = sim.Player.Position + new Vector3(-4f, 0f, -6f);
        Throw(sim, away);
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Fetching, 4f) > 0f, "it was not tempted");
        Assert.Single(sim.Thrown);
        Vector3 biscuit = sim.Thrown[0].Position;
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Eating, 6f) > 0f, "it never got there");
        Assert.True(PlanDistance(sim.Dogs[0].Position, biscuit) < 1f, "it ate it from across the lawn");
        Run(sim, Step * 2f);
        Assert.Empty(sim.Thrown);
        Assert.Contains("GOOD DOG", sim.Messages);
        Assert.Equal(Arsenal.Biscuit.MagazineSize - 1, sim.Weapons.Slots[sim.Weapons.SlotOf(Arsenal.Biscuit.Id)].Magazine);

        // The player walks about under its nose, and it is all one to it, until long after.
        for (int i = 0; i < 60 * (int)(GameSim.BiscuitSeconds + GameSim.FullSeconds - 2f); i++)
        {
            Run(sim, Step, PlayerCommand.Idle with { Move = new Vector2(0f, i / 60 % 2 == 0 ? 0.4f : -0.4f) });
            Assert.True(sim.Dogs[0].Mood is DogMood.Eating or DogMood.Scouting, $"{sim.Dogs[0].Mood} after {i / 60f:0.0} s");
        }
    }

    /// <summary>"one per dog so two cant hone in on one biscuit": the nearest has it, and the other wants one of its own.</summary>
    [Fact]
    public void OneBiscuit_IsOneDogs_AndTheOtherWantsItsOwn()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 12f), yaw: 90f, gunAway: false, two: true);
        Assert.True(RunUntil(sim, () => sim.Dogs.All(dog => dog.Mood == DogMood.Tracking), 15f) > 0f, "they never had the scent");
        Throw(sim, new Vector3(13f, 0f, 12f));
        Assert.True(RunUntil(sim, () => sim.Dogs.Any(dog => dog.Mood == DogMood.Fetching), 4f) > 0f, "neither was tempted");
        for (int i = 0; i < 180; i++)
        {
            Run(sim, Step);
            Assert.Equal(1, sim.Dogs.Count(dog => dog.Mood is DogMood.Fetching or DogMood.Eating));
        }

        Throw(sim, new Vector3(14f, 0f, 14f));
        Assert.True(RunUntil(sim, () => sim.Dogs.All(dog => dog.Mood is DogMood.Fetching or DogMood.Eating), 5f) > 0f, "the second had none");
    }
    /// <summary>"if you snipe a dogs walker when theyre together ... they also bark and alert other guards".</summary>
    [Fact]
    public void WithItsHandlerDown_ItCallsTheOthersToHim()
    {
        GameSim sim = Lawn(new Vector3(38f, 0f, 1f), two: true);
        Run(sim, 1f);
        Vector3 fell = Body(sim, 0).Position;
        sim.Guards.OnSlashed(sim.Guards.All[0].Figure, sim.Player.Position, 500f, sim.Seconds, sim.Events, 500f);
        Assert.True(Body(sim, 0).IsDown);
        Run(sim, 0.2f);
        Assert.Equal(DogMood.Calling, sim.Dogs[0].Mood);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DogBarked && e.Subject == 0);
        Assert.True(sim.Guards.All[1].Alert, $"nobody listened: {sim.Guards.All[1].Mind}");
        Assert.True(RunUntil(sim, () => PlanDistance(Body(sim, 1).Position, fell) < 3f, 8f) > 0f, "nobody came");
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Leaving, GameSim.CallsSeconds + 1f) > 0f, "it never stopped");
    }

    /// <summary>A dog with a biscuit has other things on its mind, whoever falls over.</summary>
    [Fact]
    public void ADogWithABiscuit_CallsNobody()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 10f), yaw: 90f, gunAway: false);
        Throw(sim, new Vector3(13f, 0f, 10f));
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Eating, 8f) > 0f, "it was not tempted");
        Clear(sim);
        sim.Guards.OnSlashed(sim.Guards.All[0].Figure, sim.Player.Position, 500f, sim.Seconds, sim.Events, 500f);
        Run(sim, 10f);
        Assert.Equal(DogMood.Eating, sim.Dogs[0].Mood);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.DogBarked);
    }

    [Fact]
    public void NothingHurtsOne_TheTriggerWillNotWorkOnIt_AndItRunsOffWhenItsHandlerIsDown()
    {
        GameSim sim = Lawn(new Vector3(14f, 0f, 10f), yaw: 90f, gunAway: false);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        sim.Guards.Frozen = false;
        Run(sim, 0.1f);
        TurnTo(sim, sim.Dogs[0].Position + Vector3.UnitY * 0.45f);
        Clear(sim);
        for (int i = 0; i < 30; i++)
        {
            TurnTo(sim, sim.Dogs[0].Position + Vector3.UnitY * 0.45f);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        }

        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.ShotFired);
        Assert.Contains("NOT THE DOG", sim.Messages);

        // Its handler is another matter: with him down it calls for a while, and then it is off away from the player and gone.
        Clear(sim);
        sim.AddGrenade(Body(sim, 0).Position + Vector3.UnitY * 0.3f, Vector3.Zero, 0.1f, byGuard: false);
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Leaving, GameSim.CallsSeconds + 3f) > 0f, "it stayed");
        Assert.True(Body(sim, 0).IsDown);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DogBarked);
        float near = PlanDistance(sim.Dogs[0].Position, sim.Player.Position);
        Run(sim, 1f);
        Assert.True(sim.Dogs[0].Handler < 0 || PlanDistance(sim.Dogs[0].Position, sim.Player.Position) > near + 2f, "it never ran");
        Run(sim, GameSim.BoltSeconds);
        Assert.True(sim.Dogs[0].Handler < 0, "it is still here");
    }

    /// <summary>A study with a wired floor, a table to stand on, a switch in a bust, and a bookcase that is a door.</summary>
    private static GameSim Study(Vector3 player)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "bookshelf", Locked: true), b =>
        {
            b.Prop("table", "west", new Vector3(1f, 0f, 1f), new Vector3(4f, 0.7f, 4f), "door_wood");
            b.Button("bust", "west", new Vector3(11.8f, 1.4f, 8f), ButtonAction.Switch, "steel");
            b.Mission = new MissionDef("Test")
            {
                Objectives =
                [
                    new ObjectiveDef("alarms", ObjectiveKind.Collect, "Shut it off") { Targets = ["fuse"] },
                    new ObjectiveDef("way", ObjectiveKind.Collect, "Open the way") { Targets = ["way.open"] },
                ],
                Pressure = new PressureDef(["west"], "alarms"),
                Hack = new HackDef([new HackStep("It is the bust. It is always the bust.", "bust")], "way.open"),
                Unlocks = [new UnlockDef("way", new Vector2(12.15f, 5f), 0f) { Opens = true }],
            };
        });
        return new GameSim(level, player, -90f * MathF.PI / 180f, guardTuning: Quiet);
    }

    [Fact]
    public void AWiredFloorRings_WhatStandsOnItDoesNot_AndShutOffItIsAFloor()
    {
        // In from the next room, on to a low platform, and then off the end of it.
        GameSim Walker()
        {
            Level level = TwoHalls(null, b =>
            {
                b.Prop("platform", "west", new Vector3(8f, 0f, 3f), new Vector3(12f, 0.3f, 7f), "door_wood");
                b.Mission = new MissionDef("Test")
                {
                    Objectives = [new ObjectiveDef("alarms", ObjectiveKind.Collect, "Shut it off") { Targets = ["fuse"] }],
                    Pressure = new PressureDef(["west"], "alarms"),
                };
            });
            return new GameSim(level, new Vector3(14f, 0f, 5f), 90f * MathF.PI / 180f, guardTuning: Quiet);
        }

        GameSim sim = Walker();
        Assert.True(RunUntil(sim, () => sim.Player.Position.X < 9.5f, 5f, Ahead) > 0f);
        Assert.True(sim.Player.Position.Y > 0.25f, $"not on the platform: {sim.Player.Position}");
        Assert.False(sim.Guards.AlarmOn);
        Assert.True(RunUntil(sim, () => sim.Guards.AlarmOn, 3f, Ahead) > 0f, "the floor never rang");
        Assert.Contains("PRESSURE FLOOR", sim.Messages);

        sim = Walker();
        sim.Devices.Give(ItemKind.Quest, key: "fuse");
        Run(sim, 4f, Ahead);
        Assert.True(sim.Player.Position.X < 6f && sim.Player.Position.Y < 0.1f, $"never got to the floor: {sim.Player.Position}");
        Assert.False(sim.Guards.AlarmOn);
    }

    [Fact]
    public void TheBustOpensTheBookcase_AndNothingElseDoes()
    {
        GameSim sim = Study(new Vector3(11f, 0f, 5f));
        Run(sim, 0.5f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        Run(sim, 2f);
        Assert.Equal(0f, sim.State.DoorOpen[0]);

        sim = Study(new Vector3(11f, 0f, 8f));
        Run(sim, 0.5f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        Run(sim, 3f);
        Assert.True(sim.State.DoorOpen[0] > 0.9f, "the bookcase never moved");
    }
}
