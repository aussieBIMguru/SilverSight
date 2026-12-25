using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>Guns, the marks they leave, targets and the test bays' buttons.</summary>
internal static class EffectPainters
{
    /// <summary>Blued gun steel with a worn edge.</summary>
    public static Canvas GunSteel()
    {
        Rgba steel = C(0x3A3E46);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float sheen = y % 16 is 2 or 3 ? 1.5f : 1f;
            return Worn(steel, x, y, 32, 8, 70, 0.14f).Scaled(sheen);
        }).Quantise(Ramp(steel, 6, 0.7f, 1.6f));
    }

    /// <summary>Matt black grips and furniture, stippled.</summary>
    public static Canvas GunBlack()
    {
        Rgba black = C(0x1E2022);
        return new Canvas(32, 32)
            .Paint((x, y) => (x + y) % 4 == 0 ? black.Scaled(1.7f) : Worn(black, x, y, 32, 8, 71, 0.2f))
            .Quantise(Ramp(black, 4, 0.8f, 1.7f));
    }

    /// <summary>Oiled wood for stocks and handguards, grain running along the gun.</summary>
    public static Canvas GunWood()
    {
        Rgba wood = C(0x7A4A26);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float grain = Noise.Stretched(x, y, 32, 16, 2, 72) * 0.7f + Noise.Stretched(x, y, 32, 32, 4, 73) * 0.3f;
            return wood.Scaled(0.75f + grain * 0.5f);
        }).Quantise(Ramp(wood, 5, 0.7f, 1.3f));
    }

    /// <summary>Bright nickel plate for the Opus Magnum: pale, with a hard sheen line along it.</summary>
    public static Canvas GunSilver()
    {
        // Cool and a good deal darker than white, so it stands off a pale wall; the bright line and the
        // dark one under it are what say "polished metal" at this size.
        Rgba plate = C(0x7A8CA8);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float sheen = y % 16 is 3 or 4 ? 1.7f : y % 16 is 5 or 12 or 13 ? 0.6f : 1f;
            return Worn(plate, x, y, 32, 8, 74, 0.08f).Scaled(sheen);
        }).Quantise(Ramp(plate, 6, 0.5f, 1.7f));
    }

    /// <summary>Light brown grips for the Opus Magnum: pale walnut, grain running down the grip.</summary>
    public static Canvas GunTan()
    {
        Rgba wood = C(0xB98A56);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float grain = Noise.Stretched(x, y, 32, 16, 2, 75) * 0.7f + Noise.Stretched(x, y, 32, 32, 4, 76) * 0.3f;
            return wood.Scaled(0.8f + grain * 0.4f);
        }).Quantise(Ramp(wood, 5, 0.75f, 1.25f));
    }

    /// <summary>A muzzle flash: a ragged star, white hot in the middle, on nothing.</summary>
    public static Canvas MuzzleFlash()
    {
        Rgba white = C(0xFFF8D8), yellow = C(0xFFD050), orange = C(0xF08A20);
        return new Canvas(32, 32, Rgba.Clear).Paint((x, y) =>
        {
            float dx = x - 15.5f, dy = y - 15.5f;
            float distance = MathF.Sqrt(dx * dx + dy * dy);
            float angle = MathF.Atan2(dy, dx);

            // Six uneven spikes.
            float reach = 6f + 9f * MathF.Pow(MathF.Abs(MathF.Cos(angle * 3f)), 3f) + 2f * Noise.Hash((int)(angle * 5f + 20f), 0, 74);
            if (distance > reach)
            {
                return Rgba.Clear;
            }

            return distance < 4f ? white : distance < reach * 0.6f ? yellow : orange;
        }).Quantise([white, yellow, orange]);
    }

    /// <summary>A bullet strike on steel: a bright dished dent with a dark middle.</summary>
    public static Canvas DecalMetal() => Decal(C(0x16181A), C(0xC8CED2), C(0x6A7074), ragged: 0.15f, chips: 0, seed: 75);

    /// <summary>A bullet strike on concrete: a pale crater with chips thrown round it.</summary>
    public static Canvas DecalConcrete() => Decal(C(0x2A2A28), C(0x6E6E66), C(0xC4C2B4), ragged: 0.5f, chips: 9, seed: 76);

    /// <summary>A bullet strike on wood: a dark hole with pale splinters.</summary>
    public static Canvas DecalWood() => Decal(C(0x1C120A), C(0x4A3018), C(0xD0A870), ragged: 0.6f, chips: 5, seed: 77);

    /// <summary>A bullet strike on glass: a hole with cracks running out from it.</summary>
    public static Canvas DecalGlass()
    {
        Rgba hole = C(0x0C1418), crack = C(0xD8ECF0), frost = C(0x9CC0C8);
        Canvas canvas = new(32, 32, Rgba.Clear);
        for (int i = 0; i < 7; i++)
        {
            float angle = i * 0.9f + Noise.Hash(i, 0, 78);
            float length = 9f + 6f * Noise.Hash(i, 1, 78);
            for (float r = 2f; r < length; r += 0.5f)
            {
                canvas[(int)(16f + MathF.Cos(angle) * r), (int)(16f + MathF.Sin(angle) * r)] = crack;
            }
        }

        canvas.Disc(16f, 16f, 4.5f, frost).Disc(16f, 16f, 2.6f, hole);
        return canvas.Quantise([hole, crack, frost]);
    }

    /// <summary>The small red mark a shot leaves on a body (D-24): a blot, nothing more.</summary>
    public static Canvas HitMark()
    {
        Rgba red = C(0xA01818), dark = C(0x5A0C0C);
        return new Canvas(16, 16, Rgba.Clear).Paint((x, y) =>
        {
            float dx = x - 7.5f, dy = y - 7.5f;
            float distance = MathF.Sqrt(dx * dx + dy * dy) + 1.5f * Noise.Hash(x / 2, y / 2, 79);
            return distance > 6.5f ? Rgba.Clear : distance < 3f ? dark : red;
        }).Quantise([red, dark]);
    }

    /// <summary>A range target of our own: black and white chevrons closing on a red centre bar.</summary>
    public static Canvas TargetBoard()
    {
        Rgba paper = C(0xD8D4C0), ink = C(0x26262A), red = C(0xB8281E), edge = C(0x7A6A48);
        return new Canvas(64, 64).Paint((x, y) =>
        {
            if (x < 2 || y < 2 || x >= 62 || y >= 62)
            {
                return edge;
            }

            int fromCentre = Math.Max(Math.Abs(x - 32), Math.Abs(y - 26) * 2 / 3);
            if (fromCentre < 4)
            {
                return red;
            }

            return fromCentre / 5 % 2 == 0 ? ink : Worn(paper, x, y, 64, 16, 80, 0.1f);
        }).Quantise(Join(Ramp(paper, 3, 0.9f, 1.08f), [ink, red, edge]));
    }

    /// <summary>The hurt button: a red plate with a white bolt.</summary>
    public static Canvas ButtonHurt() => Button(C(0xB42A20), (x, y) => Math.Abs(x - 16 + (y - 16) / 3) < 3 && y is > 6 and < 26 && (y < 15 || y > 17 || x is > 10 and < 22));

    /// <summary>The heal button: a green plate with a white plus.</summary>
    public static Canvas ButtonHeal() => Button(C(0x2A8C48), (x, y) => (Math.Abs(x - 16) < 3 && y is > 7 and < 25) || (Math.Abs(y - 16) < 3 && x is > 7 and < 25));

    /// <summary>The armour button: a blue plate with a white shield.</summary>
    public static Canvas ButtonArmour() => Button(C(0x2A5A9C), (x, y) => y is > 7 and < 25 && Math.Abs(x - 16) < (y < 16 ? 8 : 8 - (y - 16)));

    /// <summary>The ammunition button: an amber plate with three white rounds.</summary>
    public static Canvas ButtonAmmo() => Button(C(0xC08A1E), (x, y) => y is > 9 and < 24 && (x - 8) % 6 is >= 0 and < 4 && x is > 7 and < 25 && (y > 12 || (x - 8) % 6 is 1 or 2));

    /// <summary>A square push button: a coloured plate in a steel surround, with a white sign on it.</summary>
    private static Canvas Button(Rgba colour, Func<int, int, bool> sign)
    {
        Rgba steel = C(0x5A6066), white = C(0xF0EEE0);
        Canvas canvas = new Canvas(32, 32, steel);
        canvas.Panel(0, 0, 32, 32, steel, steel.Scaled(1.4f), steel.Scaled(0.6f));
        canvas.Panel(4, 4, 24, 24, colour, colour.Scaled(1.35f), colour.Scaled(0.6f));
        canvas.Change((x, y, old) => x is > 4 and < 27 && y is > 4 and < 27 && sign(x, y) ? white : old);
        return canvas.Quantise(Join(Ramp(steel, 3, 0.6f, 1.4f), Ramp(colour, 3, 0.6f, 1.35f), [white]));
    }

    /// <summary>A round strike mark: a dark middle, a ring, a ragged rim, and loose chips beyond it.</summary>
    private static Canvas Decal(Rgba middle, Rgba ring, Rgba rim, float ragged, int chips, int seed)
    {
        Canvas canvas = new Canvas(32, 32, Rgba.Clear).Paint((x, y) =>
        {
            float dx = x - 15.5f, dy = y - 15.5f;
            float distance = MathF.Sqrt(dx * dx + dy * dy) + ragged * 5f * (Noise.Hash(x / 2, y / 2, seed) - 0.5f);
            return distance < 3f ? middle : distance < 6f ? ring : distance < 8.5f ? rim : Rgba.Clear;
        });

        for (int i = 0; i < chips; i++)
        {
            float angle = i * 2.4f, reach = 10f + 4f * Noise.Hash(i, 0, seed);
            canvas[(int)(15.5f + MathF.Cos(angle) * reach), (int)(15.5f + MathF.Sin(angle) * reach)] = rim;
        }

        return canvas.Quantise([middle, ring, rim]);
    }
}
