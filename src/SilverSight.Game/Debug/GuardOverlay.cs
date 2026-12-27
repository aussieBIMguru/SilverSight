using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using N = System.Numerics;

namespace SilverSight.Game.Debug;

/// <summary>
/// Debug lines for what guards are doing, drawn with the room and portal lines (F9): each one's cone of
/// vision, a bar over his head for how far his notice has filled, the way he is walking, and a line to
/// whatever has his interest. The colour says what he is doing.
/// </summary>
public static class GuardOverlay
{
    /// <summary>How long the cone's edges are drawn, in metres.</summary>
    private const float ConeMetres = 6f;

    /// <summary>Height of a full notice bar, in metres.</summary>
    private const float BarMetres = 0.7f;

    /// <summary>The colour for each thing a guard can be doing.</summary>
    public static Color ColourOf(GuardMind mind) => mind switch
    {
        GuardMind.Post or GuardMind.Patrol or GuardMind.Chat => new Color(90, 220, 110),
        GuardMind.Curious => new Color(240, 230, 90),
        GuardMind.Investigate or GuardMind.Search => new Color(250, 160, 50),
        GuardMind.Cover => new Color(255, 110, 50),
        GuardMind.Spotted => new Color(255, 60, 50),
        GuardMind.CheckBody or GuardMind.RunForAlarm or GuardMind.FetchGun => new Color(230, 90, 230),
        GuardMind.HandsUp => new Color(90, 200, 255),
        _ => new Color(110, 110, 110),
    };

    /// <summary>Adds every guard's lines to a batch.</summary>
    public static void Add(LineBatch lines, GameSim sim)
    {
        GuardTuning tuning = sim.Guards.Tuning;
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            FigureState body = sim.Figures.States[guard.Figure];
            if (guard.Mind == GuardMind.Down)
            {
                continue;
            }

            Color colour = ColourOf(guard.Mind);
            N.Vector3 eye = body.Position + N.Vector3.UnitY * tuning.EyeHeight;

            // His clear cone of vision, and the wider edge of it, on the floor plane at eye height.
            float clear = (guard.Alert ? tuning.AlertDegrees : tuning.ClearDegrees) * MathF.PI / 180f;
            float edge = MathF.Max(clear, tuning.EdgeDegrees * MathF.PI / 180f);
            foreach (float turn in (ReadOnlySpan<float>)[-clear, clear])
            {
                lines.Add(eye.ToXna(), (eye + Along(body.Yaw + turn) * ConeMetres).ToXna(), colour);
            }

            foreach (float turn in (ReadOnlySpan<float>)[-edge, edge])
            {
                lines.Add(eye.ToXna(), (eye + Along(body.Yaw + turn) * (ConeMetres * 0.5f)).ToXna(), colour * 0.5f);
            }

            // Notice: a bar over his head, with ticks where he gets curious and suspicious.
            N.Vector3 foot = body.Position + N.Vector3.UnitY * 2f;
            lines.Add(foot.ToXna(), (foot + N.Vector3.UnitY * (BarMetres * guard.Notice)).ToXna(), Color.Lerp(Color.LimeGreen, Color.Red, guard.Notice));
            foreach (float mark in (ReadOnlySpan<float>)[tuning.CuriousAt, tuning.SuspiciousAt, 1f])
            {
                N.Vector3 at = foot + N.Vector3.UnitY * (BarMetres * mark);
                lines.Add((at - Along(body.Yaw + MathF.PI / 2f) * 0.08f).ToXna(), (at + Along(body.Yaw + MathF.PI / 2f) * 0.08f).ToXna(), Color.White * 0.6f);
            }

            // The way he is walking.
            N.Vector3 from = body.Position + N.Vector3.UnitY * 0.1f;
            for (int point = guard.Path.Next; point < guard.Path.Count; point++)
            {
                N.Vector3 to = guard.Path.Point(point) + N.Vector3.UnitY * 0.1f;
                lines.Add(from.ToXna(), to.ToXna(), colour * 0.8f);
                from = to;
            }

            // What has his interest.
            if (guard.Mind is GuardMind.Curious or GuardMind.Investigate or GuardMind.Search or GuardMind.Spotted)
            {
                lines.Add(eye.ToXna(), (guard.Interest + N.Vector3.UnitY).ToXna(), Color.White * 0.5f);
            }
        }
    }

    private static N.Vector3 Along(float yaw) => new(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));
}
