using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Two small things of SUBWAY's (R46): what a train's headlamps do to somebody in night-vision goggles, and
// wires with tins on them, which tell whoever is listening that somebody has come in.
public sealed partial class GameSim
{
    /// <summary>How near a headlamp must be to blind somebody in goggles outright, how far off it begins to, in metres, and how near the middle of the view, in degrees. First guesses.</summary>
    public const float GlareFullMetres = 14f, GlareFromMetres = 48f, GlareDegrees = 48f;

    /// <summary>The whitest it gets, which is not quite blind; and how much of the view it takes a second to reach.</summary>
    public const float GlareMost = 0.92f, GlarePerSecond = 3f;

    /// <summary>Seconds before a wire that has been touched can rattle again, how near a body must come to it, in metres, and how fast the player must be going to shake it.</summary>
    public const float RattleGapSeconds = 1.1f, RattleReach = 0.3f, RattleLeastSpeed = 0.3f;

    /// <summary>
    /// How white goggles go in a room too bright for them: bad enough to take off, not so bad that a fight can't be walked out of. And the
    /// least time between one telling and the next, in seconds. First guesses.
    /// </summary>
    public const float DrownedShare = 0.78f, DrownedAgainSeconds = 12f;

    private bool _drowned;
    private double _drownedToldAt;
    private double[]? _rattledAt;
    private int[]? _wireRooms;

    /// <summary>How many times a wire has been touched.</summary>
    public int Rattles { get; private set; }

    /// <summary>A headlamp seen through goggles drowns the picture: look away, take them off, or be somewhere else.</summary>
    private void StepGlare(float stepSeconds)
    {
        if (GogglesDown < 0.5f || PlayerDead || Player.Room < 0)
        {
            _drowned = false;
            return;
        }

        Vector3 look = Aim.Direction(Player.Yaw, Player.Pitch);
        bool drowned = TooBrightForGoggles;
        if (drowned && !_drowned && Seconds >= _drownedToldAt)
        {
            _drownedToldAt = Seconds + DrownedAgainSeconds;
            Messages.Add(Level.Def.Mission!.Goggles!.TooBrightHint);
        }

        _drowned = drowned;
        float most = drowned ? DrownedShare : 0f;
        for (int i = 0; i < Headlamps.Count; i++)
        {
            TrainHeadlamp lamp = Headlamps[i];
            if (!lamp.Rooms[Player.Room])
            {
                continue;
            }

            Vector3 from = lamp.Beam.Position with { X = Math.Clamp(lamp.Beam.Position.X, lamp.FromX + 0.1f, lamp.ToX - 0.1f) }, to = from - Player.Eye;
            float far = to.Length(), really = Vector3.Distance(lamp.Beam.Position, Player.Eye);
            if (far < 0.1f || really > GlareFromMetres || Vector3.Dot(to, lamp.Beam.Direction) > 0f || Vector3.Dot(look, to / far) < MathF.Cos(GlareDegrees * MathF.PI / 180f)
                || Level.RayCast(null, Player.Eye, to / far, far - LightSampler.SurfaceOffset, Player.Room, out _, light: true))
            {
                continue;
            }

            most = MathF.Max(most, GlareMost * Math.Clamp((GlareFromMetres - really) / (GlareFromMetres - GlareFullMetres), 0f, 1f));
        }

        // It floods in rather than snapping, and is gone as quickly as any other white once the lamp is.
        float now = WhiteOut;
        if (most > now)
        {
            _whiteLeft = MathF.Min(most, now + (GlarePerSecond + 1f) * stepSeconds) * WhiteFadeSeconds;
        }
    }

    /// <summary>Tins on a wire, whoever walks into it.</summary>
    private void StepWires()
    {
        IReadOnlyList<WireDef> wires = Level.Def.Wires;
        if (wires.Count == 0)
        {
            return;
        }

        if (_rattledAt is null || _wireRooms is null)
        {
            _rattledAt = new double[wires.Count];
            Array.Fill(_rattledAt, double.MinValue);
            _wireRooms = [.. wires.Select(wire => Level.RoomIndex(wire.Room))];
        }

        for (int i = 0; i < wires.Count; i++)
        {
            if (Seconds - _rattledAt[i] < RattleGapSeconds)
            {
                continue;
            }

            WireDef wire = wires[i];
            bool touched = Player.Room == _wireRooms[i] && MathF.Abs(Player.Position.Z - wire.Z) < RattleReach && Player.Position.Y < wire.Y && SeenPlayer().Speed > RattleLeastSpeed;
            float x = Player.Position.X;
            for (int guard = 0; !touched && guard < Guards.All.Count; guard++)
            {
                FigureState body = Figures.States[Guards.All[guard].Figure];
                touched = body.Room == _wireRooms[i] && !body.Absent && !body.IsDown && MathF.Abs(body.Position.Z - wire.Z) < RattleReach;
                x = body.Position.X;
            }

            if (touched)
            {
                _rattledAt[i] = Seconds;
                Rattles++;
                Events.Add(new SimEvent(SimEventKind.TinsRattled, i, new Vector3(x, wire.Y, wire.Z)));
            }
        }
    }
}