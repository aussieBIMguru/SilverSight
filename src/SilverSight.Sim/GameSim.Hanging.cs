using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Somebody on a rope in the cell across, and then on the gantry over it (HangingDef; ESCAPE, whose other end is RESCUE).
public sealed partial class GameSim
{
    private int _hanging = -2, _hangingRope = -1, _hangingLeg;
    private double _cellsOpenAt = double.MaxValue;

    /// <summary>The figure on the rope, or at the board after it, while they are somewhere they could be seen; −1 when they are not there at all.</summary>
    public int HangingFigure => _hanging >= 0 && !Figures.States[_hanging].Absent ? _hanging : -1;

    /// <summary>True while they are on the rope.</summary>
    public bool OnTheRope { get; private set; }

    private void StepHanging(float stepSeconds)
    {
        if (Level.Def.Mission?.Hanging is not HangingDef def || _hanging == -1)
        {
            return;
        }

        if (_hanging == -2)
        {
            _hanging = FigureIndex(def.Who);
            _hangingRope = def.Rope is string rope ? PropNamed(rope) : -1;
            if (_hanging < 0)
            {
                return;
            }

            // On the job, and nobody's to stop: a round through a window finds nothing of them.
            Figures.States[_hanging].Unhurt = true;
        }

        _cellsOpenAt = CellsOpen && _cellsOpenAt == double.MaxValue ? Seconds : _cellsOpenAt;
        Figures.RememberPlace(_hanging);
        OnTheRope = Seconds >= def.Heights[0].Seconds && Seconds < def.Heights[^1].Seconds;
        if (_hangingRope >= 0)
        {
            State.PropGone[_hangingRope] = !OnTheRope;
        }

        if (OnTheRope)
        {
            float y = HeightOnRope(def.Heights, (float)Seconds);
            if (_hangingRope >= 0)
            {
                State.PropShift[_hangingRope] = Vector3.UnitY * y;
            }

            Figures.States[_hanging].Absent = false;
            Figures.Play(_hanging, StoryClips.UpsideDown, 0f, restart: false);
            PlaceHanging(new Vector3(def.At.X, y, def.At.Y), def.YawDegrees);
        }
        else if (Seconds < def.Heights[0].Seconds || _hangingLeg >= def.Way.Length)
        {
            Figures.States[_hanging].Absent = true;
        }
        else if (Seconds < _cellsOpenAt + def.RunsAfter)
        {
            Figures.States[_hanging].Absent = false;
            Figures.Play(_hanging, StoryClips.AtPanel, 0f, restart: false);
            PlaceHanging(def.Board, def.BoardYawDegrees);
        }
        else
        {
            _hangingLeg += WalkToMark(_hanging, def.Way[_hangingLeg], def.RunSpeed, null, stepSeconds) ? 1 : 0;
        }
    }

    /// <summary>How high somebody on a rope is at a moment. Pure.</summary>
    public static float HeightOnRope(RopeKey[] keys, float seconds)
    {
        for (int i = 0; i + 1 < keys.Length; i++)
        {
            if (seconds < keys[i + 1].Seconds)
            {
                float share = Math.Clamp((seconds - keys[i].Seconds) / (keys[i + 1].Seconds - keys[i].Seconds), 0f, 1f);
                return keys[i].Y + (keys[i + 1].Y - keys[i].Y) * Smooth(share);
            }
        }

        return keys[^1].Y;
    }

    /// <summary>The room is looked for at the middle of the body: head down, the place the feet would be is under the floor at the bottom of the rope.</summary>
    private void PlaceHanging(Vector3 at, float yawDegrees) =>
        Figures.Place(_hanging, at, yawDegrees * MathF.PI / 180f, Level.FindRoom(at + Vector3.UnitY, Figures.States[_hanging].Room));
}
