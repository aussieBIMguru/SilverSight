using Microsoft.Xna.Framework;

namespace SilverSight.Game.Art;

// Act Three's armoury in the hand (R62). First guesses, judged from stills.
public static partial class GunModels
{
    private static GunModel? BuildActThree(string weaponId) => weaponId switch
    {
        "lullaby" => DartPistol(),
        "narwhal" => HarpoonGun(),
        "thresher" => BeltGun(),
        "katana" => Katana(),
        "star" => ThrowingStar(),
        "pulse_disc" => PulseDisc(),
        "mockingbird" => Mockingbird(),
        "long_ear" => LongEar(),
        "wren9_s" => Wren9(quiet: true),
        _ => null,
    };

    /// <summary>The radio spoofer: a guard's own handset, with a second speaker strapped to it and a lit dial.</summary>
    private static GunModel Mockingbird()
    {
        Kit kit = new();
        kit.Box("paint_olive", 0f, 0.07f, -0.05f, 0.07f, 0.17f, 0.04f);
        kit.Box(Black, 0f, 0.1f, -0.073f, 0.05f, 0.05f, 0.006f);
        kit.Box("tank_cyan_glow", 0f, 0.045f, -0.073f, 0.036f, 0.016f, 0.006f);
        kit.Box(Black, 0.024f, 0.22f, -0.045f, 0.012f, 0.14f, 0.012f);
        kit.Box(Steel, -0.02f, 0.16f, -0.045f, 0.016f, 0.014f, 0.016f);
        kit.Box(Steel, -0.046f, 0.08f, -0.05f, 0.022f, 0.08f, 0.046f);
        Palm(kit);
        return kit.Finish(new Vector3(0f, 0.1f, -0.09f), new Vector3(0.16f, -0.17f, -0.4f), twoHanded: false);
    }

    /// <summary>The distance microphone: a shallow dish with its pick-up held out in front of it on a stalk, over a pistol grip.</summary>
    private static GunModel LongEar()
    {
        Kit kit = new();
        for (int i = 0; i < 4; i++)
        {
            kit.Box(Steel, 0f, 0.06f, -0.13f, 0.2f, 0.085f, 0.008f, roll: i * 45f);
            kit.Box(Black, 0f, 0.06f, -0.121f, 0.11f, 0.05f, 0.014f, roll: i * 45f);
        }

        kit.Box(Bright, 0f, 0.06f, -0.2f, 0.008f, 0.008f, 0.14f);
        kit.Box(Black, 0f, 0.06f, -0.28f, 0.026f, 0.026f, 0.034f);
        kit.Box(Black, 0f, 0.05f, -0.03f, 0.036f, 0.05f, 0.16f);
        kit.Box("button_red", 0f, 0.079f, 0.01f, 0.012f, 0.008f, 0.012f);
        kit.Box(Black, 0f, -0.02f, 0.02f, 0.028f, 0.1f, 0.036f, pitch: -16f);
        kit.GripHand();
        return kit.Finish(new Vector3(0f, 0.06f, -0.3f), new Vector3(0.17f, -0.17f, -0.3f), twoHanded: false);
    }

    /// <summary>The dart pistol: a long thin barrel over a gas bottle, a dart's red tail showing at the breech, and a slim grip.</summary>
    private static GunModel DartPistol()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.03f, -0.03f, 0.024f, 0.034f, 0.12f);
        kit.Box(Steel, 0f, 0.038f, -0.2f, 0.014f, 0.014f, 0.24f);
        kit.Tube(Bright, 0f, 0.012f, -0.24f, -0.09f, 0.013f);
        kit.Box("button_red", 0f, 0.052f, 0.02f, 0.01f, 0.01f, 0.03f);
        kit.Box(Black, 0f, 0.052f, -0.31f, 0.004f, 0.016f, 0.01f);
        kit.Box(Black, 0f, -0.014f, -0.04f, 0.007f, 0.022f, 0.044f);
        kit.Box(Black, 0f, -0.045f, 0.02f, 0.026f, 0.1f, 0.034f, pitch: -16f);
        kit.GripHand();
        return kit.Finish(new Vector3(0f, 0.038f, -0.33f), new Vector3(0.13f, -0.12f, -0.3f), twoHanded: false);
    }

    /// <summary>The harpoon gun: a yellow tube, a band of rubber down each side, and a barbed steel shaft standing well out of the front.</summary>
    private static GunModel HarpoonGun()
    {
        Kit kit = new();
        kit.Tube("cloth_yellow", 0f, 0.02f, -0.5f, 0.14f, 0.022f);
        kit.Box(Black, 0f, 0.02f, -0.5f, 0.06f, 0.05f, 0.03f);
        kit.Box(Black, -0.032f, 0.024f, -0.26f, 0.007f, 0.01f, 0.46f);
        kit.Box(Black, 0.032f, 0.024f, -0.26f, 0.007f, 0.01f, 0.46f);

        // The shaft, its point, and a barb laid back either side of it.
        kit.Box(Bright, 0f, 0.046f, -0.42f, 0.01f, 0.01f, 0.84f);
        kit.Box(Bright, 0f, 0.046f, -0.87f, 0.02f, 0.006f, 0.07f);
        kit.Box(Bright, -0.016f, 0.046f, -0.82f, 0.006f, 0.006f, 0.07f, yaw: -24f);
        kit.Box(Bright, 0.016f, 0.046f, -0.82f, 0.006f, 0.006f, 0.07f, yaw: 24f);
        kit.Box(Black, 0f, -0.045f, 0.02f, 0.03f, 0.1f, 0.038f, pitch: -16f);
        kit.Box(Black, 0f, -0.014f, -0.04f, 0.007f, 0.022f, 0.046f);
        kit.GripHand();
        kit.ForeHand(-0.34f);
        return kit.Finish(new Vector3(0f, 0.046f, -0.9f), new Vector3(0.13f, -0.14f, -0.24f), twoHanded: true);
    }

    /// <summary>The belt-fed gun: a long square receiver, a box under it with the belt coming up out of it, a heavy barrel and two folded legs.</summary>
    private static GunModel BeltGun()
    {
        Kit kit = new();
        kit.Box(Steel, 0f, 0.02f, -0.1f, 0.07f, 0.085f, 0.4f);
        kit.Box(Black, 0f, 0.07f, -0.14f, 0.062f, 0.02f, 0.2f);
        kit.Box(Steel, 0f, 0.03f, -0.52f, 0.03f, 0.03f, 0.46f);
        kit.Box(Black, 0f, 0.03f, -0.42f, 0.046f, 0.046f, 0.2f);
        kit.Box(Black, 0f, 0.03f, -0.77f, 0.036f, 0.036f, 0.06f);
        kit.Box(Steel, 0f, 0.064f, -0.72f, 0.006f, 0.04f, 0.012f);
        kit.Box(Black, 0f, 0.1f, -0.1f, 0.012f, 0.02f, 0.13f);

        // The box of rounds, and the belt over its lip into the near side.
        kit.Box("paint_olive", -0.03f, -0.085f, -0.13f, 0.1f, 0.11f, 0.15f);
        foreach (int i in new[] { 0, 1, 2, 3 })
        {
            kit.Box("brass", -0.072f + i * 0.006f, -0.02f + i * 0.018f, -0.13f, 0.05f, 0.01f, 0.07f, roll: -50f + i * 12f);
        }

        kit.Box(Black, -0.02f, -0.008f, -0.6f, 0.01f, 0.01f, 0.24f);
        kit.Box(Black, 0.02f, -0.008f, -0.6f, 0.01f, 0.01f, 0.24f);
        kit.Box(Black, 0f, -0.06f, 0.05f, 0.032f, 0.1f, 0.04f, pitch: -16f);
        kit.GripHand();
        kit.ForeHand(-0.36f);
        return kit.Finish(new Vector3(0f, 0.03f, -0.82f), new Vector3(0.14f, -0.17f, -0.2f), twoHanded: true);
    }

    /// <summary>The katana, held up and forward in both hands: a long blade with a little bend to it, a square guard, a bound grip.</summary>
    private static GunModel Katana()
    {
        Kit kit = new();
        const float lean = 52f;
        float up = MathF.Sin(MathHelper.ToRadians(lean)), on = MathF.Cos(MathHelper.ToRadians(lean));

        // So far along it from the guard, and so far back from its edge as it bends.
        void Along(string texture, float from, float length, float wide, float deep, float back = 0f, float turn = 0f)
        {
            float middle = from + length / 2f;
            kit.Box(texture, 0f, middle * up + back * on, -middle * on + back * up, wide, deep, length, pitch: lean + turn);
        }

        Along(Black, -0.25f, 0.24f, 0.028f, 0.034f);
        foreach (float at in new[] { -0.21f, -0.15f, -0.09f })
        {
            Along("cloth_red", at, 0.016f, 0.0295f, 0.0355f);
        }

        Along("brass", -0.008f, 0.012f, 0.07f, 0.074f);
        Along(Bright, 0.004f, 0.26f, 0.007f, 0.032f);
        Along(Bright, 0.255f, 0.24f, 0.0065f, 0.03f, 0.005f, 2f);
        Along(Bright, 0.485f, 0.2f, 0.006f, 0.027f, 0.017f, 5f);
        Along(Bright, 0.68f, 0.05f, 0.005f, 0.018f, 0.026f, 16f);
        kit.Box(Skin, 0.002f, -0.055f, 0.045f, 0.055f, 0.07f, 0.07f, pitch: lean);
        kit.Box(Skin, -0.002f, -0.14f, 0.105f, 0.055f, 0.07f, 0.07f, pitch: lean);
        kit.Box(Sleeve, 0.05f, -0.14f, 0.24f, 0.08f, 0.08f, 0.36f, pitch: -20f, yaw: -8f);
        kit.ForeArm(-0.1f, -0.25f, 0.22f);
        return kit.Finish(new Vector3(0f, 0.73f * up, -0.73f * on), new Vector3(0.15f, -0.2f, -0.5f), twoHanded: true);
    }

    /// <summary>A throwing star held out flat at arm's length, by one point between finger and thumb, the rest of it ahead of the hand: a hub and eight points.</summary>
    private static GunModel ThrowingStar()
    {
        Kit kit = new();
        const float ahead = -0.12f, high = 0.035f;
        for (int i = 0; i < 4; i++)
        {
            kit.Box(Bright, 0f, high, ahead, 0.15f, 0.005f, 0.016f, yaw: i * 45f);
        }

        kit.Box(Steel, 0f, high, ahead, 0.05f, 0.008f, 0.05f);
        kit.Box(Black, 0f, high, ahead, 0.016f, 0.01f, 0.016f);
        Palm(kit);
        return kit.Finish(new Vector3(0f, high, ahead - 0.07f), new Vector3(0.13f, -0.15f, -0.42f), twoHanded: false);
    }

    /// <summary>The pulse disc: a flat black puck with a ring of blue light and a switch.</summary>
    private static GunModel PulseDisc()
    {
        Kit kit = new();
        for (int i = 0; i < 4; i++)
        {
            kit.Box(Black, 0f, 0.02f, -0.03f, 0.12f, 0.024f, 0.05f, yaw: i * 45f);
            kit.Box("tank_cyan_glow", 0f, 0.034f, -0.03f, 0.09f, 0.006f, 0.036f, yaw: i * 45f);
        }

        kit.Box(Steel, 0f, 0.039f, -0.03f, 0.05f, 0.008f, 0.05f);
        kit.Box("button_red", 0f, 0.045f, -0.03f, 0.016f, 0.008f, 0.016f);
        Palm(kit);
        return kit.Finish(new Vector3(0f, 0.03f, -0.09f), new Vector3(0.15f, -0.13f, -0.34f), twoHanded: false);
    }
}
