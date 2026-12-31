using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// Marks on things that don't stay where they are. A mark used to be left in the world, so a crate that burst, a pane that broke, a
// panel that slid or a board that lay down left its bullet holes hanging in the air (Gavin, 1 Jan 2027). A door keeps its own (DoorView).
public sealed partial class EffectsView
{
    /// <summary>One mark that has something to go with: its room, its prop (−1 for a wall or a floor), where it was made, and how the prop stood when it was last put in its place.</summary>
    private struct Follow
    {
        public bool Live;
        public int Room, Prop;
        public Vector3 A, B, C, D;
        public N.Vector3 Moved;
        public float Tilt;

        // On something the player is carried by, which is drawn in time with the eye; and not drawn just now, since its room isn't.
        public bool WithTheEye, Unseen;
    }

    private readonly Follow[][] _follows = NewFollows();

    private static Follow[][] NewFollows()
    {
        Follow[][] all = new Follow[Enum.GetValues<SurfaceKind>().Length][];
        for (int i = 0; i < all.Length; i++)
        {
            all[i] = new Follow[MarksPerSurface];
        }

        return all;
    }

    /// <summary>
    /// From where a prop was built to where it is drawn now: lifted, shifted, and swung about its hinge. The same sums as
    /// <see cref="GearView"/> draws it with.
    /// </summary>
    public static Matrix PropPlacement(PropDef prop, LevelState state, int index)
    {
        N.Vector3 built = (prop.Min + prop.Max) / 2f, now = built + state.PropShift[index] + N.Vector3.UnitY * state.PropLift[index];
        float tilt = state.PropTilt[index], up = tilt != 0f ? now.Y - state.PropHingeY[index] : 0f;
        return Matrix.CreateTranslation(-built.X, up - built.Y, -built.Z) * Matrix.CreateRotationX(tilt) * Matrix.CreateTranslation(now.X, now.Y - up, now.Z);
    }

    /// <summary>
    /// Where on a prop, as it was built, a round struck it. Most things are met where they were built however they are drawn
    /// (<see cref="LevelState.PropShift"/>); a painted board is met where it is.
    /// </summary>
    /// <param name="prop">The prop.</param>
    /// <param name="placement">Where it is now (<see cref="PropPlacement"/>).</param>
    /// <param name="point">Where the round struck, in the world.</param>
    public static Vector3 PointAsBuilt(PropDef prop, Matrix placement, Vector3 point)
    {
        // A board still on its way up is met as if it were upright, so the two may be a hand apart: the mark goes on the board.
        const float near = 0.3f;
        Vector3 back = Vector3.Transform(point, Matrix.Invert(placement));
        N.Vector2 plan = PropShape.ToLocal(prop, new N.Vector2(back.X, back.Z)), min = new(prop.Min.X, prop.Min.Z), max = new(prop.Max.X, prop.Max.Z);
        N.Vector2 on = N.Vector2.Clamp(plan, min, max);
        float y = Math.Clamp(back.Y, prop.Min.Y, prop.Max.Y);
        if (N.Vector2.Distance(on, plan) > near || MathF.Abs(y - back.Y) > near)
        {
            return point;
        }

        on = PropShape.ToWorld(prop, on);
        return new Vector3(on.X, y, on.Y);
    }

    /// <summary>Adds a mark, and remembers what it is on.</summary>
    private void Leave(Level level, LevelState state, int pool, int room, int prop, Vector3 position, Vector3 normal, float halfSize, Color light)
    {
        int carrier = CarrierOf(level.Def, prop);
        if (carrier != prop)
        {
            // Struck on what stands in for the thing: it goes with the thing, from where that is now to where it was built.
            position -= (state.PropShift[carrier] + N.Vector3.UnitY * state.PropLift[carrier]).ToXna();
        }
        else if (prop >= 0)
        {
            position = PointAsBuilt(level.Props[prop].Def, PropPlacement(level.Props[prop].Def, state, prop), position);
        }

        (Vector3 a, Vector3 b, Vector3 c, Vector3 d) = MarkCorners(position, normal, halfSize);
        int quad = _marks[pool].AddQuad(a, b, c, d, light);

        // As if the prop had not been moved; the next picture puts it where it is.
        _follows[pool][quad] = new Follow
        {
            Live = true, Room = room, Prop = carrier, A = a, B = b, C = c, D = d,
            WithTheEye = carrier >= 0 && GearView.KeepsWithTheEye(level.Def.Mission, level.Props[carrier].Def.Id),
        };
    }

    /// <summary>
    /// What a mark on a prop goes with: the prop itself, except for the solid parts of a plane that stands and then leaves
    /// (<see cref="RampDef.Stops"/>), which are not seen and stay behind. Those are the plane's, so its marks go with what is drawn of it.
    /// </summary>
    public static int CarrierOf(LevelDef level, int prop)
    {
        if (prop < 0 || level.Mission?.Ramp is not { Stops.Length: > 0, Hull.Length: > 0 } ramp || !level.Props[prop].Id.StartsWith(ramp.Stops, StringComparison.Ordinal))
        {
            return prop;
        }

        for (int i = 0; i < level.Props.Count; i++)
        {
            if (level.Props[i].Id.StartsWith(ramp.Hull, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return prop;
    }

    /// <summary>
    /// Where a mark goes so that all of it is on what was struck: moved in from an edge by up to half its width. A round a finger's
    /// breadth from a doorway left half a hole hanging in the opening.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Its state.</param>
    /// <param name="position">Where the round struck.</param>
    /// <param name="normal">The way the surface faces.</param>
    /// <param name="room">The room it faces into.</param>
    /// <param name="halfSize">Half the mark's width.</param>
    public static N.Vector3 WhollyOn(Level level, LevelState state, N.Vector3 position, N.Vector3 normal, int room, float halfSize)
    {
        if (room < 0 || !Backed(level, state, position, normal, room))
        {
            return position;
        }

        N.Vector3 across = N.Vector3.Normalize(N.Vector3.Cross(MathF.Abs(normal.Y) > 0.9f ? N.Vector3.UnitX : N.Vector3.UnitY, normal));
        position = InFrom(across, position);
        return InFrom(N.Vector3.Cross(normal, across), position);

        N.Vector3 InFrom(N.Vector3 way, N.Vector3 at)
        {
            bool ahead = Backed(level, state, at + way * halfSize, normal, room), behind = Backed(level, state, at - way * halfSize, normal, room);
            if (ahead == behind)
            {
                // Nothing to mend, or too narrow a thing to be mended on.
                return at;
            }

            N.Vector3 inward = behind ? -way : way;
            N.Vector3 half = at + inward * (halfSize / 2f);
            return Backed(level, state, half - inward * halfSize, normal, room) ? half : at + inward * halfSize;
        }
    }

    /// <summary>Whether there is a surface behind a point that is on, or level with, one.</summary>
    private static bool Backed(Level level, LevelState state, N.Vector3 point, N.Vector3 normal, int room)
    {
        const float off = 0.03f;
        N.Vector3 from = point + normal * off;
        int inRoom = level.FindRoom(from, room);
        return inRoom >= 0 && level.RayCast(state, from, -normal, off * 2f, inRoom, out RayHit hit) && MathF.Abs(hit.Distance - off) < off / 2f;
    }

    /// <summary>Puts every mark where the thing it is on is now, and takes away those whose thing, or whose room, is no longer there.</summary>
    private void MoveMarks(Level level, LevelState state, PortalView inView, N.Vector3 withTheEye)
    {
        for (int pool = 0; pool < _marks.Length; pool++)
        {
            for (int quad = 0; quad < _marks[pool].Count; quad++)
            {
                ref Follow mark = ref _follows[pool][quad];
                if (!mark.Live)
                {
                    continue;
                }

                if ((mark.Room >= 0 && state.RoomGone[mark.Room]) || (mark.Prop >= 0 && state.PropGone[mark.Prop]))
                {
                    mark.Live = false;
                    _marks[pool].PlaceQuad(quad, Vector3.Zero, Vector3.Zero, Vector3.Zero, Vector3.Zero);
                    continue;
                }

                N.Vector3 moved = mark.Prop < 0 ? default : state.PropShift[mark.Prop] + N.Vector3.UnitY * state.PropLift[mark.Prop];
                float tilt = mark.Prop < 0 ? 0f : state.PropTilt[mark.Prop];
                moved += mark.WithTheEye ? withTheEye : default;

                // A room out of view is not drawn, so what is on its walls would hang in the air (a thing that has moved may be in another).
                bool unseen = mark.Room >= 0 && moved == default && tilt == 0f && !inView.IsVisible(mark.Room);
                if (moved == mark.Moved && tilt == mark.Tilt && unseen == mark.Unseen)
                {
                    continue;
                }

                (mark.Moved, mark.Tilt, mark.Unseen) = (moved, tilt, unseen);
                if (unseen)
                {
                    _marks[pool].PlaceQuad(quad, Vector3.Zero, Vector3.Zero, Vector3.Zero, Vector3.Zero);
                    continue;
                }

                Matrix now = mark.Prop < 0 ? Matrix.Identity : PropPlacement(level.Props[mark.Prop].Def, state, mark.Prop);
                now *= mark.WithTheEye ? Matrix.CreateTranslation(withTheEye.ToXna()) : Matrix.Identity;
                _marks[pool].PlaceQuad(quad, Vector3.Transform(mark.A, now), Vector3.Transform(mark.B, now), Vector3.Transform(mark.C, now), Vector3.Transform(mark.D, now));
            }
        }
    }

    /// <summary>What was inside a box is somewhere else now, in another room and on other things (<see cref="CarryMarks"/>): it stays as it is put.</summary>
    private void LetGo(int pool, BoundingBox within)
    {
        for (int quad = 0; quad < _marks[pool].Count; quad++)
        {
            ref Follow mark = ref _follows[pool][quad];
            if (!mark.Live || within.Contains(mark.A) == ContainmentType.Disjoint)
            {
                continue;
            }

            mark.Live = false;
            if (mark.Unseen)
            {
                // Back where it was, to be carried with the rest.
                _marks[pool].PlaceQuad(quad, mark.A, mark.B, mark.C, mark.D);
            }
        }
    }
}
