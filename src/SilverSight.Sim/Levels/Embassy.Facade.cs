using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The face the house shows the night: lit windows on both storeys, a portico over the front door,
// floodlights at the foot of the walls, and inside, the curtains drawn across those same windows.
public static partial class Embassy
{
    private const float WindowWidth = 1.4f, WindowHeight = 1.9f, GroundSill = 1f, UpperSill = UpperY + 1f;

    private static readonly float[] FrontWindows = [8.5f, 12.5f, 17.6f, 26.4f, 31.5f, 35.5f, 38.6f];
    private static readonly float[] GardenWindows = [7.6f, 13.3f, 19.6f, 22.3f];
    private static readonly float[] KitchenWindows = [32.5f, 39f];
    private static readonly float[] UpperGardenWindows = [8f, 12f, 16f, 30f, 34f, 38f];

    /// <summary>A lit window on an outside wall: a glowing slab just proud of the stone, with a sill under it.</summary>
    /// <param name="faceZ">Where the wall's outer face is.</param>
    /// <param name="outward">+1 if the outside is to the south of the wall, −1 if to the north.</param>
    private static void Window(LevelBuilder b, string id, string room, float x, float sill, float faceZ, float outward)
    {
        float near = faceZ + outward * 0.01f, far = faceZ + outward * 0.06f, ledge = faceZ + outward * 0.16f;
        b.Scenery(id, room, new Vector3(x - WindowWidth / 2f, sill, MathF.Min(near, far)), new Vector3(x + WindowWidth / 2f, sill + WindowHeight, MathF.Max(near, far)), "window_glow", 1.9f);
        b.Scenery(id + ".sill", room, new Vector3(x - WindowWidth / 2f - 0.1f, sill - 0.12f, MathF.Min(near, ledge)), new Vector3(x + WindowWidth / 2f + 0.1f, sill, MathF.Max(near, ledge)), "ceiling_plaster", 1f);
    }

    private static void BuildFacade(Plan plan)
    {
        LevelBuilder b = plan.Builder;

        // The front: seven windows on the ground floor, the same seven and one over the door above.
        foreach (float x in FrontWindows)
        {
            Window(b, $"window.front.{x:0}", Forecourt, x, GroundSill, -Wall, -1f);
            Window(b, $"window.front.up.{x:0}", Forecourt, x, UpperSill, -Wall, -1f);
        }

        Window(b, "window.front.up.door", Forecourt, 22f, UpperSill, -Wall, -1f);

        // The portico: two columns and a flat stone roof over the door.
        b.Prop("portico.column.w", Forecourt, new Vector3(20.2f, 0f, -2.3f), new Vector3(20.7f, GardenWall, -1.8f), "ceiling_plaster", 1f);
        b.Prop("portico.column.e", Forecourt, new Vector3(23.3f, 0f, -2.3f), new Vector3(23.8f, GardenWall, -1.8f), "ceiling_plaster", 1f);
        b.Scenery("portico.roof", Forecourt, new Vector3(19.9f, GardenWall, -2.6f), new Vector3(24.1f, GardenWall + 0.45f, -Wall), "ceiling_plaster", 2f);

        // Floodlights at the foot of the front, and a lamp standard by each car.
        foreach (float x in (float[])[10.5f, 15.5f, 28.5f, 33.5f])
        {
            b.Lamp($"forecourt.flood.{x:0}", Forecourt, new Vector3(x, 0.3f, -1.6f), WarmLamp, 9f, breakable: false);
        }

        foreach ((string id, float x) in new[] { ("w", 8.4f), ("e", 37.6f) })
        {
            b.Prop($"forecourt.standard.{id}", Forecourt, new Vector3(x - 0.08f, 0f, -6.1f), new Vector3(x + 0.08f, 3f, -5.94f), "door_frame", 1f);
            b.Lamp($"forecourt.standard.{id}.lamp", Forecourt, new Vector3(x, 3.05f, -6.02f), Lantern, 9f);
        }

        // The garden side: the ballroom's windows between its doors, the kitchen's, and the upper floor's.
        foreach (float x in GardenWindows)
        {
            Window(b, $"window.garden.{x:0}", x < 13f ? TerraceWest : Terrace, x, GroundSill, 27f, 1f);
        }

        foreach (float x in KitchenWindows)
        {
            Window(b, $"window.kitchen.{x:0}", "garden.side", x, GroundSill, 27f, 1f);
        }

        foreach (float x in UpperGardenWindows)
        {
            Window(b, $"window.garden.up.{x:0}", x < 13f ? TerraceWest : x < 28f ? Terrace : "garden.side", x, UpperSill, 26.98f, 1f);
        }

        // Light thrown up the garden front from the terrace's edge, and more lanterns out among the hedges.
        b.Lamp("terrace.flood.w", TerraceWest, new Vector3(9f, 0.3f, 28.4f), WarmLamp, 8f, breakable: false);
        b.Lamp("terrace.flood.e", Terrace, new Vector3(21f, 0.3f, 28.4f), WarmLamp, 8f, breakable: false);
        b.Lamp("garden.side.lamp", "garden.side", new Vector3(34.6f, 2.7f, 27.5f), CoolLamp, 6f);
        b.Lamp("garden.lantern.ne", Garden, new Vector3(25f, 1.6f, 36.5f), Lantern, 5.5f);
        b.Lamp("garden.lantern.sw", Garden, new Vector3(12f, 1.6f, 44.6f), Lantern, 5f);

        // Inside, the curtains: drawn across every window of the rooms a guest sees.
        void Curtain(string id, string room, float x0, float z0, float x1, float z1) =>
            b.Prop(id, room, new Vector3(x0, 0f, z0), new Vector3(x1, 3f, z1), "cloth_red", 1.2f);

        foreach (float x in (float[])[17.6f, 26.4f])
        {
            Curtain($"hall.curtain.{x:0}", Hall, x - 0.9f, 0.02f, x + 0.9f, 0.14f);
        }

        foreach (float x in (float[])[7.6f, 13.3f, 22.3f])
        {
            Curtain($"ballroom.curtain.{x:0}", Ballroom, x - 0.9f, 26.56f, x + 0.9f, 26.68f);
        }

        foreach (float z in (float[])[3.5f, 7f, 10.5f])
        {
            Curtain($"dining.curtain.{z:0}", Dining, 39.86f, z - 0.9f, 39.98f, z + 0.9f);
        }

        Curtain("smoking.curtain", Smoking, 6.02f, 11.6f, 6.14f, 13.4f);
    }
}
