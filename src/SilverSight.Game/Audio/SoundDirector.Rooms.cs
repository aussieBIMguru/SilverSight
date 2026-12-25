using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// The sound of places (R9, BRIEF §12): each room's own echo on a gunshot, the hum, wind and sea that sit
// under everything, and the footsteps of people who aren't you.
public sealed partial class SoundDirector
{
    /// <summary>Seconds before the first echo of a shot comes back in the smallest room, and how much later in the biggest.</summary>
    public const float EchoDelaySeconds = 0.07f;

    /// <inheritdoc cref="EchoDelaySeconds"/>
    public const float EchoDelaySpread = 0.11f;

    /// <summary>How loud the first echo is beside the shot, in a room that rings fully. A second, fainter one follows.</summary>
    public const float EchoVolume = 0.45f;

    /// <summary>A shot quieter than this, in metres of carry, raises no echo: silenced guns stay dry.</summary>
    public const float EchoNeedsMetres = 15f;

    /// <summary>How loud the wind and the sea are under open sky, and the hum at its fullest.</summary>
    public const float WindVolume = 0.32f;

    /// <inheritdoc cref="WindVolume"/>
    public const float SeaVolume = 0.3f;

    /// <inheritdoc cref="WindVolume"/>
    public const float HumVolume = 0.4f;

    /// <summary>
    /// How much of the wind and the sea is left where it is raining (Gavin, 24 Dec 2026, of SHIPYARD after
    /// the rain alone was more than halved: "rain still 2x too loud").
    /// </summary>
    public const float StormAirScale = 0.35f;

    /// <summary>How much of the wind and sea is still heard one room in from the open air.</summary>
    public const float OutdoorsNextDoor = 0.3f;

    /// <summary>How fast a loop's level follows where you are, per second.</summary>
    public const float LoopEase = 2.5f;

    /// <summary>How far someone else's footsteps carry, at a walk and at a run, in metres.</summary>
    public const float OthersWalkMetres = 9f;

    /// <inheritdoc cref="OthersWalkMetres"/>
    public const float OthersRunMetres = 18f;

    /// <summary>Metres between someone else's footfalls.</summary>
    public const float OthersStrideMetres = 0.8f;

    private readonly (string Sound, float Volume, float In)[] _echoes = new (string, float, float)[8];
    private N.Vector3[] _lastSeenAt = [];
    private float[] _walked = [];
    private float _wind;
    private float _sea;
    private float _hum;
    private int _footfalls;

    /// <summary>
    /// How much of the open air is heard from a room: all of it under the sky, some of it one doorway in,
    /// none deeper inside.
    /// </summary>
    public static float OpenAir(Level level, int room)
    {
        if (room < 0)
        {
            return 0f;
        }

        if (level.Rooms[room].Def.OpenSky)
        {
            return 1f;
        }

        foreach (int portal in level.Rooms[room].Portals)
        {
            Portal through = level.Portals[portal];
            int other = through.RoomA == room ? through.RoomB : through.RoomA;
            if (other >= 0 && level.Rooms[other].Def.OpenSky)
            {
                return OutdoorsNextDoor;
            }
        }

        return 0f;
    }

    /// <summary>
    /// When a room's echo of a shot comes back, and how loud, for the first echo (0) and the second (1):
    /// later and louder the more the room rings.
    /// </summary>
    public static (float Seconds, float Volume) EchoOf(float roomEcho, int which)
    {
        float delay = (EchoDelaySeconds + EchoDelaySpread * roomEcho) * (which + 1);
        float volume = EchoVolume * roomEcho * (which == 0 ? 1f : 0.45f);
        return (delay, volume);
    }

    /// <summary>Queues the room's answer to a loud sound made where the player stands.</summary>
    private void AddEcho(GameSim sim, string sound, float carriesMetres)
    {
        int room = sim.Player.Room;
        if (room < 0 || carriesMetres < EchoNeedsMetres)
        {
            return;
        }

        float ring = RoomSound.EchoOf(sim.Level.Rooms[room]);
        for (int which = 0; which < 2 && ring > 0.05f; which++)
        {
            (float seconds, float volume) = EchoOf(ring, which);
            for (int i = 0; i < _echoes.Length; i++)
            {
                if (_echoes[i].In <= 0f)
                {
                    _echoes[i] = (sound, volume, seconds);
                    break;
                }
            }
        }
    }

    private void UpdateRoomSound(GameSim sim, float frameSeconds)
    {
        // Echoes whose time has come: the same sound again, duller and a little lower.
        for (int i = 0; i < _echoes.Length; i++)
        {
            if (_echoes[i].In <= 0f)
            {
                continue;
            }

            _echoes[i].In -= frameSeconds;
            if (_echoes[i].In <= 0f)
            {
                _player.Play(_echoes[i].Sound, _echoes[i].Volume, muffled: true, pitch: -0.08f);
            }
        }

        // The loops follow the room the player's head is in, easing so a doorway isn't a switch.
        int room = sim.Level.FindRoom(sim.Player.Eye, sim.Player.Room);
        float air = OpenAir(sim.Level, room);
        float hum = room >= 0 ? sim.Level.Rooms[room].Def.Hum : 0f;
        float ease = 1f - MathF.Exp(-LoopEase * frameSeconds);

        // In rain the wind and the sea are the same kind of hiss as the rain, and the three together were
        // what was too loud: they stand back and leave it to the rain.
        float outdoors = air * (sim.Level.Def.Storm is { Rain: true } ? StormAirScale : 1f);
        float gale = 1f + (WhiteoutWindScale - 1f) * sim.WhiteoutStrength;
        _wind += (outdoors * WindVolume * gale - _wind) * ease;
        _sea += (outdoors * SeaVolume - _sea) * ease;
        _hum += (hum * HumVolume - _hum) * ease;
        _player.SetLoop(Sounds.Wind, _wind * _duck);
        _player.SetLoop(Sounds.Sea, _sea * _duck);
        _player.SetLoop(Sounds.Hum, _hum * _duck);

        UpdateOthersFootsteps(sim);
    }

    /// <summary>
    /// Other people's feet: each figure on the move drops a footfall every stride, heard from where he is by
    /// the same routes as any sound. A walk is quiet; a run carries.
    /// </summary>
    private void UpdateOthersFootsteps(GameSim sim)
    {
        IReadOnlyList<FigureState> figures = sim.Figures.States;
        if (_lastSeenAt.Length != figures.Count)
        {
            _lastSeenAt = new N.Vector3[figures.Count];
            _walked = new float[figures.Count];
            for (int i = 0; i < figures.Count; i++)
            {
                _lastSeenAt[i] = figures[i].Position;
            }
        }

        for (int i = 0; i < figures.Count; i++)
        {
            FigureState figure = figures[i];
            N.Vector3 moved = figure.Position - _lastSeenAt[i];
            _lastSeenAt[i] = figure.Position;
            float metres = new N.Vector2(moved.X, moved.Z).Length();

            // A jump in place (a restart, a wave arriving) is not a step.
            if (figure.IsDown || metres <= 0f || metres > 1f || figure.Room < 0)
            {
                continue;
            }

            _walked[i] += metres;
            if (_walked[i] < OthersStrideMetres)
            {
                continue;
            }

            _walked[i] = 0f;
            int guard = sim.Guards.GuardOf(i);
            bool running = guard >= 0 && sim.Guards.All[guard].Speed > sim.Guards.Tuning.WalkSpeed * 1.3f;
            Placed(sim, Sounds.Footstep(RoomSound.FloorOf(sim.Level.Rooms[figure.Room])), figure.Position, running ? OthersRunMetres : OthersWalkMetres, 0.7f);
        }
    }
}
