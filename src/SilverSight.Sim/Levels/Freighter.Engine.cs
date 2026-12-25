using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Her engine room (R34), under the house: the place below that a stranger expects of a ship, and what
// makes the house a stage and not an alleyway. Two casings stand at the alleyway's after end, one each
// side of it. Down the port one, a stair to a landing and then a catwalk forward along the port side of
// the engine, at the height of its cylinder heads, with the engine in a well beside it; across a
// platform at the engine's fore end, where she is worked from and where the master stands with the
// chief; and aft again along the starboard catwalk and up the starboard casing, which comes out by the
// stair to the bridge. The key to the bridge's door is on the master, so it is gone round.
public static partial class Freighter
{
    /// <summary>The engine room's rooms, by id: the two casings' heads on the upper deck, the two catwalks and their after ends, the platform, and the well the engine stands in.</summary>
    public const string EngineIn = "engine.in", EngineOut = "engine.out", CatwalkPort = "engine.cat.n", CatwalkPortAft = "engine.cat.n.aft", CatwalkStarboard = "engine.cat.s",
        CatwalkStarboardAft = "engine.cat.s.aft", Platform = "engine.platform", EngineWell = "engine.well", LandingPort = "engine.in.landing", LandingStarboard = "engine.out.landing";

    /// <summary>The height of the catwalks and the platform, and of the engine room's deckhead.</summary>
    public const float EngineY = -1f, EngineTop = UpperY - 0.2f;

    /// <summary>Where the casings begin along X (the pantry and the master's cabin stop short of it), and where the engine room's fore end is.</summary>
    public const float CasingX = 116.6f, EngineX = 104f;

    private const float FlightX = CasingX + 2f, LandingX = FlightX + 19 * 0.3f, EngineAftX = 125.7f;

    private static readonly RoomLook EngineLook = new("hold_ribs", "grating", "hull_plate");
    private static readonly RoomLook CasingLook = new("hull_plate", "grating", "hull_plate");

    private static RoomDef Engine(RoomDef room) => room with
    {
        Ambient = new Vector3(0.2f, 0.17f, 0.13f), Fog = new FogDef(new Vector3(0.05f, 0.04f, 0.03f), 8f, 46f), TextureMetres = 2.2f, RailHeight = 1f, RailTexture = "railing", Echo = 0.9f, Hum = 1f,
    };

    private static void BuildEngineRoom(Site s)
    {
        LevelBuilder b = s.Builder;

        // The port casing: its head on the upper deck, a flight aft and down, a landing, and the
        // catwalk's after end coming forward beside the flight.
        string headIn = b.Box(EngineIn, CasingX, 2f + Wall, FlightX, 7f - Wall, UpperY, CabinTop, CasingLook, Engine);
        IReadOnlyList<string> down = b.Steps("engine.in.stair", new Vector2(FlightX, 2f + Wall), Vector2.UnitX, Vector2.UnitY, 2f, 19, 0.3f, UpperY, -0.2f, CabinTop, CasingLook, Engine);
        string landingIn = b.Box(LandingPort, LandingX, 2f + Wall, EngineAftX, 7f - Wall, EngineY, CabinTop, CasingLook, Engine);
        string portAft = b.Box(CatwalkPortAft, FlightX, 4.7f, LandingX, 7f - Wall, EngineY, EngineTop, EngineLook, Engine);
        b.Doorway(Alley, headIn, new Vector2(CasingX + 1f, 7f - Wall / 2f), 1.1f, 2.1f, Frame, SteelDoor);
        b.Link(headIn, down[0]);
        b.Link(down[^1], landingIn);
        b.Link(landingIn, portAft);

        // The two catwalks, the platform across the engine's fore end, and the well between them.
        string port = b.Box(CatwalkPort, EngineX + 2f, 2f + Wall, FlightX, 7f - Wall, EngineY, EngineTop, EngineLook, Engine);
        string platform = b.Box(Platform, EngineX, 2f + Wall, EngineX + 2f, 14f - Wall, EngineY, EngineTop, EngineLook, Engine);
        string starboard = b.Box(CatwalkStarboard, EngineX + 2f, 9f + Wall, FlightX, 14f - Wall, EngineY, EngineTop, EngineLook, Engine);
        string well = b.Box(EngineWell, EngineX + 2f, 7f - Wall, LandingX, 9f + Wall, HoldY, EngineTop, new RoomLook("hold_ribs", "deck_plate", "hull_plate"), Engine);
        b.Link(portAft, port);
        b.Link(port, platform);
        b.Link(platform, starboard);

        // The starboard casing, the other's mirror: the catwalk's after end, a landing, a flight forward and up.
        string starboardAft = b.Box(CatwalkStarboardAft, FlightX, 9f + Wall, LandingX, 11.3f, EngineY, EngineTop, EngineLook, Engine);
        string landingOut = b.Box(LandingStarboard, LandingX, 9f + Wall, EngineAftX, 14f - Wall, EngineY, CabinTop, CasingLook, Engine);
        IReadOnlyList<string> up = b.Steps("engine.out.stair", new Vector2(LandingX, 11.7f), -Vector2.UnitX, Vector2.UnitY, 2f, 19, 0.3f, EngineY, 0.2f, CabinTop, CasingLook, Engine);
        string headOut = b.Box(EngineOut, CasingX, 9f + Wall, FlightX, 14f - Wall, UpperY, CabinTop, CasingLook, Engine);
        b.Link(starboard, starboardAft);
        b.Link(starboardAft, landingOut);
        b.Link(landingOut, up[0]);
        b.Link(up[^1], headOut);
        b.Doorway(Alley, headOut, new Vector2(CasingX + 1f, 9f + Wall / 2f), 1.1f, 2.1f, Frame, SteelDoor);

        // The well is looked into and shot across from every side of it, and stood in by nobody.
        foreach (string beside in (string[])[port, portAft, platform, starboard, starboardAft])
        {
            b.Link(beside, well, fence: true);
        }

        b.Lamp("engine.in.lamp", headIn, new Vector3(CasingX + 1f, CabinTop - 0.12f, 4.5f), RedLamp, 6f);
        b.Lamp("engine.out.lamp", headOut, new Vector3(CasingX + 1f, CabinTop - 0.12f, 11.5f), RedLamp, 6f);
        b.Lamp("engine.in.landing.lamp", landingIn, new Vector3(EngineAftX - 0.14f, EngineY + 2.6f, 4.5f), WarmLamp, 8f);
        b.Lamp("engine.out.landing.lamp", landingOut, new Vector3(EngineAftX - 0.14f, EngineY + 2.6f, 11.5f), WarmLamp, 8f);
        foreach ((string id, string room, float x, float z) in ((string, string, float, float)[])
            [("n.1", port, 109f, 4.5f), ("n.2", port, 115f, 4.5f), ("s.1", starboard, 109f, 11.5f), ("s.2", starboard, 115f, 11.5f), ("n.3", portAft, 121.5f, 5.7f), ("s.3", starboardAft, 121.5f, 10.3f)])
        {
            b.Lamp("engine.lamp." + id, room, new Vector3(x, EngineTop - 0.12f, z), WarmLamp * 1.1f, 9f);
        }

        b.Lamp("engine.platform.lamp", platform, new Vector3(EngineX + 1f, EngineTop - 0.12f, 8f), RedLamp, 8f);
        b.BareLamp("engine.well.lamp.1", well, new Vector3(110f, HoldY + 1.2f, 7.05f), WarmLamp * 0.9f, 7f);
        b.BareLamp("engine.well.lamp.2", well, new Vector3(118f, HoldY + 1.2f, 8.95f), WarmLamp * 0.9f, 7f);
        DressEngineRoom(s);
    }

    /// <summary>
    /// The engine and what stands round it: six cylinders in a row down the well with their heads above
    /// the catwalks, the uptake to the funnel, pumps and lockers to fight round, pipes under the
    /// deckhead, and on the platform the desk she is worked from.
    /// </summary>
    private static void DressEngineRoom(Site s)
    {
        LevelBuilder b = s.Builder;
        const float bedTop = 3.4f, headTop = 4.7f;

        // The engine: its bed and crankcase, a head on each cylinder standing above the catwalks, a
        // rocker cover on each head, and the uptake at its after end going up through the deckhead.
        s.Put("engine.bed", EngineWell, 107.4f, 7.15f, 121.4f, 8.85f, bedTop, "engine", 1.7f);
        for (int i = 0; i < 6; i++)
        {
            float x = 107.8f + i * 2.3f;
            s.Put($"engine.head.{i + 1}", EngineWell, x, 7.45f, x + 1.5f, 8.55f, headTop - bedTop, "hull_plate", 1.3f, up: bedTop);
            s.Put($"engine.cover.{i + 1}", EngineWell, x + 0.3f, 7.6f, x + 1.2f, 8.4f, 0.22f, "brass", 0.5f, up: headTop);
        }

        s.Put("engine.uptake", EngineWell, 121.8f, 7.2f, 123.4f, 8.8f, EngineTop - HoldY, "hull_rust", 1.6f);
        s.Put("engine.flywheel", EngineWell, 106.4f, 7.5f, 107.1f, 8.5f, 2.6f, "gun_black", 1f);

        // Pipes under the deckhead, along both catwalks and across the platform.
        Pipes(b, "engine.pipes.n", CatwalkPort, EngineTop, EngineX + 2.1f, FlightX - 0.1f, 6.1f, 6.6f);
        Pipes(b, "engine.pipes.s", CatwalkStarboard, EngineTop, EngineX + 2.1f, FlightX - 0.1f, 9.4f, 9.9f);
        Pipes(b, "engine.pipes.n.aft", CatwalkPortAft, EngineTop, FlightX + 0.1f, LandingX - 0.1f, 4.8f, 5.2f);
        Pipes(b, "engine.pipes.s.aft", CatwalkStarboardAft, EngineTop, FlightX + 0.1f, LandingX - 0.1f, 10.8f, 11.2f);
        Pipes(b, "engine.pipes.w", Platform, EngineTop, EngineX + 0.05f, EngineX + 0.5f, 2.4f, 13.6f);

        // The port catwalk: a pump, a locker, a bench of valves against her side.
        s.Put("engine.pump.n", CatwalkPort, 112.2f, 2.34f, 114f, 3.5f, 1.25f, "engine", 1.25f);
        s.Put("engine.locker.n", CatwalkPort, 107.2f, 2.34f, 108.6f, 2.95f, 1.9f, "door_metal", 1.9f);
        s.Put("engine.valves.n", CatwalkPort, 116f, 2.34f, 118.2f, 2.8f, 1.1f, "pipes", 0.55f);
        s.Put("engine.drum.n", CatwalkPort, 110f, 4.6f, 110.9f, 5.5f, 1.1f, "drum", 1.1f);
        s.Put("engine.crate.n.aft", CatwalkPortAft, 120.2f, 4.74f, 121.5f, 5.5f, 1.15f, "crate_metal", 1.15f);

        // The starboard catwalk: the generator, a workbench, drums.
        s.Put("engine.generator", CatwalkStarboard, 110.6f, 12.4f, 113.4f, 13.66f, 1.4f, "engine", 1.4f);
        s.Put("engine.bench", CatwalkStarboard, 115.4f, 12.9f, 118f, 13.66f, 0.9f, "toolboard", 0.9f);
        s.Put("engine.drum.s", CatwalkStarboard, 107.4f, 10.6f, 108.3f, 11.5f, 1.1f, "drum", 1.1f);
        s.Put("engine.locker.s", CatwalkStarboard, 113.8f, 10.2f, 114.5f, 11.4f, 1.3f, "door_metal", 1.3f);
        s.Put("engine.crate.s.aft", CatwalkStarboardAft, 120.6f, 10.5f, 121.9f, 11.26f, 1.15f, "crate_metal", 1.15f);

        // The platform: the desk she is worked from, with its levers and its telegraph, a log desk, and a vest behind it.
        s.Put("engine.desk", Platform, EngineX + 0.04f, 6.6f, EngineX + 0.6f, 9.4f, 1.05f, "console", 1.05f);
        s.Put("engine.levers", Platform, EngineX + 0.6f, 7.4f, EngineX + 0.85f, 8.6f, 1.2f, "lever_frame", 1.2f);
        s.Put("engine.telegraph", Platform, EngineX + 0.04f, 9.7f, EngineX + 0.44f, 10.1f, 1.15f, "brass", 0.6f);
        s.Put("engine.log", Platform, EngineX + 0.04f, 3.2f, EngineX + 0.8f, 4.8f, 1f, "wood_dark");
        s.Put("engine.spares", Platform, EngineX + 0.04f, 11.6f, EngineX + 1f, 13.2f, 1.2f, "crate_wood", 1.2f);
        b.Item(Vests[2], Platform, new Vector3(EngineX + 0.5f, EngineY + 1.3f, 12.4f), ItemKind.Armour);
    }
}
