using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Hud;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

/// <summary>
/// Every screen outside a mission, drawn as Registry paperwork (R14): no floating menus, only things on a
/// desk that are opened, signed, stamped or shredded. It draws what <see cref="ScreenFlow"/> says and decides
/// nothing. Layout keeps whatever must be read inside the middle 320 pixels, so 4:3 loses only desk.
/// </summary>
/// <remarks>The cases, the dossier and the two forms a mission ends on are in <c>PaperScreens.Cases.cs</c>.</remarks>
public static partial class PaperScreens
{
    /// <summary>The width everything that must be read fits inside.</summary>
    private const int ReadWidth = 320;

    private static readonly string[] ClearanceNames = ["Agent", "Secret Agent", "Covert Agent"];
    private static readonly string[] ClearanceFor = ["For anyone. Most finish on the first or second try.", "A real challenge, but manageable.", "The best only. Learn the place, then do it."];
    private static readonly Color[] ClearanceBand = [new(92, 124, 96), new(70, 98, 142), new(148, 62, 54)];
    private static readonly Color Silver = new(198, 206, 216);

    /// <summary>Draws the screen the flow is on.</summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="flow">The flow, read only.</param>
    /// <param name="scene">The game's last picture, for the photograph on a casualty form; null for none.</param>
    public static void Draw(HudCanvas canvas, ScreenFlow flow, Texture2D? scene)
    {
        switch (flow.Screen)
        {
            case FlowScreen.Credits:
                DrawCredits(canvas, flow.Clock);
                break;
            case FlowScreen.Spy:
                DrawSpy(canvas, flow.Clock);
                break;
            case FlowScreen.Title:
                DrawTitle(canvas, flow.Clock);
                break;
            case FlowScreen.Files or FlowScreen.Shred:
                DrawFiles(canvas, flow);
                break;
            case FlowScreen.Designer:
                DrawDesignerList(canvas, flow);
                break;
            case FlowScreen.Clearance:
                DrawClearance(canvas, flow);
                break;
            case FlowScreen.Cases:
                DrawCases(canvas, flow);
                break;
            case FlowScreen.Dossier:
                DrawDossier(canvas, flow, scene);
                break;
            case FlowScreen.Casualty:
                DrawCasualty(canvas, flow, scene);
                break;
            case FlowScreen.Report:
                DrawReport(canvas, flow);
                break;
        }
    }

    /// <summary>The left edge of the middle 320 pixels.</summary>
    private static int Left(HudCanvas canvas) => (canvas.Width - Math.Min(ReadWidth, canvas.Width)) / 2;

    /// <summary>Two microfilm slides: an index card on black, every line but one blacked out.</summary>
    private static void DrawCredits(HudCanvas canvas, float clock)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(6, 6, 7));
        bool second = clock >= ScreenFlow.CreditsSeconds / 2f;
        Rectangle card = new(canvas.Width / 2 - 104, canvas.Height / 2 - 52, 208, 104);

        // The projector's light, and the card in it, ruled like an index card.
        canvas.Rect(card.X - 14, card.Y - 12, card.Width + 28, card.Height + 24, new Color(22, 22, 20));
        Paper.Page(canvas, card, Paper.Card);
        canvas.Rect(card.X, card.Y + 17, card.Width, 1, new Color(190, 96, 88));
        for (int rule = 0; rule < 6; rule++)
        {
            canvas.Rect(card.X, card.Y + 31 + rule * 13, card.Width, 1, new Color(150, 172, 196) * 0.6f);
        }

        Paper.Type(canvas, second ? "REGISTRY  card 2 of 2" : "REGISTRY  card 1 of 2", card.X + 8, card.Y + 6, Paper.Faded);
        int shown = second ? 2 : 1;
        int[] bars = second ? [22, 28, 0, 14] : [26, 0, 18, 30];
        for (int line = 0; line < 4; line++)
        {
            int y = card.Y + 22 + line * 13 + 13;
            if (line == shown)
            {
                Paper.Type(canvas, second ? "AUTHOR: GAVIN NICHOLLS" : "PRODUCED WITH: CLAUDE CODE", card.X + 10, y - 9);
            }
            else
            {
                Paper.Bar(canvas, card.X + 10, y - 9, bars[line]);
            }
        }
    }

    /// <summary>
    /// The spy, watched through a long lens. A stand-in drawn flat until the real one (R14 P3: a real
    /// figure and real clips, in the engine): the same beats, at the same times.
    /// </summary>
    private static void DrawSpy(HudCanvas canvas, float clock)
    {
        int width = canvas.Width, height = canvas.Height;

        // Shutter clicks freeze the picture for a moment.
        float[] clicks = [1.5f, 3f, 4.2f];
        float time = clock;
        int frame = 1;
        foreach (float click in clicks)
        {
            frame += clock >= click ? 1 : 0;
            time = clock >= click && clock < click + 0.15f ? click : time;
        }

        if (clock >= 6.35f)
        {
            // After the shot: black, the cracks and the ring.
            canvas.Rect(0, 0, width, height, new Color(4, 4, 5));
            DrawLens(canvas, TitleRing(canvas), LensRadius, cracked: true, 1f);
            return;
        }

        // A street at night: sky, a long concrete wall, snow on the ground, one lamp.
        canvas.Rect(0, 0, width, height, new Color(22, 28, 38));
        canvas.Rect(0, 62, width, 110, new Color(58, 66, 80));
        canvas.Rect(0, 172, width, height - 172, new Color(112, 124, 140));
        int lampX = (int)(width * 0.66f);
        for (int glow = 5; glow >= 1; glow--)
        {
            canvas.TurnedRect(new Vector2(lampX, 96f), new Vector2(34f * glow, 30f * glow), 0f, new Color(190, 204, 222) * 0.05f);
        }

        canvas.Rect(lampX, 56, 2, 116, new Color(14, 16, 20));
        canvas.Rect(lampX - 5, 54, 12, 3, new Color(14, 16, 20));

        // Snow, falling.
        for (int flake = 0; flake < 46; flake++)
        {
            float seedX = flake * 0.618f % 1f, seedY = flake * 0.371f % 1f;
            int x = (int)(seedX * width + MathF.Sin(clock + flake) * 3f), y = (int)((seedY * height + clock * (22f + flake % 5 * 6f)) % height);
            canvas.Rect(x, y, 1, 1, new Color(210, 218, 228) * 0.7f);
        }

        // The figure: solid black, a long coat. Walks in, stops at 4.2, turns at 5.2, raises a hand at 5.6.
        float stop = width * 0.5f;
        float figureX = time < 4.2f ? MathHelper.Lerp(-16f, stop, time / 4.2f) : stop;
        bool walking = time < 4.2f, facing = clock >= 5.2f, aiming = clock >= 5.6f;
        int feet = 174, sway = walking ? (int)(MathF.Sin(time * 9f) * 1.5f) : 0;
        Color black = new(4, 4, 5);
        int bodyWidth = facing ? 15 : 11, fx = (int)figureX;
        canvas.Rect(fx - bodyWidth / 2, feet - 44 + sway, bodyWidth, 30, black);
        canvas.Rect(fx - bodyWidth / 2 - 2, feet - 22 + sway, bodyWidth + 4, 12, black);
        canvas.Rect(fx - 3, feet - 53 + sway, 7, 9, black);
        int stride = walking ? (int)(MathF.Sin(time * 9f) * 4f) : 0;
        canvas.Rect(fx - 4 + stride, feet - 11, 4, 11, black);
        canvas.Rect(fx + 1 - stride, feet - 11, 4, 11, black);
        if (aiming)
        {
            canvas.Rect(fx - 2, feet - 41, 5, 6, black);
        }

        // The shot: a flash where the hand is, then the whole picture whites out.
        if (clock >= 6.2f)
        {
            float white = Math.Clamp((clock - 6.2f) / 0.15f, 0f, 1f);
            canvas.TurnedRect(new Vector2(fx, feet - 38), new Vector2(18f), MathHelper.PiOver4, Color.White);
            canvas.Rect(0, 0, width, height, Color.White * white);
        }

        // The viewfinder: a thin ring with one line through it, and a frame counter. A click whitens the edge.
        DrawLens(canvas, TitleRing(canvas), LensRadius, cracked: false, 0.75f);
        bool clicking = clock - time > 0f;
        canvas.Typed($"FR {frame:0000}", width - 60, height - 14, clicking ? Color.White : new Color(170, 182, 196));
        if (clicking)
        {
            canvas.Rect(0, 0, width, 3, Color.White * 0.7f);
            canvas.Rect(0, height - 3, width, 3, Color.White * 0.7f);
        }
    }

    private const string GameName = "SILVERSIGHT";
    private const int NameScale = 4, SecondI = 7;
    private const float LensRadius = 21f;

    /// <summary>
    /// Where the lens's ring is, in the spy's sequence and on the title alike: round the second I of the name.
    /// It is the one place the shot lands, so nothing jumps when the name comes up (Gavin: "it is centre then
    /// offset on the word, can it remain where it is").
    /// </summary>
    private static Vector2 TitleRing(HudCanvas canvas)
    {
        int x = (canvas.Width - HudCanvas.TextWidth(GameName.Length, NameScale)) / 2, y = canvas.Height / 2 - 20;
        return new Vector2(x + SecondI * PixelFont.Advance * NameScale + PixelFont.GlyphWidth * NameScale / 2f, y + PixelFont.GlyphHeight * NameScale / 2f);
    }
    /// <summary>The ring with one line through it, and after the shot the cracks that run from its middle.</summary>
    private static void DrawLens(HudCanvas canvas, Vector2 middle, float radius, bool cracked, float strength)
    {
        Color line = Silver * (0.55f * strength);
        if (cracked)
        {
            // Fixed cracks, each with one kink: always the same lens.
            (float Angle, float Length, float Kink)[] cracks =
            [
                (0.35f, 150f, 0.22f), (1.1f, 96f, -0.3f), (1.9f, 130f, 0.18f), (2.75f, 170f, -0.2f), (3.6f, 110f, 0.26f), (4.4f, 140f, -0.16f),
                (5.2f, 92f, 0.3f), (5.85f, 160f, -0.24f),
            ];
            foreach ((float angle, float length, float kink) in cracks)
            {
                Vector2 elbow = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (length * 0.45f);
                Vector2 end = elbow + new Vector2(MathF.Cos(angle + kink), MathF.Sin(angle + kink)) * (length * 0.55f);
                canvas.Line(middle, elbow, 1f, line * 0.8f);
                canvas.Line(elbow, end, 1f, line * 0.5f);
            }
        }

        canvas.Ring(middle, radius, 1.2f, line);
        canvas.Line(middle - new Vector2(0f, radius + 9f), middle + new Vector2(0f, radius + 9f), 1f, line);
    }

    /// <summary>
    /// The title: the name comes out of the dark round the ring that is already there, and the ring ends up
    /// round the second I, so that I is the front post of a sight.
    /// </summary>
    private static void DrawTitle(HudCanvas canvas, float clock)
    {
        const string name = GameName;
        const int scale = NameScale;
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(4, 4, 5));
        int width = HudCanvas.TextWidth(name.Length, scale);
        int x = (canvas.Width - width) / 2, y = canvas.Height / 2 - 20;
        Vector2 ring = TitleRing(canvas);

        // The lens first, exactly where the spy left it; one crack catches the light now and then.
        DrawLens(canvas, ring, LensRadius, cracked: true, 0.9f);
        float glint = MathF.Max(0f, MathF.Sin(clock * 0.9f));
        Vector2 along = new(MathF.Cos(2.75f), MathF.Sin(2.75f));
        canvas.Line(ring + along * (20f + glint * 40f), ring + along * (34f + glint * 40f), 1f, Color.White * (0.5f * glint));

        // The letters, in cold silver, coming up over the first second.
        float shown = Math.Clamp(clock / 0.9f, 0f, 1f);
        canvas.Typed(name, x + 2, y + 2, Color.Black * shown, scale: scale);
        canvas.Typed(name, x, y, Silver * shown, scale: scale);
        canvas.Rect(x, y + PixelFont.GlyphHeight * scale + 5, width, 1, Silver * (0.35f * shown));

        if (clock > 1f && (clock - 1f) * 1.4f % 1f < 0.62f)
        {
            const string press = "PRESS ANY KEY";
            canvas.Typed(press, (canvas.Width - HudCanvas.TextWidth(press.Length)) / 2, y + PixelFont.GlyphHeight * scale + 22, Silver * 0.7f);
        }
    }

    /// <summary>The filing cabinet's open drawer: three personnel cards, and on its label what else can be done here.</summary>
    private static void DrawFiles(HudCanvas canvas, ScreenFlow flow)
    {
        Paper.Desk(canvas);
        int left = Left(canvas);
        bool shredding = flow.Screen == FlowScreen.Shred;

        // The drawer: steel sides, a dark inside, the cards standing in it.
        canvas.Rect(left + 2, 30, ReadWidth - 4, 162, new Color(74, 80, 86));
        canvas.Rect(left + 6, 34, ReadWidth - 12, 154, new Color(24, 26, 28));
        Paper.Type(canvas, shredding ? "SHRED WHICH FILE?" : "PERSONNEL", left + 8, 12, Paper.OnDesk);

        bool choosingCard = !shredding || flow.Shredding < 0;
        for (int slot = 0; slot < FileCabinet.Slots; slot++)
        {
            bool picked = choosingCard && flow.Picked == slot;
            Rectangle card = new(left + 12 + slot * 100, picked ? 40 : 48, 96, 130);
            DrawPersonnelCard(canvas, card, slot, flow.CardAt(slot, out bool damaged), damaged, picked);
        }

        // The drawer's label: what else is here. On the shred screen, only the way back.
        string[] labels = shredding ? ["BACK"] : ["SHRED A FILE", "LEVEL DESIGNER", "QUIT"];
        int labelX = left + 10;
        for (int i = 0; i < labels.Length; i++)
        {
            bool picked = choosingCard && flow.Picked == FileCabinet.Slots + i;
            int width = labels[i].Length * PixelFont.Advance + 10;
            canvas.Rect(labelX, 198, width, 15, picked ? Paper.Card : new Color(170, 164, 148));
            canvas.Rect(labelX, 198, width, 1, Color.White * 0.25f);
            Paper.Type(canvas, labels[i], labelX + 5, 202, picked ? Paper.Ink : Paper.Faded);
            if (picked)
            {
                canvas.Rect(labelX, 213, width, 2, Paper.StampRed);
            }

            labelX += width + 8;
        }

        if (shredding && flow.Shredding >= 0)
        {
            // Confirm first, with "no" picked.
            Rectangle slip = new(canvas.Width / 2 - 86, 78, 172, 76);
            Paper.Page(canvas, slip, Paper.Sheet);
            Paper.Type(canvas, $"Shred file {flow.Shredding + 1}?", slip.X + 10, slip.Y + 10);
            Paper.Pencil(canvas, "It can't be got back.", slip.X + 10, slip.Y + 24);
            string[] answers = ["No, keep it", "Yes, shred it"];
            for (int i = 0; i < answers.Length; i++)
            {
                if (flow.Picked == i)
                {
                    Paper.Pick(canvas, slip.X + 12, slip.Y + 44 + i * 12, answers[i].Length);
                }

                Paper.Type(canvas, answers[i], slip.X + 12, slip.Y + 44 + i * 12, i == 1 ? Paper.StampRed : Paper.Ink);
            }
        }

        Paper.Note(canvas, flow.Note, 219);
        Paper.Keys(canvas, "W S: move   Enter: choose   Esc: back");
    }

    private static void DrawPersonnelCard(HudCanvas canvas, Rectangle card, int slot, PersonnelFile? file, bool damaged, bool picked)
    {
        Paper.Page(canvas, card, picked ? Paper.Card : new Color(206, 200, 182));
        int x = card.X + 6, y = card.Y + 6;
        Paper.Type(canvas, $"FILE {slot + 1}", x, y, Paper.Faded);
        canvas.Rect(card.X + 4, y + 10, card.Width - 8, 1, Paper.Faded * 0.6f);
        y += 16;
        if (file is null)
        {
            // A blank form: its rules, and what choosing it does.
            for (int rule = 0; rule < 5; rule++)
            {
                canvas.Rect(x, y + 34 + rule * 13, card.Width - 12, 1, Paper.Faded * 0.35f);
            }

            if (damaged)
            {
                Paper.Stamp(canvas, "DAMAGED", new Vector2(card.Center.X, card.Y + 70), -0.2f, Paper.StampRed);
            }
            else
            {
                Paper.Type(canvas, "NEW FILE", x + 16, y + 8, picked ? Paper.Ink : Paper.Faded);
            }

            return;
        }

        // The photograph is blacked out: Sparrow is never seen.
        canvas.Rect(x, y, 26, 30, new Color(240, 238, 230));
        canvas.Rect(x + 2, y + 2, 22, 26, new Color(14, 13, 13));
        Paper.Type(canvas, "SPARROW", x + 32, y + 4);
        Paper.Pencil(canvas, "active", x + 32, y + 16);
        y += 38;
        int closed = CaseLadder.ClosedAt(Cases.CampaignBest(file), 0);
        Paper.Type(canvas, "Cases closed", x, y, Paper.Faded);
        Paper.Type(canvas, $"{closed} of 12", x, y + Paper.LinePitch);
        Paper.Type(canvas, "Field time", x, y + 24, Paper.Faded);
        Paper.Type(canvas, MissionReport.Clock(file.FieldSeconds), x, y + 24 + Paper.LinePitch);
        Paper.Type(canvas, "Clearance", x, y + 48, Paper.Faded);
        Paper.Type(canvas, file.HighestClearance >= 0 ? ClearanceNames[file.HighestClearance] : "none yet", x, y + 48 + Paper.LinePitch);
    }

    /// <summary>The level designer's list: a typed sheet on a clipboard.</summary>
    private static void DrawDesignerList(HudCanvas canvas, ScreenFlow flow)
    {
        Paper.Desk(canvas);
        Rectangle board = new(canvas.Width / 2 - 104, 10, 208, 204);
        canvas.Rect(board.X - 4, board.Y - 2, board.Width + 8, board.Height + 6, new Color(92, 66, 44));
        Paper.Page(canvas, board, Paper.Sheet);
        canvas.Rect(board.Center.X - 22, board.Y - 5, 44, 9, new Color(150, 156, 164));
        Paper.Type(canvas, "LEVEL DESIGNER", board.X + 12, board.Y + 14);
        canvas.Rect(board.X + 10, board.Y + 25, board.Width - 20, 1, Paper.Faded);

        List<string> lines = ["A new level", .. flow.Levels, "The rig, to look at"];
        int first = Math.Clamp(flow.Picked - 7, 0, Math.Max(0, lines.Count - 15)), y = board.Y + 32;
        for (int i = first; i < Math.Min(lines.Count, first + 15); i++)
        {
            if (i == flow.Picked)
            {
                Paper.Pick(canvas, board.X + 14, y, Math.Min(30, lines[i].Length));
            }

            Paper.Type(canvas, lines[i], board.X + 14, y);
            y += 11;
        }

        Paper.Pencil(canvas, "kept in assets/levels/custom", board.X + 12, board.Bottom - 14);
        Paper.Note(canvas, flow.Note, 219);
        Paper.Keys(canvas, "W S: move   Enter: open   Esc: back");
    }

    /// <summary>Three passes side by side: who each is for, and how far you have got on it.</summary>
    private static void DrawClearance(HudCanvas canvas, ScreenFlow flow)
    {
        Paper.Desk(canvas);
        int left = Left(canvas);
        Paper.Type(canvas, $"FILE {flow.Slot + 1}: CLEARANCE", left + 8, 12, Paper.OnDesk);
        int[] best = Cases.CampaignBest(flow.File);
        for (int clearance = 0; clearance < CaseLadder.Clearances; clearance++)
        {
            bool picked = flow.Picked == clearance;
            Rectangle pass = new(left + 10 + clearance * 102, picked ? 34 : 44, 96, 150);
            Paper.Page(canvas, pass, picked ? Paper.Card : new Color(204, 198, 180));
            canvas.Rect(pass.X, pass.Y, pass.Width, 22, ClearanceBand[clearance] * (picked ? 1f : 0.75f));
            canvas.Typed("CLEARANCE", pass.X + 6, pass.Y + 8, Color.White * 0.9f);

            int x = pass.X + 6, y = pass.Y + 30;
            foreach (string line in Paper.Wrap(ClearanceNames[clearance].ToUpperInvariant(), Paper.Letters(pass.Width - 12)))
            {
                Paper.Type(canvas, line, x, y);
                y += Paper.LinePitch;
            }

            y += 6;
            foreach (string line in Paper.Wrap(ClearanceFor[clearance], Paper.Letters(pass.Width - 12)))
            {
                Paper.Pencil(canvas, line, x, y);
                y += Paper.LinePitch;
            }

            Paper.Type(canvas, "Cases closed", x, pass.Bottom - 28, Paper.Faded);
            Paper.Type(canvas, $"{CaseLadder.ClosedAt(best, clearance)} of 12", x, pass.Bottom - 28 + Paper.LinePitch);
            if (picked)
            {
                canvas.Rect(pass.X, pass.Bottom, pass.Width, 2, ClearanceBand[clearance]);
            }
        }

        Paper.Note(canvas, flow.Note, 204);
        Paper.Keys(canvas, "A D: choose   Enter: take it   Esc: files");
    }
}
