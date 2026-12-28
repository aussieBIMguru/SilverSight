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
    private static GameSim Lawn(Vector3 player, float yaw = -90f, bool gunAway = true)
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
        LevelDef def = b.Build() with { Dogs = [new DogDef("rex", "handler") { Ground = ["lawn", "far"] }] };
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

    [Fact]
    public void ItComesOnTheTrail_Barks_AndBringsItsHandlerAfterThePlayer()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 10f));
        Run(sim, 2.5f, Ahead);
        float went = sim.Player.Position.X;
        Assert.True(went > 24f, $"only got to {went}");
        RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Tracking, 25f);
        Assert.True(sim.Dogs[0].Mood == DogMood.Tracking, $"{sim.Dogs[0].Mood}, handler {sim.Guards.All[0].Mind} spotted {sim.Guards.All[0].HasSpotted}: {string.Join(";", sim.Messages)}");
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DogBarked);
        Assert.Contains("A DOG HAS YOUR SCENT", sim.Messages);
        Assert.True(RunUntil(sim, () => Body(sim, 0).Position.X > went - 5f, 15f) > 0f, "its handler never came");
        Assert.True(Vector3.Distance(sim.Dogs[0].Position, Body(sim, 0).Position) < GameSim.LeadMetres + 1f, "off its lead");
    }

    [Fact]
    public void NobodyWalkedThere_AndItStaysAtHeel()
    {
        GameSim sim = Lawn(new Vector3(30f, 0f, 10f));
        Run(sim, 10f);
        Assert.Equal(DogMood.AtHeel, sim.Dogs[0].Mood);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.DogBarked);
    }

    [Fact]
    public void WaterEndsTheTrail()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 10f));
        Assert.True(RunUntil(sim, () => sim.Player.Position.X > 50f, 30f, Ahead) > 0f);
        RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Tracking, 25f);
        Assert.True(sim.Dogs[0].Mood == DogMood.Tracking, $"{sim.Dogs[0].Mood}, handler {sim.Guards.All[0].Mind} spotted {sim.Guards.All[0].HasSpotted}: {string.Join(";", sim.Messages)}");
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.AtHeel, 40f) > 0f, "it never lost it");
        Assert.Contains("THE DOG HAS LOST YOU", sim.Messages);
        Assert.True(sim.Dogs[0].Position.X < 43f, "it crossed the water");
        Run(sim, 5f);
        Assert.Equal(DogMood.AtHeel, sim.Dogs[0].Mood);
    }

    [Fact]
    public void ABiscuitStopsIt_AndItForgets()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 10f), gunAway: false);
        Run(sim, 2.5f, Ahead);
        RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Tracking && Vector3.Distance(sim.Dogs[0].Position, sim.Player.Position) < 8f, 30f);
        Assert.Equal(DogMood.Tracking, sim.Dogs[0].Mood);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf(Arsenal.Biscuit.Id) + 1 }, Step);
        Run(sim, 0.8f);
        TurnTo(sim, sim.Dogs[0].Position + Vector3.UnitY * 0.4f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Eating, 4f) > 0f, "it was not tempted");
        Assert.Contains("GOOD DOG", sim.Messages);
        Assert.Equal(Arsenal.Biscuit.MagazineSize - 1, sim.Weapons.Slots[sim.Weapons.SlotOf(Arsenal.Biscuit.Id)].Magazine);
        Assert.Empty(sim.Thrown);
        Run(sim, GameSim.BiscuitSeconds + 1f);
        Assert.Equal(DogMood.AtHeel, sim.Dogs[0].Mood);
    }

    /// <summary>He used to walk on while it ate, and the lead reached seven metres.</summary>
    [Fact]
    public void ItsHandlerWaits_WhileItEats()
    {
        GameSim sim = Lawn(new Vector3(18f, 0f, 14f), yaw: 90f, gunAway: false);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf(Arsenal.Biscuit.Id) + 1 }, Step);
        Run(sim, 0.8f);
        RunUntil(sim, () => Body(sim, 0).Position.X > 11f, 20f);
        TurnTo(sim, sim.Dogs[0].Position + Vector3.UnitY * 0.4f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Eating, 4f) > 0f, "it was not tempted");
        for (int i = 0; i < 60 * 11; i++)
        {
            Run(sim, Step);
            Assert.True(PlanDistance(sim.Dogs[0].Position, Body(sim, 0).Position) < GameSim.LeadMetres + 0.3f, $"the lead is {PlanDistance(sim.Dogs[0].Position, Body(sim, 0).Position):0.0} m after {i / 60f:0.0} s");
        }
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

        // Its handler is another matter: with him down it barks once, and is off away from the player and gone.
        Clear(sim);
        sim.AddGrenade(Body(sim, 0).Position + Vector3.UnitY * 0.3f, Vector3.Zero, 0.1f, byGuard: false);
        Assert.True(RunUntil(sim, () => sim.Dogs[0].Mood == DogMood.Leaving, 3f) > 0f, "it stayed");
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
