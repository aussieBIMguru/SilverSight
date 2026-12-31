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
        if (prop >= 0)
        {
            position = PointAsBuilt(level.Props[prop].Def, PropPlacement(level.Props[prop].Def, state, prop), position);
        }

        (Vector3 a, Vector3 b, Vector3 c, Vector3 d) = MarkCorners(position, normal, halfSize);
        int quad = _marks[pool].AddQuad(a, b, c, d, light);

        // As if the prop had not been moved; the next picture puts it where it is.
        _follows[pool][quad] = new Follow { Live = true, Room = room, Prop = prop, A = a, B = b, C = c, D = d };
    }

    /// <summary>Puts every mark where the thing it is on is now, and takes away those whose thing, or whose room, is no longer there.</summary>
    private void MoveMarks(Level level, LevelState state)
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

                if (mark.Prop < 0)
                {
                    continue;
                }

                N.Vector3 moved = state.PropShift[mark.Prop] + N.Vector3.UnitY * state.PropLift[mark.Prop];
                float tilt = state.PropTilt[mark.Prop];
                if (moved == mark.Moved && tilt == mark.Tilt)
                {
                    continue;
                }

                (mark.Moved, mark.Tilt) = (moved, tilt);
                Matrix now = PropPlacement(level.Props[mark.Prop].Def, state, mark.Prop);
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
            mark.Live &= within.Contains(mark.A) == ContainmentType.Disjoint;
        }
    }
}
