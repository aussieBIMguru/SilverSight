using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Bodies;

namespace SilverSight.Game.Screens;

// The reel's colour half (R37): missiles, money, the volcano; then the mark again, the homage, and black.
internal static partial class ReelPainter
{
    /// <summary>Where each of the money scene's bombs goes off: across from the middle of the picture, and down it.</summary>
    private static readonly Vector2[] BombPlaces = [new(-118f, 150f), new(96f, 172f), new(-150f, 118f), new(16f, 176f), new(-70f, 170f), new(150f, 168f), new(-142f, 140f), new(50f, 174f), new(-20f, 172f), new(132f, 170f), new(-128f, 130f), new(76f, 172f)];

    /// <summary>
    /// The first colour: a red sun, and a missile going up across it with every pair, on whichever side
    /// the credits aren't. The credits climb as it does.
    /// </summary>
    private static void DrawMissiles(HudCanvas canvas, ReelPart part, float beats, bool calm)
    {
        int width = canvas.Width, height = canvas.Height, pair = Math.Min(2, (int)(beats / 8f));
        float middle = width / 2f, since = beats - pair * 8f;
        const float ground = 212f;
        Fill(canvas, Black);
        Vector2 sun = new(middle, 128f);
        canvas.Disc(sun, 112f + 4f * Pulse(beats), Soot);
        canvas.Disc(sun, 94f + 5f * Pulse(beats), Red);

        int side = pair == 1 ? -1 : 1;

        // Others, a long way off: a thread of fire each, bending over as they climb. All on the missile's
        // side of the picture, where there are no words for them to run through.
        for (int far = 0; far < 4; far++)
        {
            float up = since - far * 1.4f - 1f;
            if (up <= 0f)
            {
                continue;
            }

            float foot = middle + side * (44f + far * 44f), lean = side * (8f + 26f * Scatter(far + pair * 4, 22)), top = MathF.Min(up / 5f, 1.2f);
            Vector2 last = new(foot, ground);
            for (int piece = 1; piece <= 14; piece++)
            {
                float share = top * piece / 14f;
                Vector2 next = new(foot + lean * share * share, ground - share * 230f);
                canvas.Line(last, next, piece > 11 ? 2f : 1f, piece > 11 ? Yellow : Orange);
                last = next;
            }

            canvas.Disc(last, 3f, White);
        }

        float at = middle + side * 104f, climb = MathF.Max(0f, since - 1f), rise = 24f * climb * climb;
        float shake = !calm && since < 1.6f ? MathF.Sin(beats * 60f) * 1.5f : 0f;
        DrawSmoke(canvas, new Vector2(at, ground), since, rise);

        // The ground, and the gantry it stood against.
        canvas.Rect(0, (int)ground, width, height - (int)ground, Black);
        canvas.Rect(0, (int)ground, width, 2, Orange);
        int tower = (int)at + side * 26;
        canvas.Rect(tower - 3, 78, 6, (int)ground - 78, Black);
        for (int rung = 0; rung < 8; rung++)
        {
            canvas.Line(new Vector2(tower - 8f, 84f + rung * 16f), new Vector2(tower + 8f, 92f + rung * 16f), 2f, Black);
        }

        if (rise < 330f)
        {
            Missile(canvas, new Vector2(at + shake, ground - 8f - rise), beats, lit: true);
        }

        if (!calm && since < 0.25f)
        {
            Fill(canvas, Yellow);
        }

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                float y = slot == 0 ? 62f : 128f;
                Vector2 place = side > 0 ? new Vector2(middle - 150f, y) : new Vector2(middle + 150f, y - 22f);
                Vector2 shade = new(1f, 1f);

                // Black under it by a pixel, so that it holds over the edge of the sun.
                Credit(canvas, credit, up, place + shade, side > 0 ? 0f : 1f, Black, Black, new Vector2(-side * 260f, 40f * side), 0.13f);
                Credit(canvas, credit, up, place, side > 0 ? 0f : 1f, Yellow, White, new Vector2(-side * 260f, 40f * side), 0.13f);
            }
        }

        Sweep(canvas, part, beats, Red);
    }

    /// <summary>A missile standing on its tail: white one side and dark the other, as if cut from two papers.</summary>
    private static void Missile(HudCanvas canvas, Vector2 foot, float beats, bool lit)
    {
        const float half = 15f, tall = 112f;
        Vector2 P(float x, float up) => new(foot.X + x, foot.Y - up);
        if (lit)
        {
            float lick = 50f + 14f * MathF.Sin(beats * 41f) + 8f * MathF.Sin(beats * 67f);
            canvas.FillHull([P(-13f, 2f), P(13f, 2f), P(8f, -lick * 0.6f), P(0f, -lick), P(-8f, -lick * 0.6f)], Orange);
            canvas.FillHull([P(-8f, 2f), P(8f, 2f), P(0f, -lick * 0.62f)], Yellow);
            canvas.FillHull([P(-4f, 2f), P(4f, 2f), P(0f, -lick * 0.3f)], White);
        }

        canvas.FillHull([P(-half, 34f), P(-half, 4f), P(-half - 13f, -4f), P(-half - 13f, 12f)], White);
        canvas.FillHull([P(half, 34f), P(half, 4f), P(half + 13f, -4f), P(half + 13f, 12f)], Grey);
        canvas.FillHull([P(-half, 0f), P(half, 0f), P(half, tall), P(10f, tall + 20f), P(0f, tall + 36f), P(-10f, tall + 20f), P(-half, tall)], White);
        canvas.FillHull([P(3f, 0f), P(half, 0f), P(half, tall), P(10f, tall + 20f), P(3f, tall + 32f)], new Color(120, 116, 112));
        canvas.Rect((int)(foot.X - half), (int)(foot.Y - tall), (int)half * 2, 5, Black);
        canvas.Rect((int)(foot.X - half), (int)(foot.Y - 40f), (int)half * 2, 5, Black);
        Mark(canvas, new Vector2(foot.X, foot.Y - 76f), 8f, 2f, Black);
    }

    /// <summary>The smoke a launch leaves: banks of it rolling out along the ground, and a column up after it.</summary>
    private static void DrawSmoke(HudCanvas canvas, Vector2 foot, float since, float rise)
    {
        for (int puff = 0; puff < 22; puff++)
        {
            float rolled = Arrive(since / (4f + Scatter(puff, 31) * 3f)) * (30f + Scatter(puff, 32) * 90f), way = puff % 2 == 0 ? 1f : -1f;
            float size = 6f + Arrive(since / 3f) * (8f + Scatter(puff, 33) * 14f);
            Color ink = since < 1.2f ? Orange : puff % 3 == 0 ? new Color(150, 60, 30) : puff % 3 == 1 ? new Color(84, 34, 26) : Soot;
            canvas.Disc(foot + new Vector2(rolled * way, -size * 0.5f), size, ink);
        }

        for (float up = 0f; up < MathF.Min(rise, 260f); up += 13f)
        {
            float wide = 7f + MathF.Min(9f, (rise - up) * 0.05f);
            canvas.Disc(foot + new Vector2(MathF.Sin(up * 0.2f + since) * 3f, -up), wide, ((int)(up / 13f) & 1) == 0 ? new Color(150, 60, 30) : new Color(84, 34, 26));
        }
    }

    /// <summary>
    /// Money, stacking up along the foot of the picture a layer a beat, while bombs come down among it. The
    /// credits are on banknotes of the house that pays for both.
    /// </summary>
    private static void DrawMoney(HudCanvas canvas, ReelPart part, float beats, bool calm)
    {
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f;
        Fill(canvas, Red);
        float since = CreditsReel.SinceHit(part, beats);
        for (int ray = 0; ray < 12; ray++)
        {
            // Rays of a darker red, turning a notch a beat.
            float angle = Stepping(beats) * 0.13f + ray * MathHelper.TwoPi / 12f;
            Vector2 from = new(middle, 170f);
            canvas.FillHull([from, from + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 420f, from + new Vector2(MathF.Cos(angle + 0.26f), MathF.Sin(angle + 0.26f)) * 420f], new Color(168, 22, 22));
        }

        for (int bomb = 0; bomb < part.Hits.Count; bomb++)
        {
            float age = beats - part.Hits[bomb];
            Vector2 place = new(middle + BombPlaces[bomb].X, BombPlaces[bomb].Y);
            if (age is >= 0f and < 3f)
            {
                // Out fast, then eaten from the middle.
                float reach = 74f * Arrive(age * 1.1f);
                Burst(canvas, place, reach, bomb, Orange);
                Burst(canvas, place, reach * 0.72f, bomb + 9, Yellow);
                canvas.Disc(place, reach * 0.3f * MathF.Max(0f, 1f - age), White);
                canvas.Disc(place, reach * 0.62f * Math.Clamp(age - 1f, 0f, 1.6f), Ember);
            }
            else if (age is < 0f and > -2f)
            {
                Bomb(canvas, new Vector2(place.X, place.Y + age * 110f), 1f);
            }
        }

        // Loose notes coming down.
        for (int note = 0; note < 26; note++)
        {
            float fall = (Scatter(note, 41) * 260f + beats * (16f + 14f * Scatter(note, 42))) % 260f - 10f;
            Vector2 at = new(Scatter(note, 43) * width + MathF.Sin(beats * 1.4f + note) * 9f, fall);
            float tilt = MathF.Sin(beats * 1.9f + note * 2f);
            canvas.TurnedRect(at, new Vector2(17f, 9f), tilt, Black);
            canvas.TurnedRect(at, new Vector2(14f, 6f), tilt, Yellow);
        }

        // The stacks: every beat another bundle on each, tallest at the sides.
        const int across = 27, layer = 6;
        int columns = width / across + 1;
        for (int column = 0; column < columns; column++)
        {
            float edge = MathF.Abs(column - (columns - 1) / 2f) / (columns / 2f);
            int layers = (int)Math.Min(4f + edge * 9f + Scatter(column, 44) * 4f, MathF.Floor(beats * 0.75f) + 1f + (int)(Scatter(column, 45) * 2f));
            int x = column * across + (int)(Scatter(column, 46) * 5f) - 6;
            for (int at = 0; at < layers; at++)
            {
                int y = height - (at + 1) * layer, nudge = (int)(Scatter(at, column) * 3f);
                canvas.Rect(x + nudge, y, across - 3, layer, Black);
                canvas.Rect(x + nudge + 1, y + 1, across - 5, layer - 2, at == layers - 1 ? Yellow : Orange);
                canvas.Rect(x + nudge + 9, y + 1, 5, layer - 2, Black);
            }
        }

        if (!calm && since < 0.18f)
        {
            Fill(canvas, Yellow * 0.5f);
        }

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                float left = middle - (slot == 0 ? 152f : 112f), top = slot == 0 ? 16f : 84f;
                Banknote(canvas, new Vector2(left, top - 170f * (1f - Arrive(up * 2f))), credit);
            }
        }

        Sweep(canvas, part, beats, Soot);
    }

    /// <summary>A banknote with a credit for its denomination, and the Meridian's mark where a head of state would be.</summary>
    private static void Banknote(HudCanvas canvas, Vector2 at, ReelCredit credit)
    {
        const int wide = 264, deep = 56;
        int x = (int)at.X, y = (int)at.Y;
        canvas.Rect(x + 4, y + 4, wide, deep, Ember);
        canvas.Rect(x, y, wide, deep, Black);
        canvas.Rect(x + 2, y + 2, wide - 4, deep - 4, Yellow);
        canvas.Rect(x + 5, y + 5, wide - 10, deep - 10, Black);
        canvas.Rect(x + 6, y + 6, wide - 12, deep - 12, Yellow);
        canvas.Disc(new Vector2(x + wide - 34f, y + deep / 2f), 19f, Orange);
        Mark(canvas, new Vector2(x + wide - 34f, y + deep / 2f), 15f, 2f, Black);
        Line(canvas, credit.Role, x + 15f, y + 14f, Ember);
        Line(canvas, credit.Name, x + 15f, y + 27f, Black, 2);
    }

    private static void Bomb(HudCanvas canvas, Vector2 nose, float size)
    {
        Vector2 P(float x, float up) => new(nose.X + x * size, nose.Y - up * size);
        canvas.FillHull([P(0f, 0f), P(8f, 8f), P(10f, 20f), P(6f, 38f), P(-6f, 38f), P(-10f, 20f), P(-8f, 8f)], Black);
        canvas.FillHull([P(-4f, 34f), P(4f, 34f), P(11f, 52f), P(-11f, 52f)], Black);
        canvas.Line(P(-5f, 28f), P(-4f, 12f), 2f, Orange);
    }

    /// <summary>
    /// The volcano, in bars of evening sky. The credits are cut out of the mountain, which is as wide as it
    /// needs to be; somebody in a long coat is leaving down the side of it.
    /// </summary>
    private static void DrawVolcano(HudCanvas canvas, ReelPart part, float beats, bool calm)
    {
        int width = canvas.Width, height = canvas.Height;
        Color[] sky = VolcanoSky;
        int band = height / sky.Length + 1;
        for (int i = 0; i < sky.Length; i++)
        {
            canvas.Rect(0, i * band, width, band, sky[i]);
        }

        float since = CreditsReel.SinceHit(part, beats), shake = !calm && since < 1.2f ? MathF.Sin(beats * 55f) * 2f * (1.2f - since) : 0f;
        Vector2 crater = new(width / 2f + shake, 86f);
        float SlopeAt(float y) => 24f + (y - crater.Y) * 1.24f;

        // Ash, going up and spreading.
        for (int cloud = 0; cloud < 24; cloud++)
        {
            float age = (Scatter(cloud, 51) + beats * 0.07f) % 1f;
            Vector2 at = crater + new Vector2((Scatter(cloud, 52) - 0.5f) * (40f + 420f * age * age), -16f - age * 84f);
            canvas.Disc(at, 9f + 24f * age, cloud % 2 == 0 ? Soot : new Color(66, 14, 16));
        }

        // What is thrown out: a steady fountain, and a great deal more on each hit.
        for (int rock = 0; rock < 90; rock++)
        {
            bool big = rock >= 30;
            float time = big ? since * part.BeatSeconds : (Scatter(rock, 61) + beats * 0.31f) % 1f * 1.5f;
            if (time > 3f)
            {
                continue;
            }

            float across = (Scatter(rock, 62) - 0.5f) * (big ? 330f : 130f), up = big ? 130f + 190f * Scatter(rock, 63) : 90f + 80f * Scatter(rock, 63);
            Vector2 at = crater + new Vector2(across * time, -up * time + 130f * time * time), was = crater + new Vector2(across * (time - 0.07f), -up * (time - 0.07f) + 130f * (time - 0.07f) * (time - 0.07f));
            Color ink = time < 0.4f ? White : time < 1f ? Yellow : time < 1.8f ? Orange : Red;
            canvas.Line(was, at, big ? 4f : 2f, ink);
            canvas.Disc(at, big ? 2f + 3f * Scatter(rock, 64) : 1.5f, ink);
        }

        if (since < 1.5f)
        {
            Burst(canvas, crater, 52f * (1f - since / 1.5f), (int)beats, Yellow);
        }

        // The mountain, its lit lip, and the lava down both flanks: further with every beat.
        canvas.FillHull([new(crater.X - 24f, crater.Y), new(crater.X + 24f, crater.Y), new(crater.X + SlopeAt(height), height), new(crater.X - SlopeAt(height), height)], Black);
        canvas.FillHull([new(crater.X - 24f, crater.Y - 2f), new(crater.X + 24f, crater.Y - 2f), new(crater.X + 17f, crater.Y + 6f), new(crater.X - 17f, crater.Y + 6f)], Yellow);
        float run = Math.Clamp(Stepping(beats) / 20f, 0f, 1f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 last = crater + new Vector2(side * 14f, 2f);
            for (int piece = 1; piece <= (int)(20f * run); piece++)
            {
                float y = crater.Y + piece * (height - crater.Y) / 20f;
                Vector2 next = new(crater.X + side * (SlopeAt(y) - 9f - 3f * MathF.Sin(piece * 1.9f + side)), y);
                canvas.Line(last, next, 7f, Orange);
                canvas.Line(last, next, 3f, Yellow);
                last = next;
            }
        }

        float down = beats / part.Beats, feet = crater.Y + 8f + down * 132f;
        GuardClips.Run.Clip.Sample(beats * part.BeatSeconds * 1.6f, Posed);
        Figure(canvas, Posed, new Vector2(crater.X + SlopeAt(feet) + 3f, feet), 17f, 1, Black);

        for (int slot = 0; slot < 2; slot++)
        {
            if (CreditsReel.CreditAt(part, beats, slot, out float up) is ReelCredit credit)
            {
                Credit(canvas, credit, up, new Vector2(width / 2f, slot == 0 ? 142f : 192f), 0.5f, Orange, White, new Vector2(0f, slot == 0 ? 110f : 60f));
            }
        }

        // The last of it takes the whole picture.
        float end = beats - (part.Beats - 1.5f);
        if (end > 0f)
        {
            float reach = end / 1.5f;
            canvas.Disc(crater, reach * reach * 360f, Orange);
            canvas.Disc(crater, reach * reach * 300f, Yellow);
            canvas.Disc(crater, reach * reach * 210f, White);
        }
    }

    private static readonly Color[] VolcanoSky = [new(48, 8, 14), new(84, 12, 16), new(132, 20, 18), new(180, 38, 20), new(220, 74, 22), new(242, 124, 32), new(250, 172, 52)];

    /// <summary>
    /// Everything stops. The mark, still hot, cooling to white; and the credit that sums it up, cut in two
    /// by its line.
    /// </summary>
    private static void DrawEverything(HudCanvas canvas, ReelPart part, float beats)
    {
        const string rest = "EVERYTHING";
        if (!ReferenceEquals(_everythingOf, part))
        {
            // Cut up once, not at every frame.
            (string all, string by) = (part.Credits[0].Role, part.Credits[0].Name);
            _everythingRole = all[..(all.IndexOf(rest, StringComparison.Ordinal) - 1)];
            _everythingBy = (by[..by.IndexOf(' ')], by[(by.IndexOf(' ') + 1)..]);
            _everythingOf = part;
        }

        Fill(canvas, Black);
        Vector2 middle = new(canvas.Width / 2f, canvas.Height / 2f);
        Color heat = beats < 3f ? Color.Lerp(Yellow, Red, beats / 3f) : Color.Lerp(Red, White, Math.Clamp((beats - 3f) / 3f, 0f, 1f));
        float settle = 1f + 0.25f * (1f - Arrive(beats));
        Mark(canvas, middle, 94f * settle, 4f, heat);

        // The words cut the circle where they cross it.
        int x = (int)middle.X, gap = 9;
        string role = _everythingRole;
        canvas.Rect(x - gap - HudCanvas.TextWidth(role.Length, 2) - 6, 84, HudCanvas.TextWidth(role.Length, 2) + 10, 22, Black);
        canvas.Rect(x + gap - 4, 84, HudCanvas.TextWidth(rest.Length, 2) + 10, 22, Black);
        Line(canvas, role, x - gap - HudCanvas.TextWidth(role.Length, 2), 88f, White, 2);
        Line(canvas, rest, x + gap, 88f, White, 2);
        float name = beats - 4f;
        if (name < 0f)
        {
            return;
        }

        canvas.Rect(x - 12, 108, 24, 13, Black);
        Line(canvas, "BY", x - 5f, 111f, White);
        int wide = HudCanvas.TextWidth(_everythingBy.First.Length, 3);
        canvas.Rect(x - gap - wide - 6, 123, wide + 10, 30, Black);
        float slide = 160f * (1f - Arrive(name * 1.5f));
        Line(canvas, _everythingBy.First, x - gap - wide - slide, 128f, White, 3);
        Line(canvas, _everythingBy.Last, x + gap + slide, 128f, White, 3);
    }

    private static ReelPart? _everythingOf;
    private static string _everythingRole = string.Empty;
    private static (string First, string Last) _everythingBy = (string.Empty, string.Empty);

    /// <summary>What it is all a homage to, over the boat home and the dawn.</summary>
    private static void DrawHomage(HudCanvas canvas, ReelPart part, float beats)
    {
        int width = canvas.Width, height = canvas.Height;
        float middle = width / 2f, rise = beats * 0.9f;
        const int sea = 190;
        Fill(canvas, Black);
        canvas.Rect(0, 126, width, 24, Soot);
        canvas.Rect(0, 150, width, 20, Ember);
        canvas.Rect(0, 170, width, 20, Red);
        Vector2 sun = new(middle, 206f - rise);
        canvas.Disc(sun, 46f, Orange);
        canvas.Disc(sun, 40f, Yellow);

        // The island behind, still smoking.
        canvas.FillHull([new(middle - 128f, 158f), new(middle - 116f, 158f), new(middle - 70f, sea), new(middle - 176f, sea)], Black);
        for (int puff = 0; puff < 7; puff++)
        {
            canvas.Disc(new Vector2(middle - 122f + puff * 7f + beats * 0.6f, 154f - puff * 5f), 4f + puff, Black);
        }

        canvas.Rect(0, sea, width, height - sea, Black);
        for (int glint = 0; glint < 9; glint++)
        {
            int half = (int)(44f - glint * 3f + MathF.Sin(beats * 2f + glint * 1.7f) * 7f);
            canvas.Rect((int)middle - half, sea + 3 + glint * 5, half * 2, 2, glint % 2 == 0 ? Orange : Yellow);
        }

        // The boat, riding along the skyline so that it is black on the sun, and the one in it.
        float bob = MathF.Sin(beats * 1.1f) * 1.2f, boat = middle - 12f + beats * 1.4f;
        Idle.Sample(beats * part.BeatSeconds, Posed);
        Figure(canvas, Posed, new Vector2(boat - 6f, sea - 5f + bob), 17f, 1, Black);
        canvas.FillHull([new(boat - 26f, sea - 9f + bob), new(boat + 34f, sea - 12f + bob), new(boat + 22f, sea + 2f), new(boat - 22f, sea + 2f)], Black);
        for (int bird = 0; bird < 5; bird++)
        {
            Bird(canvas, new Vector2(middle + 60f + bird * 17f + beats * 3f, 150f - (bird % 3) * 8f), 5f, MathF.Sin(beats * 6f + bird), 1, Black);
        }

        HomageWords(canvas, beats, CreditsReel.ActOne.ThanksBeat);
        ToBlack(canvas, part, beats);
    }

    /// <summary>What the game is a homage to, and then, from a beat, whose those things are: the same words in both reels.</summary>
    private static void HomageWords(HudCanvas canvas, float beats, float thanksBeat)
    {
        float middle = canvas.Width / 2f;
        ReadOnlySpan<(float At, float Y, int Scale)> set = [(0f, 14f, 1), (0.5f, 28f, 2), (1f, 48f, 1), (3f, 64f, 3), (4f, 90f, 1), (5f, 102f, 3)];
        for (int i = 0; i < set.Length; i++)
        {
            string words = CreditsReel.Homage[i];
            float up = beats - set[i].At;
            if (up > 0f && beats < thanksBeat)
            {
                Centred(words, set[i].Y, (set[i].Scale == 3 ? Yellow : i == 0 ? Orange : White) * Arrive(up), set[i].Scale);
            }
        }

        // Whose they are, a beat apart, and that this is nothing to do with them.
        float thanks = beats - thanksBeat;
        if (thanks > 0f)
        {
            Centred("WITH THANKS TO", 8f, Orange * Arrive(thanks), 1);
            for (int i = 0; i < CreditsReel.Thanks.Count; i++)
            {
                float up = thanks - 0.5f - i;
                if (up > 0f)
                {
                    Centred(CreditsReel.Thanks[i].Role, 24f + i * 29f, White * Arrive(up), 1);
                    Centred(CreditsReel.Thanks[i].Name, 34f + i * 29f, Yellow * Arrive(up), 2);
                }
            }

            for (int i = 0; i < CreditsReel.NotAffiliated.Count && thanks > 4f; i++)
            {
                Centred(CreditsReel.NotAffiliated[i], 114f + i * 10f, White * Arrive(thanks - 4f), 1);
            }
        }

        void Centred(string words, float y, Color ink, int scale) =>
            Line(canvas, words, middle - HudCanvas.TextWidth(words.Length, scale) / 2f, y, ink, scale);
    }

    /// <summary>Down, over a part's last beat, to the black the name comes out of.</summary>
    private static void ToBlack(HudCanvas canvas, ReelPart part, float beats)
    {
        float end = beats - (part.Beats - 1f);
        if (end > 0f)
        {
            Fill(canvas, Color.Black * Math.Min(1f, end));
        }
    }
}
