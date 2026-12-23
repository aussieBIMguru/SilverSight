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
    /// The boat landing: a dock under the block, at the pump room's level, where a launch is brought in
    /// through a sea door in its south wall. A door leads into the foot of the stairwell, beside the pump
    /// room. The launch on its slip, some cargo, and two lamps.
    /// </summary>
    /// <remarks>
    /// It is a room with a ceiling, not a stage under the sky: the lamp store stands directly above it. (As
    /// first built in R10 it was open to the sky, straight up through the lamp store's floor. The level
    /// designer's checker found that the day it was written, R11.)
    /// </remarks>
    private static void BuildLanding(LevelBuilder b)
    {
        const float west = 6.3f, east = 13.7f, north = 5.6f, south = 10.6f, ceiling = -0.4f;
        string landing = b.Box("landing", west, north, east, south, LandingY, ceiling, Plant, r => r with
        {
            // The sea door: the whole south wall.
            EdgeTextures = [null, null, "door_blast"],
            Ambient = new Vector3(0.07f, 0.08f, 0.1f),
            Hum = 0.3f,
        });

        // Through the hull into the foot of the stairs. A blast door: this is the rig's outside.
        b.Doorway("stairs.bottom", landing, new Vector2(7.8f, 5.45f), 1.2f, 2f, Frame, SlidingDoor with { Texture = "door_blast", OpenSeconds = 1.1f });
        b.Lamp("landing.door", landing, new Vector3(7.8f, ceiling - 0.15f, 6.4f), WarmLamp, 6.5f);
        b.Lamp("landing.slip", landing, new Vector3(11.6f, ceiling - 0.15f, 8.6f), CoolLamp, 5.5f);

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
