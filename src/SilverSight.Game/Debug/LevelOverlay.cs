using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Debug;

/// <summary>
/// The room and portal overlay (F9): every room's outline at floor level, every portal's opening, each door
/// by its state, and the player's body. Lines show through walls, so it reads like a plan laid over the view.
/// </summary>
public static class LevelOverlay
{
    private const float Lift = 0.04f;
    private const int CircleSides = 10;

    private static readonly Color RoomInView = new(90, 255, 120);
    private static readonly Color RoomHidden = new(70, 90, 80);
    private static readonly Color OpenPortal = new(80, 200, 255);
    private static readonly Color ShutDoor = new(255, 70, 60);
    private static readonly Color MovingDoor = new(255, 210, 60);
    private static readonly Color Body = new(255, 255, 255);

    /// <summary>Adds the overlay's lines for this redraw.</summary>
    /// <param name="lines">Where to add them.</param>
    /// <param name="level">The level.</param>
    /// <param name="state">Door positions.</param>
    /// <param name="inView">Which rooms the last portal flood reached.</param>
    /// <param name="player">The player's body.</param>
    public static void Add(LineBatch lines, Level level, LevelState state, PortalView inView, PlayerBody player)
    {
        foreach (Room room in level.Rooms)
        {
            Color colour = inView.IsVisible(room.Index) ? RoomInView : RoomHidden;
            foreach (RoomEdge edge in room.Edges)
            {
                lines.Add(
                    new Vector3(edge.A.X, room.FloorAt(edge.A) + Lift, edge.A.Y),
                    new Vector3(edge.B.X, room.FloorAt(edge.B) + Lift, edge.B.Y), colour);
            }
        }

        foreach (Portal portal in level.Portals)
        {
            Color colour = OpenPortal;
            if (portal.Door >= 0)
            {
                float open = state.DoorOpen[portal.Door];
                colour = open <= 0f ? ShutDoor : open >= 1f ? OpenPortal : MovingDoor;
            }

            // Portals between open-sky rooms reach far up; draw a man-high frame instead.
            float head = MathF.Min(portal.Head, portal.Sill + 2.2f);
            Vector3 a0 = new(portal.A.X, portal.Sill + Lift, portal.A.Y), a1 = new(portal.A.X, head, portal.A.Y);
            Vector3 b0 = new(portal.B.X, portal.Sill + Lift, portal.B.Y), b1 = new(portal.B.X, head, portal.B.Y);
            lines.Add(a0, a1, colour);
            lines.Add(a1, b1, colour);
            lines.Add(b1, b0, colour);
            if (portal.Door >= 0)
            {
                lines.Add(a0, b1, colour);
            }
        }

        // The body: its circle at the feet and at the head.
        N.Vector3 feet = player.Position;
        float radius = player.Tuning.Radius;
        for (int i = 0; i < CircleSides; i++)
        {
            float from = MathHelper.TwoPi * i / CircleSides, to = MathHelper.TwoPi * (i + 1) / CircleSides;
            Vector3 p0 = new(feet.X + MathF.Cos(from) * radius, feet.Y + Lift, feet.Z + MathF.Sin(from) * radius);
            Vector3 p1 = new(feet.X + MathF.Cos(to) * radius, feet.Y + Lift, feet.Z + MathF.Sin(to) * radius);
            lines.Add(p0, p1, Body);
            lines.Add(p0 + Vector3.UnitY * player.Height, p1 + Vector3.UnitY * player.Height, Body);
        }
    }
}
