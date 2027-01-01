using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Story;

namespace SilverSight.Game.Screens;

/// <summary>One page of the story dossier, with everything on it placed. Positions are from the page's top left corner.</summary>
public sealed class StorySide(StoryPageKind kind, string heading)
{
    /// <summary>What the page is.</summary>
    public StoryPageKind Kind { get; } = kind;

    /// <summary>The heading typed across its top with a rule under it; empty for a blank page.</summary>
    public string Heading { get; } = heading;

    /// <summary>True for a tab that can't be read yet: its heading and the stamp, nothing else.</summary>
    public bool Locked { get; init; }

    /// <summary>Whose picture is clipped to it, and where; null for none.</summary>
    public string? Portrait { get; init; }

    /// <inheritdoc cref="Portrait"/>
    public Rectangle PortraitAt { get; init; }

    /// <summary>True for a face; false for an outline.</summary>
    public bool PortraitShown { get; init; }

    /// <summary>A rubber stamp across it; empty for none.</summary>
    public string Stamp { get; init; } = string.Empty;

    /// <summary>Its lines.</summary>
    public List<DossierLine> Lines { get; } = [];

    /// <summary>Marsh's notes.</summary>
    public List<DossierSlip> Slips { get; } = [];
}

/// <summary>Two facing pages of the story dossier.</summary>
/// <param name="Left">The left page.</param>
/// <param name="Right">The right page.</param>
public sealed record StorySpread(StorySide Left, StorySide Right);

/// <summary>
/// Where every word of the story dossier goes (R22): the pages a file may read, wrapped and placed two to
/// a spread with the same margins and feet as a mission's dossier (<see cref="DossierLayout"/>), so nothing
/// runs off a page. A page too long for its side goes on overleaf. It draws nothing.
/// </summary>
public sealed class StoryLayout
{
    /// <summary>A person's photograph: its width and height, and the gap under it.</summary>
    public const int PortraitWidth = 40;

    /// <inheritdoc cref="PortraitWidth"/>
    public const int PortraitHeight = 46;

    /// <inheritdoc cref="PortraitWidth"/>
    public const int UnderPortrait = 6;

    /// <summary>Sparrow's own photograph is the small blacked-out one from the personnel card, in the page's top corner.</summary>
    public const int SmallPortraitWidth = 26;

    /// <inheritdoc cref="SmallPortraitWidth"/>
    public const int SmallPortraitHeight = 30;

    /// <summary>Clear paper between a row of words and the small photograph beside it, and how far the photograph's shadow falls under it.</summary>
    public const int BesidePortrait = 4, PhotoShadow = 2;

    /// <summary>Pixels between one paragraph and the next, and the same on Sparrow's sheet, where every line is its own.</summary>
    public const int ParagraphGap = 3;

    /// <inheritdoc cref="ParagraphGap"/>
    public const int SheetGap = 3;

    /// <summary>A wanted page's picture, across the middle of the page, and how far down it starts: WANTED is printed over it.</summary>
    public const int WantedWidth = 48, WantedHeight = 50, WantedTop = DossierLayout.HeadedTop + 18;

    private readonly List<StorySide> _sides = [];
    private readonly List<StorySpread> _spreads = [];

    /// <summary>The spreads, in the order they are turned through. Never none.</summary>
    public IReadOnlyList<StorySpread> Spreads => _spreads;

    /// <summary>The width of a page this was laid out for.</summary>
    public int PageWidth { get; }

    /// <summary>Lays the story's pages out.</summary>
    /// <param name="pages">The pages a file may read (<see cref="StoryBook.Pages"/>).</param>
    /// <param name="pageWidth">A page's width in pixels.</param>
    public StoryLayout(IReadOnlyList<StoryPage> pages, int pageWidth)
    {
        PageWidth = pageWidth;
        foreach (StoryPage page in pages)
        {
            // A mission that can be read takes a spread: what happened on the left, what is on file on the right.
            if (page is { Kind: StoryPageKind.Account, Locked: false } && _sides.Count % 2 == 1)
            {
                _sides.Add(new StorySide(page.Kind, string.Empty));
            }

            Place(page);
        }

        if (_sides.Count % 2 == 1 || _sides.Count == 0)
        {
            _sides.Add(new StorySide(StoryPageKind.Cover, string.Empty));
        }

        if (_sides.Count % 2 == 1)
        {
            _sides.Add(new StorySide(StoryPageKind.Cover, string.Empty));
        }

        for (int i = 0; i < _sides.Count; i += 2)
        {
            _spreads.Add(new StorySpread(_sides[i], _sides[i + 1]));
        }
    }

    private int Letters => Paper.Letters(PageWidth - 2 * DossierLayout.TextLeft);

    private int Foot => _sides.Count % 2 == 1 ? DossierLayout.LeftFoot : DossierLayout.RightFoot;

    private void Place(StoryPage page)
    {
        if (page.Locked)
        {
            _sides.Add(new StorySide(page.Kind, page.Heading) { Locked = true, Stamp = page.Stamp });
            return;
        }

        bool small = page.Kind == StoryPageKind.Sparrow;
        Rectangle portraitAt = small
            ? new Rectangle(PageWidth - DossierLayout.TextLeft - SmallPortraitWidth, DossierLayout.Top, SmallPortraitWidth, SmallPortraitHeight)
            : page.Kind == StoryPageKind.Wanted ? new Rectangle((PageWidth - WantedWidth) / 2, WantedTop, WantedWidth, WantedHeight)
            : new Rectangle(DossierLayout.TextLeft + 4, DossierLayout.HeadedTop, PortraitWidth, PortraitHeight);
        StorySide side = new(page.Kind, page.Heading) { Portrait = page.Portrait, PortraitAt = portraitAt, PortraitShown = page.PortraitShown, Stamp = page.Stamp };
        _sides.Add(side);
        int y = page.Portrait is not null && !small ? portraitAt.Bottom + UnderPortrait : DossierLayout.HeadedTop;
        int start = y, gap = small ? SheetGap : ParagraphGap;

        void Turn()
        {
            // The heading again, if there is room to say so; on a narrow page, the one word.
            string again = page.Heading + ", continued";
            side = new StorySide(page.Kind, page.Heading.Length == 0 ? string.Empty : again.Length <= Letters ? again : "continued");
            _sides.Add(side);
            y = start = DossierLayout.HeadedTop;
        }

        foreach (StoryLine line in page.Lines)
        {
            if (line.Ink == StoryInk.Marsh)
            {
                // Her note: stuck on whole, overleaf if it will not fit here.
                int width = PageWidth - 26;
                List<string> words = Paper.Wrap(line.Text, Paper.Letters(width - 2 * DossierLayout.SlipInset));
                int height = words.Count * Paper.LinePitch + 2 * DossierLayout.SlipInset;
                if (y > start && y + 2 + height > Foot)
                {
                    Turn();
                }

                int top = y == start ? y : y + 2;
                side.Slips.Add(new DossierSlip(new Rectangle((PageWidth - width) / 2, top, width, height), words, Quill: false));
                y = top + height + gap + 2;
                continue;
            }

            DossierInk ink = line.Ink switch
            {
                StoryInk.Faded => DossierInk.Faded,
                StoryInk.Pencil => DossierInk.Pencil,
                StoryInk.Redacted => DossierInk.Redacted,
                _ => DossierInk.Typed,
            };
            for (string left = line.Text; left.Length > 0; y += Paper.LinePitch)
            {
                if (y + PixelFont.GlyphHeight > Foot)
                {
                    Turn();
                }

                // Beside the small photograph a row is shorter: it ran on under the picture.
                bool beside = side.Portrait is not null && small && y < portraitAt.Bottom + PhotoShadow;
                int letters = beside ? Paper.Letters(portraitAt.X - BesidePortrait - DossierLayout.TextLeft) : Letters;
                string row = line.Ink == StoryInk.Redacted ? left[..Math.Min(letters, left.Length)] : Paper.Wrap(left, letters)[0];
                side.Lines.Add(new DossierLine(row, DossierLayout.TextLeft, y, ink));
                left = line.Ink == StoryInk.Redacted ? left[row.Length..] : left[Math.Min(row.Length, left.Length)..].TrimStart();
            }

            y += gap;
        }
    }
}
