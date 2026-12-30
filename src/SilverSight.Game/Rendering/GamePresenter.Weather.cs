using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// What a storm and its marksmen look like (SHIPYARD): rain as streaks round the eye while it is out of
// doors, a flash that lights the ground with each stroke of lightning, and for a marksman taking aim the
// glint of his scope and the thin line of his sight through the rain, brighter as his aim settles.
public sealed partial class GamePresenter
{
    /// <summary>How many streaks of rain are drawn, how far out from the eye, and over what height. First guesses.</summary>
    public const int RainStreaks = 110;

    /// <inheritdoc cref="RainStreaks"/>
    public const float RainReach = 11f;

    /// <inheritdoc cref="RainStreaks"/>
    public const float RainHeight = 8f;

    /// <summary>How fast the rain falls, in metres a second, how long a streak is, and how far it leans with the wind.</summary>
    public const float RainSpeed = 15f;

    /// <inheritdoc cref="RainSpeed"/>
    public const float RainStreak = 0.75f;

    /// <inheritdoc cref="RainSpeed"/>
    public const float RainLean = 0.22f;

    /// <summary>How far a flash of lightning lights the ground round the player, in metres.</summary>
    public const float LightningRadius = 90f;

    private static readonly Color RainColour = new(92, 104, 120);
    private static readonly Color SightDim = new(120, 26, 20), SightBright = new(255, 70, 50), Glint = new(255, 250, 235);

    /// <summary>A stroke of lightning: for a moment everything near is lit from overhead.</summary>
    private void Lightning(GameSim sim)
    {
        if (Calm)
        {
            return;
        }

        if (sim.Player.Room < 0 || sim.Level.Rooms[sim.Player.Room].Def.OpenSky)
        {
            _lights.AddFlash(sim.Level, sim.State, sim.Player.Eye + N.Vector3.UnitY * 3f, LightningRadius);
        }
        else if (WindowNear(sim.Level, sim.Player.Room, sim.Player.Eye) is N.Vector3 window)
        {
            _lights.AddFlash(sim.Level, sim.State, window, WindowFlashRadius);
        }
    }

    /// <summary>How far into a building a flash of lightning reaches from the window it comes in by, in metres. A first guess.</summary>
    public const float WindowFlashRadius = 16f;

    /// <summary>
    /// The nearest opening onto the open sky from a room or from one next to it, a little way in from it
    /// so that what it lights is the inside; null where there is none (SIEGE: only a room with real windows flashes).
    /// </summary>
    public static N.Vector3? WindowNear(Level level, int room, N.Vector3 eye)
    {
        N.Vector3? best = null;
        float nearest = float.MaxValue;
        void Look(int from)
        {
            foreach (int index in level.Rooms[from].Portals)
            {
                Portal portal = level.Portals[index];
                if (!level.Rooms[portal.Other(from)].Def.OpenSky)
                {
                    continue;
                }

                N.Vector2 middle = (portal.A + portal.B) / 2f, inside = N.Vector2.Normalize((level.Rooms[from].BoundsMin + level.Rooms[from].BoundsMax) / 2f - middle);
                N.Vector3 at = new(middle.X + inside.X * 0.4f, (portal.Sill + portal.Head) / 2f, middle.Y + inside.Y * 0.4f);
                float away = N.Vector3.DistanceSquared(at, eye);
                if (away < nearest)
                {
                    nearest = away;
                    best = at;
                }
            }
        }

        Look(room);
        foreach (int index in level.Rooms[room].Portals)
        {
            Look(level.Portals[index].Other(room));
        }

        return best;
    }

    /// <summary>How brightly the sky may be lit with flashing turned down, 0 to 1.</summary>
    public const float CalmSkyFlash = 0.3f;

    /// <summary>
    /// How brightly lightning lights the sky just now, 0 to 1 (Gavin, 24 Dec 2026: "we need the sky to
    /// light up w lightning as well"). With flashing turned down it is one soft glow and no flicker.
    /// </summary>
    private float SkyFlash(GameSim sim)
    {
        if (BlastView.FlashAt(sim.SinceLanding) is > 0f and float blast)
        {
            return Calm ? MathF.Min(CalmSkyFlash, blast) : blast;
        }

        if (sim.Level.Def.Storm is not Sim.World.StormDef storm)
        {
            return 0f;
        }

        float strength = storm.FlashStrength(sim.Seconds);
        return Calm ? (strength > 0f ? CalmSkyFlash : 0f) : strength;
    }

    /// <summary>How big the red spot on a marked man is, as a share of how far off he is. A first guess.</summary>
    private const float MarkSpot = 0.008f;

    /// <summary>A small star, the same size on the screen however far off it is.</summary>
    private void AddStar(N.Vector3 eye, N.Vector3 where, float share, Color colour)
    {
        float size = MathF.Max(0.05f, N.Vector3.Distance(eye, where) * share);
        Vector3 at = where.ToXna();
        _lines.Add(at - Vector3.UnitY * size, at + Vector3.UnitY * size, colour);
        _lines.Add(at - Vector3.UnitX * size, at + Vector3.UnitX * size, colour);
        _lines.Add(at - Vector3.UnitZ * size, at + Vector3.UnitZ * size, colour);
    }

    /// <summary>Adds the rain and any marksman's line of sight to the lines drawn in the scene.</summary>
    private void AddWeather(GameSim sim, in CameraPose camera)
    {
        N.Vector3 eye = camera.Eye;
        foreach (NestSight sight in sim.NestSights)
        {
            // From his scope to where it rests on you, dim at first and bright as he is about to fire; and the glint of the scope.
            Color line = Color.Lerp(SightDim, SightBright, sight.Aim);
            _lines.Add(sight.Eye.ToXna(), sight.Target.ToXna(), line);
            AddStar(eye, sight.Eye, 0.006f + 0.006f * sight.Aim, Glint);
        }

        if (sim.OverwatchSight is NestSight marked)
        {
            // A friend's: bright from the first, with a red spot on whoever it is for (ESCAPE).
            _lines.Add(marked.Eye.ToXna(), marked.Target.ToXna(), SightBright);
            AddStar(eye, marked.Target, MarkSpot, SightBright);
        }

        if (camera.Room < 0 || !sim.Level.Rooms[camera.Room].Def.OpenSky)
        {
            if (camera.Room >= 0 && sim.Level.Def.Blizzard is { Snow: true, SnowsIn: null })
            {
                AddSnowOutside(sim, camera.Room);
            }

            return;
        }

        // Nor in the open back of a plane that is moving: the flakes keep to the air round the eye, and would be in the hold with it.
        if (sim.Level.Def.Blizzard is { Snow: true } falling && !sim.RampMoving && (falling.SnowsIn is null || falling.SnowsIn == sim.Level.Rooms[camera.Room].Def.Id))
        {
            AddSnow(sim, eye);
        }

        if (sim.Level.Def.Storm is not { Rain: true })
        {
            return;
        }

        // Each streak has its own place in a box that travels with the eye, and falls through it over and
        // over: the same streaks every frame, so nothing is made here.
        float fallen = (float)(sim.Seconds * RainSpeed % RainHeight);
        for (int i = 0; i < RainStreaks; i++)
        {
            float hx = Hash(i, 1), hz = Hash(i, 2), hy = Hash(i, 3);
            float x = eye.X + Wrap(hx * RainReach * 2f - eye.X, RainReach * 2f) - RainReach;
            float z = eye.Z + Wrap(hz * RainReach * 2f - eye.Z, RainReach * 2f) - RainReach;
            float y = eye.Y + RainHeight * 0.6f - Wrap(hy * RainHeight + fallen, RainHeight);
            _lines.Add(new Vector3(x, y, z), new Vector3(x + RainLean * RainStreak, y - RainStreak, z), RainColour);
        }
    }

    /// <summary>How many flakes of snow are drawn, and how many more at the full of a whiteout. First guesses.</summary>
    public const int SnowFlakes = 150, WhiteoutFlakes = 260;

    /// <summary>How fast snow falls and is blown along, in metres a second, and how much faster it is blown in a whiteout.</summary>
    public const float SnowFall = 3.2f, SnowBlow = 5f, WhiteoutBlowScale = 3.5f;

    private static readonly Color SnowColour = new(226, 232, 240);

    /// <summary>
    /// Snow: short streaks in a box that travels with the eye, falling slowly and blown along X; in a
    /// whiteout there are more of them and they go nearly flat. The same flakes every frame: nothing is made.
    /// </summary>
    private void AddSnow(GameSim sim, N.Vector3 eye)
    {
        float white = sim.WhiteoutStrength, wind = sim.Level.Def.Blizzard?.Wind ?? 1f;
        float blow = SnowBlow * wind * (1f + (WhiteoutBlowScale - 1f) * white);
        float fallen = (float)(sim.Seconds * SnowFall % RainHeight), blown = (float)(sim.Seconds * blow % (RainReach * 2f));
        int flakes = (int)(SnowFlakes * (sim.Level.Def.Blizzard?.Flakes ?? 1f)) + (int)(WhiteoutFlakes * white);
        float streak = 0.05f * wind + 0.3f * white;
        for (int i = 0; i < flakes; i++)
        {
            float hx = Hash(i, 4), hz = Hash(i, 5), hy = Hash(i, 6);
            float x = eye.X + Wrap(hx * RainReach * 2f + blown - eye.X, RainReach * 2f) - RainReach;
            float z = eye.Z + Wrap(hz * RainReach * 2f - eye.Z, RainReach * 2f) - RainReach;
            float y = eye.Y + RainHeight * 0.6f - Wrap(hy * RainHeight + fallen, RainHeight);
            _lines.Add(new Vector3(x, y, z), new Vector3(x + streak, y - 0.05f, z), SnowColour);
        }
    }

    /// <summary>How many flakes go by outside each opening onto the sky, how far out they reach, and how far past its sides, in metres. First guesses.</summary>
    private const int OutsideFlakes = 220;

    /// <inheritdoc cref="OutsideFlakes"/>
    private const float OutsideDeep = 7f, OutsideWide = 3f;

    /// <summary>
    /// Snow as it is seen from indoors: a box of it beyond each opening from this room onto the open sky, blown across it. The walls hide
    /// whatever isn't seen through the opening (ESCAPE; Gavin, 29 Dec 2026: "we see snow out our window in the dark").
    /// </summary>
    /// <remarks>A door through a thick wall is a small room of its own, so it is looked through to the sky beyond it: the garage stood open on bare blue.</remarks>
    private void AddSnowOutside(GameSim sim, int room, int cameBy = -1, int doorways = 0)
    {
        Level level = sim.Level;
        foreach (int index in level.Rooms[room].Portals)
        {
            Portal portal = level.Portals[index];
            int beyond = portal.Other(room);
            if (index == cameBy)
            {
                continue;
            }

            if (level.Rooms[beyond].Def.OpenSky)
            {
                AddSnowBeyond(sim, room, portal);
                continue;
            }

            N.Vector2 size = level.Rooms[beyond].BoundsMax - level.Rooms[beyond].BoundsMin;
            if (doorways < DoorwayRooms && MathF.Min(size.X, size.Y) <= DoorwayDeep)
            {
                AddSnowOutside(sim, beyond, index, doorways + 1);
            }
        }
    }

    /// <summary>How many small rooms a way through a wall can be: one either side of the door in it.</summary>
    private const int DoorwayRooms = 2;

    /// <summary>The deepest a room can be and still be no more than the way through a wall, in metres.</summary>
    private const float DoorwayDeep = 1f;

    /// <summary>The box of snow beyond one opening of a room onto the sky.</summary>
    private void AddSnowBeyond(GameSim sim, int room, Portal portal)
    {
        Room within = sim.Level.Rooms[room];
        N.Vector2 along = portal.B - portal.A, middle = (portal.A + portal.B) / 2f, inside = (within.BoundsMin + within.BoundsMax) / 2f - middle;
        float width = along.Length() + OutsideWide * 2f;
        along = N.Vector2.Normalize(along);
        N.Vector2 outward = new(along.Y, -along.X);
        outward = N.Vector2.Dot(outward, inside) > 0f ? -outward : outward;
        float fallen = (float)(sim.Seconds * SnowFall % RainHeight), blown = (float)(sim.Seconds * SnowBlow % width), top = (portal.Sill + portal.Head) / 2f + RainHeight / 2f;
        for (int i = 0; i < OutsideFlakes; i++)
        {
            float side = Wrap(Hash(i, 7) * width + blown, width) - width / 2f, y = top - Wrap(Hash(i, 9) * RainHeight + fallen, RainHeight);
            N.Vector2 at = middle + along * side + outward * (0.7f + Hash(i, 8) * OutsideDeep);
            _lines.Add(new Vector3(at.X, y, at.Y), new Vector3(at.X + along.X * 0.06f, y - 0.05f, at.Y + along.Y * 0.06f), SnowColour);
        }
    }

    private static float Wrap(float value, float size)
    {
        float wrapped = value % size;
        return wrapped < 0f ? wrapped + size : wrapped;
    }

    private static float Hash(int index, int salt)
    {
        uint h = (uint)(index * 374761393 + salt * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
    }
}
