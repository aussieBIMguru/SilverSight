using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Bodies;

namespace SilverSight.Game.Screens;

// Act Two's reel (R59), its last scenes: the rockets and what they leave behind, still in the ice's colours; the plane, and the blast that
// brings red, orange and yellow in behind it; both agents' birds over the credit that sums it up; and the flight home.
internal static partial class ReelPainter
{
    /// <summary>
    /// Rockets, one on every hit. What they leave is not smoke: it is made of round things with knobs on, it does not blow away, and by the
    /// last bar there is no picture left that isn't full of it.
    /// </summary>
    private static void DrawClouds(HudCanvas canvas, ReelPart part, float beats)
    {
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f, filled = beats / part.Beats;
        Fill(canvas, Black);
        for (int star = 0; star < 40; star++)
        {
            canvas.Rect((int)(Scatter(star, 101) * width), (int)(Scatter(star, 102) * 170f), 1, 1, Slate);
        }

        // The far bank, rising the whole time.
        for (int cloud = 0; cloud < FarClouds; cloud++)
        {
            (Vector2 at, float size) = FarCloud(cloud, filled, width, height);
            Virus(canvas, at, size, beats * 0.3f + cloud, cloud % 2 == 0 ? Deep : Slate);
        }

        ReadOnlySpan<float> pads = [-104f, 96f, -20f, 132f, -138f, 48f, -64f];
        for (int hit = 0; hit < part.Hits.Count; hit++)
        {
            float age = beats - part.Hits[hit];
            if (age is < 0f or > 9f)
            {
                continue;
            }

            float climb = MathF.Max(0f, age - 0.4f), rise = 15f * climb * climb;
            Vector2 foot = new(middle + pads[hit], 214f - rise);

            // What it leaves: a column of them, each bigger than the last, and they go on growing.
            for (float up = 0f; up < MathF.Min(rise, 250f); up += 15f)
            {
                float old = age - MathF.Sqrt(up / 15f) - 0.4f, size = 7f + MathF.Min(20f, old * 3.4f);
                int number = (int)(up / 15f);
                Virus(canvas, new Vector2(foot.X + MathF.Sin(number * 2.1f + hit) * (4f + old * 2f), 214f - up), size, beats * 0.5f + number, number % 2 == 0 ? Ice : Slate);
            }

            if (rise < 340f)
            {
                float lick = 40f + 10f * MathF.Sin(beats * 41f);
                canvas.FillHull([foot + new Vector2(-11f, -2f), foot + new Vector2(11f, -2f), foot + new Vector2(0f, lick)], Ice);
                canvas.FillHull([foot + new Vector2(-6f, -2f), foot + new Vector2(6f, -2f), foot + new Vector2(0f, lick * 0.6f)], Frost);
                Missile(canvas, foot, beats, lit: false);
            }
        }

        // The near bank, which takes the last of it.
        for (int cloud = 0; cloud < NearClouds; cloud++)
        {
            (Vector2 at, float size) = NearCloud(cloud, filled, width, height);
            Virus(canvas, at, size, -beats * 0.4f + cloud, cloud % 3 == 0 ? Frost : cloud % 3 == 1 ? Ice : new Color(190, 222, 238));
        }

        float shut = beats - (part.Beats - 2f);
        if (shut > 0f)
        {
            Fill(canvas, Frost * Math.Min(1f, shut));
        }

        // The credits are on black bars, so that whatever has got behind them they can be read.
        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                int way = slot == 0 ? 1 : -1;
                Barred(canvas, credit, up, new Vector2(middle - way * 40f, slot == 0 ? 16f : 66f), way, Black, Ice, Frost);
            }
        }

        Sweep(canvas, part, beats, Frost);
    }

    /// <summary>How many there are in each bank. First guesses: enough to fill the picture when they have all come to rest.</summary>
    internal const int FarClouds = 46, NearClouds = 66;

    /// <summary>Where one of the far bank is, and how big: up from under the picture to a height of its own, where it stays. They fill it from the bottom, and nothing rises off the top.</summary>
    internal static (Vector2 At, float Size) FarCloud(int cloud, float filled, int width, int height)
    {
        float size = 16f + 26f * Scatter(cloud, 104), rise = MathF.Min(filled * filled * 330f * (0.7f + 0.5f * Scatter(cloud, 103)), size + Scatter(cloud, 109) * height);
        return (new Vector2(Scatter(cloud, 105) * width, height + size - rise), size);
    }

    /// <summary>The same for the near bank, which starts later: laid out in rows and columns, a little out of true, so that there is no hole left in it.</summary>
    internal static (Vector2 At, float Size) NearCloud(int cloud, float filled, int width, int height)
    {
        const int across = 11, rows = NearClouds / across;
        float share = Math.Clamp((filled - 0.25f) / 0.6f, 0f, 1f), size = 28f + 26f * Scatter(cloud, 107);
        float rest = (cloud / across + 0.9f * Scatter(cloud, 109)) / rows * height, column = (cloud % across + 0.5f + 0.7f * (Scatter(cloud, 108) - 0.5f)) / across;
        float rise = MathF.Min(share * share * 400f * (0.75f + 0.5f * Scatter(cloud, 106)), size * 1.4f + rest);
        return (new Vector2(column * width, height + size * 1.4f - rise), size);
    }

    /// <summary>A credit on a leaning bar just long enough for it, slid in from one side.</summary>
    private static void Barred(HudCanvas canvas, ReelCredit credit, float since, Vector2 top, int way, Color bar, Color role, Color name)
    {
        float half = MathF.Max(HudCanvas.TextWidth(credit.Role.Length), HudCanvas.TextWidth(credit.Name.Length, 2)) / 2f + 18f, slide = -way * canvas.Width * (1f - Arrive(since * 2.5f));
        Slab(canvas, top + new Vector2(slide, 0f), half, 36f, bar);
        Credit(canvas, credit, since, top + new Vector2(0f, 6f), 0.5f, role, name, new Vector2(-way * canvas.Width, 0f));
    }

    /// <summary>A round thing with knobs on it, turning slowly.</summary>
    private static void Virus(HudCanvas canvas, Vector2 middle, float radius, float turn, Color ink)
    {
        if (middle.Y - radius * 1.3f > canvas.Height || middle.Y + radius * 1.3f < 0f)
        {
            return;
        }

        canvas.Disc(middle, radius * 0.8f, ink);
        const int knobs = 9;
        for (int i = 0; i < knobs; i++)
        {
            float angle = turn + i * MathHelper.TwoPi / knobs;
            Vector2 way = new(MathF.Cos(angle), MathF.Sin(angle));
            canvas.Line(middle + way * radius * 0.7f, middle + way * radius * 1.1f, MathF.Max(1f, radius * 0.1f), ink);
            canvas.Disc(middle + way * radius * 1.14f, MathF.Max(1.5f, radius * 0.15f), ink);
        }
    }

    /// <summary>
    /// A white runway and a black plane getting off it, for two bars. Then it goes off behind them, and every colour that was left out of the
    /// reel until now comes in at once.
    /// </summary>
    private static void DrawBlast(HudCanvas canvas, ReelPart part, float beats, bool calm)
    {
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f, since = beats - part.Hits[1], hit = CreditsReel.SinceHit(part, beats);
        bool lit = since >= 0f;
        const float ground = 184f;
        Vector2 zero = new(middle - 92f, ground);
        float shake = !calm && lit && hit < 1.4f ? MathF.Sin(beats * 55f) * 2.5f * (1.4f - hit) : 0f;

        // The sky: ice, and then rings of light with the blast in the middle of them.
        Fill(canvas, lit ? Soot : Frost);
        if (lit)
        {
            float open = Arrive(since / 6f);
            canvas.Disc(zero, 460f * open, Ember);
            canvas.Disc(zero, 330f * open + 5f * Pulse(beats), Red);
            canvas.Disc(zero, 220f * open + 5f * Pulse(beats), Orange);
            canvas.Disc(zero, 128f * open, Yellow);
        }
        else
        {
            canvas.Disc(new Vector2(middle + 90f, 92f), 40f, Ice);
        }

        for (int peak = 0; peak < 7; peak++)
        {
            float x = peak * 74f - 30f - beats * 2f, tall = 18f + 26f * Scatter(peak, 111);
            canvas.FillHull([new(x, ground), new(x + 44f, ground - tall), new(x + 88f, ground)], lit ? Ember : Ice);
        }

        if (lit)
        {
            Mushroom(canvas, zero + new Vector2(shake, 0f), since, beats);
        }

        canvas.Rect(0, (int)ground, width, height - (int)ground, Black);
        canvas.Rect(0, (int)ground, width, 2, lit ? Yellow : Slate);
        for (int dash = 0; dash < 12; dash++)
        {
            // The runway's lights, going by faster and faster until there isn't one.
            float x = width + 40f - (dash * 44f + beats * beats * 3f + beats * 24f) % (width + 88f);
            if (beats < 9f)
            {
                canvas.Rect((int)x, (int)ground - 3, 4, 3, Black);
            }
        }

        // The plane: along, up, and away from it, getting no smaller, since it is coming with us.
        float roll = Math.Clamp(beats / 6f, 0f, 1f), lift = Arrive((beats - 5f) / 9f), late = MathF.Max(0f, beats - 14f);
        Vector2 at = new(middle - 210f + 290f * roll * roll + late * 1.5f + shake, ground - 17f - 72f * lift + MathF.Sin(beats * 1.1f) * 2f * lift);
        Plane(canvas, at, 44f, -0.2f * Arrive((beats - 4.5f) / 2f) + 0.08f * Arrive(late / 6f), beats, Black);
        if (hit < 3f && lit && beats > 15f)
        {
            // The wave going past them: a bright edge across the picture.
            float edge = zero.X + hit * 190f;
            canvas.Ring(zero, edge - zero.X + 40f, 5f * (1f - hit / 3f) + 1f, White);
        }

        if (!calm && since is >= 0f and < 0.3f)
        {
            Fill(canvas, White);
        }

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                if (slot == 0)
                {
                    Barred(canvas, credit, up, new Vector2(middle, 10f), 1, Black, lit ? Orange : Ice, lit ? White : Frost);
                }
                else
                {
                    Credit(canvas, credit, up, new Vector2(middle, 200f), 0.5f, lit ? Orange : Ice, lit ? Yellow : Frost, new Vector2(260f, 0f));
                }
            }
        }

        // It catches up with everything in the end.
        float end = beats - (part.Beats - 1.5f);
        if (end > 0f)
        {
            float reach = end / 1.5f;
            canvas.Disc(zero, reach * reach * 460f, Yellow);
            canvas.Disc(zero, reach * reach * 380f, White);
        }
    }

    /// <summary>The cloud: a stem, a skirt round it, and a cap that rolls out and up for as long as it is looked at.</summary>
    private static void Mushroom(HudCanvas canvas, Vector2 foot, float since, float beats)
    {
        float up = 118f * Arrive(since / 14f), wide = 20f + 40f * Arrive(since / 12f);
        Vector2 cap = foot - new Vector2(0f, up);
        canvas.FillHull([foot + new Vector2(-wide * 0.8f, 0f), foot + new Vector2(wide * 0.8f, 0f), cap + new Vector2(wide * 0.28f, 0f), cap + new Vector2(-wide * 0.28f, 0f)], Ember);
        canvas.FillHull([foot + new Vector2(-wide * 0.3f, 0f), foot + new Vector2(wide * 0.3f, 0f), cap + new Vector2(wide * 0.12f, 0f), cap + new Vector2(-wide * 0.12f, 0f)], Orange);
        for (int layer = 0; layer < 3; layer++)
        {
            for (int puff = 0; puff < 11; puff++)
            {
                // Each puff goes over the top and in underneath, as the whole cap does.
                float angle = puff * MathHelper.TwoPi / 11f + beats * 0.16f + layer;
                Vector2 at = cap + new Vector2(MathF.Cos(angle) * wide * (1.1f - layer * 0.26f), MathF.Sin(angle) * wide * (0.46f - layer * 0.1f) - layer * wide * 0.12f);
                canvas.Disc(at, wide * (0.46f - layer * 0.08f), layer switch { 0 => Ember, 1 => Red, _ => puff % 2 == 0 ? Orange : Yellow });
            }
        }

        // Banks of it, along the ground.
        for (int puff = 0; puff < 16; puff++)
        {
            float way = puff % 2 == 0 ? 1f : -1f, rolled = Arrive(since / (5f + 4f * Scatter(puff, 113))) * (40f + 130f * Scatter(puff, 114));
            canvas.Disc(foot + new Vector2(way * rolled, -3f), 7f + 9f * Scatter(puff, 115), puff % 3 == 0 ? Orange : Ember);
        }
    }

    /// <summary>
    /// A big, high-winged transport from the side with its ramp down, and somebody standing on it.
    /// </summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="at">The middle of its floor.</param>
    /// <param name="size">Half its length, in pixels.</param>
    /// <param name="pitch">How far its nose is down, in radians: less than nothing is up.</param>
    /// <param name="beats">For its propellers.</param>
    /// <param name="ink">Its colour.</param>
    private static void Plane(HudCanvas canvas, Vector2 at, float size, float pitch, float beats, Color ink)
    {
        float cos = MathF.Cos(pitch) * size, sin = MathF.Sin(pitch) * size;
        Vector2 P(float x, float y) => new(at.X + x * cos - y * sin, at.Y + x * sin + y * cos);
        canvas.FillHull([P(1.16f, 0.02f), P(1.06f, -0.18f), P(0.84f, -0.32f), P(-0.7f, -0.32f), P(-1.3f, -0.26f), P(-0.62f, 0.1f), P(0.96f, 0.12f)], ink);
        canvas.FillHull([P(-0.9f, -0.26f), P(-1.32f, -0.24f), P(-1.5f, -0.94f), P(-1.24f, -0.94f)], ink);
        canvas.FillHull([P(-1.16f, -0.3f), P(-1.62f, -0.34f), P(-1.62f, -0.4f), P(-1.2f, -0.4f)], ink);
        canvas.FillHull([P(-0.62f, 0.06f), P(-0.58f, 0.12f), P(-1.06f, 0.3f), P(-1.1f, 0.24f)], ink);
        canvas.FillHull([P(0.36f, -0.36f), P(-0.22f, -0.36f), P(-0.16f, -0.46f), P(0.3f, -0.46f)], ink);
        for (int engine = 0; engine < 2; engine++)
        {
            float x = 0.44f - engine * 0.12f, blade = 0.3f * MathF.Abs(MathF.Sin(beats * 19f + engine)) + 0.06f;
            canvas.FillHull([P(x, -0.3f), P(x - 0.36f, -0.3f), P(x - 0.3f, -0.18f), P(x - 0.02f, -0.18f)], ink);
            canvas.Line(P(x + 0.03f, -0.24f - blade), P(x + 0.03f, -0.24f + blade), 2f, ink);
        }

        // Two of the cockpit's windows, cut out of it.
        canvas.FillHull([P(1f, -0.16f), P(0.9f, -0.25f), P(0.84f, -0.25f), P(0.86f, -0.16f)], Frost);
        Posed.CopyFrom(Poses.Stand);
        Figure(canvas, Posed, P(-0.92f, 0.2f), size * 0.19f, -1, ink, pitch);
    }

    /// <summary>Everything stops, as it does in Act One's; but this time both birds come in, one from each side, and stay.</summary>
    private static void DrawTogether(HudCanvas canvas, ReelPart part, float beats)
    {
        DrawEverything(canvas, part, beats);
        float middle = canvas.Width / 2f, near = Arrive((beats - 6f) / 5f);
        if (beats > 6f)
        {
            Bird(canvas, new Vector2(middle - 60f - 200f * (1f - near), 190f + MathF.Sin(beats) * 3f), 19f, MathF.Sin(beats * 5f), 1, White);
            Eagle(canvas, new Vector2(middle + 60f + 200f * (1f - near), 188f - MathF.Sin(beats) * 3f), 21f, MathF.Sin(beats * 2.2f), -1, White);
        }
    }

    /// <summary>What it is all a homage to, over the ice at sunrise and the plane going home across it.</summary>
    private static void DrawDawn(HudCanvas canvas, ReelPart part, float beats)
    {
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f;
        const int horizon = 194;
        Fill(canvas, Black);
        canvas.Rect(0, 130, width, 20, Soot);
        canvas.Rect(0, 150, width, 18, Ember);
        canvas.Rect(0, 168, width, 14, Red);
        canvas.Rect(0, 182, width, 12, Orange);
        canvas.Disc(new Vector2(middle + 40f, 214f - beats * 0.5f), 34f, Yellow);

        // What is left of the ice, and the light on it.
        canvas.Rect(0, horizon, width, height - horizon, Deep);
        for (int floe = 0; floe < 16; floe++)
        {
            float x = (Scatter(floe, 121) * (width + 80f) - beats * (2f + floe % 4)) % (width + 80f);
            x = (x < 0f ? x + width + 80f : x) - 60f;
            float y = horizon + 4f + floe % 5 * 8f, wide = 22f + floe % 5 * 9f;
            canvas.FillHull([new(x, y), new(x + wide, y - 1f), new(x + wide + 7f, y + 4f), new(x + 6f, y + 5f)], floe % 3 == 0 ? Orange : Frost);
        }

        Plane(canvas, new Vector2(middle - 150f + beats * 6f, 172f - beats * 0.5f + MathF.Sin(beats * 0.8f)), 22f, -0.06f, beats, Black);
        Bird(canvas, new Vector2(middle - 40f + beats * 6f, 160f - beats * 0.4f + MathF.Sin(beats * 1.1f) * 2f), 5f, MathF.Sin(beats * 8f), 1, Black);
        Eagle(canvas, new Vector2(middle - 20f + beats * 6f, 152f - beats * 0.4f + MathF.Sin(beats * 0.9f) * 2f), 6f, MathF.Sin(beats * 3f), 1, Black);
        HomageWords(canvas, beats, CreditsReel.ActTwo.ThanksBeat);
        ToBlack(canvas, part, beats);
    }
}
