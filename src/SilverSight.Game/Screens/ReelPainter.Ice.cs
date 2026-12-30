using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Bodies;

namespace SilverSight.Game.Screens;

// Act Two's reel (R59), its cold half: black, white and the blue of ice, and nothing warm anywhere until the blast (ReelPainter.Fire.cs).
// The mark in frost, two birds, the agency's cards, the emptying table, the holiday and the prison.
internal static partial class ReelPainter
{
    private static readonly Color Frost = new(232, 242, 248), Ice = new(150, 200, 228), Slate = new(66, 104, 142), Deep = new(16, 34, 60);

    /// <summary>The Meridian's circle freezes on to the glass, spine by spine; then its line goes through it as a crack, and the ice behind it is let in.</summary>
    private static void DrawFrost(HudCanvas canvas, ReelPart part, float beats)
    {
        Fill(canvas, Black);
        const float radius = 64f, flood = 12.5f;
        Vector2 middle = new(canvas.Width / 2f, canvas.Height / 2f);
        float cut = part.Hits[0], drawn = Math.Clamp(beats / (cut - 1f), 0f, 1f);
        const int spines = 120;
        for (int i = 0; i < spines * drawn; i++)
        {
            // Each spine has two barbs on it, and goes on growing after the circle has passed.
            float angle = i * MathHelper.TwoPi / spines - MathF.PI / 2f, old = Math.Clamp(drawn * 5f - i * 5f / spines, 0f, 1f), reach = (5f + 24f * Scatter(i, 71)) * old, way = i % 3 == 0 ? -0.7f : 1f;
            Vector2 along = new(MathF.Cos(angle), MathF.Sin(angle)), foot = middle + along * radius, tip = foot + along * reach * way, across = new Vector2(-along.Y, along.X) * reach * 0.3f;
            canvas.Line(foot, tip, 1f, Ice);
            Vector2 half = (foot + tip) / 2f;
            canvas.Line(half, half + across + along * reach * 0.25f * way, 1f, Slate);
            canvas.Line(half, half - across + along * reach * 0.25f * way, 1f, Slate);
        }

        Mark(canvas, middle, radius, 3f, Frost, drawn, cut: 0f);
        float since = beats - cut;
        if (since < 0f)
        {
            return;
        }

        // The crack: down through the middle first, and then out from it in every direction.
        float grown = Arrive(since * 0.9f);
        for (int crack = 0; crack < 14; crack++)
        {
            bool main = crack < 2;
            float angle = main ? (crack * 2 - 1) * MathF.PI / 2f : crack * 2.39996f, reach = main ? 78f + 60f * grown : (60f + 220f * Scatter(crack, 72)) * grown;
            Vector2 last = middle;
            for (int piece = 1; piece <= 7; piece++)
            {
                float bend = main ? 0f : (Scatter(crack * 10 + piece, 73) - 0.5f) * 0.7f;
                Vector2 next = last + new Vector2(MathF.Cos(angle + bend), MathF.Sin(angle + bend)) * reach * (main ? MathF.Min(1f, since * 4f) : 1f) / 7f;
                canvas.Line(last, next, main ? 4f : piece < 4 ? 2f : 1f, main ? Frost : Ice);
                last = next;
            }
        }

        // And the white comes in through it.
        float open = Arrive((beats - flood) / (part.Beats - flood));
        if (beats > flood)
        {
            float wide = open * canvas.Width * 0.75f;
            canvas.FillHull([new(middle.X, -4f), new(middle.X + wide, -4f), new(middle.X + wide * 1.2f, middle.Y), new(middle.X + wide, canvas.Height + 4f), new(middle.X, canvas.Height + 4f)], Frost);
            canvas.FillHull([new(middle.X, -4f), new(middle.X - wide, -4f), new(middle.X - wide * 1.2f, middle.Y), new(middle.X - wide, canvas.Height + 4f), new(middle.X, canvas.Height + 4f)], Frost);
        }
    }

    /// <summary>
    /// A sparrow and an eagle over the ice. Each pair of credits is brought in by the two of them crossing close enough to fill the picture;
    /// by the last pair it is night, and they are flying the same way.
    /// </summary>
    private static void DrawTwoBirds(HudCanvas canvas, ReelPart part, float beats)
    {
        int width = canvas.Width, height = canvas.Height, pair = Math.Min(2, (int)(beats / 8f));
        float middle = width / 2f, since = beats - pair * 8f;
        bool night = pair == 2;
        Color sky = BirdsGround(night, 0), ink = BirdsGround(night, 1), far = night ? Deep : Ice;
        Fill(canvas, sky);
        canvas.Disc(new Vector2(middle - 70f + pair * 70f, 92f), 50f + 3f * Pulse(beats), far);

        // Peaks, and the pack ice under them, going by at two speeds.
        for (int peak = 0; peak < 9; peak++)
        {
            float x = (peak * 74f - beats * 5f) % (9f * 74f);
            x = x < -90f ? x + 9f * 74f : x;
            float tall = 26f + 40f * Scatter(peak, 74);
            canvas.FillHull([new(x, 168f), new(x + 46f, 168f - tall), new(x + 92f, 168f)], night ? Slate : new Color(96, 146, 182));
            canvas.FillHull([new(x + 46f, 168f - tall), new(x + 62f, 168f), new(x + 92f, 168f)], night ? Deep : Slate);
        }

        canvas.Rect(0, 168, width, height - 168, ink);
        for (int floe = 0; floe < 12; floe++)
        {
            float x = (floe * 61f - beats * 16f) % (12f * 61f);
            x = x < -70f ? x + 12f * 61f : x;
            float y = 172f + (floe % 3) * 8f;
            canvas.FillHull([new(x, y), new(x + 44f, y - 1f), new(x + 52f, y + 3f), new(x + 8f, y + 4f)], night ? Slate : Ice);
        }

        // Small, circling each other, and closer at each pass.
        float round = beats * 0.55f, apart = 58f - pair * 18f;
        Vector2 hub = new(middle + 6f, 104f);
        Bird(canvas, hub + new Vector2(MathF.Cos(round) * apart * 1.6f, MathF.Sin(round) * apart * 0.4f), 11f, MathF.Sin(beats * 9f), MathF.Sin(round) > 0f ? -1 : 1, ink);
        Eagle(canvas, hub - new Vector2(MathF.Cos(round) * apart * 1.6f, MathF.Sin(round) * apart * 0.4f), 15f, MathF.Sin(beats * 3.4f), MathF.Sin(round) > 0f ? 1 : -1, ink);

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                Credit(canvas, credit, up, slot == 0 ? new Vector2(middle - 150f, 12f) : new Vector2(middle + 150f, 204f), slot, BirdsInk(night, slot), BirdsInk(night, slot), new Vector2(slot == 0 ? -260f : 260f, 0f));
            }
        }

        // The near ones: against each other twice, and then together.
        if (since < 2.6f)
        {
            float share = since / 2.2f, across = width + 420f;
            Eagle(canvas, new Vector2(night ? -210f + share * across : width + 210f - share * across, 124f - share * 20f), 118f, MathF.Sin(1.4f + since * 2.1f), night ? 1 : -1, ink);
            Bird(canvas, new Vector2(-150f + share * across, 86f + share * 44f), 74f, MathF.Sin(1.2f + since * 4.4f), 1, night ? Ice : Slate);
        }

        Sweep(canvas, part, beats, Deep);
    }

    /// <summary>What a credit over the two birds lies on: the sky for the upper one, and for the lower the ground, which is the sky's opposite.</summary>
    internal static Color BirdsGround(bool night, int slot) => night == (slot == 0) ? Black : Frost;

    /// <summary>What both its lines are written in, so that they show on it.</summary>
    internal static Color BirdsInk(bool night, int slot) => night == (slot == 0) ? Frost : Black;

    /// <summary>An eagle on the wing, from the side: a heavier body than a sparrow's, a hooked beak, and long wings that end in fingers.</summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="at">Its middle.</param>
    /// <param name="size">Half its length, in pixels.</param>
    /// <param name="flap">Where its wings are: 1 right up, −1 right down.</param>
    /// <param name="way">1 flying right, −1 left.</param>
    /// <param name="ink">Its colour.</param>
    private static void Eagle(HudCanvas canvas, Vector2 at, float size, float flap, int way, Color ink)
    {
        Vector2 P(float x, float y) => new(at.X + x * size * way, at.Y + y * size);
        canvas.FillHull([P(0.92f, -0.12f), P(0.7f, -0.22f), P(-0.4f, -0.14f), P(-0.8f, 0f), P(-0.3f, 0.18f), P(0.4f, 0.18f), P(0.8f, 0.06f)], ink);
        canvas.FillHull([P(0.8f, -0.18f), P(1.06f, -0.1f), P(1.1f, 0.08f), P(0.98f, 0.02f), P(0.78f, 0.02f)], ink);
        canvas.FillHull([P(-0.6f, -0.08f), P(-0.6f, 0.1f), P(-1.2f, 0.24f), P(-1.32f, 0.02f), P(-1.2f, -0.12f)], ink);
        for (int wing = 0; wing < 2; wing++)
        {
            // The near wing, and the far one a little forward and shorter.
            float forward = wing * 0.24f, reach = (1.5f - wing * 0.24f) * flap;
            canvas.FillHull([P(0.42f + forward, -0.1f), P(-0.34f + forward, -0.06f), P(-0.46f + forward, -reach * 0.62f), P(0.24f + forward, -reach * 0.72f)], ink);
            for (int finger = 0; finger < 5; finger++)
            {
                float from = 0.18f - finger * 0.16f + forward;
                canvas.FillHull([P(from + 0.06f, -reach * 0.68f), P(from - 0.1f, -reach * 0.6f), P(from - 0.22f - finger * 0.09f, -reach * (1.08f - finger * 0.07f))], ink);
            }
        }
    }

    /// <summary>The agency's cards, dealt face up on a dark table, a credit to a card, with others face down round them.</summary>
    private static void DrawCards(HudCanvas canvas, ReelPart part, float beats)
    {
        Fill(canvas, Deep);
        int width = canvas.Width, height = canvas.Height, pair = (int)(beats / 8f);
        float middle = width / 2f;

        // The cloth's weave, and the backs: more of them with every hit.
        for (int line = -height; line < width; line += 14)
        {
            canvas.Line(new Vector2(line, 0f), new Vector2(line + height, height), 1f, new Color(22, 44, 74));
        }

        for (int back = 0; back < 18; back++)
        {
            float down = beats - part.Hits[back % part.Hits.Count] - 0.06f * (back / part.Hits.Count);
            if (down <= 0f)
            {
                continue;
            }

            Vector2 rest = new(Scatter(back, 81) * width, 14f + Scatter(back, 82) * (height - 28f)), from = new(middle, height + 60f);
            float turn = (Scatter(back, 83) - 0.5f) * 2.6f + 3f * (1f - Arrive(down));
            Vector2 at = Vector2.Lerp(from, rest, Arrive(down));
            canvas.TurnedRect(at + new Vector2(2f, 3f), new Vector2(38f, 56f), turn, Black);
            canvas.TurnedRect(at, new Vector2(38f, 56f), turn, Slate);
            canvas.TurnedRect(at, new Vector2(30f, 48f), turn, Ice);
            canvas.TurnedRect(at, new Vector2(24f, 42f), turn, Slate);
        }

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                // Across from its own side, and down on the table with the hit.
                float side = slot == 0 ? -1f : 1f, slide = side * 330f * (1f - Arrive(up * 3f));
                AgentCard(canvas, new Vector2(middle + side * 14f + slide - 104f, slot == 0 ? 20f : 126f), credit, pair * 2 + slot);
            }
        }

        Sweep(canvas, part, beats, Black);
    }

    /// <summary>One card: a dark band with what was done on it, who did it, and a photograph that is one of the two birds.</summary>
    private static void AgentCard(HudCanvas canvas, Vector2 at, ReelCredit credit, int number)
    {
        const int wide = 208, deep = 92;
        int x = (int)at.X, y = (int)at.Y;
        canvas.Rect(x + 4, y + 5, wide, deep, Black);
        canvas.Rect(x, y, wide, deep, Frost);
        canvas.Rect(x, y, wide, 20, Black);
        canvas.Rect(x, y + 20, wide, 2, Ice);
        Line(canvas, credit.Role, x + 10f, y + 7f, Frost);
        Line(canvas, credit.Name, x + 10f, y + 32f, Black, 2);
        canvas.Rect(x + 10, y + 58, 92, 2, Ice);
        canvas.Rect(x + 10, y + 66, 70, 2, Ice);
        canvas.Rect(x + 10, y + 74, 84, 2, Ice);
        canvas.Rect(x + wide - 56, y + 54, 46, 32, Slate);
        if (number % 2 == 0)
        {
            Bird(canvas, new Vector2(x + wide - 34f, y + 73f), 14f, 0.8f, 1, Frost);
        }
        else
        {
            Eagle(canvas, new Vector2(x + wide - 34f, y + 74f), 13f, 0.75f, -1, Frost);
        }
    }

    /// <summary>The long table from its foot, white in the dark, with the credits lying on it as papers do. On every hit somebody is no longer in their chair.</summary>
    private static void DrawChairs(HudCanvas canvas, ReelPart part, float beats)
    {
        Fill(canvas, Black);
        int height = canvas.Height;
        float middle = canvas.Width / 2f;
        const float head = 70f;
        float HalfAt(float y) => 62f + (y - head) * 0.72f;
        canvas.Disc(new Vector2(middle, 40f), 58f, Deep);

        // Who has gone, in the order they went: his is the first.
        ReadOnlySpan<int> leaves = [1, 6, 3, 4];
        for (int seat = 0; seat < 8; seat++)
        {
            int row = seat / 2, side = seat % 2 == 0 ? -1 : 1;
            float y = head + 12f + row * row * 8f + row * 16f, size = 9f + row * 5.5f, x = middle + side * (HalfAt(y) + size * 1.4f);
            float gone = -1f;
            for (int i = 0; i < leaves.Length; i++)
            {
                gone = leaves[i] == seat ? beats - part.Hits[i] : gone;
            }

            // The chair's back stays.
            canvas.FillHull([new(x - size * 0.8f, y - size * 1.9f), new(x + size * 0.8f, y - size * 1.9f), new(x + size * 0.95f, y + size * 1.7f), new(x - size * 0.95f, y + size * 1.7f)], gone >= 0f ? Slate : Deep);
            if (gone is < 0f)
            {
                Sitter(canvas, new Vector2(x, y), size, Ice);
            }
            else if (gone < 1.6f)
            {
                // Down through the floor, as if there were a hole in it.
                Sitter(canvas, new Vector2(x, y + gone * gone * 90f), size, Ice);
            }
        }

        Sitter(canvas, new Vector2(middle, 54f), 14f, Frost);
        canvas.FillHull([new(middle - HalfAt(head), head), new(middle + HalfAt(head), head), new(middle + HalfAt(height), height), new(middle - HalfAt(height), height)], Frost);
        canvas.FillHull([new(middle - HalfAt(head), head), new(middle + HalfAt(head), head), new(middle + HalfAt(head) + 2f, head + 4f), new(middle - HalfAt(head) - 2f, head + 4f)], Ice);
        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                Credit(canvas, credit, up, new Vector2(middle, slot == 0 ? 122f : 184f), 0.5f, Slate, Black, new Vector2(0f, -60f));
            }
        }

        Sweep(canvas, part, beats, Frost);
    }

    /// <summary>Somebody sitting, as much of them as is over a table's edge: a head and a pair of shoulders.</summary>
    private static void Sitter(HudCanvas canvas, Vector2 at, float size, Color ink)
    {
        canvas.Disc(at - new Vector2(0f, size * 1.1f), size * 0.56f, ink);
        canvas.FillHull([new(at.X - size * 0.5f, at.Y - size * 0.6f), new(at.X + size * 0.5f, at.Y - size * 0.6f), new(at.X + size * 1.05f, at.Y - size * 0.1f), new(at.X + size * 1.1f, at.Y + size * 1.6f), new(at.X - size * 1.1f, at.Y + size * 1.6f), new(at.X - size * 1.05f, at.Y - size * 0.1f)], ink);
    }

    /// <summary>
    /// A beach, a palm and a deckchair with somebody in it, for exactly two bars. Then a helicopter comes over the headland on every hit, and
    /// boats under them, and the chair has nobody in it.
    /// </summary>
    private static void DrawHoliday(HudCanvas canvas, ReelPart part, float beats)
    {
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f;
        const float shore = 176f;
        Fill(canvas, Frost);
        canvas.Disc(new Vector2(middle + 62f, 92f), 38f + 2f * Pulse(beats), Ice);
        for (int ray = 0; ray < 12; ray++)
        {
            float angle = beats * 0.08f + ray * MathHelper.TwoPi / 12f;
            Vector2 along = new(MathF.Cos(angle), MathF.Sin(angle));
            canvas.Line(new Vector2(middle + 62f, 92f) + along * 45f, new Vector2(middle + 62f, 92f) + along * 54f, 2f, Ice);
        }

        // The sea, the headland, and the fall coming off it.
        canvas.Rect(0, 134, width, 60, Ice);
        canvas.FillHull([new(-10f, 142f), new(-10f, 62f), new(middle - 128f, 74f), new(middle - 104f, 142f)], Slate);
        canvas.Rect((int)middle - 136, 78, 9, 64, Frost);
        for (int drop = 0; drop < 5; drop++)
        {
            canvas.Rect((int)middle - 134 + drop % 2 * 3, 78 + (int)((beats * 26f + drop * 13f) % 62f), 2, 7, Ice);
        }

        canvas.Disc(new Vector2(middle - 131f, 143f), 9f + Pulse(beats * 2f) * 2f, Frost);
        for (int wave = 0; wave < 14; wave++)
        {
            float x = (wave * 47f + beats * (6f + wave % 3 * 3f)) % (width + 40f) - 20f;
            canvas.Rect((int)x, 140 + wave * 5 % 34, 18, 1, Frost);
        }

        // Helicopters: from beyond the headland, one to a hit after the first, each lower and nearer; and a boat with every other one.
        for (int hit = 1; hit < part.Hits.Count; hit++)
        {
            float age = beats - part.Hits[hit];
            if (age < 0f)
            {
                continue;
            }

            float size = 13f + hit * 3.2f, x = middle - 190f + Arrive(age / 5f) * (110f + hit * 42f) + MathF.Sin(beats * 0.9f + hit) * 5f;
            Helicopter(canvas, new Vector2(x, 58f + hit % 3 * 22f + MathF.Sin(beats * 1.3f + hit * 2f) * 3f), size, beats, Black);
            if (hit % 2 == 0)
            {
                float run = -60f + age * 25f;
                Boat(canvas, new Vector2(run % (width + 120f) - 20f, 152f + hit * 3f + MathF.Abs(MathF.Sin(beats * 2.4f + hit)) * -4f), 17f + hit * 2f, Black);
            }
        }

        // The beach, the palm, and the chair.
        canvas.FillHull([new(-4f, shore + 10f), new(middle, shore), new(width + 4f, shore + 6f), new(width + 4f, height + 4f), new(-4f, height + 4f)], Black);
        float lean = beats >= 8f ? 5f + 5f * MathF.Sin(beats * 5f) : 2f * MathF.Sin(beats * 0.8f), palm = middle + 132f;
        Vector2 crown = new(palm - 12f - lean, 88f);
        canvas.FillHull([new(palm - 4f, 190f), new(palm + 6f, 190f), new(crown.X + 3f, crown.Y), new(crown.X - 2f, crown.Y)], Black);
        for (int leaf = 0; leaf < 7; leaf++)
        {
            float angle = -MathF.PI + leaf * MathF.PI / 6f, reach = 38f + 6f * Scatter(leaf, 91);
            Vector2 tip = crown + new Vector2(MathF.Cos(angle) * reach - lean, MathF.Sin(angle) * reach * 0.55f + 13f), rise = crown + new Vector2(MathF.Cos(angle) * reach * 0.5f - lean * 0.4f, MathF.Sin(angle) * reach * 0.6f - 4f);
            canvas.FillHull([crown, rise, tip, crown + new Vector2(0f, 4f)], Black);
        }

        float chair = middle - 58f, fled = beats - 15.5f, flat = Math.Clamp(beats - 16f, 0f, 1f);
        canvas.Line(new Vector2(chair - 16f, shore - 14f + 13f * flat), new Vector2(chair + 14f, shore + 3f), 3f, Black);
        canvas.Line(new Vector2(chair - 10f, shore + 4f), new Vector2(chair + 8f, shore - 8f + 10f * flat), 2f, Black);
        if (fled < 0f)
        {
            // Lying back in it with one knee up, and sitting up when the first of them is heard.
            float up = Arrive((beats - 8.5f) * 2f);
            Vector2 seat = new(chair + 1f, shore - 5f), shoulders = seat + new Vector2(-11f + 8f * up, -7f - 7f * up);
            canvas.Line(seat, shoulders, 6f, Black);
            canvas.Disc(shoulders + new Vector2(-2f + 2f * up, -6f), 4f, Black);
            canvas.Rect((int)(shoulders.X - 9f + 2f * up), (int)shoulders.Y - 9, 14, 2, Black);
            canvas.Line(seat, seat + new Vector2(10f, -8f), 4f, Black);
            canvas.Line(seat + new Vector2(10f, -8f), seat + new Vector2(17f, 3f), 4f, Black);
        }
        else
        {
            GuardClips.Run.Clip.Sample(beats * part.BeatSeconds * 1.5f, Posed);
            Figure(canvas, Posed, new Vector2(chair + 6f + fled * 26f, shore + 6f), 19f, 1, Black);
        }

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                Credit(canvas, credit, up, slot == 0 ? new Vector2(middle - 152f, 10f) : new Vector2(middle + 152f, 203f), slot, slot == 0 ? Slate : Ice, slot == 0 ? Black : Frost, new Vector2(slot == 0 ? -260f : 260f, 0f));
            }
        }

        Sweep(canvas, part, beats, Deep);
    }

    /// <summary>A helicopter from the side, nose down and coming on to the right: its rotor is a line that is long, then short.</summary>
    private static void Helicopter(HudCanvas canvas, Vector2 at, float size, float beats, Color ink)
    {
        Vector2 P(float x, float y) => new(at.X + x * size, at.Y + (y + x * 0.12f) * size);
        canvas.FillHull([P(1.1f, 0.1f), P(0.8f, -0.36f), P(0.1f, -0.5f), P(-0.6f, -0.3f), P(-0.5f, 0.3f), P(0.6f, 0.42f)], ink);
        canvas.FillHull([P(-0.4f, -0.3f), P(-0.4f, 0.04f), P(-2f, -0.2f), P(-2f, -0.34f)], ink);
        canvas.FillHull([P(-1.86f, -0.26f), P(-2.06f, -0.26f), P(-2.26f, -0.8f), P(-2.06f, -0.8f)], ink);
        canvas.Rect((int)P(0.1f, 0f).X - 1, (int)P(0.1f, -0.76f).Y, 2, (int)(size * 0.3f) + 1, ink);
        float blade = size * (1.1f + 0.9f * MathF.Abs(MathF.Sin(beats * 17f)));
        canvas.Line(P(0.1f, -0.76f) - new Vector2(blade, blade * 0.1f), P(0.1f, -0.76f) + new Vector2(blade, blade * 0.1f), 2f, ink);
        canvas.Line(P(-0.5f, 0.62f), P(0.8f, 0.62f), 1f, ink);
        canvas.Line(P(-0.2f, 0.3f), P(-0.2f, 0.62f), 1f, ink);
        canvas.Line(P(0.4f, 0.4f), P(0.4f, 0.62f), 1f, ink);
    }

    /// <summary>A fast boat with its nose up, two in it, and what it throws up behind.</summary>
    private static void Boat(HudCanvas canvas, Vector2 at, float size, Color ink)
    {
        Vector2 P(float x, float y) => new(at.X + x * size, at.Y + y * size);
        canvas.FillHull([P(-1f, 0f), P(1.3f, -0.34f), P(0.7f, 0.24f), P(-0.9f, 0.3f)], ink);
        canvas.FillHull([P(0f, -0.1f), P(0.16f, -0.5f), P(0.3f, -0.5f), P(0.5f, -0.16f)], ink);
        canvas.Disc(P(-0.2f, -0.52f), size * 0.15f, ink);
        canvas.FillHull([P(-0.4f, 0f), P(-0.32f, -0.4f), P(-0.06f, -0.4f), P(0f, 0f)], ink);
        canvas.Disc(P(-0.66f, -0.46f), size * 0.15f, ink);
        canvas.FillHull([P(-0.86f, 0f), P(-0.78f, -0.34f), P(-0.52f, -0.34f), P(-0.46f, 0f)], ink);
        canvas.FillHull([P(-1f, 0.3f), P(-1.1f, -0.1f), P(-2f, -0.3f), P(-1.7f, 0.32f)], Frost);
    }

    /// <summary>
    /// A castle in the snow, and one lit window with bars in it and Eagle behind them. Sparrow comes down past it on a rope, head first; the
    /// window goes; and on the last two hits they both leave by it.
    /// </summary>
    private static void DrawPrison(HudCanvas canvas, ReelPart part, float beats)
    {
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f, gone = beats - part.Hits[2], leave = beats - part.Hits[3];
        Fill(canvas, Deep);
        canvas.Disc(new Vector2(middle - 110f, 46f), 30f, Slate);

        // The wall, with its courses, and the window in it.
        int wall = (int)middle + 36;
        canvas.Rect(wall, 0, width - wall, height, Black);
        for (int course = 0; course < 12; course++)
        {
            for (int stone = 0; stone < 6; stone++)
            {
                canvas.Rect(wall + 4 + stone * 34 + course % 2 * 17, course * 20 + 2, 30, 1, new Color(26, 34, 46));
            }
        }

        const float left = 58f, wide = 82f, top = 62f, sill = 186f;
        float centre = middle + left + wide / 2f;
        canvas.Disc(new Vector2(centre, top), wide / 2f, Ice);
        canvas.Rect((int)(middle + left), (int)top, (int)wide, (int)(sill - top), Ice);
        if (leave < 0f)
        {
            Idle.Sample(beats * part.BeatSeconds, Posed);
            Figure(canvas, Posed, new Vector2(centre - 18f, sill), 58f, gone < 0f ? 0 : -1, Slate);
        }

        if (gone < 0f)
        {
            for (int bar = 0; bar < 5; bar++)
            {
                canvas.Rect((int)(middle + left + 7f + bar * 16f), (int)(top - 40f), 4, (int)(sill - top + 40f), Black);
            }

            canvas.Rect((int)(middle + left), 118, (int)wide, 4, Black);
        }
        else if (gone < 5f)
        {
            // The glass, and what were the bars, on their way down.
            Burst(canvas, new Vector2(centre, 120f), 70f * MathF.Max(0f, 1f - gone), 5, Frost);
            for (int shard = 0; shard < 26; shard++)
            {
                Vector2 at = new(centre + (Scatter(shard, 95) - 0.5f) * (60f + 70f * gone), 60f + Scatter(shard, 96) * 110f + 26f * gone * gone);
                canvas.TurnedRect(at, new Vector2(3f + 7f * Scatter(shard, 97), 3f), gone * 3f + shard, shard % 3 == 0 ? Black : Frost);
            }
        }

        // The rope, and whoever is on it, upside down. It starts from nowhere anybody can see.
        float down = Arrive((beats - 4f) / 5f), swing = MathF.Sin(beats * 0.9f) * 5f * down;
        if (leave < 0f)
        {
            // (To the right of the window's middle, or the gun is in among the words.)
            Vector2 hangs = new(centre + 14f + swing, -40f + 116f * down);
            canvas.Line(new Vector2(centre + 14f, 0f), hangs, 2f, Frost);
            Pose.Blend(Poses.Stand, Poses.Aim, gone < 0f ? 0.25f : 1f, Posed);
            Figure(canvas, Posed, hangs, 48f, 1, Frost, MathF.PI, armed: true);
        }
        else
        {
            // Out, both of them, on one line across the whole picture, over the top of the words.
            Vector2 high = new(width + 20f, -6f), low = new(-20f, 32f);
            canvas.Line(high, low, 2f, Frost);
            for (int one = 0; one < 2; one++)
            {
                float share = (leave - one * 1.4f) / 6f;
                if (share is > 0f and < 1.1f)
                {
                    Vector2 grip = Vector2.Lerp(new Vector2(centre, high.Y + (low.Y - high.Y) * ((high.X - centre) / (high.X - low.X))), low, share);
                    Posed.CopyFrom(Poses.Stand);
                    Figure(canvas, Posed, grip + new Vector2(6f, 62f), 34f, -1, one == 0 ? Frost : Ice, 0.22f);
                }
            }
        }

        // The battlements, and the night shift going round and round on them.
        const int walk = 214;
        canvas.Rect(0, walk, width, height - walk, Frost);
        for (int merlon = -1; merlon < width / 26 + 1; merlon++)
        {
            canvas.Rect(merlon * 26 + 4, walk - 7, 14, 8, Frost);
        }

        for (int guard = 0; guard < 5; guard++)
        {
            float x = (guard * 92f + Stepping(beats) * 9f) % (width + 60f) - 30f;
            GuardClips.Run.Clip.Sample(beats * part.BeatSeconds * 0.8f + guard * 0.2f, Posed);
            Figure(canvas, Posed, new Vector2(x, height - 2f), 14f, 1, Black);
        }

        // Snow, in front of all of it.
        for (int flake = 0; flake < 70; flake++)
        {
            float fall = (Scatter(flake, 98) * height + beats * (13f + 12f * Scatter(flake, 99))) % height, x = (Scatter(flake, 100) * width + MathF.Sin(beats * 0.7f + flake) * 8f + width - beats * 5f % width) % width;
            int size = flake % 5 == 0 ? 2 : 1;
            canvas.Rect((int)x, (int)fall, size, size, Frost);
        }

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                // A little of the night behind it, so that no snow falls through the letters.
                Vector2 at = new(middle - 152f, slot == 0 ? 104f : 152f);
                float wideWords = MathF.Max(HudCanvas.TextWidth(credit.Role.Length), HudCanvas.TextWidth(credit.Name.Length, 2));
                canvas.Rect((int)(at.X - 260f * (1f - Arrive(up * 2.5f))) - 5, (int)at.Y - 4, (int)wideWords + 10, 34, Deep);
                Credit(canvas, credit, up, at, 0f, Ice, Frost, new Vector2(-260f, 0f));
            }
        }

        Sweep(canvas, part, beats, Black);
    }
}
