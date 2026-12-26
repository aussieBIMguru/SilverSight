using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Bodies;

namespace SilverSight.Game.Screens;

// The reel's black and white half (R37): the mark, the duel, the sparrows, the two halves, the devices.
internal static partial class ReelPainter
{
    private static readonly PoseClip Idle = Poses.Find("idle");

    /// <summary>
    /// The Meridian's circle draws itself, fills, and is cut by its line; and then one half of it grows
    /// until it is one side of the duel's picture.
    /// </summary>
    private static void DrawMark(HudCanvas canvas, ReelPart part, float beats)
    {
        Fill(canvas, Black);
        const float radius = 64f, parts = 12f;
        Vector2 middle = new(canvas.Width / 2f, canvas.Height / 2f);
        float cut = part.Hits[0];
        if (beats < cut)
        {
            Mark(canvas, middle, radius, 3f, White, drawn: beats / (cut - 1f), cut: 0f);
            return;
        }

        // Cut: white, in two halves, with a jolt that settles.
        float since = beats - cut, grow = Arrive((beats - parts) / 4f), jolt = 5f * (1f - Arrive(since * 0.8f));
        float leftRadius = radius + grow * canvas.Width * 0.75f, rightRadius = radius * (1f - grow);
        HalfDisc(canvas, middle - new Vector2(2f + jolt, 0f) * (1f - grow), leftRadius, MathF.PI / 2f, White);
        if (rightRadius > 2f)
        {
            HalfDisc(canvas, middle + new Vector2(2f + jolt + grow * 60f, 0f), rightRadius, -MathF.PI / 2f, White);
        }
    }

    /// <summary>
    /// Two spies, one each side of a picture that is black on white and white on black. They fire in turn,
    /// on the credits' own beats; the second pair swaps the sides, the third comes in close, and the scene
    /// ends in a volley.
    /// </summary>
    private static void DrawDuel(HudCanvas canvas, ReelPart part, float beats, bool calm)
    {
        int pair = Math.Min(2, (int)(beats / 8f)), middle = canvas.Width / 2, right = canvas.Width - middle;
        float since = CreditsReel.SinceHit(part, beats);

        // In the volley every shot turns the picture inside out for a moment.
        bool swapped = pair == 1 || (!calm && beats >= 20f && since < 0.35f && (int)beats % 2 == 0);
        Color here = swapped ? Black : White, there = swapped ? White : Black;
        bool close = pair == 2;
        float scale = close ? 100f : 66f, stand = close ? 118f : 122f;
        int ground = close ? 232 : 188;

        canvas.Rect(0, 0, middle, canvas.Height, here);
        canvas.Rect(middle, 0, right, canvas.Height, there);
        canvas.Rect(0, ground, middle, canvas.Height - ground, there);
        canvas.Rect(middle, ground, right, canvas.Height - ground, here);

        // Whose shot it is: they take turns. The one just fired on is down on a knee for a beat or so.
        int shot = -1;
        for (int i = 0; i < part.Hits.Count && part.Hits[i] <= beats; i++)
        {
            shot = i;
        }

        bool leftFired = shot % 2 == 0;
        for (int side = -1; side <= 1; side += 2)
        {
            bool fired = leftFired == (side < 0);
            float duck = fired || close ? 0f : Arrive(since * 3f) * (1f - Arrive((since - 1.2f) * 2f));
            Pose.Blend(Poses.Aim, Poses.Kneel, duck, Posed);
            float kick = fired ? 5f * (1f - Arrive(since * 2f)) : 0f;
            Color ink = side < 0 ? there : here;
            Vector2 muzzle = Figure(canvas, Posed, new Vector2(middle + side * (stand + kick), ground), scale, -side, ink, armed: true);
            if (!fired)
            {
                continue;
            }

            if (since < 0.5f)
            {
                Burst(canvas, muzzle, (close ? 26f : 18f) * (1f - since), shot, ink);
            }

            // The round: a long streak that changes ink as it crosses the middle.
            float head = muzzle.X - side * since * 900f, tail = head + side * 130f;
            int from = (int)MathF.Min(head, tail), to = (int)MathF.Max(head, tail), y = (int)muzzle.Y - 1;
            (from, to) = side < 0 ? (Math.Max(from, (int)muzzle.X), to) : (from, Math.Min(to, (int)muzzle.X));
            if (from < middle && to > from)
            {
                canvas.Rect(from, y, Math.Min(to, middle) - from, 3, there);
            }

            if (to > middle && to > from)
            {
                int start = Math.Max(from, middle);
                canvas.Rect(start, y, to - start, 3, here);
            }
        }

        // The credits are on slabs shot across the picture, one from each side.
        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is not ReelCredit credit)
            {
                continue;
            }

            int way = slot == 0 ? 1 : -1, top = slot == 0 ? 12 : 196;
            Color slab = slot == 0 ? Black : White, letters = slot == 0 ? White : Black;
            float slide = -way * canvas.Width * (1f - Arrive(up * 2.5f)), edge = canvas.Width / 2f - 6f;
            Slab(canvas, new Vector2(middle + slide, top - 2f), edge + 2f, 36f, letters);
            Slab(canvas, new Vector2(middle + slide, top), edge, 32f, slab);
            Credit(canvas, credit, up, new Vector2(middle, top + 4f), 0.5f, letters, letters, new Vector2(-way * canvas.Width, 0f));
        }

        Sweep(canvas, part, beats, White);
    }

    /// <summary>A bar with leaning ends, by the middle of its top edge and half its length.</summary>
    private static void Slab(HudCanvas canvas, Vector2 top, float half, float deep, Color ink) =>
        canvas.FillHull([new(top.X - half + 10f, top.Y), new(top.X + half, top.Y), new(top.X + half - 10f, top.Y + deep), new(top.X - half, top.Y + deep)], ink);

    /// <summary>
    /// Sparrows over the rooftops. The credits are strung along the telegraph wires with the birds that
    /// haven't gone yet; each pair is brought in by one that passes close enough to fill the picture.
    /// </summary>
    private static void DrawSparrows(HudCanvas canvas, ReelPart part, float beats)
    {
        // Day, day, and then night.
        bool night = beats >= 16f;
        Color sky = night ? Black : White, ink = night ? White : Black;
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f;
        Fill(canvas, sky);
        canvas.Disc(new Vector2(middle + 86f, 84f), 58f + 3f * Pulse(beats), night ? new Color(58, 58, 62) : new Color(206, 202, 192));

        // Wires, climbing to a pole on the right.
        const float climb = 0.11f;
        float WireAt(int wire, float x) => 84f + wire * 24f - (x - middle) * climb;
        for (int wire = 0; wire < 4; wire++)
        {
            canvas.Line(new Vector2(0f, WireAt(wire, 0f)), new Vector2(width, WireAt(wire, width)), 1f, ink);
        }

        int pole = (int)middle + 146;
        canvas.Rect(pole, 34, 6, height - 34, ink);
        canvas.FillHull([new(pole - 16f, 52f), new(pole + 22f, 47f), new(pole + 22f, 51f), new(pole - 16f, 56f)], ink);

        // The ones still sitting: each goes up with the hit that starts a pair.
        for (int perch = 0; perch < 9; perch++)
        {
            int wire = perch % 4, leaves = perch % 3;
            float x = middle - 150f + Scatter(perch, 3) * 285f, since = beats - part.Hits[leaves] - Scatter(perch, 4) * 0.5f;
            float y = WireAt(wire, x);
            if (leaves > 0 && since < 0f)
            {
                float hop = 2f * MathF.Max(0f, Pulse(beats + Scatter(perch, 5)) - 0.6f);
                canvas.FillHull([new(x - 3f, y - 3f - hop), new(x - 1f, y - 8f - hop), new(x + 3f, y - 8f - hop), new(x + 2f, y - 1f - hop)], ink);
                canvas.Line(new Vector2(x - 2f, y - 3f - hop), new Vector2(x - 6f, y + 2f - hop), 2f, ink);
            }
            else if (since < 5f)
            {
                Bird(canvas, new Vector2(x + since * 46f, y - 6f - since * 34f), 9f, MathF.Sin(since * 14f), 1, ink);
            }
        }

        // The flock, near ones bigger and faster.
        for (int bird = 0; bird < 26; bird++)
        {
            float depth = Scatter(bird, 1), size = 4f + depth * 9f, span = width + 80f;
            float x = (Scatter(bird, 2) * span + beats * (26f + depth * 38f)) % span - 40f;
            float y = 16f + Scatter(bird, 6) * 150f + MathF.Sin(beats * 1.3f + bird) * 6f;
            Bird(canvas, new Vector2(x, y), size, MathF.Sin(beats * 9f + bird * 1.7f), 1, ink);
        }

        // Rooftops, and the agent they are named for.
        canvas.FillHull([new(-10f, height), new(-10f, 206f), new(middle - 96f, 206f), new(middle - 96f, height)], ink);
        canvas.FillHull([new(middle - 104f, height), new(middle - 104f, 222f), new(middle - 40f, 196f), new(middle + 30f, 222f), new(middle + 30f, height)], ink);
        canvas.FillHull([new(middle + 20f, height), new(middle + 20f, 214f), new(width + 10f, 214f), new(width + 10f, height)], ink);
        canvas.Rect((int)middle - 78, 192, 9, 22, ink);
        Idle.Sample(beats * CreditsReel.BeatSeconds, Posed);
        Figure(canvas, Posed, new Vector2(middle + 104f, 215f), 27f, -1, ink);

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                // Each letter sits on a wire: the name on one, the role on the space over it.
                int wire = slot == 0 ? 1 : 3;
                float x = middle - 146f, y = WireAt(wire, x) - 27f;
                Plate(canvas, x, y, credit, climb, sky, up);
                Credit(canvas, credit, up, new Vector2(x, y), 0f, ink, ink, new Vector2(-240f, 26f), climb);
            }
        }

        // The near one.
        float past = CreditsReel.SinceHit(part, beats);
        if (past < 2.4f)
        {
            float share = past / 2f;
            Bird(canvas, new Vector2(-190f + share * (width + 380f), 128f - share * 34f), 130f, MathF.Sin(1.2f + past * 3.4f), 1, ink);
        }

        Sweep(canvas, part, beats, Black);
    }

    /// <summary>A little of the sky behind a climbing credit, so that wires and birds don't run through its letters.</summary>
    private static void Plate(HudCanvas canvas, float x, float y, ReelCredit credit, float climb, Color sky, float up)
    {
        float wide = MathF.Max(HudCanvas.TextWidth(credit.Role.Length), HudCanvas.TextWidth(credit.Name.Length, 2)) + 6f;
        if (up > 0.2f)
        {
            canvas.FillHull([new(x - 4f, y - 2f), new(x + wide, y - 2f - wide * climb), new(x + wide, y + 25f - wide * climb), new(x - 4f, y + 25f)], sky);
        }
    }

    /// <summary>
    /// A yin and yang with an agent in each half, one armed and one not, going over like a playing card
    /// with each pair. What Gavin did is set on the white side, and Claude's side of it on the black.
    /// </summary>
    private static void DrawHalves(HudCanvas canvas, ReelPart part, float beats)
    {
        int width = canvas.Width, height = canvas.Height;
        Vector2 middle = new(width / 2f, height / 2f);
        Fill(canvas, White);
        canvas.FillHull([new(middle.X + 100f, 0f), new(width + 1f, 0f), new(width + 1f, height), new(middle.X - 100f, height)], Black);

        // Half a turn as each pair lands, coming to rest with one of them upright, and a rock on every beat.
        int pair = (int)(beats / 8f);
        float turn = MathF.PI * (pair + Arrive((beats - pair * 8f) / 2.5f)) + MathF.PI / 2f + MathF.Sin(beats * MathF.PI / 2f) * 0.07f;
        float radius = 72f + 2.5f * Pulse(beats);
        Vector2 axis = new(MathF.Cos(turn), MathF.Sin(turn));
        canvas.Disc(middle, radius + 6f, Black);
        canvas.Disc(middle, radius + 3f, White);
        HalfDisc(canvas, middle, radius, turn, Black);
        Vector2 dark = middle + axis * radius / 2f, light = middle - axis * radius / 2f;
        canvas.Disc(dark, radius / 2f, Black);
        canvas.Disc(light, radius / 2f, White);

        // In the middle of each half stands the other's agent, head to the rim: feet to feet, as on a card.
        const float scale = 32f, foot = 33f;
        float roll = MathF.Atan2(axis.Y, axis.X) + MathF.PI / 2f;
        Pose.Blend(Poses.Stand, Poses.Aim, Arrive((beats % 4f) * 1.5f) * (1f - Arrive((beats % 4f - 2.5f) * 1.5f)), Posed);
        Figure(canvas, Posed, dark - axis * foot, scale, 1, White, roll, armed: true);
        Idle.Sample(beats * CreditsReel.BeatSeconds, Posed);
        Figure(canvas, Posed, light + axis * foot, scale, 0, Black, roll + MathF.PI);

        if (CreditsReel.CreditAt(part, beats, 0, out float up) is ReelCredit his)
        {
            Credit(canvas, his, up, new Vector2(middle.X - 152f, 9f), 0f, Black, Black, new Vector2(-260f, 0f));
        }

        if (CreditsReel.CreditAt(part, beats, 1, out up) is ReelCredit its)
        {
            Credit(canvas, its, up, new Vector2(middle.X + 152f, height - 34f), 1f, White, White, new Vector2(260f, 0f));
        }

        Sweep(canvas, part, beats, Black);
    }

    /// <summary>
    /// Cartridges marching past to the clock, a device over them for each pair (a safe's dial, a radio, a
    /// timer), and the credits stamped into the sides of two rounds in flight. The timer counts the beats
    /// to the missiles, and on the last of them there is nothing else.
    /// </summary>
    private static void DrawDevices(HudCanvas canvas, ReelPart part, float beats)
    {
        Fill(canvas, Black);
        int width = canvas.Width, height = canvas.Height, pair = (int)(beats / 8f);
        Vector2 middle = new(width / 2f, 110f);
        bool breath = beats >= part.Beats - Audio.Music.CreditsBreathBeats;
        if (breath)
        {
            DrawTimer(canvas, middle, 0, lit: true);
            return;
        }

        // Air going by.
        for (int streak = 0; streak < 18; streak++)
        {
            float span = width + 120f, x = span - (Scatter(streak, 11) * span + beats * (120f + 90f * Scatter(streak, 12))) % span - 60f;
            canvas.Rect((int)x, 8 + (int)(Scatter(streak, 13) * 188f), 30 + (int)(Scatter(streak, 14) * 50f), 1, new Color(86, 86, 88));
        }

        const float pitch = 24f;
        float along = Stepping(beats) * pitch % pitch;
        for (float x = -pitch - along; x < width + pitch; x += pitch)
        {
            canvas.Rect((int)x, height - 5, 15, 3, White);
            canvas.Rect((int)x + 1, height - 23, 13, 17, White);
            canvas.FillHull([new(x + 2f, height - 24f), new(x + 13f, height - 24f), new(x + 11f, height - 32f), new(x + 7.5f, height - 37f), new(x + 4f, height - 32f)], Grey);
        }

        switch (pair)
        {
            case 0: DrawDial(canvas, middle, beats); break;
            case 1: DrawRadio(canvas, middle, beats); break;
            default: DrawTimer(canvas, middle, (int)MathF.Ceiling(part.Beats - beats) - 1, lit: Pulse(beats) > 0.3f); break;
        }

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                int way = slot == 0 ? 1 : -1, top = slot == 0 ? 14 : 162;
                Vector2 from = new(-way * width, 0f);
                Round(canvas, new Vector2(middle.X, top) + from * (1f - Arrive(up * 2.5f)), way);
                Credit(canvas, credit, up, new Vector2(middle.X - way * 26f, top + 6f), 0.5f, Black, Black, from);
            }
        }
    }

    /// <summary>A round on its side, long enough to be written on: rim, case, neck, and a nose pointing the way it goes.</summary>
    private static void Round(HudCanvas canvas, Vector2 top, int way)
    {
        const float deep = 36f, tail = -144f, neck = 92f, nose = 146f;
        Vector2 P(float x, float y) => new(top.X + x * way, top.Y + y);
        canvas.FillHull([P(tail, 1f), P(tail + 5f, 1f), P(tail + 5f, deep - 1f), P(tail, deep - 1f)], White);
        canvas.FillHull([P(tail + 8f, 0f), P(neck, 0f), P(neck, deep), P(tail + 8f, deep)], White);
        canvas.FillHull([P(neck + 2f, 3f), P(neck + 24f, 5f), P(neck + 42f, 11f), P(nose, deep / 2f), P(neck + 42f, deep - 11f), P(neck + 24f, deep - 5f), P(neck + 2f, deep - 3f)], Grey);
        canvas.FillHull([P(neck + 2f, 18f), P(nose, deep / 2f), P(neck + 42f, deep - 11f), P(neck + 24f, deep - 5f), P(neck + 2f, deep - 3f)], new Color(104, 102, 98));
    }

    private static void DrawDial(HudCanvas canvas, Vector2 middle, float beats)
    {
        // It goes one way for a bar and back the next, as a safe's does.
        float bar = MathF.Floor(beats / 4f), into = Stepping(beats - bar * 4f), turn = ((int)bar % 2 == 0 ? into : 4f - into) * 0.45f;
        canvas.Disc(middle, 45f, White);
        canvas.Disc(middle, 41f, Black);
        for (int tick = 0; tick < 24; tick++)
        {
            float angle = turn + tick * MathHelper.TwoPi / 24f;
            Vector2 way = new(MathF.Cos(angle), MathF.Sin(angle));
            canvas.Line(middle + way * (tick % 6 == 0 ? 27f : 33f), middle + way * 38f, tick % 6 == 0 ? 3f : 1f, White);
        }

        canvas.Disc(middle, 19f, White);
        canvas.TurnedRect(middle, new Vector2(30f, 5f), turn, Black);
        canvas.FillHull([middle - new Vector2(5f, 53f), middle - new Vector2(-5f, 53f), middle - new Vector2(0f, 44f)], White);
    }

    private static void DrawRadio(HudCanvas canvas, Vector2 middle, float beats)
    {
        // A field radio, and what it is saying, a ring a beat.
        for (int ring = 0; ring < 3; ring++)
        {
            float age = (beats + ring) % 3f;
            canvas.Ring(middle + new Vector2(17f, -44f), 8f + age * 34f, 2f, White * (1f - age / 3f));
        }

        int x = (int)middle.X - 26, y = (int)middle.Y - 30;
        canvas.Rect(x + 41, y - 18, 3, 22, White);
        canvas.Rect(x, y, 52, 78, White);
        canvas.Rect(x + 6, y + 7, 40, 14, Black);
        canvas.Rect(x + 9 + (int)(Stepping(beats) * 5f) % 34, y + 9, 2, 10, White);
        for (int slit = 0; slit < 6; slit++)
        {
            canvas.Rect(x + 8, y + 30 + slit * 6, 36, 3, Black);
        }

        canvas.Disc(new Vector2(x + 42f, y + 71f), 3f, Pulse(beats) > 0.5f ? Black : Grey);
    }

    private static void DrawTimer(HudCanvas canvas, Vector2 middle, int left, bool lit)
    {
        // Three sticks, a strap, and a clock wired to them.
        int x = (int)middle.X, y = (int)middle.Y;
        for (int stick = -1; stick <= 1; stick++)
        {
            canvas.Rect(x + stick * 26 - 12, y - 42, 24, 86, White);
            canvas.Rect(x + stick * 26 - 12, y - 36, 24, 2, Black);
        }

        canvas.Line(new Vector2(x - 26f, y - 42f), new Vector2(x - 8f, y - 48f), 2f, White);
        canvas.Line(new Vector2(x - 8f, y - 48f), new Vector2(x + 20f, y - 22f), 2f, Grey);
        canvas.Rect(x - 56, y - 22, 112, 44, White);
        canvas.Rect(x - 53, y - 19, 106, 38, Black);
        Color digits = lit ? White : new Color(96, 96, 98);
        int start = x - HudCanvas.TextWidth(4, 4) / 2;
        Line(canvas, "0:", start, y - 14f, digits, 4);
        Line(canvas, Letters['0' + left / 10 % 10], start + 48f, y - 14f, digits, 4);
        Line(canvas, Letters['0' + left % 10], start + 72f, y - 14f, digits, 4);
    }
}
