using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Hud;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Screens;

/// <summary>
/// The dossier's pages (R20; Gavin, 24 Dec 2026: "sticky notes on briefing pages overflowing pages",
/// "mission brief notes overflowing and cant scroll down or go next page to read the rest after ..."):
/// every word of every order, note and objective is on some page, inside it, and can be turned to.
/// </summary>
public sealed class DossierLayoutTests
{
    /// <summary>The two page widths there are: a wide picture's, and a 4:3 one's.</summary>
    private static readonly int[] PageWidths = [DossierLayout.PageWidthFor(426), DossierLayout.PageWidthFor(320)];

    public static TheoryData<string> BuiltLevels => [Barracks.Bay, Train.Bay, Vienna.Bay, Safehouse.Bay, Embassy.Bay, Archive.Bay, Shipyard.Bay, Jungle.Bay, Summit.Bay, Prison.Bay, Tower.Bay, Caves.Bay, Workshop.Bay, Freighter.Bay, SilverSight.Sim.Levels.Countdown.Bay, Lair.Bay, Siege.Bay, Streets.Bay, Raid.Bay, Chambers.Bay, Subway.Bay, Trial.Bay, Quarry.Bay, Mansion.Bay, Underworks.Bay, Airport.Bay, SilverSight.Sim.Levels.Plane.Bay, Retreat.Bay, Escape.Bay, Fortress.Bay, Surface.Bay, Haven.Bay, Rescue.Bay, Carrier.Bay, Factory.Bay, Command.Bay, PlatformRig.Bay, "all"];

    private static MissionDef MissionOf(string bay)
    {
        CaseEntry entry = Cases.WithLevel(bay) ?? (bay == "all" ? Cases.OldRig : Cases.Rig);
        return Cases.MissionOf(entry, null)!;
    }

    /// <summary>Who writes underneath: whichever of the two the order was not from (COMMAND's is Sparrow's, and Eagle answers it).</summary>
    private static string Answering(MissionDef mission) => mission.OrdersFrom == "sparrow" ? "eagle" : "sparrow";

    private static string[] Words(IEnumerable<string> texts) => [.. texts.SelectMany(text => text.Split(' ', StringSplitOptions.RemoveEmptyEntries))];

    /// <summary>Everything a layout must hold to: nothing outside its page, a note's words inside the note, and no word of the mission's left out.</summary>
    private static void AssertSound(DossierLayout layout, MissionDef mission, int clearance)
    {
        Rectangle page = new(0, 0, layout.PageWidth, DossierLayout.PageHeight);
        List<string> typedOrders = [], answered = [], pencil = [], marsh = [], quill = [], objectives = [], headings = [];
        Assert.True(layout.Spreads.Count >= ScreenFlow.LeastSpreads);
        Assert.Equal(DossierSideKind.Stamp, layout.Spreads[^1].Right.Kind);
        Assert.Equal(DossierSideKind.Orders, layout.Spreads[0].Left.Kind);
        for (int s = 0; s < layout.Spreads.Count; s++)
        {
            DossierSide[] sides = [layout.Spreads[s].Left, layout.Spreads[s].Right];
            for (int side = 0; side < 2; side++)
            {
                DossierSide at = sides[side];
                int foot = side == 0 ? DossierLayout.LeftFoot : DossierLayout.RightFoot;
                string where = $"spread {s + 1}, {(side == 0 ? "left" : "right")}, page {layout.PageWidth} wide";
                int floor = at.Heading.Length > 0 ? DossierLayout.HeadedTop : at.Photo ? DossierLayout.UnderPhoto : DossierLayout.Top;
                Assert.False(at.Heading.Length > 0 && at.Lines.Count == 0 && at.Slips.Count == 0, $"nothing under '{at.Heading}': {where}");
                foreach (DossierLine line in at.Lines)
                {
                    Assert.True(line.X >= DossierLayout.TextLeft && line.X + line.Text.Length * PixelFont.Advance <= layout.PageWidth - DossierLayout.TextLeft + PixelFont.Advance, $"'{line.Text}' runs off the side: {where}");
                    Assert.True(line.Y >= floor && line.Y + PixelFont.GlyphHeight <= foot, $"'{line.Text}' at y {line.Y} is off the page: {where}");
                    if (line.Ink == DossierInk.Heading)
                    {
                        // A section's heading is the layout's own, not a word of the mission's; and it is
                        // never the last thing on its page.
                        headings.Add(line.Text);
                        Assert.Contains(at.Lines, under => under.Ink != DossierInk.Heading && under.Y > line.Y);
                    }
                    else if (at.Kind == DossierSideKind.Orders)
                    {
                        (line.Ink == DossierLayout.HandOf(Answering(mission)) ? answered : line.Ink is DossierInk.Pencil or DossierInk.Hand ? pencil : typedOrders).Add(line.Text);
                    }
                    else if (at.Kind == DossierSideKind.Objectives && line.Text != "-")
                    {
                        objectives.Add(line.Text);
                    }
                }

                // No two lines of a page are written over each other.
                Assert.Equal(at.Lines.Count, at.Lines.Select(line => (line.X, line.Y)).Distinct().Count());

                if (at.SignatureY >= 0)
                {
                    Assert.True(at.SignatureY >= floor && at.SignatureY + DossierLayout.SignatureHeight <= foot, $"the signature is off the page: {where}");
                    Assert.DoesNotContain(at.Lines, line => line.Y + PixelFont.GlyphHeight > at.SignatureY && line.Y < at.SignatureY + DossierLayout.SignatureHeight);
                }

                for (int i = 0; i < at.Slips.Count; i++)
                {
                    DossierSlip slip = at.Slips[i];
                    Assert.True(page.Contains(slip.At) && slip.At.Bottom <= foot, $"a note {slip.At} is off the page: {where}");
                    Assert.True(slip.At.Contains(slip.Words), $"a note's words {slip.Words} spill out of it {slip.At}: {where}");
                    Assert.True(slip.At.Width <= layout.PageWidth - DossierLayout.SlipWidestMargin);
                    Assert.DoesNotContain(at.Lines, line => line.Y + PixelFont.GlyphHeight > slip.At.Y && line.Y < slip.At.Bottom);
                    for (int other = 0; other < i; other++)
                    {
                        Assert.False(slip.At.Intersects(at.Slips[other].At), $"two notes lie over each other: {where}");
                    }

                    (slip.Quill ? quill : marsh).AddRange(slip.Lines);
                    if (slip.Heading.Length > 0)
                    {
                        headings.Add(slip.Heading);
                        Assert.Equal(DossierLayout.SectionName(slip.Quill ? "quill" : "marsh"), slip.Heading);
                        Assert.True(slip.Words.Y >= slip.At.Y + DossierLayout.SlipInset + slip.HeadingHeight, $"a note's words lie over its heading: {where}");
                    }
                }
            }
        }

        // Every word, in order: the order as typed, Hask's pencil, Marsh's notes, Quill's slips, the objectives.
        Assert.Equal(Words(mission.Briefing), Words(typedOrders));
        Assert.Equal(Words(mission.Notes.Where(note => string.Equals(note.From, Answering(mission), StringComparison.OrdinalIgnoreCase)).Select(note => note.Text)), Words(answered));
        Assert.Equal(Words(mission.Notes.Where(note => note.From.ToLowerInvariant() is "hask" or "ellery").Select(note => note.Text)), Words(pencil));
        Assert.Equal(Words(mission.Notes.Where(note => string.Equals(note.From, "marsh", StringComparison.OrdinalIgnoreCase)).Select(note => note.Text)), Words(marsh));
        Assert.Equal(Words(mission.Notes.Where(note => string.Equals(note.From, "quill", StringComparison.OrdinalIgnoreCase)).Select(note => note.Text)), Words(quill));
        Assert.Equal(Words(mission.Objectives.Where(objective => !objective.NotInFolder).Select(objective => objective.Text)), Words(objectives));
        _ = clearance;

        // The briefing's shape (R35): where things stand first, then a headed section from each person
        // who has written in it, and nobody's section without its heading.
        // Words scratched on a wall have no headings, and only the first page is the wall (ESCAPE).
        Assert.Equal(mission.Scratched ? 1 : 0, layout.Spreads.Sum(spread => (spread.Left.Stone ? 1 : 0) + (spread.Right.Stone ? 1 : 0)));
        if (mission.Scratched)
        {
            Assert.True(layout.Spreads[0].Left.Stone);
            Assert.Empty(headings);
        }
        else if (layout.Spreads[0].Left.Ruled)
        {
            // A note between the two agents, which starts with what it has to say (CARRIER).
            Assert.DoesNotContain(DossierLayout.SituationHeading, headings);
        }
        else if (mission.Briefing.Length > 0)
        {
            Assert.Equal(DossierLayout.SituationHeading, headings[0]);
            Assert.Equal(DossierLayout.SituationHeading, layout.Spreads[0].Left.Lines[0].Text);
        }

        foreach (string from in mission.Notes.Select(note => note.From.ToLowerInvariant()).Distinct())
        {
            Assert.Contains(DossierLayout.SectionName(from), headings);
        }
    }

    public static TheoryData<string> DeskCases => [.. Cases.Campaign.Select(entry => entry.Id), Cases.RigId];

    private static readonly string[] Briefers = ["ellery", "hask", "quill", "marsh"];

    /// <summary>The words that say how, which a briefing must not (Gavin, 25 Dec 2026): the objectives carry the requirements.</summary>
    private static readonly string[] GivesTheRouteAway =
    [
        "keycard", "key hangs", "key is on", "its key", "combination", "side door", "back stair", "trellis", "ivy", "ventilator", "book lift", "fuse board",
        "pipe", "service door", "wash house", "go up for his pass", "anchor chain", "junction box", "is on him", "has it on him", "on the desk",
    ];

    [Theory]
    [MemberData(nameof(DeskCases))]
    public void EveryBriefing_IsASituationThenASectionFromEachPerson_AndDoesNotSayHow(string id)
    {
        CaseEntry entry = Cases.Campaign.FirstOrDefault(found => found.Id == id) ?? Cases.Rig;
        MissionDef mission = Cases.MissionOf(entry, null)!;

        // A short situation: one or two paragraphs that fit the first page.
        Assert.InRange(mission.Briefing.Length, 1, 3);
        Assert.True(mission.Briefing.Sum(paragraph => paragraph.Length) <= 420, $"{entry.Title}'s situation is {mission.Briefing.Sum(paragraph => paragraph.Length)} letters");

        // Sections only from the people STORY has briefing Sparrow, one each, each a few lines.
        Assert.NotEmpty(mission.Notes);
        Assert.All(mission.Notes, note => Assert.Contains(note.From.ToLowerInvariant(), Briefers));
        Assert.Equal(mission.Notes.Length, mission.Notes.Select(note => note.From.ToLowerInvariant()).Distinct().Count());
        Assert.All(mission.Notes, note => Assert.True(note.Text.Length <= 360, $"{entry.Title}, {note.From}: {note.Text.Length} letters"));

        // Hask is gone from the folder in missions 7 and 8 and the Chief from 9 on (STORY, "The dossier through the game").
        bool chief = mission.Notes.Any(note => note.From.Equals("ellery", StringComparison.OrdinalIgnoreCase));
        bool hask = mission.Notes.Any(note => note.From.Equals("hask", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(entry.Number is 0 or <= 8, chief);
        Assert.Equal(entry.Number is not (7 or 8 or 9), hask);
        Assert.Equal(entry.Number >= 9, mission.NoOrder);

        // None of it says how.
        string all = string.Join(" ", mission.Briefing.Concat(mission.Notes.Select(note => note.Text))).ToLowerInvariant();
        Assert.All(GivesTheRouteAway, phrase => Assert.DoesNotContain(phrase, all));

        // What the place itself shows instead is one line on the screen each.
        Assert.All(mission.Cues.Where(cue => cue.Seen), cue => Assert.InRange(cue.Line.Length, 1, RadioCueDef.SeenLetters));
    }

    [Theory]
    [MemberData(nameof(BuiltLevels))]
    public void EveryCasesDossier_KeepsEveryWordOnAPage_AtEveryClearance(string bay)
    {
        MissionDef mission = MissionOf(bay);
        foreach (int pageWidth in PageWidths)
        {
            for (int clearance = 0; clearance < ScreenFlow.ClearanceIds.Count; clearance++)
            {
                AssertSound(new DossierLayout(mission, clearance, pageWidth, DossierLayout.Issued(mission)), mission, clearance);
            }
        }
    }

    /// <summary>A mission with far more to say than any page holds.</summary>
    private static MissionDef LongWinded()
    {
        string sentence = "The courier leaves the quay at the quarter hour and is met under the third lamp by a man who has never been seen twice in the same coat. ";
        string LongText(int times) => string.Concat(Enumerable.Repeat(sentence, times)).Trim();
        return new MissionDef("The Long Night")
        {
            Briefing = [LongText(9), LongText(7), "Short.", LongText(8)],
            Notes =
            [
                new DossierNote("hask", LongText(6)), new DossierNote("hask", LongText(5)),
                new DossierNote("marsh", LongText(2)), new DossierNote("marsh", LongText(3)), new DossierNote("marsh", LongText(14)),
                new DossierNote("quill", LongText(4)), new DossierNote("quill", LongText(4)),
            ],
            Objectives = [.. Enumerable.Range(0, 26).Select(i => new ObjectiveDef($"o{i}", ObjectiveKind.Reach, $"Number {i}: " + sentence.Trim()) { From = i % 3 == 0 ? "covert" : "agent" })],
            Loadout = [.. Enumerable.Repeat(new LoadoutItem("halden_s"), 20)],
        };
    }

    [Fact]
    public void ALongOrder_LongNotes_AndManyObjectives_RunOnToMorePages_NotOffThem()
    {
        MissionDef mission = LongWinded();
        foreach (int pageWidth in PageWidths)
        {
            DossierLayout layout = new(mission, 0, pageWidth, DossierLayout.Issued(mission));
            AssertSound(layout, mission, 0);
            Assert.True(layout.Spreads.Count > 6);

            // A note longer than a page is cut across two; one that only needed room is made wider or moved, whole.
            Assert.Contains(layout.Spreads.SelectMany(spread => new[] { spread.Left, spread.Right }), side => side.Slips.Any(slip => slip.At.Width == pageWidth - DossierLayout.SlipWidestMargin));

            // The equipment list says how many rows it left out, and still fits.
            Assert.Contains(layout.Spreads.SelectMany(spread => spread.Left.Lines), line => line.Text.StartsWith("and ", StringComparison.Ordinal) && line.Text.EndsWith(" more", StringComparison.Ordinal));

            // Objectives above the clearance are blacked out; the rest are typed.
            Assert.Contains(layout.Spreads.SelectMany(spread => spread.Left.Lines), line => line.Ink == DossierInk.Redacted);
        }
    }

    [Fact]
    public void AShortOrder_IsStillThreeSpreads_SignedOnTheLeft_WithThePhotographOpposite()
    {
        MissionDef mission = new("Brief") { Briefing = ["Go in. Come out."], Objectives = [new ObjectiveDef("go", ObjectiveKind.Reach, "Go in")] };
        DossierLayout layout = new(mission, 1, 172, DossierLayout.Issued(mission));

        Assert.Equal(3, layout.Spreads.Count);
        Assert.True(layout.Spreads[0].Left.SignatureY > 0);
        Assert.True(layout.Spreads[0].Right.Photo);
        Assert.Equal(DossierSideKind.Equipment, layout.Spreads[1].Left.Kind);
        Assert.Equal(DossierSideKind.Objectives, layout.Spreads[2].Left.Kind);
        AssertSound(layout, mission, 1);

        // No mission at all: a page that says so, and nothing else to go wrong.
        DossierLayout none = new(null, 1, 172, DossierLayout.Issued(null));
        Assert.Equal(3, none.Spreads.Count);
        Assert.Contains(none.Spreads[0].Left.Lines, line => line.Text == "No orders on file.");
    }

    [Theory]
    [MemberData(nameof(BuiltLevels))]
    public void EverySpreadOfEveryDossier_CanBeTurnedTo_AndTheLastOneStartsTheMission(string bay)
    {
        string folder = Path.Combine(Path.GetTempPath(), "silversight-dossier-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (int width in (int[])[426, 320])
            {
                ScreenFlow flow = new(new FileCabinet(folder), null) { PaperWidth = width };
                Assert.True(flow.JumpTo("dossier", bay is "all" or PlatformRig.Bay ? null : bay));
                int spreads = flow.SpreadCount;
                Assert.Equal(flow.Dossier.Spreads.Count, spreads);
                for (int turn = 1; turn < spreads; turn++)
                {
                    Assert.Equal(default, flow.Press(turn % 2 == 0 ? FlowKey.Confirm : FlowKey.Right));
                    Assert.Equal(turn, flow.Spread);
                    Assert.Contains($"PAGE {turn + 1} OF {spreads}", flow.View().Note);
                }

                // Right does nothing more on the last; left goes all the way back; Enter on the last issues the case.
                flow.Press(FlowKey.Right);
                Assert.Equal(spreads - 1, flow.Spread);
                for (int turn = spreads - 2; turn >= 0; turn--)
                {
                    flow.Press(FlowKey.Left);
                    Assert.Equal(turn, flow.Spread);
                }

                for (int turn = 1; turn < spreads; turn++)
                {
                    flow.Press(FlowKey.Right);
                }

                Assert.Equal(FlowAction.StartMission, flow.Press(FlowKey.Confirm).Action);
            }
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [Fact]
    public void TheWristComputersBriefing_IsCutIntoSheets_SoAllOfItCanBeRead()
    {
        string[] briefing =
        [
            "The courier leaves the quay at the quarter hour and is met under the third lamp by a man who has never been seen twice in the same coat. Follow neither of them.",
            "The house you want is the fourth from the bridge. Its door is opened only for someone who has not been followed, and the police have your description from the hotel.",
            "If the contact is not at the table by the window, leave at once by the way you came and do not go back to the hotel for anything you left there.",
            "Kill nobody who is only doing their job. The man on the roof is not doing his job, and London would like to know whose job he is doing.",
            "The last line of all, which used to be lost: LANTERN.",
        ];
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b => b.Mission = new MissionDef("The Long Night")
        {
            Briefing = briefing,
            Objectives = [new ObjectiveDef("leave", ObjectiveKind.Escape, "Leave by the east door") { Targets = ["east"] }],
        });
        GameSim sim = new(level, new System.Numerics.Vector3(4f, 0f, 5f), 0f, difficulty: Difficulty.Agent);
        WristComputer wrist = new(new PauseMenu("agent", night: false));
        wrist.Open(sim);
        wrist.Turn(1, sim);
        Assert.Equal(WristPage.Briefing, wrist.Page);
        Assert.True(wrist.Sheets > 1);

        // Down through every sheet: each fits the screen, each says where it is, and together they are the whole briefing.
        List<string> read = [];
        for (int sheet = 0; sheet < wrist.Sheets; sheet++)
        {
            Assert.Equal(sheet, wrist.Sheet);
            Assert.Equal(WristComputer.ScreenRows, wrist.Lines.Count);
            Assert.StartsWith($"SHEET {sheet + 1} / {wrist.Sheets}", wrist.Lines[^1]);
            Assert.DoesNotContain("...", wrist.Lines);
            read.AddRange(wrist.Lines.Take(WristComputer.SheetRows));
            wrist.Move(1, sim);
        }

        Assert.Equal(Words(briefing.Select(paragraph => paragraph.ToUpperInvariant())), Words(read));

        // Down again does nothing at the foot; up goes back; another page starts at its own top.
        Assert.Equal(wrist.Sheets - 1, wrist.Sheet);
        wrist.Move(-1, sim);
        Assert.Equal(wrist.Sheets - 2, wrist.Sheet);
        wrist.Turn(1, sim);
        wrist.Turn(-1, sim);
        Assert.Equal(0, wrist.Sheet);
    }
}
