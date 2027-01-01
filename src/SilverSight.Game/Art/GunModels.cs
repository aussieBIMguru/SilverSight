using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Art;

/// <summary>A gun as it is drawn in the player's hands.</summary>
/// <param name="Parts">Its triangles, grouped by texture name.</param>
/// <param name="Muzzle">The end of the barrel, in the gun's own space: where the flash appears.</param>
/// <param name="Rest">Where the gun sits in view from the hip: X right, Y up, −Z into the screen, in metres.</param>
/// <param name="TwoHanded">Whether a second hand holds the fore-end.</param>
public sealed record GunModel(
    IReadOnlyList<(string Texture, MeshBuilder Builder)> Parts, Vector3 Muzzle, Vector3 Rest, bool TwoHanded);

/// <summary>
/// The four guns, built from boxes in code. Shapes are our own: they suggest a type (pocket pistol, silenced
/// service pistol, assault rifle, scoped bolt rifle) without copying any real or fictional weapon. In a
/// gun's own space the barrel points along −Z, +Y is up and the origin is where the hand grips.
/// </summary>
public static partial class GunModels
{
    private const string Steel = "gun_steel";
    private const string Black = "gun_black";
    private const string Wood = "gun_wood";
    private const string Skin = "skin";
    private const string Sleeve = "cloth_grey";

    /// <summary>Metres per texture repeat on gun parts: small, so the grain reads at arm's length.</summary>
    private const float TextureMetres = 0.12f;

    /// <summary>
    /// A weapon as it lies in the world to be picked up: the same model as in the hand, without the hand
    /// and sleeve (R35: a gun to pick up looks like that gun).
    /// </summary>
    public static IReadOnlyList<(string Texture, MeshBuilder Builder)> BuildLoose(string weaponId) =>
        [.. Build(weaponId).Parts.Where(part => part.Texture is not (Skin or Sleeve))];

    /// <summary>Builds the model for a weapon id; an unknown id gets the first pistol.</summary>
    public static GunModel Build(string weaponId) => weaponId switch
    {
        "halden_s" => HaldenS(),
        "kolt_varga_74" => KoltVarga74(),
        "longacre" => Longacre(quiet: false),
        "longacre_s" => Longacre(quiet: true),
        "krieg" => Krieg(quiet: false),
        "krieg_s" => Krieg(quiet: true),
        "opus_magnum" => OpusMagnum(),
        "harrow12" => Harrow12(),
        "knife" => Knife(),
        "grenade" => Grenade(),
        "kettle" => Kettle(),
        "camera" => Camera(),
        "cricket" => Cricket(),
        "nightcap" => Nightcap(),
        "blinker" => Blinker(),
        "detonator" => Detonator(),
        _ => BuildActTwo(weaponId) ?? BuildActThree(weaponId) ?? Wren9(),
    };

    /// <summary>The pump shotgun: a fat barrel over a tube, a wooden slide under the left hand, a plain stock.</summary>
    private static GunModel Harrow12()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.025f, -0.08f, 0.046f, 0.062f, 0.28f);
        kit.Box(Steel, 0f, 0.04f, -0.5f, 0.03f, 0.03f, 0.58f);
        kit.Box(Black, 0f, 0.008f, -0.44f, 0.026f, 0.026f, 0.44f);
        kit.Box(Steel, 0f, 0.06f, -0.77f, 0.008f, 0.012f, 0.012f);
        kit.Box(Wood, 0f, 0.006f, -0.4f, 0.05f, 0.046f, 0.17f);
        kit.Box(Wood, 0f, -0.005f, 0.2f, 0.042f, 0.095f, 0.3f, pitch: -7f);
        kit.Box(Wood, 0f, -0.058f, 0.02f, 0.034f, 0.085f, 0.042f, pitch: -18f);
        kit.GripHand();
        kit.ForeHand(-0.4f);
        return kit.Finish(new Vector3(0f, 0.04f, -0.8f), new Vector3(0.12f, -0.135f, -0.2f), twoHanded: true);
    }

    /// <summary>The knife, point forward in the fist: a short grip, a guard, and a blade with a clipped tip.</summary>
    private static GunModel Knife()
    {
        Kit kit = new();
        kit.Box(Black, 0f, -0.02f, 0.01f, 0.026f, 0.034f, 0.11f);
        kit.Box(Steel, 0f, -0.02f, -0.052f, 0.05f, 0.012f, 0.012f);
        kit.Box(Steel, 0f, -0.02f, -0.14f, 0.005f, 0.032f, 0.17f);
        kit.Box(Steel, 0f, -0.014f, -0.235f, 0.005f, 0.02f, 0.03f, pitch: -18f);
        kit.Box(Skin, 0.004f, -0.03f, 0.012f, 0.052f, 0.06f, 0.07f);
        kit.Box(Sleeve, 0.03f, -0.105f, 0.2f, 0.08f, 0.08f, 0.36f, pitch: -24f, yaw: -6f);
        return kit.Finish(new Vector3(0f, -0.02f, -0.25f), new Vector3(0.14f, -0.12f, -0.3f), twoHanded: false);
    }

    /// <summary>The Travelling Kettle, held by its handle: a squat steel body, a lid with a knob, and a spout pointing the way it will go.</summary>
    private static GunModel Kettle()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.02f, -0.1f, 0.13f, 0.11f, 0.13f);
        kit.Box(Steel, 0f, 0.085f, -0.1f, 0.1f, 0.02f, 0.1f);
        kit.Box(Black, 0f, 0.105f, -0.1f, 0.03f, 0.025f, 0.03f);
        kit.Box(Steel, 0f, 0.045f, -0.2f, 0.028f, 0.028f, 0.1f, pitch: 28f);
        kit.Box(Black, 0f, 0.05f, 0f, 0.02f, 0.1f, 0.02f);
        kit.Box(Black, 0f, 0.1f, -0.04f, 0.02f, 0.02f, 0.1f);
        kit.Box(Skin, 0.004f, 0.045f, 0.004f, 0.052f, 0.07f, 0.06f);
        kit.Box(Sleeve, 0.03f, -0.05f, 0.2f, 0.08f, 0.08f, 0.36f, pitch: -16f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.07f, -0.26f), new Vector3(0.16f, -0.16f, -0.32f), twoHanded: false);
    }

    /// <summary>The Clockwork Cricket on the open palm: a tin body the size of a matchbox, two bent legs, and a butterfly key in its back.</summary>
    private static GunModel Cricket()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.03f, -0.04f, 0.05f, 0.03f, 0.08f);
        kit.Box(Black, 0f, 0.05f, -0.07f, 0.03f, 0.012f, 0.02f);
        kit.Box(Black, 0.03f, 0.02f, -0.02f, 0.008f, 0.03f, 0.05f, pitch: 30f);
        kit.Box(Black, -0.03f, 0.02f, -0.02f, 0.008f, 0.03f, 0.05f, pitch: 30f);
        kit.Box(Steel, 0f, 0.065f, -0.02f, 0.006f, 0.03f, 0.006f);
        kit.Box(Steel, 0f, 0.085f, -0.02f, 0.035f, 0.02f, 0.006f);
        kit.Box(Skin, 0.004f, -0.005f, -0.01f, 0.075f, 0.03f, 0.1f);
        kit.Box(Sleeve, 0.03f, -0.085f, 0.2f, 0.08f, 0.08f, 0.36f, pitch: -22f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.03f, -0.09f), new Vector3(0.15f, -0.14f, -0.36f), twoHanded: false);
    }

    /// <summary>The Nightcap, held like a pocket telephone: a long dark body, an earpiece, a short aerial, a grid of keys, two bright studs at the business end.</summary>
    private static GunModel Nightcap()
    {
        Kit kit = new();
        kit.Box(Black, 0f, 0.05f, -0.06f, 0.05f, 0.14f, 0.028f);
        kit.Box(Steel, 0f, 0.1f, -0.076f, 0.032f, 0.02f, 0.006f);
        kit.Box(Steel, 0f, 0.035f, -0.076f, 0.034f, 0.06f, 0.004f);
        kit.Box(Steel, 0.018f, 0.15f, -0.055f, 0.006f, 0.07f, 0.006f);
        kit.Box(Steel, -0.012f, 0.125f, -0.062f, 0.006f, 0.012f, 0.006f);
        kit.Box(Steel, 0.004f, 0.125f, -0.062f, 0.006f, 0.012f, 0.006f);
        kit.Box(Skin, 0.004f, 0f, -0.045f, 0.07f, 0.06f, 0.05f);
        kit.Box(Sleeve, 0.03f, -0.09f, 0.18f, 0.08f, 0.08f, 0.36f, pitch: -22f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.12f, -0.09f), new Vector3(0.15f, -0.17f, -0.4f), twoHanded: false);
    }

    /// <summary>The Blinker, held like a pager: a squat grey box with a clip, a strip of window and one button.</summary>
    private static GunModel Blinker()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.04f, -0.05f, 0.085f, 0.055f, 0.026f);
        kit.Box(Black, 0f, 0.052f, -0.065f, 0.06f, 0.018f, 0.004f);
        kit.Box(Black, 0.028f, 0.026f, -0.065f, 0.014f, 0.014f, 0.006f);
        kit.Box(Black, 0f, 0.07f, -0.04f, 0.05f, 0.008f, 0.01f);
        kit.Box(Skin, 0.004f, -0.005f, -0.035f, 0.07f, 0.045f, 0.05f);
        kit.Box(Sleeve, 0.03f, -0.09f, 0.18f, 0.08f, 0.08f, 0.36f, pitch: -22f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.04f, -0.09f), new Vector3(0.15f, -0.15f, -0.42f), twoHanded: false);
    }

    /// <summary>The detonator, held in the fist: a dark box, a steel guard over its switch, a short aerial.</summary>
    private static GunModel Detonator()
    {
        Kit kit = new();
        kit.Box(Black, 0f, 0.05f, -0.05f, 0.06f, 0.1f, 0.035f);
        kit.Box(Steel, 0f, 0.105f, -0.05f, 0.03f, 0.014f, 0.03f);
        kit.Box(Steel, 0f, 0.075f, -0.07f, 0.02f, 0.03f, 0.006f);
        kit.Box(Steel, 0.022f, 0.15f, -0.045f, 0.005f, 0.09f, 0.005f);
        kit.Box(Skin, 0.004f, 0f, -0.04f, 0.075f, 0.06f, 0.055f);
        kit.Box(Sleeve, 0.03f, -0.09f, 0.18f, 0.08f, 0.08f, 0.36f, pitch: -22f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.11f, -0.09f), new Vector3(0.15f, -0.16f, -0.4f), twoHanded: false);
    }

    /// <summary>A miniature camera held up in the fingers: a flat black body, a lens, a winder and a wrist cord.</summary>
    private static GunModel Camera()
    {
        Kit kit = new();
        kit.Box(Black, 0f, 0.04f, -0.05f, 0.11f, 0.05f, 0.03f);
        kit.Box(Steel, 0f, 0.04f, -0.072f, 0.034f, 0.034f, 0.02f);
        kit.Box(Steel, 0.04f, 0.07f, -0.05f, 0.02f, 0.012f, 0.02f);
        kit.Box(Steel, -0.035f, 0.068f, -0.05f, 0.03f, 0.008f, 0.012f);
        kit.Box(Skin, 0.004f, -0.005f, -0.035f, 0.07f, 0.045f, 0.05f);
        kit.Box(Sleeve, 0.03f, -0.09f, 0.18f, 0.08f, 0.08f, 0.36f, pitch: -22f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.04f, -0.09f), new Vector3(0.15f, -0.15f, -0.42f), twoHanded: false);
    }

    /// <summary>A grenade in the open hand: a ribbed body, a neck and a lever.</summary>
    private static GunModel Grenade()
    {
        Kit kit = new();
        kit.Box(Black, 0f, 0.01f, -0.02f, 0.06f, 0.075f, 0.06f);
        kit.Box(Black, 0f, 0.01f, -0.02f, 0.068f, 0.02f, 0.068f);
        kit.Box(Steel, 0f, 0.058f, -0.02f, 0.026f, 0.024f, 0.026f);
        kit.Box(Steel, 0.02f, 0.045f, -0.02f, 0.008f, 0.07f, 0.02f, pitch: 0f);
        kit.Box(Skin, 0.004f, -0.035f, 0f, 0.07f, 0.03f, 0.09f);
        kit.Box(Sleeve, 0.03f, -0.115f, 0.2f, 0.08f, 0.08f, 0.36f, pitch: -24f, yaw: -6f);
        return kit.Finish(new Vector3(0f, 0.02f, -0.08f), new Vector3(0.15f, -0.13f, -0.3f), twoHanded: false);
    }

    private static GunModel Wren9(bool quiet = false)
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.02f, -0.07f, 0.028f, 0.034f, 0.17f);
        kit.Box(Steel, 0f, 0.02f, -0.163f, 0.014f, 0.014f, 0.02f);
        kit.Box(Steel, 0f, 0.041f, -0.145f, 0.004f, 0.008f, 0.012f);
        kit.Box(Steel, 0f, 0.041f, 0.005f, 0.014f, 0.007f, 0.01f);
        kit.Box(Black, 0f, -0.045f, 0.008f, 0.026f, 0.085f, 0.042f, pitch: -14f);
        kit.Box(Black, 0f, -0.014f, -0.045f, 0.008f, 0.022f, 0.045f);
        if (quiet)
        {
            // Slimmer than the Halden's, and nearly as long as the gun it is on.
            kit.Box(Black, 0f, 0.02f, -0.245f, 0.029f, 0.029f, 0.15f);
            kit.Box(Steel, 0f, 0.02f, -0.172f, 0.025f, 0.025f, 0.01f);
        }

        kit.GripHand();
        return kit.Finish(new Vector3(0f, 0.02f, quiet ? -0.325f : -0.18f), new Vector3(0.13f, -0.125f, -0.3f), twoHanded: false);
    }

    private static GunModel HaldenS()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.024f, -0.085f, 0.03f, 0.036f, 0.2f);
        kit.Box(Black, 0f, 0f, -0.07f, 0.028f, 0.014f, 0.15f);
        kit.Box(Black, 0f, -0.055f, 0.012f, 0.03f, 0.095f, 0.048f, pitch: -12f);
        kit.Box(Black, 0f, -0.018f, -0.05f, 0.008f, 0.022f, 0.05f);

        // The suppressor: fatter than the barrel, longer than the grip.
        kit.Box(Black, 0f, 0.024f, -0.275f, 0.036f, 0.036f, 0.18f);
        kit.Box(Steel, 0f, 0.024f, -0.187f, 0.03f, 0.03f, 0.012f);
        kit.GripHand();
        return kit.Finish(new Vector3(0f, 0.024f, -0.37f), new Vector3(0.13f, -0.13f, -0.28f), twoHanded: false);
    }

    private static GunModel KoltVarga74()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.02f, -0.1f, 0.045f, 0.06f, 0.3f);
        kit.Box(Steel, 0f, 0.03f, -0.48f, 0.018f, 0.018f, 0.46f);
        kit.Box(Steel, 0f, 0.052f, -0.36f, 0.016f, 0.016f, 0.2f);
        kit.Box(Steel, 0f, 0.06f, -0.66f, 0.006f, 0.05f, 0.012f);
        kit.Box(Steel, 0f, 0.058f, -0.02f, 0.02f, 0.016f, 0.03f);

        // The curved magazine, as two boxes at a growing angle.
        kit.Box(Steel, 0f, -0.07f, -0.135f, 0.03f, 0.12f, 0.06f, pitch: 16f);
        kit.Box(Steel, 0f, -0.165f, -0.175f, 0.03f, 0.1f, 0.055f, pitch: 34f);

        kit.Box(Wood, 0f, 0.022f, -0.36f, 0.05f, 0.05f, 0.22f);
        kit.Box(Wood, 0f, -0.005f, 0.2f, 0.04f, 0.09f, 0.3f, pitch: -6f);
        kit.Box(Wood, 0f, -0.06f, 0.02f, 0.032f, 0.09f, 0.04f, pitch: -18f);
        kit.GripHand();
        kit.ForeHand(-0.36f);
        return kit.Finish(new Vector3(0f, 0.03f, -0.72f), new Vector3(0.12f, -0.13f, -0.2f), twoHanded: true);
    }

    /// <summary>
    /// The Krieg SMG: a short square receiver, a stubby barrel in a ventilated jacket, a straight
    /// magazine ahead of the grip and a wire stock folded along the side. Nothing on it is wood. Silenced,
    /// a fat tube as long again as the gun's front half.
    /// </summary>
    private static GunModel Krieg(bool quiet)
    {
        Kit kit = new();
        kit.Box(Black, 0f, 0.025f, -0.09f, 0.044f, 0.058f, 0.26f);
        kit.Box(Steel, 0f, 0.06f, -0.09f, 0.012f, 0.012f, 0.2f);
        kit.Box(Steel, 0f, 0.068f, -0.2f, 0.006f, 0.018f, 0.012f);
        kit.Box(Steel, 0f, 0.066f, 0.02f, 0.02f, 0.014f, 0.016f);

        // The barrel jacket, and the muzzle showing past it.
        kit.Box(Steel, 0f, 0.028f, -0.28f, 0.034f, 0.034f, 0.13f);
        kit.Box(Black, 0f, 0.028f, -0.36f, 0.018f, 0.018f, 0.04f);

        // A straight magazine, well forward of the grip: what tells it from the rifle at a glance.
        kit.Box(Steel, 0f, -0.085f, -0.15f, 0.026f, 0.17f, 0.04f, pitch: 4f);

        // The cocking handle on the left, and the wire stock folded forward along the right side.
        kit.Box(Steel, -0.03f, 0.04f, -0.14f, 0.02f, 0.01f, 0.014f);
        kit.Box(Steel, 0.026f, 0.03f, -0.02f, 0.006f, 0.008f, 0.3f);
        kit.Box(Steel, 0.026f, 0.005f, -0.17f, 0.006f, 0.06f, 0.008f);
        kit.Box(Black, 0f, -0.05f, 0.016f, 0.03f, 0.09f, 0.044f, pitch: -14f);
        float muzzle = -0.38f;
        if (quiet)
        {
            kit.Box(Black, 0f, 0.028f, -0.5f, 0.044f, 0.044f, 0.26f);
            kit.Box(Steel, 0f, 0.028f, -0.372f, 0.036f, 0.036f, 0.012f);
            muzzle = -0.63f;
        }

        kit.GripHand();
        kit.ForeHand(-0.27f);
        return kit.Finish(new Vector3(0f, 0.028f, muzzle), new Vector3(0.12f, -0.13f, -0.22f), twoHanded: true);
    }

    /// <summary>
    /// The Opus Magnum (Gavin: "silver gun with barrel and light brown stock"): a big nickel revolver. A
    /// long heavy barrel with a rib along the top and a lug under it, a fat cylinder, a hammer spur, and
    /// pale walnut grips that swell at the heel.
    /// </summary>
    private static GunModel OpusMagnum()
    {
        Kit kit = new();
        const string Silver = "gun_silver", Tan = "gun_tan";

        // Frame and top strap.
        kit.Box(Silver, 0f, 0.022f, -0.03f, 0.03f, 0.05f, 0.1f);
        kit.Box(Silver, 0f, 0.052f, -0.05f, 0.022f, 0.012f, 0.14f);

        // The cylinder, wider than the frame, in two crossed boxes so it reads as round.
        kit.Box(Silver, 0f, 0.022f, -0.07f, 0.052f, 0.04f, 0.066f);
        kit.Box(Silver, 0f, 0.022f, -0.07f, 0.04f, 0.052f, 0.066f);
        kit.Box(Steel, 0f, 0.022f, -0.07f, 0.054f, 0.012f, 0.05f);

        // The barrel, its rib and the lug beneath; a ramp front sight.
        kit.Box(Silver, 0f, 0.03f, -0.22f, 0.024f, 0.024f, 0.24f);
        kit.Box(Silver, 0f, 0.048f, -0.22f, 0.012f, 0.012f, 0.24f);
        kit.Box(Silver, 0f, 0.01f, -0.18f, 0.016f, 0.018f, 0.14f);
        kit.Box(Steel, 0f, 0.062f, -0.325f, 0.006f, 0.014f, 0.02f);
        kit.Box(Steel, 0f, 0.03f, -0.342f, 0.014f, 0.014f, 0.006f);

        // Hammer spur, trigger guard, and the grips.
        kit.Box(Steel, 0f, 0.058f, 0.03f, 0.01f, 0.022f, 0.02f, pitch: 30f);
        kit.Box(Silver, 0f, -0.016f, -0.045f, 0.008f, 0.024f, 0.05f);
        kit.Box(Tan, 0f, -0.04f, 0.022f, 0.032f, 0.07f, 0.046f, pitch: -16f);
        kit.Box(Tan, 0f, -0.085f, 0.04f, 0.036f, 0.04f, 0.056f, pitch: -16f);
        kit.GripHand();

        // Held a little higher and nearer the middle than the small pistol, so the pale grips show.
        return kit.Finish(new Vector3(0f, 0.03f, -0.35f), new Vector3(0.115f, -0.105f, -0.3f), twoHanded: false);
    }

    private static GunModel Longacre(bool quiet)
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.03f, -0.1f, 0.04f, 0.045f, 0.3f);
        kit.Box(Steel, 0f, 0.035f, -0.6f, 0.02f, 0.02f, 0.7f);
        kit.Box(Steel, 0.034f, 0.036f, -0.02f, 0.03f, 0.012f, 0.012f);
        kit.Box(Steel, 0f, -0.045f, -0.1f, 0.03f, 0.05f, 0.07f);

        kit.Box(Black, 0f, -0.005f, 0.22f, 0.045f, 0.1f, 0.34f, pitch: -5f);
        kit.Box(Black, 0f, 0.005f, -0.33f, 0.048f, 0.04f, 0.3f);
        kit.Box(Black, 0f, -0.055f, 0.03f, 0.034f, 0.08f, 0.04f, pitch: -20f);

        // The scope: a tube with a wider bell at each end, on two mounts.
        kit.Box(Black, 0f, 0.088f, -0.1f, 0.034f, 0.034f, 0.3f);
        kit.Box(Black, 0f, 0.088f, -0.27f, 0.046f, 0.046f, 0.05f);
        kit.Box(Black, 0f, 0.088f, 0.06f, 0.042f, 0.042f, 0.04f);
        kit.Box(Steel, 0f, 0.062f, -0.18f, 0.016f, 0.02f, 0.02f);
        kit.Box(Steel, 0f, 0.062f, -0.02f, 0.016f, 0.02f, 0.02f);
        if (quiet)
        {
            // The silencer (SHIPYARD's dead drop): until R35 this rifle was drawn as the small pistol.
            kit.Box(Black, 0f, 0.035f, -1.06f, 0.04f, 0.04f, 0.26f);
        }

        kit.GripHand();
        kit.ForeHand(-0.33f);
        return kit.Finish(new Vector3(0f, 0.035f, quiet ? -1.2f : -0.96f), new Vector3(0.12f, -0.135f, -0.18f), twoHanded: true);
    }

    /// <summary>Collects boxes by texture while a gun is put together.</summary>
    private sealed class Kit
    {
        private readonly Dictionary<string, MeshBuilder> _builders = [];
        private bool _twoHands;

        /// <summary>Adds a box by its middle and size, optionally tipped about its own middle.</summary>
        public void Box(string texture, float x, float y, float z, float width, float height, float length, float pitch = 0f, float yaw = 0f, float roll = 0f)
        {
            if (!_builders.TryGetValue(texture, out MeshBuilder? builder))
            {
                builder = new MeshBuilder();
                _builders[texture] = builder;
            }

            int first = builder.VertexCount;
            Vector3 half = new(width / 2f, height / 2f, length / 2f);
            builder.AddBox(-half, half, Color.White, TextureMetres);
            builder.TransformFrom(first,
                Matrix.CreateRotationZ(MathHelper.ToRadians(roll)) * Matrix.CreateRotationX(MathHelper.ToRadians(pitch)) * Matrix.CreateRotationY(MathHelper.ToRadians(yaw)) *
                Matrix.CreateTranslation(x, y, z));
        }

        /// <summary>A round bar lying along the gun: four boxes through one another make its eight sides.</summary>
        public void Tube(string texture, float x, float y, float z0, float z1, float radius)
        {
            const float side = 0.8284f;
            for (int i = 0; i < 4; i++)
            {
                Box(texture, x, y, (z0 + z1) / 2f, radius * 2f, radius * side, z1 - z0, roll: i * 45f);
            }
        }

        /// <summary>The sleeve of a left arm that comes across from below to a grip well out in front.</summary>
        public void ForeArm(float x, float y, float z)
        {
            _twoHands = true;
            Box(Sleeve, x, y, z, 0.085f, 0.085f, 0.44f, pitch: -26f, yaw: 24f);
        }

        /// <summary>The right hand on the grip, and its sleeve running back out of view.</summary>
        public void GripHand()
        {
            Box(Skin, 0.004f, -0.05f, 0.012f, 0.05f, 0.07f, 0.062f, pitch: -12f);
            Box(Sleeve, 0.03f, -0.125f, 0.2f, 0.08f, 0.08f, 0.36f, pitch: -24f, yaw: -6f);
        }

        /// <summary>The left hand under the fore-end, and its sleeve.</summary>
        public void ForeHand(float z)
        {
            _twoHands = true;
            Box(Skin, -0.012f, -0.02f, z, 0.06f, 0.04f, 0.09f);
            Box(Sleeve, -0.1f, -0.115f, z + 0.2f, 0.08f, 0.08f, 0.42f, pitch: -26f, yaw: 26f);
        }

        public GunModel Finish(Vector3 muzzle, Vector3 rest, bool twoHanded) =>
            new([.. _builders.Select(pair => (pair.Key, pair.Value))], muzzle, rest, twoHanded && _twoHands);
    }
}
