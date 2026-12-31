using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The outsides of the ways in on a roof. A room is only drawn from inside, so a stair or a lift that stands up through a roof was seen
/// straight through from the roof itself (Gavin, 31 Dec 2026: "the ways in aren't solid from outside"). These are its walls and lid from
/// out there: scenery, just clear of the room, which stops a body itself as high as the parapet.
/// </summary>
public static class RoofHeads
{
    /// <summary>How thick the outside walls are, and how far they stand clear of the room they go round.</summary>
    private const float Skin = 0.1f, Clear = 0.01f;

    /// <summary>How thick the lid is, and how far it overhangs.</summary>
    private const float Lid = 0.15f, Eaves = 0.1f;

    /// <summary>Shuts in a flight that comes up on to a roof along its west edge, open at its south end where the steps come out.</summary>
    /// <param name="b">The level's builder.</param>
    /// <param name="gallery">The roof beside the flight, on its east.</param>
    /// <param name="landing">The roof beyond its north end.</param>
    /// <param name="width">The flight's width, from X = 0.</param>
    /// <param name="z0">Its north end.</param>
    /// <param name="z1">Its south end.</param>
    /// <param name="roofY">The roof's floor.</param>
    /// <param name="ceilingY">The flight's ceiling.</param>
    /// <param name="wall">Texture of the walls.</param>
    public static void OverStair(LevelBuilder b, string gallery, string landing, float width, float z0, float z1, float roofY, float ceilingY, string wall)
    {
        float top = ceilingY + Clear;
        void Wall(string id, string room, float x0, float ax, float x1, float az) =>
            b.Scenery("stairhead." + id, room, new Vector3(x0, roofY, ax), new Vector3(x1, top, az), wall, 3f);
        Wall("east", gallery, width + Clear, z0 - Skin, width + Skin, z1);
        Wall("north", landing, -Skin, z0 - Skin, width + Clear, z0 - Clear);
        Wall("west", gallery, -Skin, z0 - Clear, -Clear, z1);
        b.Scenery("stairhead.lid", gallery, new Vector3(-Skin - Eaves, top, z0 - Skin - Eaves), new Vector3(width + Skin + Eaves, top + Lid, z1 + Eaves), "roof_felt", 2f);
    }

    /// <summary>Shuts in the top of a shaft that stands outside a roof's east edge, with a gap in the front for its door.</summary>
    /// <param name="b">The level's builder.</param>
    /// <param name="roof">The roof.</param>
    /// <param name="box">The outside of the shaft's own walls, in plan. Its west side is the roof's edge.</param>
    /// <param name="door">Where the doorway is along that edge.</param>
    /// <param name="doorTop">How high the doorway's top is.</param>
    /// <param name="footY">How low the walls go: past the roof's edge, so that they do not hang in the air.</param>
    /// <param name="roofY">The roof's floor.</param>
    /// <param name="ceilingY">The top of the walls.</param>
    /// <param name="wall">Texture of the walls.</param>
    public static void OverShaft(LevelBuilder b, string roof, (float X0, float Z0, float X1, float Z1) box, (float Z0, float Z1) door, float doorTop, float footY, float roofY, float ceilingY, string wall)
    {
        void Wall(string id, float x0, float y0, float z0, float x1, float z1) =>
            b.Scenery("roof.lifthead." + id, roof, new Vector3(x0, y0, z0), new Vector3(x1, ceilingY, z1), wall, 3f);
        float front = box.X0 - Skin, face = box.X0 - Clear;
        Wall("front.n", front, roofY, box.Z0, face, door.Z0);
        Wall("front.s", front, roofY, door.Z1, face, box.Z1);
        Wall("front.lintel", front, doorTop, door.Z0, face, door.Z1);
        Wall("north", box.X0 + Clear, footY, box.Z0, box.X1, box.Z0 + Skin);
        Wall("south", box.X0 + Clear, footY, box.Z1 - Skin, box.X1, box.Z1);
        Wall("east", box.X1 - Skin, footY, box.Z0 + Skin, box.X1, box.Z1 - Skin);
        b.Scenery("roof.lifthead.lid", roof, new Vector3(front - Eaves, ceilingY, box.Z0 - Eaves), new Vector3(box.X1 + Eaves, ceilingY + Lid, box.Z1 + Eaves), "roof_felt", 2f);
    }
}
