using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Hud;

// The wrist computer and the results page (R12): both are pages of plain lines on a chunky screen.
public sealed partial class HudRenderer
{
    /// <summary>Pixels from one line of the wrist computer to the next.</summary>
    public const int WristLinePitch = PixelFont.GlyphHeight + 4;

    private static readonly Color Sleeve = new(34, 38, 44);
    private static readonly Color SleeveLit = new(52, 58, 66);
    private static readonly Color Glove = new(20, 20, 22);
    private static readonly Color CaseDark = new(46, 50, 54);
    private static readonly Color CaseLit = new(92, 98, 104);
    private static readonly Color CaseEdge = new(18, 20, 22);
    private static readonly Color MarkDone = new(120, 240, 150);
    private static readonly Color MarkFailed = new(240, 96, 80);

    /// <summary>
    /// The wrist computer: the view dimmed, a forearm across the bottom, and strapped to it a thick-cased
    /// screen. Tabs along the top with the page showing lit; the page's lines; health and armour as two
    /// columns of blocks down the right, as the dials are in play.
    /// </summary>
    private void DrawWrist(HudCanvas canvas, in HudState state)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(0, 0, 0, 185));

        // The forearm: a sleeve rising from the bottom corner to behind the case, and a gloved hand beyond it.
        Vector2 middle = new(canvas.Width / 2f, canvas.Height / 2f);
        canvas.TurnedRect(new Vector2(canvas.Width * 0.5f, canvas.Height * 0.93f), new Vector2(canvas.Width * 1.2f, canvas.Height * 0.3f), -0.06f, Sleeve);
        canvas.TurnedRect(new Vector2(canvas.Width * 0.5f, canvas.Height * 0.8f), new Vector2(canvas.Width * 1.2f, 3f), -0.06f, SleeveLit);
        canvas.TurnedRect(new Vector2(canvas.Width * 0.96f, canvas.Height * 0.86f), new Vector2(canvas.Width * 0.16f, canvas.Height * 0.34f), -0.06f, Glove);

        // The case: thick, bevelled, with a strap either side and four screws.
        int width = Math.Min(canvas.Width - 16, 318), height = canvas.Height - 22;
        int left = (int)middle.X - width / 2, top = 6;
        canvas.Rect(left - 12, top + height / 2 - 22, width + 24, 44, CaseEdge);
        canvas.Rect(left - 2, top - 2, width + 4, height + 4, CaseEdge);
        canvas.Rect(left, top, width, height, CaseDark);
        canvas.Rect(left, top, width, 2, CaseLit);
        canvas.Rect(left, top, 2, height, CaseLit);
        foreach ((int sx, int sy) in (ReadOnlySpan<(int, int)>)[(left + 4, top + 4), (left + width - 7, top + 4), (left + 4, top + height - 7), (left + width - 7, top + height - 7)])
        {
            canvas.Rect(sx, sy, 3, 3, CaseEdge);
        }

        // Tabs: every page named, the one showing lit.
        IReadOnlyList<string>? tabs = state.ScreenTabs;
        int x = left + 10, y = top + 8;
        for (int i = 0; tabs is not null && i < tabs.Count; i++)
        {
            int tabWidth = tabs[i].Length * PixelFont.Advance + 6;
            bool showing = i == state.ScreenTab;
            canvas.Rect(x - 3, y - 2, tabWidth, PixelFont.GlyphHeight + 4, showing ? ScreenDim : CaseEdge);
            Line(canvas, tabs[i], x, y, showing ? ScreenInk : ScreenDim);
            x += tabWidth + 3;
        }

        // The screen.
        int screenLeft = left + 8, screenTop = top + 22, screenWidth = width - 16 - 22, screenHeight = height - 22 - 20;
        canvas.Rect(screenLeft - 1, screenTop - 1, screenWidth + 2, screenHeight + 2, CaseEdge);
        canvas.Rect(screenLeft, screenTop, screenWidth, screenHeight, ScreenBack);
        x = screenLeft + 6;
        y = screenTop + 5;
        if (state.ScreenTitle is not null)
        {
            Line(canvas, state.ScreenTitle, x, y, ScreenDim);
            y += WristLinePitch + 3;
        }

        IReadOnlyList<string>? lines = state.ScreenLines;
        for (int i = 0; lines is not null && i < lines.Count; i++)
        {
            string line = lines[i];
            bool picked = i == state.ScreenSelected;
            if (picked)
            {
                canvas.Rect(x - 3, y - 2, screenWidth - 6, PixelFont.GlyphHeight + 3, ScreenDim * 0.6f);
            }

            // An objective's mark is coloured by how it stands; the words after it are the screen's ink.
            Color ink = state.ScreenSelected >= 0 && !picked ? ScreenDim : ScreenInk;
            char standing = WristComputer.StandingOf(lines, i);
            if (standing != ' ')
            {
                // The first three letters are the mark, or the blank under it on a long one's later rows.
                bool done = standing == '+';
                Line(canvas, line[..3], x, y, done ? MarkDone : MarkFailed);
                Line(canvas, line[3..], x + 3 * PixelFont.Advance, y, done ? ScreenDim : MarkFailed);
            }
            else
            {
                Line(canvas, line, x, y, ink);
            }

            y += WristLinePitch;
        }

        // Health and armour: two columns of eight blocks, filled from the bottom.
        DrawWristColumn(canvas, left + width - 24, screenTop, screenHeight, state.Health, HealthColour);
        DrawWristColumn(canvas, left + width - 13, screenTop, screenHeight, state.Armour, ArmourColour);

        Line(canvas, "A D: PAGE   W S: MOVE   ENTER: CHOOSE   ESC: BACK", left + 8, top + height - 13, CaseLit);
    }

    private static void DrawWristColumn(HudCanvas canvas, int x, int top, int height, float share, Color colour)
    {
        const int blocks = 8;
        int each = height / blocks;
        int lit = (int)MathF.Ceiling(Math.Clamp(share, 0f, 1f) * blocks);
        for (int i = 0; i < blocks; i++)
        {
            int y = top + height - (i + 1) * each;
            canvas.Rect(x, y + 1, 8, each - 2, i < lit ? colour : Unlit);
        }
    }

    /// <summary>The results of a mission: a plain panel, a heading, and the count line by line.</summary>
    private void DrawResults(HudCanvas canvas, in HudState state)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(0, 0, 0, 200));
        IReadOnlyList<string>? lines = state.ScreenLines;
        int count = lines?.Count ?? 0;
        int width = Math.Min(canvas.Width - 20, 300), height = (count + 2) * WristLinePitch + 22;
        int left = (canvas.Width - width) / 2, top = Math.Max(4, (canvas.Height - height - WristLinePitch) / 2);
        canvas.Rect(left, top, width, height, new Color(8, 10, 12, 240));
        Frame(canvas, left, top, width, height, Ink * 0.5f);

        int x = left + 12, y = top + 9;
        _text.Clear().Append(state.ScreenTitle ?? "MISSION COMPLETE");
        canvas.Text(_text, x, y, MarkDone, scale: 2);
        y += WristLinePitch * 2 + 4;
        for (int i = 0; i < count; i++)
        {
            // The remarks at the foot (nobody killed, never seen) are picked out from the figures.
            bool remark = lines![i].EndsWith('.');
            Line(canvas, lines[i], x, y, remark ? MarkDone : Ink);
            y += WristLinePitch;
        }

        Centred(canvas, "ENTER: PLAY IT AGAIN   ESC: MENU", top + height + 3, Ink * 0.6f);
    }
}
