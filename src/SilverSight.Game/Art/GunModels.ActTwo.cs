using Microsoft.Xna.Framework;

namespace SilverSight.Game.Art;

// Act Two's armoury in the hand (R40). First guesses, judged from stills.
public static partial class GunModels
{
    private const string Leather = "luggage", Tin = "gun_tan", Bright = "gun_silver";

    private static GunModel? BuildActTwo(string weaponId) => weaponId switch
    {
        "crimson8" => Crimson8(quiet: false),
        "crimson8_s" => Crimson8(quiet: true),
        "suitcase" => Suitcase(),
        "suitcase_gun" => SuitcaseGun(),
        "flashbang" => Canister(Steel, Bright, holes: true),
        "stun_grenade" => Canister(Black, Tin, holes: false),
        "smoke_bomb" => SmokeBomb(),
        "coconut" => Coconut(),
        "trip_bomb" => TripBomb(),
        "anvil" => Anvil(),
        "biscuit" => Biscuit(),
        "scanner" => Scanner(),
        _ => null,
    };

    /// <summary>
    /// The Crimson 8: a slab-sided frame with a square magazine ahead of the trigger, a long thin barrel
    /// standing out of it, and a round wooden grip like the end of a broom.
    /// </summary>
    private static GunModel Crimson8(bool quiet)
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.03f, -0.045f, 0.026f, 0.046f, 0.15f);
        kit.Box(Steel, 0f, -0.018f, -0.1f, 0.027f, 0.07f, 0.042f);
        kit.Box(Black, 0f, -0.055f, -0.1f, 0.03f, 0.008f, 0.046f);

        // The barrel, stepped where it leaves the frame, and its sights.
        kit.Box(Steel, 0f, 0.036f, -0.135f, 0.021f, 0.021f, 0.036f);
        kit.Box(Steel, 0f, 0.036f, -0.215f, 0.013f, 0.013f, 0.15f);
        kit.Box(Steel, 0f, 0.05f, -0.278f, 0.004f, 0.014f, 0.012f);
        kit.Box(Black, 0f, 0.058f, -0.03f, 0.014f, 0.01f, 0.022f);

        // The hammer, the guard, and the grip in two crossed boxes so it reads as round.
        kit.Box(Steel, 0f, 0.052f, 0.034f, 0.01f, 0.026f, 0.014f, pitch: 24f);
        kit.Box(Black, 0f, -0.016f, -0.05f, 0.007f, 0.022f, 0.046f);
        kit.Box(Wood, 0f, -0.042f, 0.022f, 0.032f, 0.098f, 0.024f, pitch: -16f);
        kit.Box(Wood, 0f, -0.042f, 0.022f, 0.022f, 0.098f, 0.034f, pitch: -16f);
        kit.Box(Wood, 0f, -0.092f, 0.037f, 0.034f, 0.016f, 0.036f, pitch: -16f);
        float muzzle = -0.292f;
        if (quiet)
        {
            kit.Box(Black, 0f, 0.036f, -0.365f, 0.034f, 0.034f, 0.17f);
            kit.Box(Black, 0f, 0.036f, -0.365f, 0.027f, 0.04f, 0.17f);
            kit.Box(Steel, 0f, 0.036f, -0.278f, 0.026f, 0.026f, 0.01f);
            muzzle = -0.45f;
        }

        kit.GripHand();
        return kit.Finish(new Vector3(0f, 0.036f, muzzle), new Vector3(0.13f, -0.12f, -0.3f), twoHanded: false);
    }

    /// <summary>
    /// The Anvil, up on the right shoulder: a round tube as long as an arm that runs back past the ear and out of view, a
    /// flared muzzle with the rocket's nose in it, the sight in its bracket on the near side with a window to look through,
    /// and both hands on it.
    /// </summary>
    private static GunModel Anvil()
    {
        const string green = "paint_olive";
        const float x = 0.02f, y = 0.05f;
        Kit kit = new();
        kit.Tube(green, x, y, -0.62f, 0.34f, 0.066f);
        kit.Tube(Black, x, y, -0.7f, -0.6f, 0.08f);
        kit.Tube(Black, x, y, 0.3f, 0.4f, 0.086f);
        kit.Tube("hazard_stripes", x, y, -0.545f, -0.52f, 0.069f);
        kit.Tube(Steel, x, y, -0.36f, -0.335f, 0.071f);
        kit.Tube(Steel, x, y, -0.02f, 0.005f, 0.071f);
        kit.Tube(Steel, x, y, -0.78f, -0.7f, 0.04f);
        kit.Tube(Bright, x, y, -0.82f, -0.78f, 0.02f);

        // The sight: a box on a bracket, and a frame that stands up from it with nothing in it.
        kit.Box(Black, x - 0.085f, y + 0.045f, -0.2f, 0.05f, 0.055f, 0.13f);
        kit.Box(Steel, x - 0.065f, y + 0.012f, -0.2f, 0.05f, 0.02f, 0.05f);
        kit.Box("hud_green_glow", x - 0.085f, y + 0.05f, -0.134f, 0.034f, 0.034f, 0.004f);
        foreach (float side in new[] { -0.034f, 0.034f })
        {
            kit.Box(Black, x - 0.085f + side, y + 0.112f, -0.24f, 0.007f, 0.08f, 0.01f);
        }

        kit.Box(Black, x - 0.085f, y + 0.152f, -0.24f, 0.075f, 0.007f, 0.01f);
        kit.Box(Black, x - 0.085f, y + 0.112f, -0.24f, 0.003f, 0.08f, 0.004f);

        // The trigger grip under the middle, the fore grip ahead of it, and the pad that sits on the shoulder.
        kit.Box(Black, x, y - 0.115f, -0.09f, 0.032f, 0.11f, 0.04f, pitch: -12f);
        kit.Box(Black, x, y - 0.072f, -0.14f, 0.02f, 0.02f, 0.07f);
        kit.Box(Black, x, y - 0.115f, -0.4f, 0.032f, 0.11f, 0.036f);
        kit.Box(Leather, x, y - 0.075f, 0.12f, 0.1f, 0.03f, 0.18f);

        // The right hand round the trigger grip and its arm; the left, further out, and its arm across below.
        kit.Box(Skin, x + 0.002f, y - 0.12f, -0.092f, 0.056f, 0.075f, 0.066f, pitch: -12f);
        kit.Box(Sleeve, x + 0.05f, y - 0.215f, 0.07f, 0.085f, 0.085f, 0.34f, pitch: -32f, yaw: -10f);
        kit.Box(Skin, x - 0.002f, y - 0.12f, -0.402f, 0.058f, 0.078f, 0.066f);
        kit.ForeArm(x - 0.1f, y - 0.215f, -0.22f);
        return kit.Finish(new Vector3(x, y, -0.84f), new Vector3(0.17f, -0.13f, -0.3f), twoHanded: true);
    }
    /// <summary>The suitcase as anybody carries one: hanging from the hand, seen from above at the edge of the view.</summary>
    private static GunModel Suitcase()
    {
        Kit kit = new();
        Case(kit, 0f, -0.23f, -0.06f, 0f);
        kit.Box(Skin, 0.002f, -0.012f, -0.06f, 0.05f, 0.05f, 0.09f);
        kit.Box(Sleeve, 0.12f, -0.012f, 0.09f, 0.07f, 0.07f, 0.36f, yaw: 38f);
        return kit.Finish(new Vector3(0f, -0.2f, -0.34f), new Vector3(0.24f, -0.13f, -0.66f), twoHanded: false);
    }

    /// <summary>The suitcase open: held level against the hip with a hand under it, the end flap down and the barrel showing.</summary>
    private static GunModel SuitcaseGun()
    {
        Kit kit = new();
        Case(kit, 0f, -0.02f, -0.12f, 0f);
        kit.Box(Black, 0f, 0.06f, -0.366f, 0.09f, 0.12f, 0.008f);
        kit.Box(Leather, 0f, -0.02f, -0.4f, 0.1f, 0.008f, 0.08f, pitch: 18f);

        // High in the case, where it can be seen from above, and well out of it.
        kit.Box(Steel, 0f, 0.092f, -0.43f, 0.04f, 0.04f, 0.14f);
        kit.Box(Black, 0f, 0.092f, -0.53f, 0.024f, 0.024f, 0.08f);
        kit.Box(Steel, 0f, 0.12f, -0.49f, 0.006f, 0.018f, 0.012f);
        kit.Box(Skin, 0.075f, 0.05f, 0.02f, 0.05f, 0.09f, 0.08f);
        kit.Box(Sleeve, 0.1f, 0.0f, 0.2f, 0.08f, 0.08f, 0.32f, pitch: -16f, yaw: -4f);
        kit.ForeHand(-0.2f);
        return kit.Finish(new Vector3(0f, 0.092f, -0.58f), new Vector3(0.18f, -0.27f, -0.42f), twoHanded: true);
    }

    /// <summary>The case itself: leather, steel corners, two straps and a handle along the top.</summary>
    private static void Case(Kit kit, float x, float y, float z, float pitch)
    {
        kit.Box(Leather, x, y, z, 0.13f, 0.3f, 0.48f, pitch);
        kit.Box(Black, x, y + 0.152f, z, 0.132f, 0.004f, 0.482f, pitch);
        kit.Box(Tin, x, y, z - 0.15f, 0.136f, 0.306f, 0.026f, pitch);
        kit.Box(Tin, x, y, z + 0.15f, 0.136f, 0.306f, 0.026f, pitch);
        kit.Box(Bright, x, y + 0.156f, z - 0.15f, 0.05f, 0.006f, 0.034f, pitch);
        kit.Box(Bright, x, y + 0.156f, z + 0.15f, 0.05f, 0.006f, 0.034f, pitch);
        kit.Box(Black, x, y + 0.19f, z, 0.022f, 0.014f, 0.14f, pitch);
        kit.Box(Black, x, y + 0.17f, z - 0.065f, 0.02f, 0.034f, 0.012f, pitch);
        kit.Box(Black, x, y + 0.17f, z + 0.065f, 0.02f, 0.034f, 0.012f, pitch);
    }

    /// <summary>
    /// The scanner (R51): a grey box like a pocket radio, tipped so its little green screen faces whoever holds it, with a
    /// stub of an aerial, a lens at the front and three keys. Nothing about it looks like a gun: that is the point of it.
    /// </summary>
    private static GunModel Scanner()
    {
        Kit kit = new();

        // Each thing on its face is stood on the slope: up it by so much, and out from it by half its own thickness.
        kit.Box(Steel, 0f, 0.03f, -0.05f, 0.07f, 0.028f, 0.13f, pitch: 32f);
        kit.Box(Black, 0f, 0.0545f, -0.0608f, 0.056f, 0.004f, 0.062f, pitch: 32f);
        kit.Box("hud_green_glow", 0f, 0.0561f, -0.0597f, 0.046f, 0.003f, 0.05f, pitch: 32f);
        foreach (float x in new[] { -0.02f, 0f, 0.02f })
        {
            kit.Box(Black, x, 0.0224f, -0.0076f, 0.012f, 0.006f, 0.012f, pitch: 32f);
        }

        kit.Box(Black, 0f, 0.066f, -0.1077f, 0.034f, 0.022f, 0.014f, pitch: 32f);
        kit.Box(Bright, 0f, 0.0708f, -0.1153f, 0.016f, 0.012f, 0.006f, pitch: 32f);
        kit.Box(Black, 0.026f, 0.105f, -0.1f, 0.005f, 0.08f, 0.005f);
        kit.Box(Skin, 0.004f, -0.022f, 0.0f, 0.08f, 0.034f, 0.09f);
        kit.Box(Skin, 0.05f, 0.012f, -0.02f, 0.014f, 0.05f, 0.05f);
        kit.Box(Sleeve, 0.03f, -0.1f, 0.2f, 0.08f, 0.08f, 0.36f, pitch: -24f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.07f, -0.15f), new Vector3(0.14f, -0.15f, -0.32f), twoHanded: false);
    }

    /// <summary>A dog biscuit: a flat bar with a knob at each corner, held up between finger and thumb (R49).</summary>
    private static GunModel Biscuit()
    {
        Kit kit = new();
        const string Baked = "biscuit";
        kit.Box(Baked, 0f, 0.04f, -0.03f, 0.1f, 0.036f, 0.016f);
        foreach (float x in new[] { -0.052f, 0.052f })
        {
            kit.Box(Baked, x, 0.058f, -0.03f, 0.034f, 0.03f, 0.0165f);
            kit.Box(Baked, x, 0.022f, -0.03f, 0.034f, 0.03f, 0.0165f);
        }

        Palm(kit);
        return kit.Finish(new Vector3(0f, 0.04f, -0.08f), new Vector3(0.15f, -0.14f, -0.32f), twoHanded: false);
    }

    /// <summary>A canister with a lever, a ring and a coloured band: bright and pierced for the flashbang, black for the stun grenade.</summary>
    private static GunModel Canister(string body, string band, bool holes)
    {
        Kit kit = new();
        kit.Box(body, 0f, 0.035f, -0.02f, 0.046f, 0.12f, 0.034f);
        kit.Box(body, 0f, 0.035f, -0.02f, 0.034f, 0.12f, 0.046f);
        kit.Box(band, 0f, holes ? 0.03f : 0.062f, -0.02f, 0.049f, 0.02f, 0.049f);
        if (holes)
        {
            foreach (float y in new[] { 0.0f, 0.058f, 0.08f })
            {
                kit.Box(Black, 0f, y, -0.044f, 0.01f, 0.01f, 0.003f);
                kit.Box(Black, -0.024f, y, -0.02f, 0.003f, 0.01f, 0.01f);
            }
        }

        kit.Box(Steel, 0f, 0.104f, -0.02f, 0.022f, 0.022f, 0.022f);
        kit.Box(Steel, 0.026f, 0.075f, -0.02f, 0.006f, 0.08f, 0.014f, pitch: 0f);
        kit.Box(Bright, -0.022f, 0.108f, -0.02f, 0.024f, 0.004f, 0.024f);
        Palm(kit);
        return kit.Finish(new Vector3(0f, 0.04f, -0.08f), new Vector3(0.15f, -0.14f, -0.32f), twoHanded: false);
    }

    /// <summary>The smoke bomb: a round of papier-mâché the size of an apple, with a cap to strike.</summary>
    private static GunModel SmokeBomb()
    {
        Kit kit = new();
        const string Shell = "cloth_white";
        kit.Box(Shell, 0f, 0.03f, -0.02f, 0.07f, 0.046f, 0.046f);
        kit.Box(Shell, 0f, 0.03f, -0.02f, 0.046f, 0.07f, 0.046f);
        kit.Box(Shell, 0f, 0.03f, -0.02f, 0.046f, 0.046f, 0.07f);
        kit.Box(Shell, 0f, 0.03f, -0.02f, 0.06f, 0.06f, 0.06f);
        kit.Box(Black, 0f, 0.03f, -0.02f, 0.072f, 0.01f, 0.05f);
        kit.Box(Tin, 0f, 0.074f, -0.02f, 0.02f, 0.02f, 0.02f);
        Palm(kit);
        return kit.Finish(new Vector3(0f, 0.04f, -0.08f), new Vector3(0.15f, -0.13f, -0.3f), twoHanded: false);
    }

    /// <summary>Quill's coconut: a husk that fills the hand, with three eyes at one end, one of which is a push-button.</summary>
    private static GunModel Coconut()
    {
        Kit kit = new();
        kit.Box("bark", 0f, 0.035f, -0.02f, 0.1f, 0.066f, 0.066f);
        kit.Box("bark", 0f, 0.035f, -0.02f, 0.066f, 0.1f, 0.066f);
        kit.Box("bark", 0f, 0.035f, -0.02f, 0.066f, 0.066f, 0.1f);
        kit.Box("bark", 0f, 0.035f, -0.02f, 0.086f, 0.086f, 0.086f);
        kit.Box(Black, -0.012f, 0.084f, -0.012f, 0.012f, 0.006f, 0.012f);
        kit.Box(Black, 0.012f, 0.084f, -0.012f, 0.012f, 0.006f, 0.012f);
        kit.Box("button_red", 0f, 0.086f, -0.032f, 0.014f, 0.01f, 0.014f);
        Palm(kit);
        return kit.Finish(new Vector3(0f, 0.04f, -0.08f), new Vector3(0.15f, -0.14f, -0.32f), twoHanded: false);
    }

    /// <summary>The trip bomb, plate towards the wall: a grey box with a lens to one side, a lamp and two studs.</summary>
    private static GunModel TripBomb()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.05f, -0.05f, 0.13f, 0.085f, 0.04f);
        kit.Box(Black, 0f, 0.05f, -0.075f, 0.15f, 0.1f, 0.008f);
        kit.Box(Black, -0.036f, 0.05f, -0.026f, 0.034f, 0.034f, 0.014f);
        kit.Box(Bright, -0.036f, 0.05f, -0.018f, 0.016f, 0.016f, 0.004f);
        kit.Box(Tin, 0.034f, 0.066f, -0.027f, 0.04f, 0.026f, 0.006f);
        kit.Box("brass", 0.026f, 0.034f, -0.026f, 0.012f, 0.012f, 0.012f);
        kit.Box("brass", 0.046f, 0.034f, -0.026f, 0.012f, 0.012f, 0.012f);
        kit.Box(Skin, 0.06f, 0.02f, -0.04f, 0.04f, 0.06f, 0.06f);
        kit.Box(Skin, 0.01f, 0f, -0.045f, 0.1f, 0.03f, 0.05f);
        kit.Box(Sleeve, 0.06f, -0.08f, 0.17f, 0.08f, 0.08f, 0.36f, pitch: -22f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.05f, -0.09f), new Vector3(0.12f, -0.15f, -0.4f), twoHanded: false);
    }

    /// <summary>The hand under something thrown, and its sleeve: the grenade's.</summary>
    private static void Palm(Kit kit)
    {
        kit.Box(Skin, 0.004f, -0.035f, 0f, 0.07f, 0.03f, 0.09f);
        kit.Box(Skin, 0.034f, -0.01f, -0.02f, 0.014f, 0.05f, 0.05f);
        kit.Box(Sleeve, 0.03f, -0.115f, 0.2f, 0.08f, 0.08f, 0.36f, pitch: -24f, yaw: -6f);
    }
}
