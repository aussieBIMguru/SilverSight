using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

// Act Three's desk (R65; Gavin, 1 Jan 2027: loose papers, then the cockpit). There is no desk any more. Until
// CARRIER is closed the cases are torn scraps laid out on a coat in the dark; after it they are the stolen jet's
// displays, with a map and a fuel gauge. The rules are the other acts' own; only the look is different.
public static partial class PaperScreens
{
    private static readonly Color EagleBlue = new(40, 62, 150), SparrowBlack = new(26, 24, 30);
    private static readonly Color Phosphor = new(118, 224, 146), PhosphorDim = new(56, 118, 76), Glass = new(9, 20, 15), Amber = new(240, 176, 72);
    private static readonly Color Panel = new(44, 48, 54), PanelEdge = new(70, 76, 84), PanelDark = new(26, 29, 33);

    /// <summary>The map's dots: pixels from one to the next, and how large each is. Sixty of them fill the picked case's own width.</summary>
    private const int DotPitch = 3, DotSize = 2;

    /// <summary>What everything lies on: the desk; or in Act Three a coat thrown over something, and then the cockpit.</summary>
    private static void Under(HudCanvas canvas, ScreenFlow flow)
    {
        if (flow.Act != 3)
        {
            Paper.Desk(canvas);
        }
        else if (flow.InTheCockpit)
        {
            Cockpit(canvas);
        }
        else
        {
            Coat(canvas);
        }
    }

    /// <summary>A dark coat spread out by torchlight: a coarse weave, a seam, a row of buttons, and the torch's pool on it.</summary>
    private static void Coat(HudCanvas canvas)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(30, 33, 38));
        for (int y = 0; y < canvas.Height; y += 4)
        {
            canvas.Rect(0, y, canvas.Width, 1, new Color(24, 27, 32));
        }

        for (int x = 2; x < canvas.Width; x += 6)
        {
            canvas.Rect(x, 0, 1, canvas.Height, Color.Black * 0.14f);
        }

        int seam = canvas.Width - 20;
        canvas.Rect(seam, 0, 2, canvas.Height, new Color(18, 20, 24));
        for (int y = 26; y < canvas.Height; y += 52)
        {
            canvas.Disc(new Vector2(seam + 10, y), 4f, new Color(14, 15, 18));
            canvas.Ring(new Vector2(seam + 10, y), 4f, 1f, new Color(64, 66, 72));
        }

        // The torch: a cold round pool, in steps, and nothing past it.
        Vector2 middle = new(canvas.Width * 0.5f, canvas.Height * 0.48f);
        for (int ring = 4; ring >= 1; ring--)
        {
            canvas.Disc(middle, canvas.Height * 0.2f * ring, new Color(206, 220, 236) * 0.035f);
        }
    }

    /// <summary>The jet's front panel at night: dark metal, rivets, and a strip of sky with stars in it over the top.</summary>
    private static void Cockpit(HudCanvas canvas)
    {
        const int sky = 13, rivets = 46;
        canvas.Rect(0, 0, canvas.Width, canvas.Height, Panel);
        canvas.Rect(0, 0, canvas.Width, sky, new Color(8, 10, 20));
        for (int star = 0; star < 40; star++)
        {
            canvas.Rect(star * 97 % canvas.Width, star * 37 % (sky - 2), 1, 1, Color.White * (0.25f + star % 4 * 0.15f));
        }

        canvas.Rect(0, sky, canvas.Width, 2, PanelEdge);
        canvas.Rect(0, canvas.Height - 14, canvas.Width, 14, PanelDark);
        for (int x = 6; x < canvas.Width; x += rivets)
        {
            canvas.Rect(x, sky + 3, 2, 2, PanelEdge);
            canvas.Rect(x, canvas.Height - 18, 2, 2, PanelEdge);
        }
    }

    /// <summary>A page torn from a notebook: faint blue rules under every line, a red margin, and the holes it was torn along.</summary>
    private static void NotebookRules(HudCanvas canvas, Rectangle page)
    {
        for (int y = DossierLayout.HeadedTop + Paper.LinePitch - 1; y < page.Height - 4; y += Paper.LinePitch)
        {
            canvas.Rect(page.X, page.Y + y, page.Width, 1, new Color(96, 130, 176) * 0.28f);
        }

        canvas.Rect(page.X + 4, page.Y, 1, page.Height, new Color(190, 70, 70) * 0.4f);
        for (int x = 4; x < page.Width - 3; x += 7)
        {
            canvas.Rect(page.X + x, page.Y, 3, 2, Paper.ManilaDark);
        }
    }

    /// <summary>Act Three's case select: the list on the left and the picked case on the right, as scraps of paper or as displays.</summary>
    private static void DrawThirdDesk(HudCanvas canvas, ScreenFlow flow, Texture2D? scene)
    {
        Under(canvas, flow);
        int left = Left(canvas);
        bool flying = flow.InTheCockpit;
        IReadOnlyList<CaseEntry> desk = flow.Desk;
        DrawActTabs(canvas, flow, left);
        int first = Math.Clamp(flow.Picked - TabRows / 2, 0, Math.Max(0, desk.Count - TabRows));
        if (flying)
        {
            Display(canvas, new Rectangle(left + 3, 15, 116, TabRows * 14 + 1));
        }

        for (int i = first; i < Math.Min(desk.Count, first + TabRows); i++)
        {
            CaseState state = flow.StateOf(desk[i]);
            int y = (flying ? 18 : 14) + (i - first) * 14;
            if (flying)
            {
                DisplayLine(canvas, desk[i], state, i == flow.Picked, left + 6, y);
            }
            else
            {
                Scrap(canvas, desk[i], state, i == flow.Picked, i, left + 4, y);
            }
        }

        CaseEntry entry = desk[flow.Picked];
        Rectangle big = new(left + 126, 20, ReadWidth - 134, 186);
        if (entry.Source == CaseSource.Story)
        {
            DrawStoryFolder(canvas, flow, big);
        }
        else if (entry.Source == CaseSource.Feats)
        {
            DrawFeatsFolder(canvas, flow, big);
        }
        else if (flying)
        {
            DrawNavigation(canvas, flow, entry, big);
        }
        else
        {
            DrawLoosePaper(canvas, flow, entry, big, scene);
        }

        Paper.Note(canvas, flow.Note, 216);
        Paper.Keys(canvas, entry.IsToRead ? "Enter: read   A D: acts   Esc: clearance" : "Enter: open   Tab: go in   A D: acts   Esc: back");
    }

    /// <summary>One case as a torn scrap of paper, each torn a little differently.</summary>
    private static void Scrap(HudCanvas canvas, CaseEntry entry, CaseState state, bool picked, int index, int x, int y)
    {
        int width = (picked ? 112 : 102) - index * 5 % 7;
        Color paper = picked ? Paper.Card : state == CaseState.Sealed ? new Color(150, 146, 134) : new Color(204, 198, 180);
        canvas.Rect(x + 1, y + 2, width, 12, Color.Black * 0.45f);
        canvas.Rect(x, y, width, 12, paper);
        for (int tooth = 0; tooth < 6; tooth++)
        {
            // The torn end.
            canvas.Rect(x + width, y + tooth * 2, (tooth * 5 + index * 3) % 4, 2, paper);
        }

        Paper.Type(canvas, NumberOf(entry), x + 4, y + 3, Paper.Ink);
        if (state == CaseState.Sealed)
        {
            Paper.Bar(canvas, x + 22, y + 3, 9);
            return;
        }

        canvas.Typed(entry.Title, x + 22, y + 3, picked ? EagleBlue : Paper.Faded, slanted: !entry.IsToRead);
        if (state == CaseState.Closed)
        {
            canvas.Line(new Vector2(x + 20, y + 7), new Vector2(x + 24 + entry.Title.Length * PixelFont.Advance, y + 5), 1f, Paper.StampRed);
        }
    }

    /// <summary>The picked case as a sheet on top of the others: a name in Eagle's hand, where, who goes in, and a photograph if there is one.</summary>
    private static void DrawLoosePaper(HudCanvas canvas, ScreenFlow flow, CaseEntry entry, Rectangle at, Texture2D? scene)
    {
        CaseState state = flow.StateOf(entry);
        canvas.TurnedRect(at.Center.ToVector2() + new Vector2(3f, 2f), new Vector2(at.Width - 6, at.Height - 8), 0.03f, new Color(172, 166, 150));
        canvas.TurnedRect(at.Center.ToVector2(), new Vector2(at.Width - 8, at.Height - 6), -0.02f, new Color(196, 190, 172));
        Rectangle sheet = new(at.X + 4, at.Y + 2, at.Width - 10, at.Height - 8);
        Paper.Page(canvas, sheet, Paper.Sheet);
        int x = sheet.X + 10, y = sheet.Y + 10;
        Paper.Type(canvas, CaseLabel(entry, state), x, y, Paper.Faded);
        Paper.Stamp(canvas, ClearanceNames[flow.Clearance].ToUpperInvariant(), new Vector2(sheet.Right - 46, sheet.Bottom - 15), -0.04f, Paper.StampBlue);
        if (state == CaseState.Sealed)
        {
            // Folded shut and taped: there is no wax where they are.
            Paper.Bar(canvas, x, y + 34, 18);
            Paper.Bar(canvas, x, y + 48, 12);
            canvas.Rect(sheet.X, sheet.Y + 88, sheet.Width, 1, Color.Black * 0.25f);
            canvas.Rect(sheet.X, sheet.Y + 89, sheet.Width, 1, Color.White * 0.25f);
            canvas.TurnedRect(new Vector2(sheet.Center.X, sheet.Y + 88), new Vector2(18f, 46f), 0.08f, new Color(210, 196, 140) * 0.75f);
            const string shut = "NOT YET";
            Paper.Type(canvas, shut, sheet.Center.X - HudCanvas.TextWidth(shut.Length) / 2, sheet.Bottom - 30, Paper.Ink);
            if (entry.Bonus)
            {
                Paper.Type(canvas, BonusSealedLine, sheet.Center.X - HudCanvas.TextWidth(BonusSealedLine.Length) / 2, sheet.Bottom - 18, Paper.Ink);
            }

            return;
        }

        canvas.Typed(entry.Title, x, y + 17, EagleBlue, slanted: true, scale: 2);
        canvas.Line(new Vector2(x, y + 34), new Vector2(x + entry.Title.Length * PixelFont.Advance * 2, y + 32), 1f, EagleBlue);
        int place = y + 40;
        foreach (string line in Paper.Wrap(entry.Place + ".", Paper.Letters(sheet.Width - 20)))
        {
            Paper.Pencil(canvas, line, x, place);
            place += Paper.LinePitch;
        }

        Rectangle photo = Paper.PhotoFrame(canvas, new Rectangle(x, y + 68, 88, 60));
        Paper.Clip(canvas, photo.X + 12, photo.Y - 2);
        if (!SitePhoto(canvas, entry, scene, photo))
        {
            Paper.Pencil(canvas, "no photo yet", photo.X + 5, photo.Center.Y - 3, new Color(150, 154, 160));
        }

        Paper.Type(canvas, "GOING IN", x + 96, y + 70, Paper.Faded);
        Paper.Type(canvas, entry.Agent ?? string.Empty, x + 96, y + 70 + Paper.LinePitch);
        Paper.Type(canvas, "FAVOURS", x + 96, y + 96, Paper.Faded);
        Paper.Type(canvas, entry.Partner ?? string.Empty, x + 96, y + 96 + Paper.LinePitch);
        Standing(canvas, flow, entry, state, x, sheet.Bottom - 32, Paper.Ink, Paper.StampRed);
        if (state == CaseState.Closed)
        {
            Paper.Stamp(canvas, "CLOSED", new Vector2(sheet.Center.X, sheet.Y + 118), -0.16f, Paper.StampRed, scale: 3);
        }
    }

    /// <summary>A case's number with the part it is in. The part's name is left out while the case is sealed: it gives something away.</summary>
    private static string CaseLabel(CaseEntry entry, CaseState state)
    {
        string label = entry.Number > 0 ? $"CASE {entry.Number:00}" : "BONUS";
        return Cases.PartOf(entry) is not (string number, string name) ? label
            : state == CaseState.Sealed ? $"{label}, {number}"
            : $"{label}: {name}";
    }

    /// <summary>The last line about a case: its best time, or that it is open, with the badges it has earned over that.</summary>
    private static void Standing(HudCanvas canvas, ScreenFlow flow, CaseEntry entry, CaseState state, int x, int y, Color ink, Color warning)
    {
        float best = flow.File.BestSeconds(entry.Id, flow.Clearance);
        string line = state == CaseState.Closed ? (best > 0f ? $"Best time {Hud.MissionReport.Clock(best)}" : "Closed")
            : !entry.Built ? "Open. Not built yet."
            : entry.Id == flow.Withdrawn ? "Withdrawn. Open." : "Open.";
        canvas.Typed(line, x, y, entry.Built || state == CaseState.Closed ? ink : warning);
        BadgeMarks(canvas, flow.BadgesFor(entry), flow.File, entry.Id, x, y + 12);
    }

    /// <summary>A display let in to the panel: a dark glass with a bevel, and the lines of its picture.</summary>
    private static void Display(HudCanvas canvas, Rectangle at)
    {
        canvas.Rect(at.X - 2, at.Y - 2, at.Width + 4, at.Height + 4, PanelDark);
        canvas.Rect(at.X - 2, at.Bottom + 1, at.Width + 4, 1, PanelEdge);
        canvas.Rect(at.Right + 1, at.Y - 2, 1, at.Height + 4, PanelEdge);
        canvas.Rect(at.X, at.Y, at.Width, at.Height, Glass);
        for (int y = at.Y; y < at.Bottom; y += 2)
        {
            canvas.Rect(at.X, y, at.Width, 1, Color.Black * 0.22f);
        }
    }

    /// <summary>One case as a line on the display: lit when it is picked, a row of dashes while it is sealed.</summary>
    private static void DisplayLine(HudCanvas canvas, CaseEntry entry, CaseState state, bool picked, int x, int y)
    {
        if (picked)
        {
            canvas.Rect(x - 2, y - 1, 112, 11, PhosphorDim);
        }

        Color ink = picked ? Color.White : state == CaseState.Open ? Phosphor : PhosphorDim;
        canvas.Typed(NumberOf(entry), x + 1, y + 1, ink);
        canvas.Typed(state == CaseState.Sealed ? "--------" : entry.Title.ToUpperInvariant(), x + 19, y + 1, ink);
        if (state == CaseState.Closed)
        {
            // Been there: a tick at the end of the line.
            canvas.Line(new Vector2(x + 100, y + 4), new Vector2(x + 102, y + 7), 1f, ink);
            canvas.Line(new Vector2(x + 102, y + 7), new Vector2(x + 107, y + 1), 1f, ink);
        }
    }

    /// <summary>The picked case on the jet's displays: the map with the way there, what is known of it, and the fuel gauge.</summary>
    private static void DrawNavigation(HudCanvas canvas, ScreenFlow flow, CaseEntry entry, Rectangle at)
    {
        CaseState state = flow.StateOf(entry);
        Rectangle map = new(at.X + 2, at.Y, FlightPlan.Columns * DotPitch + 3, FlightPlan.Rows * DotPitch + 3);
        Display(canvas, map);
        for (int row = 0; row < FlightPlan.Rows; row++)
        {
            for (int column = 0; column < FlightPlan.Columns; column++)
            {
                if (FlightPlan.IsLand(column, row))
                {
                    canvas.Rect(map.X + 2 + column * DotPitch, map.Y + 2 + row * DotPitch, DotSize, DotSize, PhosphorDim * 0.75f);
                }
            }
        }

        Vector2 OnMap(MapFix fix)
        {
            (float column, float row) = FlightPlan.DotOf(fix);
            return new Vector2(map.X + 3 + column * DotPitch, map.Y + 3 + row * DotPitch);
        }

        MapFix jet = FlightPlan.JetAt(flow.StateOf);
        MapFix? goal = state == CaseState.Sealed ? null : entry.Fix;
        foreach (CaseEntry known in Cases.ActThree)
        {
            if (known.Fix is MapFix fix && flow.StateOf(known) != CaseState.Sealed)
            {
                Vector2 dot = OnMap(fix);
                canvas.Rect((int)dot.X - 1, (int)dot.Y - 1, 3, 3, flow.StateOf(known) == CaseState.Closed ? Phosphor : Amber);
            }
        }

        Vector2 here = OnMap(jet);
        if (goal is MapFix there)
        {
            // The way there, in dashes, and a ring round it that beats unless flashing things are switched off.
            Vector2 end = OnMap(there), way = end - here;
            int dashes = (int)(way.Length() / 5f);
            for (int dash = 0; dash < dashes; dash++)
            {
                canvas.Line(here + way * (dash / (float)dashes), here + way * ((dash + 0.5f) / dashes), 1f, Amber);
            }

            canvas.Ring(end, Calm ? 5f : 4f + flow.Clock % 1f * 3f, 1f, Amber);
        }

        // The jet: a dart, nose up.
        canvas.Line(here + new Vector2(0f, -4f), here + new Vector2(-3f, 3f), 1f, Color.White);
        canvas.Line(here + new Vector2(0f, -4f), here + new Vector2(3f, 3f), 1f, Color.White);

        Rectangle words = new(map.X, map.Bottom + 7, 124, at.Bottom - map.Bottom - 9);
        Display(canvas, words);
        int x = words.X + 4, y = words.Y + 4;
        canvas.Typed(ClearanceNames[flow.Clearance].ToUpperInvariant(), x, y, PhosphorDim);
        if (state == CaseState.Sealed)
        {
            canvas.Typed("SEALED", x, y + 14, Phosphor, scale: 2);
            canvas.Typed(Cases.PartOf(entry)?.Number ?? "WHEN IT'S ALL OVER", x, y + 34, PhosphorDim);
        }
        else
        {
            canvas.Typed(entry.Title.ToUpperInvariant(), x, y + 14, Color.White, scale: 2);
            int below = y + 33;
            foreach (string line in Paper.Wrap(entry.Place + ".", Paper.Letters(words.Width - 8)))
            {
                canvas.Typed(line, x, below, Phosphor);
                below += Paper.LinePitch;
            }

            canvas.Typed($"GOES IN {entry.Agent}", x, y + 56, Phosphor);
            canvas.Typed($"ON CALL {entry.Partner}", x, y + 56 + Paper.LinePitch, Phosphor);
            Standing(canvas, flow, entry, state, x, y + 80, Phosphor, Amber);
        }

        canvas.Typed(goal is null ? "NO FIX" : "EN ROUTE", map.X + 4, map.Bottom - 11, goal is null ? PhosphorDim : Amber);
        FuelGauge(canvas, new Vector2(words.Right + 33, words.Y + 42), FlightPlan.FuelAfter(jet, goal));
    }

    /// <summary>A round dial with what would be left in the tank on arrival: full on the right, empty on the left, and the last quarter red.</summary>
    private static void FuelGauge(HudCanvas canvas, Vector2 middle, float fuel)
    {
        const float radius = 25f, sweep = 2.2f;
        const int ticks = 8;
        canvas.Disc(middle, radius + 3f, PanelDark);
        canvas.Disc(middle, radius, new Color(14, 15, 17));
        canvas.Ring(middle, radius + 1f, 1.5f, PanelEdge);
        Vector2 Towards(float share)
        {
            float angle = (share - 0.5f) * sweep;
            return new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
        }

        for (int tick = 0; tick <= ticks; tick++)
        {
            Vector2 way = Towards(tick / (float)ticks);
            canvas.Line(middle + way * (radius - (tick % 4 == 0 ? 8f : 5f)), middle + way * (radius - 2f), 1f, tick <= ticks / 4 ? new Color(224, 70, 56) : new Color(226, 226, 214));
        }

        canvas.Typed("E", (int)middle.X - 18, (int)middle.Y + 1, new Color(224, 70, 56));
        canvas.Typed("F", (int)middle.X + 14, (int)middle.Y + 1, new Color(226, 226, 214));
        canvas.Line(middle, middle + Towards(fuel) * (radius - 6f), 1.5f, Amber);
        canvas.Disc(middle, 3f, PanelEdge);
        const string fuelWord = "FUEL";
        canvas.Typed(fuelWord, (int)middle.X - HudCanvas.TextWidth(fuelWord.Length) / 2, (int)middle.Y + 12, new Color(160, 164, 170));
        const string arrival = "ON ARRIVAL";
        canvas.Typed(arrival, (int)middle.X - HudCanvas.TextWidth(arrival.Length) / 2, (int)middle.Y + 32, PhosphorDim);
    }
}
