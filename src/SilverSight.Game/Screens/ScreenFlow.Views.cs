using SilverSight.Game.Hud;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Game.Screens;

// What each screen says, as plain lines. These are the placeholders R14's P0 asks for: the words and the
// choices are final in kind, the look is not. The paper (cards, folders, stamps, black bars) replaces the
// drawing of these, not the rules behind them.
public sealed partial class ScreenFlow
{
    /// <summary>The most lines of a list shown at once; a longer one scrolls round the pick.</summary>
    public const int ListRows = 13;

    /// <summary>The most characters across a placeholder screen.</summary>
    public const int LineWidth = 50;

    private const string ListKeys = "W S: MOVE   ENTER: CHOOSE   ESC: BACK";
    private static readonly string[] ClearanceNames = ["AGENT", "SECRET AGENT", "COVERT AGENT"];
    private static readonly string[] ClearanceFor =
    [
        "FOR ANYONE. MOST FINISH ON THE FIRST OR SECOND TRY.",
        "A REAL CHALLENGE, BUT MANAGEABLE.",
        "THE BEST ONLY. LEARN THE PLACE, THEN DO IT.",
    ];

    /// <summary>A black bar, as letters: what stands in for redaction until bars are drawn.</summary>
    public static string Bar(int length) => new('=', Math.Clamp(length, 3, LineWidth - 6));

    /// <summary>What the screen showing has on it.</summary>
    public FlowView View() => Screen switch
    {
        // Two index cards, every line but one blacked out.
        FlowScreen.Credits => _clock < CreditsSeconds / 2f
            ? new FlowView(Screen, "REGISTRY", [Bar(26), "PRODUCED WITH: CLAUDE CODE", Bar(18), Bar(30)], -1, string.Empty, "ANY KEY: SKIP")
            : new FlowView(Screen, "REGISTRY", [Bar(22), Bar(30), "AUTHOR: GAVIN NICHOLLS", Bar(14)], -1, string.Empty, "ANY KEY: SKIP"),
        FlowScreen.Spy => new FlowView(
            Screen, "SURVEILLANCE", ["A STREET AT NIGHT. SNOW. ONE LAMP.", "SOMEONE WALKS IN FROM THE LEFT, STOPS, TURNS,", "AND SHOOTS THE CAMERA.", string.Empty, "(NOT DRAWN YET.)"],
            -1, $"FRAME {(int)(_clock / 1.5f) + 1:000}", "ANY KEY: SKIP"),
        FlowScreen.Title => new FlowView(Screen, "SILVERSIGHT", [], -1, "PRESS ANY KEY", string.Empty),
        FlowScreen.Files => new FlowView(Screen, "PERSONNEL", [.. CardLines(), .. DrawerLabels], _picked, _note, ListKeys),
        FlowScreen.Shred => _shredding < 0
            ? new FlowView(Screen, "SHRED WHICH FILE?", [.. CardLines(), "BACK"], _picked, _note, ListKeys)
            : new FlowView(Screen, $"SHRED FILE {_shredding + 1}?", ["NO, KEEP IT", "YES, SHRED IT"], _picked, "IT CAN'T BE GOT BACK.", ListKeys),
        FlowScreen.CreditsChoice => new FlowView(Screen, "WHOSE CREDITS?", [.. CreditsChoices.Select(line => line.ToUpperInvariant())], _picked, _note, ListKeys),
        FlowScreen.Designer => new FlowView(
            Screen, "LEVEL DESIGNER", ["A NEW LEVEL", .. _levels.Select(name => name.ToUpperInvariant()), "THE RIG, TO LOOK AT"], _picked,
            "LEVELS ARE KEPT IN ASSETS/LEVELS/CUSTOM.", ListKeys),
        FlowScreen.Clearance => ClearanceView(),
        FlowScreen.Cases => CasesView(),
        FlowScreen.Dossier => DossierView(),
        FlowScreen.Story => StoryView(),
        FlowScreen.Casualty => new FlowView(
            Screen, FailedAlive ? "FAILURE REPORT" : "CASUALTY FORM",
            [
                WristComputer.Pair("CASE", (Case?.Title ?? string.Empty).ToUpperInvariant()),
                WristComputer.Pair("CLEARANCE", ClearanceNames[Clearance]),
                WristComputer.Pair("TIME IN THE FIELD", " " + MissionReport.Clock(_fieldSeconds)),
                WristComputer.Pair("CAUSE", _cause),
                WristComputer.Pair("OBJECTIVES DONE", $"{_objectives.Done} OF {_objectives.Of}"),
                string.Empty,
                "RE-OPEN THE CASE", "RETURN TO CASES", "QUIT TO TITLE",
            ],
            6 + _picked, FailedAlive ? "MISSION FAILED" : "LOST IN THE FIELD", "ENTER: CHOOSE"),
        FlowScreen.Report => new FlowView(Screen, "AFTER-ACTION REPORT", _report, -1, "CLOSED", "ANY KEY: BACK TO THE CASES"),
        FlowScreen.Settings => new FlowView(
            Screen, "SETTINGS", [.. Settings.Lines.Select(line => WristComputer.Pair(line.Name.ToUpperInvariant(), line.Value)), "BACK"], _picked, _note, ListKeys),
        _ => new FlowView(Screen, string.Empty, [], -1, string.Empty, string.Empty),
    };

    private IEnumerable<string> CardLines()
    {
        for (int slot = 0; slot < FileCabinet.Slots; slot++)
        {
            PersonnelFile? card = _cabinet.Load(slot, out string note);
            if (card is null)
            {
                yield return note.Length > 0 ? $"FILE {slot + 1}   DAMAGED" : $"FILE {slot + 1}   NEW FILE";
                continue;
            }

            // Cases closed out of the campaign's at any clearance, time in the field, and the highest clearance held.
            int closed = CaseLadder.ClosedAt(Cases.CampaignBest(card), 0);
            string highest = card.HighestClearance >= 0 ? ClearanceNames[card.HighestClearance] : "NONE YET";
            yield return $"FILE {slot + 1}   SPARROW  {closed}/{Cases.Campaign.Count}  {MissionReport.Clock(card.FieldSeconds)}  {highest}";
        }
    }

    private FlowView ClearanceView()
    {
        int[] best = Cases.CampaignBest(File);
        List<string> lines = [];
        for (int clearance = 0; clearance < CaseLadder.Clearances; clearance++)
        {
            lines.Add($"{ClearanceNames[clearance],-14}CASES CLOSED {CaseLadder.ClosedAt(best, clearance)}/{Cases.Campaign.Count}");
        }

        string note = _note.Length > 0 ? _note : ClearanceFor[Math.Clamp(_picked, 0, CaseLadder.Clearances - 1)];
        return new FlowView(Screen, $"FILE {Slot + 1}: CLEARANCE", lines, _picked, note, "A D: CHOOSE   ENTER: TAKE IT   ESC: FILES");
    }

    private FlowView CasesView()
    {
        // A window of the list round the pick, so a long desk scrolls.
        int first = Math.Clamp(_picked - ListRows / 2, 0, Math.Max(0, _cases.Count - ListRows));
        List<string> lines = [];
        for (int i = first; i < Math.Min(_cases.Count, first + ListRows); i++)
        {
            lines.Add(CaseLine(_cases[i]));
        }

        CaseEntry? picked = _cases.Count > 0 ? _cases[_picked] : null;
        bool known = picked is not null && Cases.StateOf(picked, Clearance, File) != CaseState.Sealed;
        string note = _note.Length > 0 ? _note
            : known ? picked!.Place.ToUpperInvariant() + "."
            : picked?.Bonus == true ? Cases.BonusSealedNote
            : string.Empty;
        return new FlowView(
            Screen, $"CASES: {ClearanceNames[Clearance]}", lines, _picked - first, note, "ENTER: OPEN   TAB: STRAIGHT IN   ESC: CLEARANCE");
    }

    /// <summary>One folder's tab: its number and name, and its stamp. A sealed case shows its number only.</summary>
    private string CaseLine(CaseEntry entry)
    {
        string number = entry.Number > 0 ? $"{entry.Number:00}" : entry.Bonus || entry.Source == CaseSource.StandIn ? "--" : entry.Source == CaseSource.Story ? "::" : "++";
        if (entry.Source == CaseSource.Story)
        {
            return $"{number} {entry.Title.ToUpperInvariant(),-22}TO READ";
        }

        CaseState state = Cases.StateOf(entry, Clearance, File);
        if (state == CaseState.Sealed)
        {
            return $"{number} {Bar(entry.Title.Length + 4),-22}SEALED";
        }

        float best = File.BestSeconds(entry.Id, Clearance);
        string stamp = state == CaseState.Closed ? (best > 0f ? $"CLOSED {MissionReport.Clock(best)}" : "CLOSED")
            : !entry.Built ? "OPEN, NOT BUILT"
            : entry.Id == _withdrawn ? "WITHDRAWN" : "OPEN";
        return $"{number} {entry.Title.ToUpperInvariant(),-22}{stamp}";
    }

    /// <summary>The story dossier's open spread, as plain lines: both pages' headings and words, bars as bars.</summary>
    private FlowView StoryView()
    {
        StoryLayout story = Story;
        int at = Math.Clamp(Spread, 0, story.Spreads.Count - 1);
        List<string> lines = [];
        foreach (StorySide side in (StorySide[])[story.Spreads[at].Left, story.Spreads[at].Right])
        {
            if (side.Heading.Length > 0)
            {
                lines.Add(side.Locked ? $"{side.Heading}   {side.Stamp}" : side.Heading);
            }

            foreach (DossierLine line in side.Lines)
            {
                lines.Add(line.Ink == DossierInk.Redacted ? Bar(line.Text.Length) : line.Text.ToUpperInvariant());
            }

            foreach (DossierSlip slip in side.Slips)
            {
                lines.AddRange(slip.Lines.Select(words => words.ToUpperInvariant()));
            }
        }

        return new FlowView(Screen, "THE STORY", lines, -1, $"PAGE {at + 1} OF {story.Spreads.Count}", "A D: PAGES   ESC: CLOSE");
    }

    private FlowView DossierView()
    {
        CaseEntry entry = Case!;
        List<string> lines = [];
        string heading;
        DossierSideKind kind = Dossier.Spreads[Math.Min(Spread, SpreadCount - 1)].Left.Kind;
        switch (kind)
        {
            case DossierSideKind.Orders:
                heading = "ORDERS";
                foreach (string paragraph in _mission?.Briefing ?? [])
                {
                    WristComputer.Wrap(paragraph.ToUpperInvariant(), lines, LineWidth);
                    lines.Add(string.Empty);
                }

                if (lines.Count == 0)
                {
                    lines.Add("NO ORDERS ON FILE.");
                }

                break;

            case DossierSideKind.Equipment:
                heading = "SITE AND KIT";
                lines.Add(WristComputer.Pair("SITE", entry.Place.ToUpperInvariant()));
                lines.Add("PLAN OF THE SITE: NOT DRAWN YET.");
                lines.Add(string.Empty);
                lines.Add("KIT: AS ISSUED.");
                break;

            default:
                heading = "OBJECTIVES";

                // Every objective that could be ordered is listed. Those above this clearance are blacked out.
                foreach (ObjectiveDef objective in _mission?.Objectives ?? [])
                {
                    if (objective.NotInFolder)
                    {
                        continue;
                    }

                    bool cleared = Sim.Missions.Mission.RankOf(objective.From) <= Clearance;
                    lines.Add("- " + (cleared ? objective.Text.ToUpperInvariant() : Bar(objective.Text.Length)));
                }

                lines.Add(string.Empty);
                lines.Add(WristComputer.Pair("CLEARANCE", ClearanceNames[Clearance]));
                float best = File.BestSeconds(entry.Id, Clearance);
                lines.Add(WristComputer.Pair("BEST TIME", best > 0f ? MissionReport.Clock(best) : "NONE"));
                break;
        }

        // Too long for the page: the end is kept, where the objectives are.
        while (lines.Count > ListRows)
        {
            lines.RemoveAt(0);
        }

        bool last = Spread >= SpreadCount - 1;
        return new FlowView(
            Screen, $"{entry.Title.ToUpperInvariant()}: {heading}", lines, -1, $"PAGE {Spread + 1} OF {SpreadCount}",
            last ? "ENTER: ISSUED, GO   A D: PAGES   ESC: CASES" : "ENTER: NEXT PAGE   TAB: STRAIGHT IN   ESC: CASES");
    }
}
