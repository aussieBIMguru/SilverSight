using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Snowmobiles that come after the player (SledDef.Hunts). With the player out on the snow one makes a run past them, goes on a little way,
// comes about and makes another. With them indoors, or once its gunner is dead, it goes back to its round. It has no line to follow, so a
// few times a second it tries a handful of turns, looks how far each would get it, and takes the one that points best at where it wants to
// be. Every number is a first guess until played.
public sealed partial class GameSim
{
    /// <summary>How far to the side of the player a run goes by, in metres: near enough to be frightening, and wide of <see cref="SledRamMetres"/>.</summary>
    public const float SledPassMetres = 2.3f;

    /// <summary>How far past the player one goes before it comes about, in metres, and the longest it takes over that, in seconds.</summary>
    private const float SledPastMetres = 15f, SledPastSeconds = 3f;

    /// <summary>How near the player it slows down for the man on the back, in metres, and to how much of its speed.</summary>
    private const float SledSteadyMetres = 13f, SledSteadyShare = 0.75f;

    /// <summary>How fast one that hunts turns, in radians a second; how often it thinks again, in seconds; and how fast it goes with nowhere to go, in metres a second.</summary>
    private const float SledHuntTurns = 2.2f, SledThinks = 0.1f, SledSlowest = 3.2f;

    /// <summary>How hard it brakes, in metres a second squared; how far off its line it may point before it slows to come round, in radians, and the share of its speed it does that at.</summary>
    private const float SledBrakes = 14f, SledWideOf = 1.1f, SledComesRound = 0.6f;

    /// <summary>How far ahead a turn is tried: this many places, each this many seconds after the last.</summary>
    private const int SledLooks = 14;

    /// <inheritdoc cref="SledLooks"/>
    private const float SledLookSeconds = 0.11f;

    /// <summary>What counts against a turn: each place short of the whole way it can go, coming near another machine, and changing its mind.</summary>
    private const float ShortCosts = 0.6f, NearCosts = 1.5f, ChangeCosts = 0.12f;

    /// <summary>How near two machines may come, in metres; how far ahead on its round one steers for; and how near the start of its way out it must come to take it.</summary>
    private const float SledsApart = 3.2f, SledRoundAhead = 8f, SledWayOutMetres = 3f;

    /// <summary>The share of the full turn each try is.</summary>
    private static readonly float[] SledTries = [0f, 0.3f, -0.3f, 0.6f, -0.6f, 1f, -1f];

    /// <summary>How much of a corner of ground that isn't clear it may cut, in metres: less than the room it is given.</summary>
    private const float SledCuts = 0.45f;

    private void DriveAtWill(int index, Sled sled, float stepSeconds)
    {
        Vector2 at = new(sled.At.X, sled.At.Z);
        if (!sled.Hunting)
        {
            // Off the end of the line it came in on.
            (sled.Hunting, sled.Ground, sled.After) = (true, _sledGround ??= new SledGround(Level, sled.Def.Hunts), true);
        }

        bool after = sled.Stage == SledStage.Running && !PlayerDead && PlayerWithin(sled.Def.Hunts, []);
        if (sled.After && !after)
        {
            sled.Along = sled.NearestOnRound(at);
        }

        sled.After = after;
        Vector2 goal = after ? PassBy(sled, at, stepSeconds) : RoundAgain(sled, at);
        if (sled.Stage == SledStage.Leaving && sled.Homing && Vector2.Distance(at, goal) < SledWayOutMetres)
        {
            // From here it is on the line it came by, and what it is off it goes in the next moments.
            (sled.GoingOut, sled.Along, sled.Off) = (true, sled.LoopStart, at - sled.Point(sled.LoopStart));
            return;
        }

        sled.PickIn -= stepSeconds;
        if (sled.PickIn <= 0f)
        {
            sled.PickIn = SledThinks;
            Steer(sled, at, goal);
        }

        float most = sled.Def.Speed * sled.SpeedShare;
        sled.Speed = sled.Speed > most ? MathF.Max(most, sled.Speed - SledBrakes * stepSeconds) : MathF.Min(most, sled.Speed + SledQuickens * stepSeconds);
        sled.Yaw = MathF.IEEERemainder(sled.Yaw + sled.Turning * stepSeconds, MathF.Tau);
        Vector3 forward = sled.Forward;
        Vector2 to = at + new Vector2(forward.X, forward.Z) * (sled.Speed * stepSeconds);
        if (sled.Ground!.IsClear(at) && !sled.Ground.IsClear(to) && !sled.Ground.IsClear(at + new Vector2(forward.X, forward.Z) * SledCuts))
        {
            // Up against something: it turns where it is until there is a way.
            (to, sled.Speed) = (at, SledSlowest);
        }

        // On its way out of a corner; and never for long, in case that way was no better.
        sled.OutMetres = MathF.Max(0f, sled.OutMetres - Vector2.Distance(at, to) - stepSeconds);

        if (!Settle(sled, to))
        {
            Crash(index, sled);
        }
    }

    /// <summary>Where one that is after the player steers for: a place beside them, and once past them, on the way it is going.</summary>
    private Vector2 PassBy(Sled sled, Vector2 at, float stepSeconds)
    {
        Vector2 player = new(Player.Position.X, Player.Position.Z), to = player - at;
        Vector3 forward3 = sled.Forward;
        Vector2 forward = new(forward3.X, forward3.Z);
        float metres = to.Length();
        if (sled.Past)
        {
            sled.PassClock += stepSeconds;
            if (metres < SledPastMetres && sled.PassClock < SledPastSeconds)
            {
                return at + forward * SledPastMetres;
            }

            // Round again, and by the other side of them.
            (sled.Past, sled.PassSide) = (false, -sled.PassSide);
        }
        else if (Vector2.Dot(forward, to) >= 0f)
        {
            sled.Ahead = true;
        }
        else if (metres < SledPastMetres && sled.Ahead)
        {
            // Only once for each time it has come at them: still near them after a slow turn, it once set off away from them again and again.
            (sled.Past, sled.Ahead, sled.PassClock) = (true, false, 0f);
            return at + forward * SledPastMetres;
        }

        return metres < 0.1f ? player : player + new Vector2(-to.Y, to.X) / metres * (SledPassMetres * sled.PassSide);
    }

    /// <summary>Where one that isn't steers for: a little further along its round, and at the end of that, if it is leaving, the start of its way out.</summary>
    private static Vector2 RoundAgain(Sled sled, Vector2 at)
    {
        if (sled.Homing)
        {
            return sled.Point(sled.LoopStart);
        }

        for (int i = 0; i < 64 && Vector2.Distance(at, sled.Point(sled.Along)) < SledRoundAhead; i++)
        {
            float next = sled.Along + SledPieceMetres;
            if (sled.Stage == SledStage.Leaving && next >= sled.WholeMetres)
            {
                sled.Homing = true;
                return sled.Point(sled.LoopStart);
            }

            sled.Along = sled.Wrap(next);
        }

        return sled.Point(sled.Along);
    }

    /// <summary>Settles how it turns, and how fast it goes, until it next thinks.</summary>
    private void Steer(Sled sled, Vector2 at, Vector2 goal)
    {
        float best = float.MaxValue, turning = 0f, speed = MathF.Max(sled.Speed, SledSlowest);
        int free = 0;
        foreach (float share in SledTries)
        {
            float turn = share * SledHuntTurns, yaw = sled.Yaw, cost = 0f;
            Vector2 place = at;
            int clear = 0;
            bool near = false;
            for (; clear < SledLooks; clear++)
            {
                yaw += turn * SledLookSeconds;
                Vector2 next = place + new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw)) * (speed * SledLookSeconds);
                if (!sled.Ground!.IsClear(next) || IntoAWreck(place, next))
                {
                    break;
                }

                place = next;
                near |= NearAnotherSled(sled, next, (clear + 1) * SledLookSeconds);
            }

            Vector2 to = goal - place;
            cost += MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - yaw, MathF.Tau)) + (SledLooks - clear) * ShortCosts + (near ? NearCosts : 0f) + MathF.Abs(turn - sled.Turning) * ChangeCosts;
            if (cost < best)
            {
                (best, turning, free) = (cost, turn, clear);
            }
        }

        if (free < FewestFree && sled.OutMetres <= 0f)
        {
            // Nose against something: it picks the nearest way that is open, and keeps to that until it is well clear. Thinking again
            // each time, it turned half way round and back for ever in the corner between the hut and a hole.
            (sled.OutYaw, sled.OutMetres) = (OpenWay(sled, at), OpenMetres * 0.8f);
        }

        if (sled.OutMetres > 0f)
        {
            float round = MathF.IEEERemainder(sled.OutYaw - sled.Yaw, MathF.Tau);
            sled.Turning = MathF.Abs(round) < SledHuntTurns * SledThinks ? round / SledThinks : MathF.Sign(round) * SledHuntTurns;
            sled.SpeedShare = MathF.Abs(round) < OutPointing ? SledSlowest / sled.Def.Speed : 0f;
            return;
        }

        sled.Turning = turning;
        Vector2 toPlayer = new(Player.Position.X - at.X, Player.Position.Z - at.Y), line = goal - at;
        float off = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-line.X, -line.Y) - sled.Yaw, MathF.Tau));
        float share1 = sled.Homing && line.Length() < SledRoundAhead * 1.5f ? 0f : off > SledWideOf ? SledComesRound : toPlayer.Length() < SledSteadyMetres ? SledSteadyShare : 1f;
        sled.SpeedShare = MathF.Max(SledSlowest / sled.Def.Speed, share1 * MathF.Min(1f, free / (SledLooks * 0.7f)));
    }

    /// <summary>With fewer places than this free ahead it is stopped; and how far a way must be open to be worth turning to, in metres, tried this many radians apart.</summary>
    private const int FewestFree = 3;

    /// <inheritdoc cref="FewestFree"/>
    private const float OpenMetres = 5f, OpenApart = 0.3f;

    /// <summary>How near to pointing out of a corner it must be before it drives, in radians.</summary>
    private const float OutPointing = 0.35f;

    private static float OpenWay(Sled sled, Vector2 at)
    {
        for (float off = OpenApart; off < MathF.PI; off += OpenApart)
        {
            // The way it is already coming round first.
            float side = sled.Turning < 0f ? -1f : 1f;
            foreach (float way in (ReadOnlySpan<float>)[side, -side])
            {
                float yaw = sled.Yaw + off * way;
                Vector2 along = new(-MathF.Sin(yaw), -MathF.Cos(yaw));
                bool open = true;
                for (float metres = 1f; open && metres <= OpenMetres; metres += 1f)
                {
                    open = sled.Ground!.IsClear(at + along * metres);
                }

                if (open)
                {
                    return yaw;
                }
            }
        }

        return sled.Yaw + MathF.PI;
    }

    private bool NearAnotherSled(Sled sled, Vector2 place, float seconds)
    {
        foreach (Sled other in _sledRuns!)
        {
            if (other == sled || other.Stage is SledStage.Waiting or SledStage.Gone)
            {
                continue;
            }

            Vector3 then = other.At + other.Forward * (other.Speed * seconds);
            if (Vector2.DistanceSquared(new Vector2(then.X, then.Z), place) < SledsApart * SledsApart)
            {
                return true;
            }
        }

        return false;
    }

    private SledGround? _sledGround;

    /// <summary>
    /// Where a snowmobile can go, worked out once, as the first of a level's machines begins to hunt: squares of half a metre, each clear if it is open
    /// ground with nothing solid near, and isn't ice that a helicopter may go through.
    /// </summary>
    private sealed class SledGround
    {
        /// <summary>How big a square is; how much room a machine needs either side of its middle; and how much more than its slabs a hole in the ice does. In metres.</summary>
        private const float Square = 0.5f, Needs = 1.4f, HoleNeeds = 0.6f;

        /// <summary>How high over the ground a thing has to be to be ridden under, in metres.</summary>
        private const float Headroom = 2.2f;

        private readonly float _west, _north;
        private readonly int _wide, _deep;
        private readonly bool[] _clear;

        public SledGround(Level level, float[] box)
        {
            (_west, _north) = (box[0], box[1]);
            _wide = Math.Max(1, (int)((box[2] - box[0]) / Square));
            _deep = Math.Max(1, (int)((box[3] - box[1]) / Square));
            bool[] ground = new bool[_wide * _deep];
            foreach (Room room in level.Rooms)
            {
                if (room.Def.OpenSky)
                {
                    Vector2 min = room.Def.Outline.Aggregate(Vector2.Min), max = room.Def.Outline.Aggregate(Vector2.Max);
                    Each(min, max, (square, at) => ground[square] |= room.ContainsPlan(at, 0.01f));
                }
            }

            // In from every edge of it by as much as a machine needs.
            _clear = [.. ground];
            // What lies beyond the box counts as solid, as the outposts' faces and the cliffs along its edges are.
            const int reach = (int)(Needs / Square), edge = reach + 1;
            for (int i = 0; i < ground.Length; i++)
            {
                _clear[i] &= i % _wide >= edge && i % _wide < _wide - edge && i / _wide >= edge && i / _wide < _deep - edge;
                if (ground[i])
                {
                    continue;
                }

                for (int z = Math.Max(0, i / _wide - reach); z <= Math.Min(_deep - 1, i / _wide + reach); z++)
                {
                    for (int x = Math.Max(0, i % _wide - reach); x <= Math.Min(_wide - 1, i % _wide + reach); x++)
                    {
                        _clear[z * _wide + x] = false;
                    }
                }
            }

            foreach (Prop prop in level.Props)
            {
                PropDef def = prop.Def;
                (Vector2 min, Vector2 max) = PropShape.Bounds(def);
                if (def.Scenery || prop.Room < 0 || def.Min.Y > level.Rooms[prop.Room].FloorAt((min + max) / 2f) + Headroom)
                {
                    continue;
                }

                Vector2 low = new(def.Min.X, def.Min.Z), high = new(def.Max.X, def.Max.Z);
                Each(min - new Vector2(Needs), max + new Vector2(Needs), (square, at) =>
                {
                    Vector2 local = PropShape.ToLocal(def, at);
                    _clear[square] &= Vector2.Distance(local, Vector2.Clamp(local, low, high)) >= Needs;
                });
            }

            foreach (IceSiteDef site in level.Def.Helicopters.SelectMany(helicopter => helicopter.Ice))
            {
                Vector2 middle = new(site.At.X, site.At.Z);
                float round = site.Metres + HoleNeeds;
                Each(middle - new Vector2(round), middle + new Vector2(round), (square, at) => _clear[square] &= Vector2.Distance(at, middle) >= round);
            }
        }

        /// <summary>Whether the middle of a machine can be here.</summary>
        public bool IsClear(Vector2 at)
        {
            int x = (int)MathF.Floor((at.X - _west) / Square), z = (int)MathF.Floor((at.Y - _north) / Square);
            return x >= 0 && z >= 0 && x < _wide && z < _deep && _clear[z * _wide + x];
        }

        private void Each(Vector2 min, Vector2 max, Action<int, Vector2> with)
        {
            int x0 = Math.Max(0, (int)MathF.Floor((min.X - _west) / Square)), x1 = Math.Min(_wide - 1, (int)MathF.Floor((max.X - _west) / Square));
            int z0 = Math.Max(0, (int)MathF.Floor((min.Y - _north) / Square)), z1 = Math.Min(_deep - 1, (int)MathF.Floor((max.Y - _north) / Square));
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    with(z * _wide + x, new Vector2(_west + (x + 0.5f) * Square, _north + (z + 0.5f) * Square));
                }
            }
        }
    }
}
