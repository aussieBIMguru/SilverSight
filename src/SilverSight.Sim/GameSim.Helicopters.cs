using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What a helicopter is doing.</summary>
public enum HelicopterStage
{
    /// <summary>Not called yet.</summary>
    Waiting,
    /// <summary>Flying in.</summary>
    Coming,
    /// <summary>Hanging in the air while its men go down.</summary>
    Hovering,
    /// <summary>Its men are down: it hangs side on to the player, and the man at its door fires.</summary>
    Attacking,
    /// <summary>Flying off.</summary>
    Leaving,
    /// <summary>Hit, and on its way to the ground.</summary>
    Falling,
    /// <summary>Flown off, for good.</summary>
    Left,
    /// <summary>On the ground, in pieces; or at the bottom, and blown up there.</summary>
    Down,
    /// <summary>Through the ice, and going under (GameSim.Ice.cs).</summary>
    Sinking,
}

// Helicopters that bring men (HelicopterDef; QUARRY, R48). Here is where each one is and what it is doing;
// the men on its ropes are GameSim.Drops.cs, and the rocket that finds one is GameSim.Rockets.cs.
public sealed partial class GameSim
{
    /// <summary>How far outside its body a rocket still strikes a helicopter, in metres. A first guess, and a kind one.</summary>
    public const float HelicopterHitMargin = 0.7f;

    /// <summary>The blast where one comes down: its reach in metres, and what it does at the middle.</summary>
    public const float CrashRadius = 7f, CrashDamage = 160f;

    /// <summary>How far one sways as it hangs there, in metres, and how fast, in radians a second.</summary>
    private const float SwayMetres = 0.25f, SwayRate = 0.9f;

    private HelicopterStage[]? _heliStage;
    private float[]? _heliClock;
    private double[]? _heliDue;
    private bool[]? _heliBoxed;
    private Vector3[]? _heliShift, _heliHitAt;
    private int[][]? _heliProps, _heliWreck;
    private int[]? _heliBody;
    private HelicopterCrew[]? _heliCrew;

    /// <summary>One that comes down of itself, for a picture (<see cref="WorkForPicture"/>); −1 for none.</summary>
    private int _fallsForPicture = -1;

    /// <summary>How many helicopters have been brought down.</summary>
    public int HelicoptersDowned { get; private set; }

    /// <summary>What a helicopter is doing, by its place in the level's list.</summary>
    public HelicopterStage HelicopterDoing(int index) => _heliStage is null ? HelicopterStage.Waiting : _heliStage[index];

    /// <summary>Where the middle of a helicopter's body is now, for the sound of it and for a test's aim.</summary>
    public Vector3 HelicopterAt(int index)
    {
        if (_heliBody is null || _heliBody[index] < 0)
        {
            return Vector3.Zero;
        }

        PropDef body = Level.Props[_heliBody[index]].Def;
        return (body.Min + body.Max) / 2f + _heliShift![index];
    }

    private void StartHelicopters()
    {
        IReadOnlyList<HelicopterDef> all = Level.Def.Helicopters;
        int count = all.Count;
        _heliStage = new HelicopterStage[count];
        _heliClock = new float[count];
        _heliDue = new double[count];
        _heliBoxed = new bool[count];
        _heliShift = new Vector3[count];
        _heliHitAt = new Vector3[count];
        _heliProps = new int[count][];
        _heliWreck = new int[count][];
        _heliBody = new int[count];
        _heliCrew = new HelicopterCrew[count];
        for (int h = 0; h < count; h++)
        {
            List<int> parts = [], wreck = [];
            _heliCrew[h] = new HelicopterCrew { GunnersLeft = GunnersOf(h), TankHealth = all[h].TankHealth, CrashAt = all[h].CrashAt };
            HideTheHoles(all[h]);
            _heliBody[h] = PropIndex(all[h].Body);
            _heliShift[h] = all[h].From;
            for (int p = 0; p < Level.Props.Count; p++)
            {
                string id = Level.Props[p].Def.Id;
                if (all[h].Has(id))
                {
                    (id.StartsWith(all[h].Props, StringComparison.Ordinal) ? parts : wreck).Add(p);
                    State.PropGone[p] = true;
                }
            }

            _heliProps[h] = [.. parts];
            _heliWreck[h] = [.. wreck];
        }
    }

    private void StepHelicopters(float stepSeconds)
    {
        IReadOnlyList<HelicopterDef> all = Level.Def.Helicopters;
        if (all.Count == 0)
        {
            return;
        }

        if (_heliStage is null)
        {
            StartHelicopters();
        }

        for (int h = 0; h < all.Count; h++)
        {
            HelicopterDef def = all[h];
            _heliClock![h] += stepSeconds;
            float fly = MathF.Max(0.1f, def.FlySeconds);
            switch (_heliStage![h])
            {
                case HelicopterStage.Waiting:
                    if (HelicopterCalled(h, def))
                    {
                        Turn(h, HelicopterStage.Coming);
                        Show(_heliProps![h], true);
                        if (def.Message.Length > 0)
                        {
                            Messages.Add(def.Message);
                        }
                    }

                    break;

                case HelicopterStage.Coming:
                    // Fast, then slowing into its hover.
                    float come = MathF.Min(1f, _heliClock[h] / fly);
                    _heliShift![h] = def.From * ((1f - come) * (1f - come));
                    if (come >= 1f)
                    {
                        Turn(h, HelicopterStage.Hovering);
                    }

                    break;

                case HelicopterStage.Hovering:
                    float t = _heliClock[h] * SwayRate;
                    _heliShift![h] = new Vector3(MathF.Sin(t), 0.4f * MathF.Sin(t * 1.7f), MathF.Sin(t * 0.6f)) * SwayMetres;
                    if (_heliClock[h] >= def.HoverSeconds && !MenOnRopesOf(h) && !(RopingIn && BringsThePlayer(h)))
                    {
                        CutRopesOf(h);
                        _heliHitAt![h] = _heliShift[h];
                        Turn(h, GunnersOf(h) > 0 ? HelicopterStage.Attacking : HelicopterStage.Leaving);
                    }

                    break;

                case HelicopterStage.Attacking:
                    if (h == _fallsForPicture)
                    {
                        BringDown(h);
                        break;
                    }

                    StepAttack(h, def, stepSeconds);
                    break;

                case HelicopterStage.Leaving:
                    float go = MathF.Min(1f, _heliClock[h] / fly);
                    _heliShift![h] = _heliHitAt![h] + def.Away * (go * go);
                    if (def.PartnerHits is float shotAt && PartnerIn && _heliClock[h] >= shotAt)
                    {
                        PartnerHitsTank(h);
                    }
                    else if (go >= 1f)
                    {
                        Show(_heliProps![h], false);
                        Turn(h, HelicopterStage.Left);
                    }

                    break;

                case HelicopterStage.Falling:
                    StepFall(h, def);
                    break;

                case HelicopterStage.Sinking:
                    StepSinking(h);
                    break;
            }

            if (_heliStage[h] is not (HelicopterStage.Waiting or HelicopterStage.Left or HelicopterStage.Down))
            {
                LeanHelicopter(h, stepSeconds);
                foreach (int prop in _heliProps![h])
                {
                    State.PropShift[prop] = _heliShift![h];
                }
            }
        }
    }

    /// <summary>How many men there are for a helicopter's gun at this clearance: none for one that only brings men here (<see cref="HelicopterDef.FightsFrom"/>).</summary>
    public int GunnersOf(int index) =>
        Mission.RankOf(Level.Def.Helicopters[index].FightsFrom) <= Mission.RankOf(Difficulty.Name) ? Level.Def.Helicopters[index].Gunners : 0;

    /// <summary>Whether an objective has got far enough: so many of its devices dealt with, or done if no number is asked for.</summary>
    private bool HasReached(string objective, int count) =>
        count > 0 ? Mission.DevicesDealtWith(this, objective) >= count : Mission.StateOf(objective) == ObjectiveState.Done;

    private bool HelicopterCalled(int index, HelicopterDef def)
    {
        if (BringsThePlayer(index))
        {
            return RopingIn;
        }

        if (PlayerDead || Guards.Frozen || FinaleBegun || (!HasReached(def.After, def.AfterCount) && !(def.OnAlarm && Guards.AlarmOn)))
        {
            return false;
        }

        // The clock starts when the objective is first seen done.
        _heliDue![index] = _heliDue[index] > 0.0 ? _heliDue[index] : Seconds + def.AfterSeconds + 1e-3;
        _heliBoxed![index] |= def.Boxes.Length == 0;
        foreach (float[] box in def.Boxes)
        {
            _heliBoxed[index] |= PlayerWithin(box, []);
        }

        return Seconds >= _heliDue[index] && _heliBoxed[index] && (def.Follows is null || HelicopterGone(def.Follows));
    }

    /// <summary>Whether a helicopter has flown off or been brought down, by id.</summary>
    private bool HelicopterGone(string id)
    {
        int index = HelicopterIndex(id);
        return index >= 0 && _heliStage is not null && _heliStage[index] is HelicopterStage.Left or HelicopterStage.Down;
    }

    /// <summary>Whether a helicopter has been brought down, by id: an objective may ask for it.</summary>
    public bool HelicopterDowned(string id)
    {
        int index = HelicopterIndex(id);
        return index >= 0 && _heliStage is not null && _heliStage[index] is HelicopterStage.Falling or HelicopterStage.Sinking or HelicopterStage.Down;
    }

    private int HelicopterIndex(string id)
    {
        for (int h = 0; h < Level.Def.Helicopters.Count; h++)
        {
            if (Level.Def.Helicopters[h].Id == id)
            {
                return h;
            }
        }

        return -1;
    }

    /// <summary>Whether something flying strikes a helicopter within a distance, and how far along its way.</summary>
    private int HelicopterStruck(Vector3 from, Vector3 direction, float reach, out float distance)
    {
        distance = reach;
        int struck = -1;
        for (int h = 0; _heliStage is not null && h < _heliStage.Length; h++)
        {
            if (_heliBody![h] < 0 || _heliStage[h] is not (HelicopterStage.Coming or HelicopterStage.Hovering or HelicopterStage.Attacking or HelicopterStage.Leaving))
            {
                continue;
            }

            PropDef body = Level.Props[_heliBody[h]].Def;
            Vector3 half = (body.Max - body.Min) / 2f;
            ToHelicopter(h, from, direction, out Vector3 near, out Vector3 along);
            if (HullMet(near, along, half, GunnersOf(h) > 0, HelicopterHitMargin, distance, out float at))
            {
                (struck, distance) = (h, at);
            }
        }

        return struck;
    }

    /// <summary>Where a line first meets a box, if it does within a distance.</summary>
    private static bool Crosses(Vector3 from, Vector3 direction, Vector3 min, Vector3 max, float within, out float at)
    {
        float enter = 0f, leave = within;
        for (int axis = 0; axis < 3; axis++)
        {
            if (MathF.Abs(direction[axis]) < 1e-7f)
            {
                if (from[axis] < min[axis] || from[axis] > max[axis])
                {
                    at = within;
                    return false;
                }

                continue;
            }

            float a = (min[axis] - from[axis]) / direction[axis], b = (max[axis] - from[axis]) / direction[axis];
            enter = MathF.Max(enter, MathF.Min(a, b));
            leave = MathF.Min(leave, MathF.Max(a, b));
        }

        at = enter;
        return enter <= leave;
    }

    /// <summary>A rocket has found one: whoever is still on its ropes is done for, and it goes down.</summary>
    private void BringDown(int index)
    {
        HelicoptersDowned++;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState guard = Guards.All[g];
            if (guard.Drop is DropStage.Above or DropStage.Sliding && HangsFrom(guard.DropLine, index))
            {
                bool died = Figures.Hurt(guard.Figure, CrashDamage * 10f, Seconds, Events);
                Guards.OnBlast(guard.Figure, HelicopterAt(index), died, Events);
            }
        }

        GoesDownWithItsMen(index);
        CutRopesOf(index);
        _heliHitAt![index] = _heliShift![index];
        ChooseTheIce(index);
        Turn(index, HelicopterStage.Falling);
    }

    /// <summary>Whoever had not got as far as a rope is still aboard. They go down with it, or an objective that counts them could never be done.</summary>
    private void GoesDownWithItsMen(int index)
    {
        DropDef[] drops = Level.Def.Mission?.Drops ?? [];
        for (int i = 0; i < drops.Length; i++)
        {
            if (drops[i].Helicopter != Level.Def.Helicopters[index].Id || (_dropBegun is not null && _dropBegun[i]))
            {
                continue;
            }

            _dropBegun ??= new bool[drops.Length];
            _dropBegun[i] = true;
            for (int g = 0; g < Guards.All.Count; g++)
            {
                if (Waits(g, drops[i].Wave))
                {
                    // Nobody saw them and nobody does now: no event, and so no cry from where they stand in the level until they are wanted.
                    Figures.Hurt(Guards.All[g].Figure, CrashDamage * 10f, Seconds, null);
                }
            }
        }
    }

    private void StepFall(int index, HelicopterDef def)
    {
        // It keeps going the way the ground is, and gathers speed.
        PropDef body = Level.Props[_heliBody![index]].Def;
        Vector3 crash = _heliCrew![index].CrashAt, to = crash - new Vector3((body.Min.X + body.Max.X) / 2f, body.Min.Y, (body.Min.Z + body.Max.Z) / 2f);
        // Further to fall takes longer.
        float t = MathF.Min(1f, _heliClock![index] / MathF.Max(MathF.Max(0.1f, def.FallSeconds), Vector3.Distance(_heliHitAt![index], to) / FallMetresPerSecond));
        Vector3 plan = Vector3.Lerp(_heliHitAt![index], to, t);
        _heliShift![index] = plan with { Y = _heliHitAt[index].Y + (to.Y - _heliHitAt[index].Y) * t * t };
        if (t < 1f)
        {
            return;
        }

        if (_heliCrew[index].Ice is IceSiteDef ice)
        {
            GoThroughTheIce(index, ice);
            return;
        }

        Show(_heliProps![index], false);
        Show(_heliWreck![index], true);
        Turn(index, HelicopterStage.Down);
        Explode(crash + Vector3.UnitY * 0.5f, CrashRadius, CrashDamage);
        Shatter(crash, def.ShattersMetres);
    }

    /// <summary>Breaks every pane of glass within so many metres of a place.</summary>
    private void Shatter(Vector3 at, float metres)
    {
        for (int i = 0; metres > 0f && i < Level.Props.Count; i++)
        {
            PropDef prop = Level.Props[i].Def;
            Vector3 middle = (prop.Min + prop.Max) / 2f;
            if (prop.Glass && !State.PropGone[i] && Vector3.Distance(middle, at) < metres)
            {
                State.PropGone[i] = true;
                Events.Add(new SimEvent(SimEventKind.GlassBroken, i, middle));
            }
        }
    }

    /// <summary>Moves one on to what it does next, and tells the sound of it.</summary>
    private void Turn(int index, HelicopterStage stage)
    {
        _heliStage![index] = stage;
        _heliClock![index] = 0f;
        Events.Add(new SimEvent(SimEventKind.Helicopter, index, HelicopterAt(index), Detail: (int)stage));
    }

    private void Show(int[] props, bool there)
    {
        foreach (int prop in props)
        {
            State.PropGone[prop] = !there;
        }
    }
}
