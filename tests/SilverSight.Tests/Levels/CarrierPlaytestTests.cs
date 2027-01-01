using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What Gavin's first play of CARRIER found (1 Jan 2027), each with what keeps it mended.</summary>
public sealed class CarrierPlaytestTests
{
    private static readonly LevelDef Def = CarrierTests.Def;
    private static readonly Level World = Level.Build(Def);

    /// <summary>Each way into a room below that the player comes by, going aft: the doorway, and a step inside it.</summary>
    private static readonly (string Into, float X, float Z, float InX, float InZ)[] WaysIn =
    [
        (Carrier.ChainRoom, 0f, -246.85f, 0f, 1f), (Carrier.EnginesFore, -2f, -233.85f, 0f, 1f), (Carrier.Stores, 13.65f, -218.4f, 1f, 0f), (Carrier.Alley, 0f, -203.15f, 0f, 1f), (Carrier.Berths, -8f, -203.15f, 0f, 1f),
        (Carrier.Washroom, -12.8f, -183.85f, 0f, 1f), (Carrier.Laundry, -6.4f, -173.85f, 0f, 1f), (Carrier.Cross, -12f, -159.85f, 0f, 1f), (Carrier.Cross, 0f, -159.85f, 0f, 1f), (Carrier.Mess, 1.65f, -188f, 1f, 0f),
        (Carrier.Galley, 1.65f, -174.6f, 1f, 0f), (Carrier.Galley, 9.4f, -179.85f, 0f, 1f), (Carrier.Cabin, 1.65f, -166f, 1f, 0f), (Carrier.Passage, 0f, -156.85f, 0f, 1f), (Carrier.Operations, 1.65f, -149f, 1f, 0f),
        (Carrier.FlagOffice, 1.65f, -129.4f, 1f, 0f), (Carrier.FlagOffice, 9.4f, -136.85f, 0f, 1f), (Carrier.Computers, -1.65f, -136f, -1f, 0f), (Carrier.Computers, -12.5f, -150.15f, 0f, 1f),
    ];

    /// <summary>"Some guards are facing doors from the get go": whoever opened one was seen before they had seen anything.</summary>
    [Fact]
    public void NobodyStartsOutFacingAWayIn()
    {
        const float within = 18f, leastDegrees = 60f;
        LevelState state = new(World);
        List<string> wrong = [];
        foreach ((string into, float x, float z, float inX, float inZ) in WaysIn)
        {
            float floor = Def.Rooms.Single(room => room.Id == into).FloorY;
            Vector3 eye = new(x + inX * 0.6f, floor + 1.2f, z + inZ * 0.6f);
            int room = World.FindRoom(eye);
            foreach (FigureDef one in Def.Figures.Where(figure => figure.Guard is { Hidden: false, Asleep: false } && figure.Id.StartsWith("crew.", StringComparison.Ordinal)))
            {
                Vector3 head = one.Position + Vector3.UnitY * 1.55f, to = eye - head;
                float yaw = one.YawDegrees * MathF.PI / 180f;
                float off = MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(new Vector2(to.X, to.Z)), new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw))), -1f, 1f)) * 180f / MathF.PI;
                if (to.Length() < within && off < leastDegrees && World.HasLineOfSight(state, eye, head, room))
                {
                    wrong.Add($"{one.Id} faces the way into {into} at {x:0.0},{z:0.0}: {to.Length():0.0} m off, {off:0} degrees");
                }
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void InTheBerths_SomeAreAsleepAndSomeAreNot(string clearance)
    {
        FigureDef[] there = [.. Def.Figures.Where(figure => figure.Room == Carrier.Berths && Mission.RankOf(figure.Guard!.From) <= Mission.RankOf(clearance))];
        Assert.True(there.Count(one => one.Guard!.Asleep) >= 4);
        Assert.True(there.Count(one => !one.Guard!.Asleep) >= 2);
        Assert.Contains(there, one => one.Guard is { Asleep: false, Route: not null });
    }

    /// <summary>"Eagle just appears out of thin air in the front room vs coming into the room."</summary>
    [Fact]
    public void Eagle_ComesInByADoor_AndIsNeverSeenToAppear()
    {
        Level level = Bays.BuildRig(Carrier.Bay, RigTime.Night, -1, []);
        GameSim sim = Bays.NewSim(level, "carrier.island", Difficulty.Find("agent"), seed: 3u);
        int eagle = level.Figures.ToList().FindIndex(one => one.Def.Id == Carrier.Eagle);
        FigureState body = sim.Figures.States[eagle];
        sim.Guards.Frozen = true;
        Assert.True(body.Absent);

        // As if everything below had been done, and then a step into the room.
        Assert.True(sim.WorkForPicture("hack"));
        sim.Player.Place(level, new Vector3(21.6f, 0f, -116.6f), MathF.PI);
        bool came = false, handed = false;
        for (int i = 0; i < 60 * 12 && !handed; i++)
        {
            bool absent = body.Absent;
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            if (absent && !body.Absent)
            {
                came = true;
                Assert.False(level.HasLineOfSight(sim.State, sim.Player.Eye, body.Position + Vector3.UnitY * 1.5f, sim.Player.Room));
                Assert.Equal(Carrier.Signals, level.Rooms[body.Room].Def.Id);
            }

            handed = sim.HandedOver(0);
        }

        Assert.True(came, "never there");
        Assert.True(handed, $"never came over: at {body.Position}");
        Assert.Equal(Carrier.Island, level.Rooms[body.Room].Def.Id);
    }

    /// <summary>"Maybe less darts to begin with ... 1 in chamber, 4 spare? Packs give you 3 more each?"</summary>
    [Fact]
    public void DartsAreFew_AndThereAreMoreToFind()
    {
        GameSim sim = Bays.NewSim(World, Carrier.Bay, Difficulty.Find("agent"), seed: 3u);
        WeaponSlot pistol = sim.Weapons.Slots[sim.Weapons.SlotOf("lullaby")];
        Assert.Equal((1, 4), (pistol.Magazine, pistol.Reserve));

        ItemDef[] packs = [.. Def.Items.Where(item => item.Weapon == "lullaby")];
        Assert.Equal(4, packs.Length);
        Assert.All(packs, pack => Assert.Equal(3, pack.Count));
        foreach (ItemDef pack in packs)
        {
            int had = pistol.Reserve;
            sim.Guards.Frozen = true;
            sim.Player.Place(World, pack.Position with { Y = Def.Rooms.Single(room => room.Id == pack.Room).FloorY } + new Vector3(0f, 0f, pack.Id == "darts.berths" ? 0.3f : 0.9f), 0f);
            for (int i = 0; i < 30 && pistol.Reserve == had; i++)
            {
                sim.Step(PlayerCommand.Idle with { Move = Vector2.UnitY }, 1f / 60f);
            }

            Assert.True(pistol.Reserve == had + 3, $"{pack.Id}: {had} and then {pistol.Reserve}, at {sim.Player.Position}");
        }
    }

    /// <summary>"The plates have meridian logos on them" and "there are signs from quills lab around the ship, and one to come see the zoo": what hangs on a ship is a ship's. The first belonged wherever the Meridian do not eat.</summary>
    [Fact]
    public void WhatIsAboard_IsTheShipsOwn()
    {
        string[] quills = [.. Def.Props.Where(prop => prop.Texture != "notice_board" && prop.Texture.StartsWith("notice_", StringComparison.Ordinal)).Select(prop => $"{prop.Id}: {prop.Texture}")];
        Assert.Empty(quills);

        string[] elsewhere = ["dinner_plate", "china_cupboard","symbol_meridian", "poster_zoo", "poster_band", "poster_umbrella", "poster_haven", "photo_rescue", "postcard_vienna", "sign_canteen", "sign_staff_only"];
        Assert.DoesNotContain(Def.Props, prop => elsewhere.Contains(prop.Texture));
        Assert.DoesNotContain(Airport.Build().Props, prop => prop.Texture == "dinner_plate");
        Assert.DoesNotContain(Retreat.Build().Props, prop => prop.Texture == "dinner_plate");
    }

    /// <summary>The crates put in the stores to dress them left no way between them and the end of the shelves: down that aisle and round to the desk.</summary>
    [Fact]
    public void TheStores_CanBeWalkedByEitherEndOfTheShelves()
    {
        GameSim sim = Bays.NewSim(World, Carrier.Bay, Difficulty.Find("agent"), seed: 3u);
        sim.Guards.Frozen = true;
        sim.Player.Place(World, new Vector3(14.8f, Carrier.EngineY, -222f), 0f);
        for (int step = 0; step < 60; step++)
        {
            sim.Step(PlayerCommand.Idle with { Move = Vector2.UnitY }, 1f / 60f);
        }

        Assert.True(sim.Player.Position.Z < -224.2f, $"stopped at {sim.Player.Position}");
    }

    /// <summary>A curtain stops a body, and they were drawn nearly across: the darts left in the first shower could hardly be got at.</summary>
    [Fact]
    public void TheShowers_CanBeWalkedInto()
    {
        for (int i = 0; i < 4; i++)
        {
            float z = -181.6f + i * 1.8f;
            GameSim sim = Bays.NewSim(World, Carrier.Bay, Difficulty.Find("agent"), seed: 3u);
            sim.Guards.Frozen = true;
            sim.Player.Place(World, new Vector3(-7f, Carrier.LowY, z), -MathF.PI / 2f);
            for (int step = 0; step < 90; step++)
            {
                sim.Step(PlayerCommand.Idle with { Move = Vector2.UnitY }, 1f / 60f);
            }

            Assert.True(sim.Player.Position.X > -5f, $"shower {i + 1}: stopped at {sim.Player.Position}");
        }
    }

    /// <summary>Out of darts, a player has only the butt of the pistol, and nobody aboard may be killed with it: a sailor goes down at one blow, seen coming or not, and a watchman at the last he can take, alive.</summary>
    [Theory]
    [InlineData("crew.storeman", 1)]
    [InlineData("crew.alley.watch", 8)]
    public void ABlow_NeverKillsOneOfTheCrew(string id, int most)
    {
        GameSim sim = Bays.NewSim(World, Carrier.Bay, Difficulty.Find("agent"), seed: 3u);
        GuardState guard = sim.Guards.All.Single(one => one.Id == id);
        FigureState body = sim.Figures.States[guard.Figure];
        guard.HasSpotted = true;
        for (int i = 0; i < most && !body.IsDown; i++)
        {
            sim.Guards.OnStruck(guard.Figure, body.Position + Vector3.UnitX, sim.Seconds, sim.Events);
        }

        Assert.True(body.IsDown);
        Assert.True(body.KnockedOut && body.IsAlive);
    }

    /// <summary>"The hangar defence they were spawned a long way away so it wasnt very difficult": seventy metres of it.</summary>
    [Fact]
    public void WhoeverComesForEagle_StartsWithinReach()
    {
        Vector3 panel = Def.Pads.Single(pad => pad.Id == "eagle.panel").Position;
        foreach (PartnerWaveDef wave in Def.Mission!.Partner!.Jobs[0].Waves)
        {
            FigureDef[] lot = [.. Def.Figures.Where(figure => figure.Guard?.Wave == wave.Wave)];
            Assert.NotEmpty(lot);
            Assert.All(lot, one => Assert.InRange(Vector3.Distance(one.Position, panel), 12f, 40f));

            // Those who are flown in are brought by something.
            Assert.Equal(wave.Flown, Def.Mission.Drops.Any(drop => drop.Wave == wave.Wave && Def.Helicopters.Any(one => one.Id == drop.Helicopter)));
        }
    }

    /// <summary>"Not many guards up the sides": one lot comes from both, and isn't seen to appear by anybody coming aft.</summary>
    [Fact]
    public void OneLotComesUpBothSides()
    {
        FigureDef[] lot = [.. Def.Figures.Where(figure => figure.Guard is { Wave: Carrier.SideLot, From: "agent" })];
        Assert.Contains(lot, one => one.Position.X > 15f);
        Assert.Contains(lot, one => one.Position.X < -15f);
        LevelState state = new(World);
        foreach (Vector3 eye in (Vector3[])[.. new[] { -12f, -6f, 0f, 6f, 12f }.Select(x => new Vector3(x, 1.7f, Carrier.SidesFrom))])
        {
            int room = World.FindRoom(eye);
            Assert.All(Def.Figures.Where(figure => figure.Guard?.Wave == Carrier.SideLot), one => Assert.False(World.HasLineOfSight(state, eye, one.Position + Vector3.UnitY * 1.2f, room), $"{one.Id} from {eye}"));
        }
    }
}
