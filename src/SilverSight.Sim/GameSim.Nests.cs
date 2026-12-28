using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>A marksman taking aim, for the view: the glint of his scope and the line of his sight.</summary>
/// <param name="Figure">Whose.</param>
/// <param name="Eye">Where his scope is.</param>
/// <param name="Target">Where he is aiming: the player's chest.</param>
/// <param name="Aim">How far through his aim he is, 0 to 1; at 1 he fires.</param>
public readonly record struct NestSight(int Figure, Vector3 Eye, Vector3 Target, float Aim);

// The men in nests (SHIPYARD): marksmen who show a glint and a line of sight before they fire, and
// spotters whose light sends the patrols. They see a long way, through the same rooms and portals as
// everyone, and only what is lit, near, or has just given itself away with an unhidden shot.
public sealed partial class GameSim
{
    private float[]? _nestAim, _nestWait, _nestWoken;
    private bool[]? _nestOut;

    /// <summary>The marksmen aiming at the player at this step. Empty when none is.</summary>
    public List<NestSight> NestSights { get; } = new(4);

    /// <summary>How strongly a spotter's beam must hold you to count, 0 to 1. The same as any spotlight's.</summary>
    public const float SpotterHoldStrength = 0.25f;

    private void StepNests(float stepSeconds)
    {
        NestSights.Clear();
        ShotGiveAwayLeft = MathF.Max(0f, ShotGiveAwayLeft - stepSeconds);
        IReadOnlyList<GuardState> guards = Guards.All;
        if (guards.Count == 0)
        {
            return;
        }

        _nestAim ??= new float[guards.Count];
        _nestWait ??= new float[guards.Count];
        _nestWoken ??= new float[guards.Count];
        _nestOut ??= new bool[guards.Count];
        Vector3 chest = Player.Position + Vector3.UnitY * (Player.Height * 0.6f);
        for (int i = 0; i < guards.Count; i++)
        {
            if (guards[i].Def.Nest is not NestDef nest || _nestOut[i])
            {
                continue;
            }

            FigureState body = Figures.States[guards[i].Figure];
            if (body.IsDown || body.Absent)
            {
                // The nest is cleared: a spotter's light goes dark with him.
                _nestOut[i] = true;
                if (nest.Light is string light && LightIndex(light) is >= 0 and int dark && !State.MovingLightOff[dark])
                {
                    State.MovingLightOff[dark] = true;
                    Events.Add(new SimEvent(SimEventKind.SpotlightBroken, dark, Level.MovingLights[dark].Def.Position));
                }

                continue;
            }

            if (Guards.Frozen || PlayerDead)
            {
                _nestAim[i] = 0f;
                continue;
            }

            _nestWait[i] = MathF.Max(0f, _nestWait[i] - stepSeconds);
            _nestWoken[i] = MathF.Max(0f, _nestWoken[i] - stepSeconds);
            Vector3 eye = body.Position + Vector3.UnitY * Guards.Tuning.EyeHeight;
            if (nest.Kind == NestKind.Spotter)
            {
                StepSpotter(i, nest, chest);
                continue;
            }

            bool seen = NestSees(guards[i].Figure, nest, eye, chest, body.Room, _nestWoken[i] > 0f);
            if (!seen || _nestWait[i] > 0f)
            {
                _nestAim[i] = MathF.Max(0f, _nestAim[i] - stepSeconds * nest.LoseAimRate);
                continue;
            }

            _nestAim[i] += stepSeconds;
            NestSights.Add(new NestSight(guards[i].Figure, eye, chest, MathF.Min(1f, _nestAim[i] / MathF.Max(0.05f, nest.AimSeconds))));
            if (_nestAim[i] < nest.AimSeconds)
            {
                continue;
            }

            // He fires. The line was clear a moment ago, so it lands.
            _nestAim[i] = 0f;
            _nestWait[i] = nest.ReloadSeconds;
            Vector3 flight = chest - eye;
            float metres = flight.Length();
            Vector3 along = metres > 1e-3f ? flight / metres : Vector3.UnitX;
            Events.Add(new SimEvent(SimEventKind.GuardFired, guards[i].Figure, eye, 1f, along, 1));
            Events.Add(new SimEvent(SimEventKind.Tracer, -1, eye, metres, along, Detail: 1));
            HurtPlayer(nest.Damage * Difficulty.DamageToYou, -along, chest);
            Messages.Add("SNIPER");

            // And whoever is on the ground nearby comes to where you were.
            Guards.OnNoise(Player.Position, Player.Room, nest.CallMetres, gunshot: false, seconds: 1f);
        }
    }

    /// <summary>One of the player's rounds has flown from one point to another: marksmen it passed close by, or struck, start looking for whoever fired it.</summary>
    private void RoundNearNests(Vector3 from, Vector3 to, int struck)
    {
        if (_nestWoken is null)
        {
            return;
        }

        Vector3 flight = to - from;
        float lengthSquared = MathF.Max(flight.LengthSquared(), 1e-6f);
        for (int i = 0; i < _nestWoken.Length; i++)
        {
            GuardState guard = Guards.All[i];
            if (guard.Def.Nest is not { Kind: NestKind.Sniper, WokenSeconds: > 0f } nest)
            {
                continue;
            }

            Vector3 eye = Figures.States[guard.Figure].Position + Vector3.UnitY * Guards.Tuning.EyeHeight;
            Vector3 nearest = from + flight * Math.Clamp(Vector3.Dot(eye - from, flight) / lengthSquared, 0f, 1f);
            if (guard.Figure == struck || Vector3.Distance(nearest, eye) <= Guards.Tuning.NearMissMetres)
            {
                _nestWoken[i] = nest.WokenSeconds;
            }
        }
    }

    /// <summary>
    /// Whether a man in a nest can see the player: inside his range and his arc, with a clear line, and
    /// either near, lit, held by a spotlight, or just given away by an unhidden shot.
    /// </summary>
    private bool NestSees(int figure, NestDef nest, Vector3 eye, Vector3 chest, int room, bool woken)
    {
        Vector3 to = chest - eye;
        float metres = to.Length();
        // A loud shot in the open turns every nest that can see its flash, however far and wherever faced.
        // So does a round past one's ear.
        bool givenAway = ShotGiveAwayLeft > 0f || woken;
        if (metres > Guards.SightCapMetres)
        {
            // A whiteout: his scope shows him snow.
            return false;
        }

        if (metres > (givenAway ? MathF.Max(nest.RangeMetres, nest.ShotRangeMetres) : nest.RangeMetres) || metres < 0.05f)
        {
            return false;
        }

        float yaw = Level.Figures[figure].Def.YawDegrees * MathF.PI / 180f;
        Vector2 forward = new(-MathF.Sin(yaw), -MathF.Cos(yaw)), flat = new(to.X, to.Z);
        if (!givenAway && flat.LengthSquared() > 1e-6f && Vector2.Dot(Vector2.Normalize(flat), forward) < MathF.Cos(nest.ConeDegrees * MathF.PI / 180f))
        {
            return false;
        }

        bool shows = metres <= nest.NearMetres || Guards.PlayerDarkness < nest.DarkAbove || Devices.InSpotlight || givenAway;
        return shows && (Level.HasLineOfSight(State, eye, chest, room) || Level.HasLineOfSight(State, eye, ViewEye, room));
    }

    /// <summary>A spotter whose light holds the player sends the patrols to them, and again every so often while it does.</summary>
    private void StepSpotter(int guard, NestDef nest, Vector3 chest)
    {
        if (nest.Light is not string id || LightIndex(id) is not (>= 0 and int index) || State.MovingLightOff[index] || _nestWait![guard] > 0f)
        {
            return;
        }

        MovingLight light = Level.MovingLights[index];
        if (!MovingLights.Reaches(light, Player.Room))
        {
            return;
        }

        LightBeam beam = MovingLights.BeamAt(light.Def, Seconds);
        if (MovingLights.Strength(beam, chest) < SpotterHoldStrength || !Level.HasLineOfSight(State, beam.Position, chest, light.Room))
        {
            return;
        }

        _nestWait[guard] = nest.CallEverySeconds;
        Messages.Add("A SPOTTER HAS YOU: THEY ARE COMING");
        Guards.OnNoise(Player.Position, Player.Room, nest.CallMetres, gunshot: false, seconds: 1f);
    }

    private int LightIndex(string id)
    {
        for (int i = 0; i < Level.MovingLights.Count; i++)
        {
            if (Level.MovingLights[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
