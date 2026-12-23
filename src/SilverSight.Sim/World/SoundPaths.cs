using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>How a sound arrives somewhere.</summary>
/// <param name="Strength">How much of it is left, 0 (unheard) to 1 (right beside it).</param>
/// <param name="Muffled">True if the only way it got there was through a shut door.</param>
/// <param name="From">The point it seems to come from: the source itself, or the last opening it came through.</param>
public readonly record struct HeardSound(float Strength, bool Muffled, Vector3 From);

/// <summary>
/// How far noise carries: it spreads through portals, losing strength at each, and more through a shut door
/// (BRIEF §7). One answer for what the player hears now and what guards will hear in M4.
/// </summary>
public static class SoundPaths
{
    /// <summary>Extra metres a sound "travels" for each opening it passes through.</summary>
    public const float PortalLossMetres = 1.5f;

    /// <summary>Extra metres for getting through a shut door.</summary>
    public const float ShutDoorLossMetres = 16f;

    /// <summary>
    /// The most rooms a level may have for sound to be worked out in it. The search keeps a few numbers a
    /// room on the stack; past this, sound is not heard at all rather than risk anything worse.
    /// </summary>
    public const int MaxRooms = 2048;

    /// <summary>How far above a portal's sill a sound is taken to pass through it at most, in metres: head height, not the top of a tall opening.</summary>
    private const float OpeningHeight = 2f;

    /// <summary>
    /// How well a sound is heard at a listener, by the quietest-losing route through the rooms.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Door positions.</param>
    /// <param name="source">Where the sound is made.</param>
    /// <param name="sourceRoom">The room it is made in.</param>
    /// <param name="loudnessMetres">How far it carries in the open.</param>
    /// <param name="listener">Where the listener is.</param>
    /// <param name="listenerRoom">The room the listener is in.</param>
    public static HeardSound Heard(
        Level level, LevelState state, Vector3 source, int sourceRoom, float loudnessMetres, Vector3 listener, int listenerRoom)
    {
        if (sourceRoom < 0 || listenerRoom < 0 || loudnessMetres <= 0f)
        {
            return default;
        }

        if (sourceRoom == listenerRoom)
        {
            return new HeardSound(Strength(Vector3.Distance(source, listener), loudnessMetres), false, source);
        }

        // Shortest route from the listener outwards, room by room, by distance travelled plus losses.
        // Each room remembers the point the route entered it by, the cost so far, and whether it passed a shut door.
        int count = level.Rooms.Count;
        if (count > MaxRooms || sourceRoom >= count || listenerRoom >= count)
        {
            return default;
        }

        Span<float> cost = stackalloc float[count];
        Span<bool> done = stackalloc bool[count];
        Span<bool> muffled = stackalloc bool[count];
        Span<Vector3> entry = stackalloc Vector3[count];
        Span<Vector3> firstOpening = stackalloc Vector3[count];
        cost.Fill(float.MaxValue);
        cost[listenerRoom] = 0f;
        entry[listenerRoom] = listener;

        while (true)
        {
            int current = -1;
            float best = loudnessMetres;
            for (int i = 0; i < count; i++)
            {
                if (!done[i] && cost[i] < best)
                {
                    best = cost[i];
                    current = i;
                }
            }

            if (current < 0)
            {
                return default;
            }

            if (current == sourceRoom)
            {
                float total = cost[current] + Vector3.Distance(entry[current], source);
                return new HeardSound(Strength(total, loudnessMetres), muffled[current], firstOpening[current]);
            }

            done[current] = true;
            foreach (int portalIndex in level.Rooms[current].Portals)
            {
                Portal portal = level.Portals[portalIndex];
                int next = portal.Other(current);
                if (next >= count || done[next])
                {
                    continue;
                }

                Vector2 middle = (portal.A + portal.B) / 2f;
                Vector3 opening = new(middle.X, (portal.Sill + MathF.Min(portal.Head, portal.Sill + OpeningHeight)) / 2f, middle.Y);
                bool shut = portal.Door >= 0 && state.DoorOpen[portal.Door] < DoorRules.BlocksRaysBelow;
                float through = cost[current] + Vector3.Distance(entry[current], opening) + PortalLossMetres + (shut ? ShutDoorLossMetres : 0f);
                if (through < cost[next])
                {
                    cost[next] = through;
                    entry[next] = opening;
                    muffled[next] = muffled[current] || shut;
                    firstOpening[next] = current == listenerRoom ? opening : firstOpening[current];
                }
            }
        }
    }

    private static float Strength(float metres, float loudnessMetres) => Math.Clamp(1f - metres / loudnessMetres, 0f, 1f);
}
