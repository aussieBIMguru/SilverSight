using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// One snowmobile with men on it, and the way it goes: what GameSim.Sleds.cs drives.
public sealed partial class GameSim
{
    /// <summary>One of them, and the way it goes.</summary>
    private sealed class Sled(SledDef def, int driver, int passenger)
    {
        public SledDef Def { get; } = def;
        public int Driver { get; } = driver;
        public int Passenger { get; } = passenger;
        public SledStage Stage;
        public Vector3 At;
        public float Yaw, Pitch, Speed, Health, Along, Clock, RamIn;
        public int Room = -1;
        public double Due;
        public bool Boxed, GoingOut;

        /// <summary>For a wreck: whether it was the player who made it one.</summary>
        public bool ByPlayer;

        /// <summary>For one that hunts (GameSim.SledHunt.cs): that it has left the line it came in on; that it is after the player just now; that it is past them; that it has had them in front of it since it last was; and that it is making for its way out.</summary>
        public bool Hunting, After, Past, Ahead, Homing;

        /// <summary>How it is turning, in radians a second; the share of its speed it wants; which side of the player it goes by; seconds since it was past them; and until it thinks again.</summary>
        public float Turning, SpeedShare = 1f, PassSide = 1f, PassClock, PickIn;

        /// <summary>Cornered, the way it is getting out by, in radians, and how much further it keeps to that.</summary>
        public float OutYaw, OutMetres;

        /// <summary>For a wreck: whether it lies in a doorway, whether it is letting the player by, and how long it has had them pinned, in seconds.</summary>
        public bool InADoorway, GivesWay;

        /// <inheritdoc cref="InADoorway"/>
        public float Pins;

        /// <summary>How far off the line it went out by it still is.</summary>
        public Vector2 Off;

        /// <summary>Where it can go.</summary>
        public SledGround? Ground;

        private Vector2[] _line = [];
        private float[] _metres = [];

        public bool HasWayIn => Def.Enters.Length > 0;

        /// <summary>How far along the round begins, and how long the way in and one round are together.</summary>
        public float LoopStart { get; private set; }

        public float WholeMetres => _metres[^1];

        public Vector3 Forward => new(-MathF.Sin(Yaw), 0f, -MathF.Cos(Yaw));

        /// <summary>Draws a smooth line through the points of the way in, and then once round.</summary>
        public void Measure()
        {
            Vector2[] enters = Def.Enters, way = Def.Way;
            List<Vector2> line = [];
            for (int i = 0; i < enters.Length; i++)
            {
                Vector2 before = i > 0 ? enters[i - 1] : enters[0] * 2f - Next(1), after = Next(i + 2);
                Stretch(line, before, enters[i], Next(i + 1), after);
            }

            int joins = line.Count;
            for (int i = 0; i < way.Length; i++)
            {
                Stretch(line, way[(i + way.Length - 1) % way.Length], way[i], way[(i + 1) % way.Length], way[(i + 2) % way.Length]);
            }

            line.Add(way[0]);
            _line = [.. line];
            _metres = new float[_line.Length];
            for (int i = 1; i < _line.Length; i++)
            {
                _metres[i] = _metres[i - 1] + Vector2.Distance(_line[i - 1], _line[i]);
            }

            LoopStart = _metres[joins];

            Vector2 Next(int i) => i < enters.Length ? enters[i] : way[(i - enters.Length) % way.Length];
        }

        private static void Stretch(List<Vector2> line, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int pieces = Math.Max(2, (int)(Vector2.Distance(b, c) / SledPieceMetres));
            for (int k = 0; k < pieces; k++)
            {
                float t = k / (float)pieces, t2 = t * t, t3 = t2 * t;
                line.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
            }
        }

        /// <summary>A distance along the way, with every round after the first put back into it.</summary>
        public float Wrap(float metres) => metres < WholeMetres ? metres : LoopStart + (metres - WholeMetres) % MathF.Max(1f, WholeMetres - LoopStart);

        /// <summary>How far along the round the nearest place on it is.</summary>
        public float NearestOnRound(Vector2 at)
        {
            float best = float.MaxValue, along = LoopStart;
            for (int i = 0; i < _line.Length; i++)
            {
                float far = Vector2.DistanceSquared(_line[i], at);
                if (_metres[i] >= LoopStart && far < best)
                {
                    (best, along) = (far, _metres[i]);
                }
            }

            return along;
        }

        public Vector2 Point(float metres)
        {
            int next = Array.BinarySearch(_metres, metres);
            next = Math.Clamp(next < 0 ? ~next : next, 1, _metres.Length - 1);
            float length = _metres[next] - _metres[next - 1];
            return Vector2.Lerp(_line[next - 1], _line[next], length > 1e-5f ? Math.Clamp((metres - _metres[next - 1]) / length, 0f, 1f) : 0f);
        }
    }
}
