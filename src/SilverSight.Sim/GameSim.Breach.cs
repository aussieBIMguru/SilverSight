using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The window ambush (R40; BreachDef): when it is sprung, who comes by which window, the glass, and where
// they land. One man's way in is Guards.Breach.cs. Numbers are ACT2's, or first guesses.
public sealed partial class GameSim
{
    /// <summary>Seconds between one man and the next.</summary>
    public const float BreachGapSeconds = 0.25f;

    /// <summary>How far off the middle of the view, in degrees, the windows may be when it is sprung: ahead or beside you, never behind.</summary>
    public const float BreachViewDegrees = 100f;

    /// <summary>The longest it waits for you to turn, in seconds, before it is called off.</summary>
    public const float BreachWaitSeconds = 4f;

    /// <summary>How far guards hear the glass come in, in metres.</summary>
    public const float BreachNoiseMetres = 40f;

    /// <summary>How far out from the glass a man hangs, how far above the sill his boots are, and how far in he first touches the floor, in metres.</summary>
    private const float HangOutMetres = 1.1f, HangAboveSill = 0.55f, TouchInMetres = 1.1f;

    /// <summary>How near a landing place somebody must be for it to be taken, in metres.</summary>
    private const float LandingClearMetres = 0.8f;

    private enum BreachWait : byte { Idle, Waiting, Over }

    private BreachWait[]? _breaches;
    private double[]? _breachSince;
    private int _nextButtonBreach;

    /// <summary>How many breaches have been sprung so far, and how many were called off because the player never turned.</summary>
    public int BreachesSprung { get; private set; }

    /// <inheritdoc cref="BreachesSprung"/>
    public int BreachesCalledOff { get; private set; }

    /// <summary>The ropes men have come in by, for the view to go on drawing them.</summary>
    public List<BreachRope> Ropes { get; } = new(8);

    private void StepBreaches()
    {
        if (Level.Def.Mission is not { Breaches: { Length: > 0 } breaches } || PlayerDead || Guards.Frozen || FinaleBegun)
        {
            return;
        }

        _breaches ??= new BreachWait[breaches.Length];
        _breachSince ??= new double[breaches.Length];
        for (int i = 0; i < breaches.Length; i++)
        {
            BreachDef breach = breaches[i];
            if (_breaches[i] == BreachWait.Idle && (!breach.OnceAlarmed || Guards.NextWave > 0) && (PlayerWithin(breach.Box, breach.Heights) || (breach.After is string id && Mission.StateOf(id) == ObjectiveState.Done)))
            {
                _breaches[i] = BreachWait.Waiting;
                _breachSince[i] = Seconds;
            }

            if (_breaches[i] != BreachWait.Waiting)
            {
                continue;
            }

            if (breach.Patient)
            {
                // It waits in the box for as long as it takes; out of the box it is as if it had never been.
                if (breach.Box.Length > 0 && !PlayerWithin(breach.Box, breach.Heights))
                {
                    _breaches[i] = BreachWait.Idle;
                }
                else if (WindowsInView(breach) && !AnyoneToSaveInside(breach))
                {
                    _breaches[i] = BreachWait.Over;
                    Spring(breach);
                }
            }
            else if (WindowsInView(breach))
            {
                _breaches[i] = BreachWait.Over;
                Spring(breach);
            }
            else if (Seconds - _breachSince[i] >= BreachWaitSeconds)
            {
                // They would come in behind you, unseen: that is not an ambush but a trick.
                _breaches[i] = BreachWait.Over;
                BreachesCalledOff++;
            }
        }
    }

    /// <summary>Whether a hostage, held or freed, is in a room the men of a breach would land in.</summary>
    private bool AnyoneToSaveInside(BreachDef breach)
    {
        foreach (BreachWay way in breach.Ways)
        {
            int room = Level.FindPad(way.Landing) is PadDef pad ? Level.FindRoom(pad.Position + Vector3.UnitY * 0.5f) : -1;
            for (int p = 0; room >= 0 && p < People.All.Count; p++)
            {
                FigureState body = Figures.States[People.All[p].Figure];
                if (People.All[p].Def.Role == FigureRole.Hostage && !body.IsDown && !body.Absent && body.Room == room)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether the player stands in a rectangle given as west, north, east, south, at a height within two if they are given.</summary>
    private bool PlayerWithin(float[] box, float[] heights) =>
        box.Length == 4 && Player.Position.X >= box[0] && Player.Position.Z >= box[1] && Player.Position.X <= box[2] && Player.Position.Z <= box[3]
        && (heights.Length != 2 || (Player.Position.Y >= heights[0] && Player.Position.Y <= heights[1]));

    /// <summary>For a test bay's button: puts the level's breaches in turn, whatever would spring them, with new glass in the windows.</summary>
    private void SpringNextBreach()
    {
        BreachDef[] breaches = Level.Def.Mission?.Breaches ?? [];
        for (int tried = 0; tried < breaches.Length; tried++)
        {
            BreachDef breach = breaches[_nextButtonBreach++ % breaches.Length];
            foreach (BreachWay way in breach.Ways)
            {
                int pane = PropNamed(way.Pane);
                if (pane >= 0)
                {
                    State.PropGone[pane] = false;
                }
            }

            if (Spring(breach) > 0)
            {
                return;
            }
        }

        Messages.Add("NOBODY LEFT TO COME");
    }

    /// <summary>Whether the middle of the windows is ahead of the player or beside them.</summary>
    private bool WindowsInView(BreachDef breach)
    {
        Vector3 middle = default;
        int windows = 0;
        foreach (BreachWay way in breach.Ways)
        {
            int pane = PropNamed(way.Pane);
            if (pane >= 0)
            {
                middle += (Level.Props[pane].Def.Min + Level.Props[pane].Def.Max) / 2f;
                windows++;
            }
        }

        Vector2 to = new(middle.X / MathF.Max(1, windows) - Player.Position.X, middle.Z / MathF.Max(1, windows) - Player.Position.Z);
        Vector2 look = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        return to.LengthSquared() < 0.01f || Vector2.Dot(Vector2.Normalize(to), look) > MathF.Cos(BreachViewDegrees * MathF.PI / 180f);
    }

    /// <summary>Puts the men of a breach on their ropes. Returns how many there were.</summary>
    private int Spring(BreachDef breach)
    {
        float warn = breach.WarnSeconds > 0f ? breach.WarnSeconds : Difficulty.BreachWarnSeconds;
        int sent = 0;
        for (int g = 0; g < Guards.All.Count && sent < breach.Ways.Length; g++)
        {
            GuardState guard = Guards.All[g];
            if (guard.Wave != breach.Wave || guard.Mind != GuardMind.Reserve || Figures.States[guard.Figure].IsDown
                || !PathOf(breach.Ways[sent], out BreachPath path))
            {
                continue;
            }

            Guards.BeginBreach(g, path, warn + BreachGapSeconds * sent, Events);
            Ropes.Add(breach.RopesFrom is float edge
                ? new BreachRope(path.Hang with { Y = edge - RopeUnderEdgeMetres }, path.Hang, (path.Hang + new Vector3(-MathF.Sin(path.Yaw), 0f, -MathF.Cos(path.Yaw)) * RopeArmMetres) with { Y = edge - RopeUnderEdgeMetres })
                : new BreachRope(path.Hang + Vector3.UnitY * RopeAboveMetres, path.Hang, null));
            sent++;
        }

        BreachesSprung += sent > 0 ? 1 : 0;
        return sent;
    }

    /// <summary>How long the arm is that holds a rope out from the wall, in metres: it stops at the outside face, or its end shows through on the roof.</summary>
    private const float RopeArmMetres = HangOutMetres - 0.05f;

    /// <summary>How far below the top of the roof's edge a rope is fixed, in metres: to the side of the building, with nothing showing over it.</summary>
    public const float RopeUnderEdgeMetres = 0.2f;

    /// <summary>How far above a man's feet his rope goes up out of sight where no roof is given, in metres.</summary>
    public const float RopeAboveMetres = 9f;

    /// <summary>Works out the way in by a window: which way is in comes from the side of the glass its landing pad is.</summary>
    private bool PathOf(BreachWay way, out BreachPath path)
    {
        path = default;
        int pane = PropNamed(way.Pane);
        if (pane < 0 || Level.FindPad(way.Landing) is not PadDef pad)
        {
            return false;
        }

        PropDef glass = Level.Props[pane].Def;
        Vector3 middle = (glass.Min + glass.Max) / 2f, size = glass.Max - glass.Min;
        Vector3 inward = size.X < size.Z
            ? new Vector3(MathF.Sign(pad.Position.X - middle.X), 0f, 0f)
            : new Vector3(0f, 0f, MathF.Sign(pad.Position.Z - middle.Z));
        Vector3 sill = middle with { Y = glass.Min.Y };
        int inside = Level.FindRoom(pad.Position + Vector3.UnitY * 0.5f);
        int outside = Level.FindRoom(middle - inward * 0.12f, inside);
        if (inside < 0)
        {
            return false;
        }

        Vector3 hang = sill - inward * HangOutMetres + Vector3.UnitY * HangAboveSill;
        Vector3 through = sill + inward * 0.1f + Vector3.UnitY * 0.15f;
        Vector3 touch = (sill + inward * TouchInMetres) with { Y = pad.Position.Y };
        path = new BreachPath(hang, through, touch, pad.Position, MathF.Atan2(-inward.X, -inward.Z), pane, outside < 0 ? inside : outside, inside);
        return true;
    }

    /// <summary>After the guards have moved: the glass each man went through, the noise of it, and somewhere clear for him to land.</summary>
    private void ResolveBreaches()
    {
        for (int i = 0; i < Guards.ThroughGlass.Count; i++)
        {
            int index = Guards.ThroughGlass[i];
            GuardState guard = Guards.All[index];
            BreachPath path = guard.BreachPath;
            PropDef glass = Level.Props[path.Pane].Def;
            Vector3 middle = (glass.Min + glass.Max) / 2f;
            Vector3 inward = new(-MathF.Sin(path.Yaw), 0f, -MathF.Cos(path.Yaw));
            if (!State.PropGone[path.Pane])
            {
                // Shot out first there is no crash: he is seen coming, and only his boots are heard.
                State.PropGone[path.Pane] = true;
                Events.Add(new SimEvent(SimEventKind.GlassBroken, path.Pane, middle, Direction: inward));
                Events.Add(new SimEvent(SimEventKind.WindowCrashed, guard.Figure, middle, BreachNoiseMetres, inward));
                Guards.OnNoise(middle + inward * 0.2f, path.Room, BreachNoiseMetres, gunshot: true);
                Devices.OnNoise(middle + inward * 0.2f, path.Room, BreachNoiseMetres);
            }

            if (Figures.States[guard.Figure].IsDown || LandingFree(path.Land, index))
            {
                continue;
            }

            if (FreeLanding(path, index) is Vector3 land)
            {
                // Aslant from the glass to where there is room, touching down on the way.
                Guards.LandElsewhere(index, Vector3.Lerp(path.Touch, land, 0.25f) with { Y = path.Touch.Y }, land);
            }
        }

        Guards.ThroughGlass.Clear();
    }

    /// <summary>The nearest pad of any breach here that nobody is on or bound for, in the same room; null if there is none.</summary>
    private Vector3? FreeLanding(in BreachPath path, int index)
    {
        Vector3? best = null;
        float nearest = float.MaxValue;
        foreach (BreachDef breach in Level.Def.Mission?.Breaches ?? [])
        {
            for (int i = 0; i < breach.Ways.Length + breach.Spare.Length; i++)
            {
                string id = i < breach.Ways.Length ? breach.Ways[i].Landing : breach.Spare[i - breach.Ways.Length];
                if (Level.FindPad(id) is not PadDef pad || Level.FindRoom(pad.Position + Vector3.UnitY * 0.5f, path.Room) != path.Room)
                {
                    continue;
                }

                float far = Vector3.Distance(pad.Position, path.Land);
                if (far < nearest && LandingFree(pad.Position, index))
                {
                    nearest = far;
                    best = pad.Position;
                }
            }
        }

        return best;
    }

    private bool LandingFree(Vector3 at, int index)
    {
        if (!PlayerDead && Near(Player.Position, at))
        {
            return false;
        }

        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState other = Guards.All[g];
            FigureState body = Figures.States[other.Figure];
            if (g != index && body.Solid && Near(other.Breach is BreachStage.None or BreachStage.Up ? body.Position : other.BreachPath.Land, at))
            {
                return false;
            }
        }

        for (int p = 0; p < People.All.Count; p++)
        {
            FigureState body = Figures.States[People.All[p].Figure];
            if (body.Solid && Near(body.Position, at))
            {
                return false;
            }
        }

        return true;

        static bool Near(Vector3 a, Vector3 b) =>
            MathF.Abs(a.Y - b.Y) < 1.5f && (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z) < LandingClearMetres * LandingClearMetres;
    }

    private int PropNamed(string id)
    {
        for (int i = 0; i < Level.Props.Count; i++)
        {
            if (Level.Props[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}

/// <summary>A rope a man has come in by.</summary>
/// <param name="Top">Its upper end.</param>
/// <param name="Boots">Where his feet were as he hung on it.</param>
/// <param name="FixedAt">Where the arm that holds it out from the wall is fixed; null if its top is out of sight.</param>
public readonly record struct BreachRope(Vector3 Top, Vector3 Boots, Vector3? FixedAt);
