using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>The time of day the rig is built for.</summary>
public enum RigTime
{
    /// <summary>Overcast daylight: the deck is bright everywhere.</summary>
    Day,
    /// <summary>Night: pools of lamp light on the deck with real dark between them.</summary>
    Night,
}

/// <summary>
/// The numbers that turn the daytime rig into the night one. All first guesses until played (R5 P0).
/// </summary>
public sealed record NightTuning
{
    /// <summary>The setting used unless a caller passes its own.</summary>
    public static NightTuning Default { get; } = new();

    /// <summary>Sky colour overhead.</summary>
    public Vector3 Zenith { get; init; } = new(0.008f, 0.01f, 0.025f);

    /// <summary>Sky colour at the horizon; outdoor fog takes it too.</summary>
    public Vector3 Horizon { get; init; } = new(0.03f, 0.04f, 0.07f);

    /// <summary>Moonlight: what reaches everywhere under open sky.</summary>
    public Vector3 OutdoorAmbient { get; init; } = new(0.065f, 0.075f, 0.11f);

    /// <summary>Metres at which outdoor fog begins and ends.</summary>
    public float OutdoorFogStart { get; init; } = 8f;

    /// <inheritdoc cref="OutdoorFogStart"/>
    public float OutdoorFogEnd { get; init; } = 60f;

    /// <summary>What an indoor room's ambient light is multiplied by: less comes in from outside.</summary>
    public float IndoorAmbientScale { get; init; } = 0.45f;

    /// <summary>What an indoor room's fog colour is multiplied by.</summary>
    public float IndoorFogScale { get; init; } = 0.5f;

    /// <summary>What the searchlight's colour is multiplied by: it no longer has to beat daylight.</summary>
    public float SearchlightScale { get; init; } = 0.55f;

    /// <summary>How far a deck floodlight's light reaches, in metres.</summary>
    public float FloodRadius { get; init; } = 12f;
}

public static partial class HalcyonRig
{
    // Over 1: a floodlight hangs four metres up, and its pool on the deck has to read as properly lit.
    private static readonly Vector3 FloodLamp = new(2.3f, 2.0f, 1.45f);

    /// <summary>Builds the rig's data for a time of day.</summary>
    public static LevelDef Build(
        RigTime time, out IReadOnlyList<string> problems, NightTuning? night = null, RigGuards guards = RigGuards.Garrison)
    {
        LevelDef day = Build(out problems, guards);
        return time == RigTime.Night ? AtNight(day, night ?? NightTuning.Default) : day;
    }

    /// <summary>
    /// The same rig after dark. Nothing moves: the sky, fog and ambient light change, the searchlight is
    /// turned down, and the deck gets floodlights on posts, which daylight had no use for.
    /// </summary>
    public static LevelDef AtNight(LevelDef day, NightTuning tuning)
    {
        List<RoomDef> rooms = new(day.Rooms.Count);
        foreach (RoomDef room in day.Rooms)
        {
            rooms.Add(room.OpenSky
                ? room with
                {
                    Ambient = tuning.OutdoorAmbient,
                    Fog = new FogDef(tuning.Horizon, tuning.OutdoorFogStart, tuning.OutdoorFogEnd),
                }
                : room with
                {
                    Ambient = room.Ambient * tuning.IndoorAmbientScale,
                    Fog = room.Fog with { Colour = room.Fog.Colour * tuning.IndoorFogScale },
                });
        }

        List<MovingLightDef> moving = new(day.MovingLights.Count);
        foreach (MovingLightDef light in day.MovingLights)
        {
            moving.Add(light.Kind == MovingLightKind.Sweep ? light with { Colour = light.Colour * tuning.SearchlightScale } : light);
        }

        // Floodlights: two on the block wall over the doors, the rest on posts at the rails. They are placed so
        // that the middle of the deck, and the cargo, fall between their pools.
        List<LampDef> lamps = [.. day.Lamps];
        List<PropDef> props = [.. day.Props];
        float r = tuning.FloodRadius;
        lamps.Add(new LampDef("deck.flood.door", "deck.1", new Vector3(14.9f, 3.2f, -1f), FloodLamp, r * 0.8f));
        lamps.Add(new LampDef("deck.flood.store", "deck.4", new Vector3(14.9f, 3.2f, 7.1f), FloodLamp, r * 0.8f));
        AddFlood(lamps, props, "deck.flood.north", "deck.2", new Vector3(26.3f, 4.2f, -9.6f), 0f, r);
        AddFlood(lamps, props, "deck.flood.south", "deck.5", new Vector3(24.2f, 4.2f, 9.6f), 0f, r);
        AddFlood(lamps, props, "deck.flood.east", "deck.6", new Vector3(37.9f, 4.2f, 5f), 0f, r);
        AddFlood(lamps, props, "deck.flood.pad", "deck.pad.a", new Vector3(37.9f, 5.4f, -8f), 1.2f, r);

        return day with
        {
            Id = day.Id + ".night",
            Sky = day.Sky with { Zenith = tuning.Zenith, Horizon = tuning.Horizon },
            Rooms = rooms,
            MovingLights = moving,
            Lamps = lamps,
            Props = props,
        };
    }

    /// <summary>A floodlight and the thin post it stands on.</summary>
    private static void AddFlood(List<LampDef> lamps, List<PropDef> props, string id, string room, Vector3 lamp, float floorY, float radius)
    {
        const float half = 0.08f;
        lamps.Add(new LampDef(id, room, lamp, FloodLamp, radius));
        props.Add(new PropDef(
            id + ".post", room, new Vector3(lamp.X - half, floorY, lamp.Z - half), new Vector3(lamp.X + half, lamp.Y - 0.15f, lamp.Z + half), "hull_rust", 1f));
    }
}
