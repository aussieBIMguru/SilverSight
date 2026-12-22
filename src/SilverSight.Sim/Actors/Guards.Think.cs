using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

public sealed partial class Guards
{
    private PadDef[][] _routes = [];

    /// <summary>Looks up each guard's route once, so thinking never searches by name.</summary>
    private void SetUpThinking()
    {
        _routes = new PadDef[_guards.Length][];
        for (int i = 0; i < _guards.Length; i++)
        {
            List<PadDef> pads = [];
            foreach (string id in _guards[i].Def.Route ?? [])
            {
                if (_level.FindPad(id) is PadDef pad)
                {
                    pads.Add(pad);
                }
            }

            _routes[i] = [.. pads];
        }
    }

    /// <summary>Changes what a guard is doing, and starts the clock on it.</summary>
    private void SetMind(int index, GuardMind mind)
    {
        GuardState guard = _guards[index];
        if (guard.Mind == mind)
        {
            return;
        }

        guard.Mind = mind;
        guard.MindSeconds = 0f;
    }

    /// <summary>One guard's decisions for this step. Each state says what he does and how he leaves it.</summary>
    private void Think(int index, in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        switch (guard.Mind)
        {
            case GuardMind.Post:
                ThinkAtPost(index, stepSeconds);
                break;

            case GuardMind.Patrol:
                if (guard.Path.Done)
                {
                    ArriveAtPost(index);
                }

                break;
        }
    }

    /// <summary>At a pad: wait, then set off for the next one. A guard with one pad, or none, stays.</summary>
    private void ThinkAtPost(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        PadDef[] route = _routes[index];
        if (route.Length == 0)
        {
            return;
        }

        // Not at his pad (just placed, or back from looking at something): walk to it first.
        FigureState body = _figures.States[guard.Figure];
        PadDef here = route[guard.RouteIndex % route.Length];
        bool away = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(here.Position.X, here.Position.Z)) > 0.6f;
        if (away && guard.WishSpeed <= 0f)
        {
            if (GoTo(index, here.Position, PatrolSpeed(guard)))
            {
                SetMind(index, GuardMind.Patrol);
            }

            return;
        }

        if (route.Length < 2 || guard.MindSeconds < Tuning.PostSeconds)
        {
            return;
        }

        guard.RouteIndex = (guard.RouteIndex + 1) % route.Length;
        if (GoTo(index, route[guard.RouteIndex].Position, PatrolSpeed(guard)))
        {
            SetMind(index, GuardMind.Patrol);
        }
        else
        {
            // No way there just now: wait here and try the one after.
            guard.MindSeconds = 0f;
        }
    }

    /// <summary>Reached a pad: stand facing the way it faces.</summary>
    private void ArriveAtPost(int index)
    {
        GuardState guard = _guards[index];
        PadDef[] route = _routes[index];
        Halt(index);
        if (route.Length > 0)
        {
            guard.FaceYaw = route[guard.RouteIndex % route.Length].YawDegrees * MathF.PI / 180f;
            guard.Facing = true;
        }

        SetMind(index, GuardMind.Post);
    }

    private float PatrolSpeed(GuardState guard) => guard.Limping ? Tuning.LimpSpeed : Tuning.WalkSpeed;
}
