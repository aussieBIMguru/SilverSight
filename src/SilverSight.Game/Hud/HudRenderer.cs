using System.Text;
using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Hud;

/// <summary>
/// Draws the HUD from a <see cref="HudState"/> onto the low-res HUD canvas (BRIEF §11): nearly nothing in
/// normal play, the ammo count at lower right, a crosshair only in precision aim, two dials that sweep in
/// when hit, one message line, and a red flash on the edge a hit came from. The arrangement follows the
/// classics; the drawing and colours are our own.
/// </summary>
public sealed partial class HudRenderer
{
    /// <summary>Segments in each dial.</summary>
    public const int DialSegments = 10;

    /// <summary>How far from the middle of the view the dials sit, as shares of its width and height.</summary>
    public const float DialRadiusX = 0.4f;
    private const float DialRadiusY = 0.42f;

    /// <summary>Degrees of arc each dial covers.</summary>
    public const float DialArcDegrees = 96f;

    /// <summary>Thickness of the band where it is widest, in low-res pixels.</summary>
    public const float DialThicknessPixels = 9f;

    /// <summary>Share of each segment given up, at each end, to the slice between it and the next.</summary>
    public const float DialSliceShare = 0.06f;

    /// <summary>How red the whole view goes at the moment of a hit, 0 to 1. Slight on purpose. A first guess.</summary>
    public const float WholeViewFlash = 0.22f;

    private const float DialSlidePixels = 24f;
    private const int Margin = 8;

    private static readonly Color Ink = new(226, 232, 222);
    private static readonly Color Shadow = new(0, 0, 0, 160);
    private static readonly Color HealthColour = new(236, 150, 52);
    private static readonly Color HealthLow = new(224, 58, 40);
    private static readonly Color ArmourColour = new(74, 170, 224);
    private static readonly Color Unlit = new(34, 38, 42, 150);
    private static readonly Color CrosshairColour = new(255, 70, 48);
    private static readonly Color HitColour = new(220, 30, 24);
    private static readonly Color LateColour = new(255, 96, 72);
    private static readonly Color Brass = new(214, 170, 70);
    private static readonly Color BulletTip = new(196, 120, 80);

    private readonly StringBuilder _text = new(48);
    private List<(short X, short Y, sbyte Segment, bool OnRim)> _dial = [];
    private int _dialWidth;
    private int _dialHeight;

    /// <summary>Draws everything the state asks for. Call between the canvas's Begin and End.</summary>
    public void Draw(HudCanvas canvas, in HudState state)
    {
        if (state.Scope && state.LauncherSight)
        {
            DrawLauncherSight(canvas, state);
        }
        else if (state.Scope)
        {
            DrawScope(canvas);
        }

        if (state.WhiteOut > 0f)
        {
            // Over the world and under the HUD: you can still read your health, and nothing else.
            canvas.Rect(0, 0, canvas.Width, canvas.Height, (state.Calm ? new Color(96, 98, 102) : Color.White) * state.WhiteOut);
        }

        if (state.DeathFade > 0f)
        {
            // Under everything else the HUD draws, so the dials and the message stay readable.
            canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(20, 0, 0) * state.DeathFade);
        }

        if (state.Screen != HudScreen.None)
        {
            // Under the hit flash and the dials: being shot at a terminal must still read.
            DrawScreen(canvas, state);
        }

        if (state.HitFlash > 0f)
        {
            DrawHitFlash(canvas, state.HitFlash, state.HitAngle, state.Calm);
        }

        if (state.Dials > 0f)
        {
            DrawDial(canvas, leftSide: true, state.Health, state.Dials, state.Health <= 0.3f ? HealthLow : HealthColour);
            DrawDial(canvas, leftSide: false, state.Armour, state.Dials, ArmourColour);
        }

        if (state.Crosshair && !state.Scope)
        {
            DrawCrosshair(canvas, state);
        }

        if (state.ShowAmmo)
        {
            DrawAmmo(canvas, state);
        }

        if (state.MissionFailed && state.Screen == HudScreen.None)
        {
            // Stays for as long as you play on (Gavin: "it should show over the bottom left continuously
            // with suggestion to abort"). Above the message line, which comes and goes under it.
            int y = canvas.Height - Margin - PixelFont.GlyphHeight - 2 * PixelFont.LineHeight - 2;
            float pulse = 0.75f + 0.25f * MathF.Sin(state.Seconds * 3f);

            // And why, on the row above: he "often failed the mission randomly ... wasn't clear" (Gavin, 25 Dec 2026).
            if (state.MissionFailedWhy is not null)
            {
                _text.Clear().Append(state.MissionFailedWhy);
                canvas.Text(_text, Margin + 1, y - PixelFont.LineHeight + 1, Shadow);
                canvas.Text(_text, Margin, y - PixelFont.LineHeight, Ink * 0.9f);
            }

            _text.Clear().Append("MISSION FAILED");
            canvas.Text(_text, Margin + 1, y + 1, Shadow);
            canvas.Text(_text, Margin, y, HitColour * pulse);
            _text.Clear().Append("ESC, THEN RESTART MISSION");
            canvas.Text(_text, Margin + 1, y + PixelFont.LineHeight + 1, Shadow);
            canvas.Text(_text, Margin, y + PixelFont.LineHeight, Ink * 0.7f);
        }

        if (state.Disguised && !state.MissionFailed && state.Screen == HudScreen.None)
        {
            // In uniform: a quiet label, and under it a bar that fills as some guard starts to wonder. It
            // reddens past the point where he comes over for a closer look.
            int y = canvas.Height - Margin - PixelFont.GlyphHeight - 2 * PixelFont.LineHeight - 2;
            // What is wrong, if anything is: the label alone means nobody has a reason to look twice.
            // The label is the mission's word for what you pass as; the fault, if any, follows it.
            string fault = state.Fault switch
            {
                SilverSight.Sim.Actors.DisguiseFault.WeaponOut => ": WEAPON OUT (H PUTS IT AWAY)",
                SilverSight.Sim.Actors.DisguiseFault.OffLimits => state.Passenger ? ": NO BUSINESS HERE" : ": OFF LIMITS HERE",
                SilverSight.Sim.Actors.DisguiseFault.Crouching => ": STAND UP",
                SilverSight.Sim.Actors.DisguiseFault.TooClose => ": TOO CLOSE",
                SilverSight.Sim.Actors.DisguiseFault.Running => ": RUNNING (HOLD WALK)",
                SilverSight.Sim.Actors.DisguiseFault.BeingChecked => ": HE IS CHECKING FACES. SIT DOWN",
                SilverSight.Sim.Actors.DisguiseFault.OpeningCase => ": OPENING THE CASE",
                _ => state.Seated ? ": SEATED" : state.OutOfSight ? ": OUT OF SIGHT" : string.Empty,
            };
            bool wrong = state.Fault != SilverSight.Sim.Actors.DisguiseFault.None;
            _text.Clear().Append(state.CoverLabel ?? "IN UNIFORM").Append(fault);
            canvas.Text(_text, Margin + 1, y + 1, Shadow);
            canvas.Text(_text, Margin, y, wrong ? HitColour * 0.9f : Ink * 0.75f);
            if (state.Doubt > 0.02f)
            {
                const int width = 44;
                int barY = y + PixelFont.LineHeight;
                canvas.Rect(Margin - 1, barY - 1, width + 2, PromptBarPixels + 2, Shadow);
                canvas.Rect(Margin, barY, (int)(width * Math.Clamp(state.Doubt, 0f, 1f)), PromptBarPixels, state.Doubt > 0.7f ? HitColour : Ink * 0.8f);
            }
        }

        if (state.Scanner && state.Screen == HudScreen.None)
        {
            DrawRadar(canvas, state.Radar, state.RadarAhead);
        }

        if (state.Waiting is not null && state.Screen == HudScreen.None)
        {
            // The wait: top middle, minutes and seconds, redder and beating in its last ten seconds.
            // The one rule for the whole seconds of any count: a board on a wall shows the same (R36).
            int whole = SilverSight.Sim.Countdown.WholeOf(state.WaitingSeconds);
            _text.Clear().Append(state.Waiting).Append(' ').Append(whole / 60).Append(':').Append((char)('0' + whole % 60 / 10)).Append((char)('0' + whole % 10));
            int width = _text.Length * PixelFont.Advance;
            int x = (canvas.Width - width) / 2;
            // A chance is green while it is open and plain until then: red is for time running out.
            bool late = whole <= WaitingLateSeconds && state.WaitingChance is null;
            float beat = late && !state.Calm ? 0.7f + 0.3f * MathF.Sin(state.Seconds * 8f) : 1f;
            if (late)
            {
                // On a dark plate, and brighter: dark red was lost against a red lamp just when it mattered most.
                canvas.Rect(x - 3, Margin - 2, width + 5, PixelFont.GlyphHeight + 4, Shadow);
            }

            canvas.Text(_text, x + 1, Margin + 1, Shadow);
            canvas.Text(_text, x, Margin, (late ? LateColour : state.WaitingChance == true ? GoColour : Ink) * beat);
        }

        if (state.Tally is not null && state.Waiting is null && state.Screen == HudScreen.None)
        {
            _text.Clear().Append(state.Tally);
            int x = (canvas.Width - _text.Length * PixelFont.Advance) / 2;
            canvas.Text(_text, x + 1, Margin + 1, Shadow);
            canvas.Text(_text, x, Margin, Ink);
        }

        if (state.Breath is float breath && state.Screen == HudScreen.None)
        {
            DrawBreath(canvas, breath);
        }

        if (state.Jet is JetGauge jet && state.Screen == HudScreen.None)
        {
            DrawJet(canvas, jet, state.Seconds, state.Calm);
        }

        if (state.Favours is int favours && state.Screen == HudScreen.None)
        {
            DrawFavours(canvas, state, favours);
        }

        if (state.Overloader is string overloader && state.Screen == HudScreen.None)
        {
            DrawOverloader(canvas, overloader, state.OverloaderReady);
        }

        if (state.Partner is not null && state.PartnerDoes != SilverSight.Sim.PartnerDoing.Nothing && state.Screen == HudScreen.None)
        {
            DrawPartner(canvas, state);
        }
        else if (state.Asker is not null && state.Screen == HudScreen.None)
        {
            DrawAsk(canvas, state);
        }
        else if (state.Screen == HudScreen.None)
        {
            DrawPlug(canvas, state);
        }

        if (state.Message is not null && state.MessageAlpha > 0f)
        {
            _text.Clear().Append(state.Message);
            int y = canvas.Height - Margin - PixelFont.GlyphHeight;
            canvas.Text(_text, Margin + 1, y + 1, Shadow * state.MessageAlpha);
            canvas.Text(_text, Margin, y, Ink * state.MessageAlpha);
        }

        if (state.Prompt is not null)
        {
            // The one prompt: just below the middle of the view, with a bar under it while a job runs.
            _text.Clear().Append(state.Prompt);
            int width = _text.Length * PixelFont.Advance;
            int x = (canvas.Width - width) / 2;
            int y = canvas.Height * (state.PromptLow ? PromptLowPercent : PromptAtPercent) / 100;
            Color ink = state.PromptPossible ? Ink : Ink * 0.55f;
            canvas.Text(_text, x + 1, y + 1, Shadow);
            canvas.Text(_text, x, y, ink);
            if (state.PromptProgress > 0f)
            {
                int barY = y + PixelFont.GlyphHeight + 3;
                canvas.Rect(x - 1, barY - 1, width + 2, PromptBarPixels + 2, Shadow);
                canvas.Rect(x, barY, (int)(width * Math.Clamp(state.PromptProgress, 0f, 1f)), PromptBarPixels, HealthColour);
            }
        }

        if (state.Subtitle is not null && state.SubtitleAlpha > 0f)
        {
            // What someone said: centred, a few lines up from the bottom, clear of the message and the ammo.
            // A long line is broken at spaces and stacked upwards, so its last row sits where one row would.
            _whole.Clear().Append('"').Append(state.Subtitle).Append('"');
            _whole.Replace('"', '\'');
            int most = Math.Max(8, (canvas.Width - 2 * Margin) / PixelFont.Advance);
            int rows = RowsOf(_whole, most);
            most = EvenRows(_whole, most);

            int y = canvas.Height - Margin - PixelFont.GlyphHeight - SubtitleRise(state) - (rows - 1) * PixelFont.LineHeight;
            Color ink = (state.SubtitleShout ? ShoutInk : SpeechInk) * state.SubtitleAlpha;
            for (int at = 0; at < _whole.Length; y += PixelFont.LineHeight)
            {
                int end = WrapEnd(_whole, at, most);
                _text.Clear().Append(_whole, at, end - at);
                int x = Math.Max(Margin, (canvas.Width - _text.Length * PixelFont.Advance) / 2);

                // On a dark band: over snow and lit walls the words alone were hard to read.
                canvas.Rect(x - SubtitleBandPixels, y - 1, _text.Length * PixelFont.Advance + 2 * SubtitleBandPixels - 1, PixelFont.LineHeight, Color.Black * (SubtitleBandInk * state.SubtitleAlpha));
                canvas.Text(_text, x + 1, y + 1, Shadow * state.SubtitleAlpha);
                canvas.Text(_text, x, y, ink);
                at = WrapNext(_whole, end);
            }
        }
    }

    /// <summary>How far the dark band behind a subtitle goes past its words at either side, in low-res pixels, and how dark it is, 0 to 1. First guesses.</summary>
    public const int SubtitleBandPixels = 4;

    /// <inheritdoc cref="SubtitleBandPixels"/>
    public const float SubtitleBandInk = 0.5f;

    // The whole of a subtitle with its quotation marks, before it is cut into rows.
    private readonly StringBuilder _whole = new(160);

    /// <summary>
    /// Where the row of wrapped text that starts at <paramref name="start"/> ends (one past its last
    /// letter): the last space that keeps it within <paramref name="most"/> letters, or the hard limit
    /// if a single word is longer than that.
    /// </summary>
    public static int WrapEnd(StringBuilder text, int start, int most)
    {
        if (text.Length - start <= most)
        {
            return text.Length;
        }

        for (int i = start + most; i > start; i--)
        {
            if (text[i] == ' ')
            {
                return i;
            }
        }

        return start + most;
    }

    /// <summary>How many rows a text takes when no row is longer than <paramref name="most"/> letters.</summary>
    public static int RowsOf(StringBuilder text, int most)
    {
        int rows = 0;
        for (int at = 0; at < text.Length; rows++)
        {
            at = WrapNext(text, WrapEnd(text, at, most));
        }

        return rows;
    }

    /// <summary>The shortest limit that takes no more rows than <paramref name="most"/> does: the rows come out about even, and no word is left on one by itself.</summary>
    public static int EvenRows(StringBuilder text, int most)
    {
        int rows = RowsOf(text, most), least = most;
        while (rows > 1 && least > 8 && RowsOf(text, least - 1) == rows)
        {
            least--;
        }

        return least;
    }

    /// <summary>Where the next row starts after one that ended at <paramref name="end"/>: past the space it was broken at.</summary>
    public static int WrapNext(StringBuilder text, int end) => end < text.Length && text[end] == ' ' ? end + 1 : end;

    /// <summary>How far down the view the Use prompt sits, as a percentage of its height, and how thick its bar is.</summary>
    public const int PromptAtPercent = 62;

    /// <summary>The same for a prompt kept low (<see cref="HudState.PromptLow"/>). A first guess.</summary>
    public const int PromptLowPercent = 78;

    /// <inheritdoc cref="PromptAtPercent"/>
    public const int PromptBarPixels = 3;

    /// <summary>The last seconds of a wait, in which its count turns red.</summary>
    public const int WaitingLateSeconds = 10;

    /// <summary>How far above the message line a subtitle sits, in low-res pixels.</summary>
    public const int SubtitleRisePixels = 26;

    /// <summary>How far above the message line a subtitle sits just now: over whatever is written at the lower left, why the mission failed or what the player passes as.</summary>
    public static int SubtitleRise(in HudState state) =>
        state.MissionFailed ? 4 * PixelFont.LineHeight + 4 : state.Disguised ? 3 * PixelFont.LineHeight + 4 : SubtitleRisePixels;

    private static readonly Color GoColour = new(110, 220, 120);
    private static readonly Color SpeechInk = new(206, 214, 170);
    private static readonly Color ShoutInk = new(255, 214, 120);

    /// <summary>Where the crosshair is on a canvas of a given size, in pixels.</summary>
    public static Vector2 CrosshairPixel(in HudState state, int width, int height)
    {
        float halfHeight = MathF.Tan(state.FieldOfViewDegrees * MathF.PI / 360f);
        float halfWidth = halfHeight * width / height;
        return new Vector2(
            width / 2f + state.CrosshairTangents.X / halfWidth * width / 2f,
            height / 2f - state.CrosshairTangents.Y / halfHeight * height / 2f);
    }

    /// <summary>How many of a dial's segments are lit for a value from 0 to 1. Any health at all lights one.</summary>
    public static int SegmentsLit(float value) =>
        value <= 0f ? 0 : Math.Clamp((int)MathF.Ceiling(value * DialSegments - 0.001f), 1, DialSegments);

    /// <summary>
    /// How strongly each edge of the screen flashes for a hit from an angle round the player (0 ahead,
    /// positive to the left): a hit from behind lights the bottom, from the left the left edge.
    /// </summary>
    public static (float Top, float Bottom, float Left, float Right) HitEdges(float angle) => (
        MathF.Max(0f, MathF.Cos(angle)), MathF.Max(0f, -MathF.Cos(angle)),
        MathF.Max(0f, MathF.Sin(angle)), MathF.Max(0f, -MathF.Sin(angle)));

    /// <summary>
    /// A dial: one continuous curved band hugging a side of the view, with slices cut through it, draining
    /// from the top (Gavin, 22 Dec 2026: a continuous arc with slices, not separate tilted blocks). It slides
    /// in from the edge as it appears.
    /// </summary>
    private void DrawDial(HudCanvas canvas, bool leftSide, float value, float visible, Color colour)
    {
        if (_dialWidth != canvas.Width || _dialHeight != canvas.Height)
        {
            _dialWidth = canvas.Width;
            _dialHeight = canvas.Height;
            _dial = DialPixels(canvas.Width, canvas.Height);
        }

        int lit = SegmentsLit(value);
        int slide = (int)((1f - visible) * DialSlidePixels);
        Color rim = new Color(colour.ToVector3() * 0.55f), unlitRim = new Color(Unlit.ToVector3() * 0.6f) * (Unlit.A / 255f);
        foreach ((short x, short y, sbyte segment, bool onRim) in _dial)
        {
            // The shape is worked out for the right-hand dial; the left one is its mirror image.
            int drawX = leftSide ? canvas.Width - 1 - x - slide : x + slide;
            Color fill = segment < lit ? (onRim ? rim : colour) : (onRim ? unlitRim : Unlit);
            canvas.Rect(drawX, y, 1, 1, fill * visible);
        }
    }

    /// <summary>
    /// The pixels of one dial: a single curved band hugging the right of the view, cut into
    /// <see cref="DialSegments"/> by thin slices, segment 0 at the bottom. Each pixel knows its segment and
    /// whether it is on the band's edge. Worked out once for a canvas size.
    /// </summary>
    public static List<(short X, short Y, sbyte Segment, bool OnRim)> DialPixels(int width, int height)
    {
        List<(short, short, sbyte, bool)> pixels = [];
        Vector2 centre = new(width / 2f, height / 2f);
        Vector2 radius = new(width * DialRadiusX, height * DialRadiusY);
        float halfBand = DialThicknessPixels / 2f / radius.X;
        float rimBand = MathF.Max(0f, halfBand - 1f / radius.X);

        int left = (int)(centre.X + radius.X * 0.5f);
        for (int y = 0; y < height; y++)
        {
            for (int x = left; x < width; x++)
            {
                Vector2 offset = (new Vector2(x + 0.5f, y + 0.5f) - centre) / radius;
                float fromMiddle = MathF.Abs(offset.Length() - 1f);
                if (fromMiddle > halfBand)
                {
                    continue;
                }

                // Angle round the centre, 0 pointing right and positive upwards; the band spans ±half the arc.
                float degrees = MathHelper.ToDegrees(MathF.Atan2(-offset.Y, offset.X));
                float along = (degrees + DialArcDegrees / 2f) / DialArcDegrees * DialSegments;
                if (along < 0f || along >= DialSegments)
                {
                    continue;
                }

                // A slice: a thin gap either side of each boundary between segments.
                float within = along - MathF.Floor(along);
                if (within < DialSliceShare || within > 1f - DialSliceShare)
                {
                    continue;
                }

                pixels.Add(((short)x, (short)y, (sbyte)along, fromMiddle > rimBand));
            }
        }

        return pixels;
    }

    private static void DrawCrosshair(HudCanvas canvas, in HudState state)
    {
        Vector2 at = CrosshairPixel(state, canvas.Width, canvas.Height);
        int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);

        // The gap opens with the spread, so the ticks show roughly where shots can land.
        float halfHeight = MathF.Tan(state.FieldOfViewDegrees * MathF.PI / 360f);
        int gap = 2 + (int)(MathF.Tan(MathHelper.ToRadians(state.SpreadDegrees)) / halfHeight * canvas.Height / 2f);
        const int tick = 4;

        canvas.Rect(x, y, 1, 1, CrosshairColour);
        canvas.Rect(x - gap - tick, y, tick, 1, CrosshairColour);
        canvas.Rect(x + gap + 1, y, tick, 1, CrosshairColour);
        canvas.Rect(x, y - gap - tick, 1, tick, CrosshairColour);
        canvas.Rect(x, y + gap + 1, 1, tick, CrosshairColour);
    }

    /// <summary>Steps in the scanner's bar, and the size of one, in pixels.</summary>
    private const int RadarSteps = 10, RadarStepWidth = 4, RadarStepHeight = 7;

    /// <summary>What the scanner beeps, drawn: steps that light as metal gets nearer, and a word over them for when it is straight ahead.</summary>
    private void DrawRadar(HudCanvas canvas, float near, bool ahead)
    {
        int left = canvas.Width - Margin - RadarSteps * (RadarStepWidth + 1) + 1, top = canvas.Height - Margin - PixelFont.GlyphHeight * 2 - RadarStepHeight - 8;
        int lit = near > 0f ? Math.Clamp((int)MathF.Ceiling(near * RadarSteps), 1, RadarSteps) : 0;
        Color colour = ahead ? HitColour : Ink;
        for (int i = 0; i < RadarSteps; i++)
        {
            canvas.Rect(left + i * (RadarStepWidth + 1), top, RadarStepWidth, RadarStepHeight, i < lit ? colour : Unlit);
        }

        _text.Clear().Append(lit == 0 ? "NO METAL" : ahead ? "METAL AHEAD" : "METAL NEAR");
        int x = canvas.Width - Margin - HudCanvas.TextWidth(_text.Length), y = top - PixelFont.LineHeight;
        canvas.Text(_text, x + 1, y + 1, Shadow);
        canvas.Text(_text, x, y, lit == 0 ? Ink * 0.6f : colour);
    }

    /// <summary>Magazine (large) and reserve (small) at lower right, with a round drawn beside them.</summary>
    private void DrawAmmo(HudCanvas canvas, in HudState state)
    {
        int right = canvas.Width - Margin;
        int bottom = canvas.Height - Margin;
        int reserveWidth = 0;
        if (!state.CountOnly)
        {
            _text.Clear().Append(state.Reserve);
            reserveWidth = HudCanvas.TextWidth(_text.Length);
            canvas.Text(_text, right - reserveWidth + 1, bottom - PixelFont.GlyphHeight + 1, Shadow);
            canvas.Text(_text, right - reserveWidth, bottom - PixelFont.GlyphHeight, Ink * 0.75f);
        }

        _text.Clear();
        if (state.Magazine < 10)
        {
            _text.Append('0');
        }

        _text.Append(state.Magazine);
        int magazineWidth = HudCanvas.TextWidth(_text.Length, 2);
        int magazineX = right - reserveWidth - 5 - magazineWidth;
        int magazineY = bottom - PixelFont.GlyphHeight * 2;
        canvas.Text(_text, magazineX + 1, magazineY + 1, Shadow, 2);
        canvas.Text(_text, magazineX, magazineY, state.Magazine == 0 ? HealthLow : Ink, 2);

        if (state.CountOnly)
        {
            // A knife or grenades: just how many, with a small dark block for the thing itself.
            canvas.Rect(magazineX - 9, bottom - 8, 6, 8, Unlit);
            canvas.Rect(magazineX - 8, bottom - 10, 4, 2, Ink * 0.6f);
            return;
        }

        // The round: a brass case with a darker tip, longer for a rifle.
        int caseHeight = state.RifleRound ? 9 : 6;
        int roundX = magazineX - 8, roundBottom = bottom;
        canvas.Rect(roundX, roundBottom - caseHeight, 4, caseHeight, Brass);
        canvas.Rect(roundX, roundBottom - caseHeight - 3, 4, 3, BulletTip);
        canvas.Rect(roundX + 1, roundBottom - caseHeight - 5, 2, 2, BulletTip);
    }

    /// <summary>Red bands along the edges facing the hit, strongest at the very edge.</summary>
    private static void DrawHitFlash(HudCanvas canvas, float strength, float angle, bool calm = false)
    {
        // The whole view reddens for the first part of the flash, so a hit is known at once wherever you
        // are looking; the edges then say where it came from. Squared, so it is gone quickly.
        if (!calm)
        {
            canvas.Rect(0, 0, canvas.Width, canvas.Height, HitColour * (WholeViewFlash * strength * strength));
        }

        (float top, float bottom, float left, float right) = HitEdges(angle);
        const int band = 4, bands = 3;
        for (int i = 0; i < bands; i++)
        {
            float fade = strength * (0.75f - i * 0.25f);
            int inset = i * band;
            canvas.Rect(0, inset, canvas.Width, band, HitColour * (fade * top));
            canvas.Rect(0, canvas.Height - inset - band, canvas.Width, band, HitColour * (fade * bottom));
            canvas.Rect(inset, 0, band, canvas.Height, HitColour * (fade * left));
            canvas.Rect(canvas.Width - inset - band, 0, band, canvas.Height, HitColour * (fade * right));
        }
    }

    /// <summary>A scope: everything outside a circle is blacked out, with fine cross lines inside it.</summary>
    private static void DrawScope(HudCanvas canvas)
    {
        float radius = canvas.Height * 0.47f;
        float centreX = canvas.Width / 2f, centreY = canvas.Height / 2f;
        for (int y = 0; y < canvas.Height; y++)
        {
            float dy = y + 0.5f - centreY;
            float halfChord = MathF.Abs(dy) < radius ? MathF.Sqrt(radius * radius - dy * dy) : 0f;
            int left = (int)(centreX - halfChord), right = (int)MathF.Ceiling(centreX + halfChord);
            canvas.Rect(0, y, left, 1, Color.Black);
            canvas.Rect(right, y, canvas.Width - right, 1, Color.Black);
        }

        int cx = (int)centreX, cy = (int)centreY, reach = (int)radius;
        canvas.Rect(cx - reach, cy, reach - 6, 1, Color.Black);
        canvas.Rect(cx + 7, cy, reach - 6, 1, Color.Black);
        canvas.Rect(cx, cy - reach, 1, reach - 6, Color.Black);
        canvas.Rect(cx, cy + 7, 1, reach - 6, Color.Black);
        canvas.Rect(cx, cy, 1, 1, CrosshairColour);
    }
}
