using System.Numerics;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using SilverSight.TextureGen;

namespace SilverSight.Tests.Levels;

/// <summary>The test level itself: sound data, and every part of it reachable by a walking player.</summary>
public sealed class HalcyonRigTests
{
    private static Level Rig()
    {
        Level level = Level.Build(HalcyonRig.Build(out IReadOnlyList<string> builderProblems));
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        return level;
    }

    [Fact]
    public void Rig_BuildsWithNoProblems_AndHasItsEightNamedRooms()
    {
        Level level = Rig();

        foreach (string id in new[] { "corridor", "store", "control", "mess", "stairs.top", "pump", "move.hall", "deck.1" })
        {
            Assert.True(level.RoomIndex(id) >= 0, $"room '{id}' is missing");
        }

        Assert.Contains(level.Rooms, r => r.Def.OpenSky);
    }

    /// <summary>The rig with nobody on guard: for walking the building itself, which guards would get in the way of.</summary>
    private static Level EmptyRig()
    {
        LevelDef def = HalcyonRig.Build();
        return Level.Build(def with { Figures = [.. def.Figures.Where(figure => figure.Guard is null)] });
    }

    private static Level NightRig()
    {
        Level level = Level.Build(HalcyonRig.Build(RigTime.Night, out IReadOnlyList<string> builderProblems));
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        return level;
    }

    private static float Brightness(Level level, Vector3 point)
    {
        Vector3 light = LightSampler.At(level, new LevelState(level), point, Vector3.UnitY, level.FindRoom(point));
        return (light.X + light.Y + light.Z) / 3f;
    }

    [Fact]
    public void NightRig_IsTheSameBuilding_WithTheSamePadsAndRooms()
    {
        Level day = Rig(), night = NightRig();

        Assert.Equal(day.Rooms.Count, night.Rooms.Count);
        Assert.Equal(day.Portals.Count, night.Portals.Count);
        Assert.Equal(day.Def.Pads, night.Def.Pads);
        Assert.True(night.Lamps.Count > day.Lamps.Count, "the deck gets floodlights at night");
    }

    [Fact]
    public void AtNight_TheDeckHasPoolsOfLight_WithRealDarkBetween()
    {
        Level day = Rig(), night = NightRig();
        Vector3 underTheDoorLamp = new(16f, 0.05f, -1f);
        Vector3 midDeck = new(21f, 0.05f, -5.5f);
        Vector3 farCorner = new(31.5f, 0.05f, 1.5f);

        float pool = Brightness(night, underTheDoorLamp);
        Assert.True(pool > 0.45f, $"under a floodlight it is {pool:0.00}");
        Assert.True(Brightness(night, midDeck) < pool * 0.3f, $"mid-deck is {Brightness(night, midDeck):0.00} against {pool:0.00}");

        // The far end of the deck, away from every post, is darker still than a pool by a wide margin.
        Assert.True(Brightness(night, farCorner) < pool * 0.3f, $"the far corner is {Brightness(night, farCorner):0.00}");

        // By day none of that matters: the whole deck is bright.
        Assert.True(Brightness(day, midDeck) > 0.6f);
    }

    [Fact]
    public void AtNight_IndoorsIsDimmerBetweenLamps_ButALampStillLightsItsOwnPatch()
    {
        Level day = Rig(), night = NightRig();
        Vector3 underCorridorLamp = new(7f, 0.05f, -1f);

        Assert.True(Brightness(night, underCorridorLamp) > 0.4f);
        Assert.True(Brightness(night, underCorridorLamp) < Brightness(day, underCorridorLamp));

        int corridor = night.RoomIndex("corridor");
        Assert.True(night.Rooms[corridor].Def.Ambient.X < day.Rooms[corridor].Def.Ambient.X * 0.6f);
    }

    [Fact]
    public void PumpRoom_SitsDirectlyUnderTheMess()
    {
        Level level = Rig();

        Assert.Equal(level.RoomIndex("mess"), level.FindRoom(new Vector3(3f, 1f, 3f)));
        Assert.Equal(level.RoomIndex("pump"), level.FindRoom(new Vector3(3f, -2f, 3f)));
    }

    [Fact]
    public void EveryRoom_CanBeReachedFromTheStart()
    {
        Level level = Rig();
        HashSet<int> reached = [level.RoomIndex("corridor")];
        Queue<int> queue = new(reached);
        while (queue.Count > 0)
        {
            int room = queue.Dequeue();
            foreach (int portal in level.Rooms[room].Portals)
            {
                int next = level.Portals[portal].Other(room);
                if (reached.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        Assert.Equal(level.Rooms.Count, reached.Count);
    }

    [Fact]
    public void EveryBayPad_Exists()
    {
        Level level = Rig();

        Assert.NotNull(level.FindPad(HalcyonRig.StartPad));
        Assert.NotNull(level.FindPad("bay.move"));
        Assert.NotNull(level.FindPad("bay.deck"));
    }

    [Fact]
    public void EveryTextureTheRigNames_Exists()
    {
        LevelDef def = HalcyonRig.Build();
        IEnumerable<string> named = def.Rooms.SelectMany(r => new[] { r.Look.Wall, r.Look.Floor }.Concat(r.OpenSky ? [] : [r.Look.Ceiling]))
            .Concat(def.Props.Select(p => p.Texture))
            .Concat(def.Ladders.Select(l => l.Texture))
            .Concat(def.Portals.Where(p => p.Door is not null).Select(p => p.Door!.Texture))
            .Append(def.Sky.SeaTexture)
            .Append(def.Sky.SkyTexture)
            .Append(RoomMeshBuilder.RailTexture)
            .Append(RoomMeshBuilder.LampTexture)
            .Distinct();

        HashSet<string> painted = [.. TextureCatalog.All.Select(spec => spec.Name)];
        Assert.All(named, name => Assert.True(painted.Contains(name), $"no texture called '{name}'"));
    }

    [Fact]
    public void ABot_CanWalkTheBlock_ThroughItsDoors_AndDownToThePumpRoom()
    {
        GameSim sim = GameSim.AtPad(EmptyRig(),HalcyonRig.StartPad);
        WalkerBot bot = new(sim);

        Go(bot, 3f, -1f, "corridor");
        Go(bot, 3f, -3.5f, "store");
        Go(bot, 3f, -1f, "corridor");
        Go(bot, 10f, -1f, "corridor");
        Go(bot, 10f, -4f, "control");
        Go(bot, 10f, -1f, "corridor");
        Go(bot, 3f, -1f, "corridor");
        Go(bot, 3f, 1.2f, "mess");
        Go(bot, 3f, -1f, "corridor");
        Go(bot, 7.8f, -1f, "corridor");
        Go(bot, 7.8f, 0.8f, "stairs.top");
        Go(bot, 7.8f, 4.8f, "stairs.bottom");
        Assert.Equal(-3.2f, sim.Player.Position.Y, 3);
        Go(bot, 5f, 4.8f, "pump");

        // And back up the stairs.
        Go(bot, 7.8f, 4.8f, "stairs.bottom");
        Go(bot, 7.8f, 0.8f, "stairs.top");
        Assert.Equal(0f, sim.Player.Position.Y, 3);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.Landed);
    }

    [Fact]
    public void ABot_CanUseEverythingInTheMoveBay()
    {
        GameSim sim = GameSim.AtPad(EmptyRig(),"bay.move");
        WalkerBot bot = new(sim);

        // Up the ramp to the gantry, along it, and down the steps.
        Go(bot, -13.3f, -1f, "move.hall");
        Go(bot, -13.3f, -7.5f, "move.gantry");
        Assert.Equal(1.5f, sim.Player.Position.Y, 3);
        Go(bot, -11f, -7.5f, "move.gantry");
        Go(bot, -11f, -5f, "move.landing");
        Go(bot, -11f, -1f, "move.hall");
        Assert.Equal(0f, sim.Player.Position.Y, 3);

        // Up the ladder, and back down it without a fall.
        Go(bot, -9.1f, -1f, "move.hall");
        Go(bot, -9.1f, -7.5f, "move.gantry");
        Assert.Equal(1.5f, sim.Player.Position.Y, 3);
        sim.Events.Clear();
        Go(bot, -9.1f, -4f, "move.shaft");
        Assert.Equal(0f, sim.Player.Position.Y, 3);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.Landed && e.Amount > 3f);

        // The vent refuses a standing body and lets a crouched one through.
        Assert.False(bot.WalkTo(-7.45f, -3.6f, seconds: 2f));
        Go(bot, -9.1f, -3.6f, "move.shaft");
        Go(bot, -7.45f, -3.6f, "move.zig.1", CommandButtons.Crouch);

        // Round the tight corners and out through the lift door.
        Go(bot, -7.45f, -5.45f, "move.zig.2");
        Go(bot, -4.95f, -5.45f, "move.zig.2");
        Go(bot, -4.95f, -4f, "move.zig.3");
        Go(bot, -4.95f, -2.75f, "move.zig.4");
        Go(bot, -2.45f, -2.75f, "move.zig.4");
        Go(bot, -2.45f, -2f, "move.zig.5");
        Go(bot, -2.45f, 0f, "move.hall");

        // Boxes: step onto the low one, jump to the next, step up to the high one.
        Go(bot, -12.9f, 2.5f, "move.hall");
        Go(bot, -12.9f, 4.4f, "move.hall");
        Assert.Equal(0.3f, sim.Player.Position.Y, 3);
        Assert.True(bot.WalkTo(-11.7f, 4.4f, hop: true));
        Settle(sim);
        Assert.Equal(0.6f, sim.Player.Position.Y, 3);
        Go(bot, -10.5f, 4.4f, "move.hall");
        Assert.Equal(1f, sim.Player.Position.Y, 3);
    }

    [Theory]
    [InlineData(-11f, CommandButtons.None)]
    [InlineData(-11f, CommandButtons.Walk)]
    [InlineData(-11.8f, CommandButtons.None)]
    [InlineData(-10.2f, CommandButtons.Walk)]
    public void ABot_CanClimbTheDrillHallSteps_WithoutJumping(float x, CommandButtons held)
    {
        // Play-test, 23 Dec 2026: "we cant get up those stairs in the backroom currrently, have to jump".
        // The other walk of this bay only ever came down them.
        GameSim sim = GameSim.AtPad(EmptyRig(), "bay.move");
        WalkerBot bot = new(sim);

        Go(bot, x, -0.5f, "move.hall");
        Go(bot, x, -5f, "move.landing", held);

        Assert.Equal(1.5f, sim.Player.Position.Y, 3);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.Jumped);
    }

    [Fact]
    public void ABot_CanCrossTheDeck_ClimbToTheHelipad_DropOff_AndClimbTheCargo()
    {
        GameSim sim = GameSim.AtPad(EmptyRig(),HalcyonRig.StartPad);
        WalkerBot bot = new(sim);

        Go(bot, 13f, -1f, "corridor");
        Go(bot, 16f, -1f, "deck.1");
        Go(bot, 28f, -4.5f, "deck.2");
        Go(bot, 34.5f, -4.5f, "deck.pad.a");
        Assert.Equal(1.2f, sim.Player.Position.Y, 3);

        // Off the south edge of the pad: a 1.2 m drop.
        Go(bot, 34.5f, 3f, "deck.6");
        Assert.Equal(0f, sim.Player.Position.Y, 3);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.Landed);

        // The rail holds at the deck's edge.
        Assert.False(bot.WalkTo(34.5f, 12f, seconds: 3f));
        Assert.Equal(10f - sim.Player.Tuning.Radius, sim.Player.Position.Z, 2);

        // Crate by crate up onto the container.
        Go(bot, 22f, 8.2f, "deck.4");
        Assert.True(bot.WalkTo(19.6f, 8.2f, hop: true));
        Assert.True(bot.WalkTo(19.6f, 7f, hop: true));
        Assert.True(bot.WalkTo(19.6f, 5.8f, hop: true));
        Assert.True(bot.WalkTo(17.8f, 5.8f, hop: true));
        Settle(sim);
        Assert.Equal(2.4f, sim.Player.Position.Y, 3);
    }

    /// <summary>Stands still for a moment, so a hop that was in the air when the bot arrived has landed.</summary>
    private static void Settle(GameSim sim)
    {
        for (int i = 0; i < 45; i++)
        {
            sim.Step(PlayerCommand.Idle, WalkerBot.Step);
        }
    }

    private static void Go(WalkerBot bot, float x, float z, string expectedRoom, CommandButtons hold = CommandButtons.None)
    {
        Assert.True(bot.WalkTo(x, z, hold), $"never reached ({x}, {z}); stopped in {bot.Room}");
        Assert.Equal(expectedRoom, bot.Room);
    }
}
