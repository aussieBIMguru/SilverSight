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
    /// <summary>
    /// True when the player has turned flashes and shake off: the white of the shot at the lens and of a
    /// shutter are left out. Set by the window from the settings.
    /// </summary>
    public static bool Calm { get; set; }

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
            case FlowScreen.Files or FlowScreen.Shred or FlowScreen.CreditsChoice:
                DrawFiles(canvas, flow);
                break;
            case FlowScreen.Designer:
                DrawDesignerList(canvas, flow);
                break;
            case FlowScreen.Clearance:
                DrawClearance(canvas, flow);
                break;
            case FlowScreen.Cases:
                DrawCases(canvas, flow, scene);
                break;
            case FlowScreen.Settings:
                DrawSettings(canvas, flow);
                break;
            case FlowScreen.Dossier:
                DrawDossier(canvas, flow, scene);
                break;
            case FlowScreen.Story:
                DrawStory(canvas, flow);
                break;
            case FlowScreen.Casualty:
                DrawCasualty(canvas, flow, scene);
                break;
            case FlowScreen.Report:
                DrawReport(canvas, flow);
                break;
            case FlowScreen.Ending:
                DrawEnding(canvas, flow);
                break;
            case FlowScreen.EndCredits:
                DrawEndCredits(canvas, flow);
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
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="clock">Seconds the name has been coming up.</param>
    /// <param name="prompt">False to leave out "PRESS ANY KEY": the same name at the end of the closing credits.</param>
    private static void DrawTitle(HudCanvas canvas, float clock, bool prompt = true)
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

        if (prompt && clock > 1f && (clock - 1f) * 1.4f % 1f < 0.62f)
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

        bool choosingCredits = flow.Screen == FlowScreen.CreditsChoice;
        bool choosingCard = !choosingCredits && (!shredding || flow.Shredding < 0);
        for (int slot = 0; slot < FileCabinet.Slots; slot++)
        {
            bool picked = choosingCard && flow.Picked == slot;
            Rectangle card = new(left + 12 + slot * 100, picked ? 40 : 48, 96, 130);
            DrawPersonnelCard(canvas, flow, card, slot, flow.CardAt(slot, out bool damaged), damaged, picked);

            // Just shredded: what is left of the card goes down in strips, each at its own pace.
            if (!shredding && flow.LastShredded == slot && flow.Clock < ShredSeconds)
            {
                const int strips = 12;
                float gone = flow.Clock / ShredSeconds;
                for (int strip = 0; strip < strips; strip++)
                {
                    float pace = 0.7f + (strip * 7 % 5) * 0.15f;
                    int x = card.X + strip * card.Width / strips, drop = (int)(gone * gone * 170f * pace);
                    canvas.Rect(x + 1, card.Y + drop, card.Width / strips - 2, Math.Max(0, card.Height - (int)(gone * 40f)), Paper.Card * (1f - gone * 0.5f));
                }
            }
        }

        // The drawer's label: what else is here. On the shred screen, only the way back.
        // Five of them (once the credits are earned) only fit the middle 320 pixels set closer together.
        IReadOnlyList<string> labels = shredding ? ["BACK"] : flow.DrawerLabels;
        bool tight = labels.Count > 4;
        int margin = tight ? 3 : 5, labelX = left + (tight ? 4 : 10);
        for (int i = 0; i < labels.Count; i++)
        {
            bool picked = choosingCard && flow.Picked == FileCabinet.Slots + i;
            int width = labels[i].Length * PixelFont.Advance + margin * 2;
            canvas.Rect(labelX, 198, width, 15, picked ? Paper.Card : new Color(170, 164, 148));
            canvas.Rect(labelX, 198, width, 1, Color.White * 0.25f);
            Paper.Type(canvas, labels[i], labelX + margin, 202, picked ? Paper.Ink : Paper.Faded);
            if (picked)
            {
                canvas.Rect(labelX, 213, width, 2, Paper.StampRed);
            }

            labelX += width + (tight ? 3 : 8);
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

        if (choosingCredits)
        {
            IReadOnlyList<string> choices = flow.CreditsChoices;
            Rectangle slip = new(canvas.Width / 2 - 78, 78, 156, 40 + choices.Count * 13);
            Paper.Page(canvas, slip, Paper.Sheet);
            Paper.Type(canvas, "Whose credits?", slip.X + 10, slip.Y + 10);
            canvas.Rect(slip.X + 10, slip.Y + 21, slip.Width - 20, 1, Paper.Faded);
            for (int i = 0; i < choices.Count; i++)
            {
                int y = slip.Y + 30 + i * 13;
                if (flow.Picked == i)
                {
                    Paper.Pick(canvas, slip.X + 12, y, choices[i].Length);
                }

                Paper.Type(canvas, choices[i], slip.X + 12, y);
            }
        }

        Paper.Note(canvas, flow.Note, 219);
        Paper.Keys(canvas, "W S: move   Enter: choose   Esc: back");
    }

    /// <summary>Seconds a shredded card takes to go, a closed case's stamp and the next seal take, and a page takes to turn.</summary>
    public const float ShredSeconds = 0.8f;

    /// <inheritdoc cref="ShredSeconds"/>
    public const float ClosingSeconds = 1f;

    /// <inheritdoc cref="ShredSeconds"/>
    public const float PageTurnSeconds = 0.15f;

    /// <summary>Pixels from one line of the settings sheet to the next: eight lines on a sheet 150 high.</summary>
    public const int SettingsPitch = 13;

    /// <summary>What the player has set, as a typed sheet: each line with ON or OFF ringed in pencil, or a number on a rule of ticks.</summary>
    private static void DrawSettings(HudCanvas canvas, ScreenFlow flow)
    {
        Paper.Desk(canvas);
        Rectangle sheet = new(canvas.Width / 2 - 112, 30, 224, 150);
        Paper.Page(canvas, sheet, Paper.Sheet);
        Paper.Type(canvas, "STANDING INSTRUCTIONS", sheet.X + 12, sheet.Y + 12);
        canvas.Rect(sheet.X + 10, sheet.Y + 23, sheet.Width - 20, 1, Paper.Faded);
        IReadOnlyList<(string Name, string Value)> lines = flow.Settings.Lines;
        for (int i = 0; i <= lines.Count; i++)
        {
            int y = sheet.Y + 32 + i * SettingsPitch;
            string name = i < lines.Count ? lines[i].Name : "Back to the drawer";
            if (flow.Picked == i)
            {
                Paper.Pick(canvas, sheet.X + 14, y, name.Length);
            }

            Paper.Type(canvas, name, sheet.X + 14, y);
            if (i >= lines.Count)
            {
                continue;
            }

            if (lines[i].Value is "ON" or "OFF")
            {
                // Both words typed; the one that holds is in ink and ringed, the other faded.
                bool on = lines[i].Value == "ON";
                Paper.Type(canvas, "ON", sheet.Right - 62, y, on ? Paper.Ink : Paper.Faded * 0.6f);
                Paper.Type(canvas, "OFF", sheet.Right - 36, y, on ? Paper.Faded * 0.6f : Paper.Ink);
                canvas.Ring(new Vector2(on ? sheet.Right - 56 : sheet.Right - 27, y + 3), on ? 9f : 11f, 1f, Paper.Graphite);
            }
            else
            {
                // A number: a row of ticks along a rule, as many inked as it is set to, and the figure after.
                int set = int.TryParse(lines[i].Value, out int parsed) ? parsed : 0;
                for (int tick = 0; tick < GameSettings.Steps; tick++)
                {
                    canvas.Rect(sheet.Right - 84 + tick * 5, y + (tick < set ? 0 : 4), 3, tick < set ? 7 : 3, tick < set ? Paper.Ink : Paper.Faded * 0.6f);
                }

                Paper.Type(canvas, lines[i].Value, sheet.Right - 28, y);
            }
        }

        Paper.Pencil(canvas, "For every file alike.", sheet.X + 12, sheet.Bottom - 14);
        Paper.Note(canvas, flow.Note, 196);
        Paper.Keys(canvas, "W S: move   A D or Enter: change   Esc: back");
    }

    private static void DrawPersonnelCard(HudCanvas canvas, ScreenFlow flow, Rectangle card, int slot, PersonnelFile? file, bool damaged, bool picked)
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
        ClosedCounts(canvas, flow, file, 0, x, y);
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

            ClosedCounts(canvas, flow, flow.File, clearance, x, pass.Bottom - 28);
            if (picked)
            {
                canvas.Rect(pass.X, pass.Bottom, pass.Width, 2, ClearanceBand[clearance]);
            }
        }

        Paper.Note(canvas, flow.Note, 204);
        Paper.Keys(canvas, "A D: choose   Enter: take it   Esc: files");
    }
}
