using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

public static partial class HalcyonRig
{
    /// <summary>Height of the boat landing and the pump room's level, below the main deck.</summary>
    private const float LandingY = -3.2f;

    /// <summary>
    /// The pad the <c>all</c> bay starts at: on the boat landing, the way onto the rig. From here the whole
    /// rig lies ahead (R10): up through the block, across the drill hall to the secure wing, and out over
    /// the deck to the helipad.
    /// </summary>
    public const string AllPad = "bay.all";

    /// <summary>The name of the rig's level file in <c>assets/levels</c>: the whole rig, everyone on it, by day.</summary>
    public const string LevelFileName = "halcyon.json";

    /// <summary>The room the <c>all</c> bay's way out ends in: the helipad.</summary>
    public const string HelipadRoom = "deck.pad.a";

    /// <summary>
    /// The boat landing: a low stage hung under the block in the notch between it and the main deck, open to
    /// the sky and to the sea on its south side. A door leads into the foot of the stairwell, beside the
    /// pump room. A moored launch, some cargo, and one lamp over the door.
    /// </summary>
    /// <remarks>
    /// Its walls stand as high as the deck above (a little over): from down here you see sky and the rig's
    /// hull, and nothing of the deck, which is drawn only through the block's own doors.
    /// </remarks>
    private static void BuildLanding(LevelBuilder b)
    {
        const float west = 6.3f, east = 13.7f, north = 5.6f, south = 10.6f, wallTop = 0.6f;
        string landing = b.Box("landing", west, north, east, south, LandingY, wallTop, Outdoors, r => r with
        {
            OpenSky = true,
            RailEdges = [LevelBuilder.South],
            Ambient = new Vector3(0.62f, 0.65f, 0.68f),
            Fog = new FogDef(new Vector3(0.62f, 0.66f, 0.7f), 14f, 75f),
            LightCell = 2f,
        });

        // Through the hull into the foot of the stairs. A blast door: this is the rig's outside.
        b.Doorway("stairs.bottom", landing, new Vector2(7.8f, 5.45f), 1.2f, 2f, Frame, SlidingDoor with { Texture = "door_blast", OpenSeconds = 1.1f });
        b.Lamp("landing.door", landing, new Vector3(7.8f, LandingY + 2.6f, 6f), WarmLamp, 6.5f);

        // The launch, tied up along the rail, and what has been unloaded from it.
        b.Prop("landing.launch", landing, new Vector3(9.4f, LandingY, 9.3f), new Vector3(13.2f, LandingY + 0.7f, 10.4f), "hull_rust", 1.5f);
        b.Prop("landing.launch.cabin", landing, new Vector3(11.6f, LandingY + 0.7f, 9.45f), new Vector3(13f, LandingY + 1.5f, 10.25f), "hull_plate", 1.2f);
        b.Prop("landing.crate.1", landing, new Vector3(12.3f, LandingY, 5.9f), new Vector3(13.4f, LandingY + 1f, 7f), "crate_wood");
        b.Prop("landing.crate.2", landing, new Vector3(11.1f, LandingY, 5.9f), new Vector3(12.1f, LandingY + 0.6f, 6.8f), "crate_metal", 0.9f);
        b.Prop("landing.drum", landing, new Vector3(6.6f, LandingY, 9.4f), new Vector3(7.4f, LandingY + 1.1f, 10.2f), "drum", 1.1f);

        // You step off the launch facing the door, across the stage.
        b.Pad(AllPad, landing, new Vector3(10.6f, LandingY, 8.5f), 42f);
    }
}
