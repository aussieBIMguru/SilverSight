using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.World;

namespace SilverSight.Game.Hud;

/// <summary>What the gauge shows of a jet on its run (<see cref="JetDef"/>).</summary>
/// <param name="Speed">How fast it is going, as a share of the whole gauge.</param>
/// <param name="FliesAt">Where the green begins, as a share of it.</param>
/// <param name="DeckLeft">How much of the deck is left, 0 to 1.</param>
/// <param name="Knots">The number beside it.</param>
/// <param name="WillFly">True while pulling back would take it off.</param>
public readonly record struct JetGauge(float Speed, float FliesAt, float DeckLeft, int Knots, bool WillFly)
{
    /// <summary>What a metre a second is shown as. A third more than it is: a real jet leaves a deck faster than this one has the room to. A first guess.</summary>
    public const float KnotsPerSpeed = 2.6f;

    /// <summary>How long it stays up once the jet is off the deck, in seconds. A first guess.</summary>
    public const float StaysSeconds = 1.5f;

    /// <summary>What to show at this moment, or null for nothing: it is there from the engines' starting until the jet is away. Pure.</summary>
    public static JetGauge? Of(GameSim sim)
    {
        bool shown = sim.JetStage is JetStage.Starting or JetStage.Rolling || (sim.JetStage == JetStage.Airborne && sim.JetSeconds < StaysSeconds);
        if (!shown || sim.PlayerDead || sim.Level.Def.Mission?.Jet is not JetDef def)
        {
            return null;
        }

        return new JetGauge(Math.Clamp(sim.JetSpeed / def.TopSpeed, 0f, 1f), sim.JetFliesAt / def.TopSpeed, sim.JetDeckLeft / def.RunMetres, (int)MathF.Round(sim.JetSpeed * KnotsPerSpeed), sim.JetWillFly);
    }
}

// The speed gauge of the jet (R66), at the top of the view where the deck is being watched: how fast, where it will fly, and how much
// deck is left to do it on.
public sealed partial class HudRenderer
{
    private const int JetBarWidth = 150, JetBarHeight = 7, JetDeckHeight = 2;

    private static readonly Color JetGreen = new(70, 190, 96), JetGreenDim = new(34, 92, 48);

    private void DrawJet(HudCanvas canvas, in JetGauge jet, float seconds, bool calm)
    {
        int left = (canvas.Width - JetBarWidth) / 2, top = Margin, green = (int)(JetBarWidth * Math.Clamp(jet.FliesAt, 0f, 1f)), at = (int)(JetBarWidth * jet.Speed);
        float beat = jet.WillFly && !calm ? 0.8f + 0.2f * MathF.Sin(seconds * 14f) : 1f;
        canvas.Rect(left - 2, top - 2, JetBarWidth + 4, JetBarHeight + JetDeckHeight + 6, Shadow);
        canvas.Rect(left + green, top, JetBarWidth - green, JetBarHeight, jet.WillFly ? JetGreen * beat : JetGreenDim);
        canvas.Rect(left, top + 2, Math.Min(at, green), JetBarHeight - 4, Ink * 0.75f);
        canvas.Rect(left + Math.Min(at, JetBarWidth - 2), top - 1, 2, JetBarHeight + 2, Ink);

        // The deck runs out from the right, as it does ahead.
        canvas.Rect(left, top + JetBarHeight + 2, (int)MathF.Ceiling(JetBarWidth * Math.Clamp(jet.DeckLeft, 0f, 1f)), JetDeckHeight, jet.DeckLeft < 0.25f ? HealthLow : Ink * 0.5f);

        _text.Clear().Append(jet.Knots).Append(" KT");
        int x = left - 6 - _text.Length * PixelFont.Advance;
        canvas.Text(_text, x + 1, top + 1, Shadow);
        canvas.Text(_text, x, top, jet.WillFly ? GoColour : Ink);
    }
}
