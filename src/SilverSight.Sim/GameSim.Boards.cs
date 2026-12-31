using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Painted boards that swing up, wait to be shot in the head, and go down again (RangeDef; TRIAL, R47). They are
// scenery the sim turns about its foot, with a ray test of their own: a body knows nothing of them.
public sealed partial class GameSim
{
    /// <summary>Seconds a board takes to swing up, to go back down unhit, and to be knocked down. First guesses.</summary>
    public const float BoardUpSeconds = 0.22f, BoardDownSeconds = 0.3f, BoardFallSeconds = 0.16f;

    /// <summary>How far up a board must be to be hit, as a share; and how far back it lies when down, in radians.</summary>
    public const float BoardHitAbove = 0.6f, BoardFlat = -1.5f;

    /// <summary>Seconds a sliding board takes to run there and back.</summary>
    public const float BoardSlideSeconds = 3.2f;

    private enum RoundResult
    {
        Going,
        Enough,
        TooFew,
    }

    private RangeDef? _range;
    private int[][] _boardProps = [];
    private float[] _boardUp = [], _boardLeft = [];
    private bool[] _boardShot = [];
    private int _roundNext;
    private float _roundWait;
    private bool _boardHit, _headsOnlySaid;

    /// <summary>How many of this round's boards have been shot in the head, how many are wanted, and how many are still to come up.</summary>
    public int BoardsDown { get; private set; }

    /// <inheritdoc cref="BoardsDown"/>
    public int BoardsNeeded => _range is null ? 0 : _range.Needs[Math.Clamp(Mission.Rank, 0, _range.Needs.Length - 1)];

    /// <inheritdoc cref="BoardsDown"/>
    public int BoardsToCome => _range is null ? 0 : Math.Max(0, _range.Order.Length - _roundNext);

    /// <summary>What the screen counts while a round is on, in capitals, or null. Made anew only when the count changes.</summary>
    public string? RoundShown { get; private set; }

    /// <summary>How far up each board is, 0 to 1.</summary>
    public IReadOnlyList<float> BoardsUp => _boardUp;

    /// <summary>The middle of a board's head where it is now: for a bot, or a test, to aim at.</summary>
    public Vector3 BoardHead(int board)
    {
        PropDef head = Level.Props[_boardProps[board][1]].Def;
        return (head.Min + head.Max) / 2f + State.PropShift[_boardProps[board][1]];
    }

    private void SetUpBoards(CourseDef course)
    {
        foreach (StationDef station in course.Stations)
        {
            _range = station as RangeDef ?? _range;
        }

        if (_range is null)
        {
            return;
        }

        _boardProps = [.. _range.Boards.Select(board => new[] { PropIndex(board.Body), PropIndex(board.Head) })];
        _boardUp = new float[_boardProps.Length];
        _boardLeft = new float[_boardProps.Length];
        _boardShot = new bool[_boardProps.Length];
        for (int i = 0; i < _boardProps.Length; i++)
        {
            PlaceBoard(i);
        }
    }

    private void BeginRound(RangeDef range, float afterSeconds)
    {
        (_roundNext, BoardsDown, _roundWait) = (0, 0, afterSeconds);
        for (int i = 0; i < Weapons.Slots.Count; i++)
        {
            // Nobody fails for want of a magazine: there are enough for the round, twice over.
            if (Weapons.Slots[i].Definition.MagazineSize > 0)
            {
                Weapons.AddAmmo(i, range.Order.Length * 2);
            }
        }

        ShowRound();
    }

    private void ShowRound() => RoundShown = $"TARGETS {BoardsDown} OF {BoardsNeeded}   {BoardsToCome} TO COME";

    private RoundResult StepRound(RangeDef range, float stepSeconds)
    {
        MoveBoards(stepSeconds);
        if (BoardsDown >= BoardsNeeded)
        {
            RoundShown = null;
            DropBoards();
            return RoundResult.Enough;
        }

        bool anyUp = AnyBoardUp();

        // As soon as there are too few left to make up the number it is over: nobody shoots on for nothing.
        if (!anyUp && BoardsDown + BoardsToCome < BoardsNeeded)
        {
            RoundShown = null;
            return RoundResult.TooFew;
        }

        _roundWait -= anyUp ? 0f : stepSeconds;
        if (!anyUp && _roundWait <= 0f && _roundNext < range.Order.Length)
        {
            RaiseBoard(range.Order[_roundNext++], range.UpSeconds[Math.Clamp(Mission.Rank, 0, range.UpSeconds.Length - 1)]);
            _roundWait = range.GapSeconds;
            ShowRound();
        }

        return RoundResult.Going;
    }

    private bool AnyBoardUp()
    {
        for (int i = 0; i < _boardLeft.Length; i++)
        {
            if (_boardLeft[i] > 0f)
            {
                return true;
            }
        }

        return false;
    }

    private void RaiseBoard(int board, float seconds)
    {
        _boardLeft[board] = seconds + BoardUpSeconds;
        _boardShot[board] = false;
        Events.Add(new SimEvent(SimEventKind.BoardUp, board, BoardHead(board)));
    }

    private void DropBoards()
    {
        Array.Clear(_boardLeft);
    }

    private void MoveBoards(float stepSeconds)
    {
        for (int i = 0; i < _boardUp.Length; i++)
        {
            _boardLeft[i] = MathF.Max(0f, _boardLeft[i] - stepSeconds);
            float rate = _boardLeft[i] > 0f ? 1f / BoardUpSeconds : -1f / (_boardShot[i] ? BoardFallSeconds : BoardDownSeconds);
            _boardUp[i] = Math.Clamp(_boardUp[i] + rate * stepSeconds, 0f, 1f);
            PlaceBoard(i);
        }
    }

    private void PlaceBoard(int board)
    {
        float slide = _range!.Boards[board].Slide * MathF.Sin((float)(Seconds % BoardSlideSeconds) / BoardSlideSeconds * MathF.Tau);
        float foot = Level.Props[_boardProps[board][0]].Def.Min.Y;
        foreach (int prop in _boardProps[board])
        {
            State.PropShift[prop] = new Vector3(slide, 0f, 0f);
            State.PropTilt[prop] = BoardFlat * (1f - _boardUp[board]);
            State.PropHingeY[prop] = foot;
        }
    }

    /// <summary>A round meets a board that is up, nearer than whatever else it would meet. Only the head puts one down.</summary>
    /// <param name="origin">Where the round is.</param>
    /// <param name="direction">Which way it goes.</param>
    /// <param name="reach">How far it would get; shortened to the board if it meets one.</param>
    /// <returns>True if a board stopped it.</returns>
    private bool StrikeBoard(Vector3 origin, Vector3 direction, ref float reach)
    {
        int hit = -1, piece = 0;
        for (int i = 0; i < _boardProps.Length; i++)
        {
            for (int p = 0; _boardUp[i] >= BoardHitAbove && _boardLeft[i] > 0f && p < 2; p++)
            {
                PropDef prop = Level.Props[_boardProps[i][p]].Def;
                Vector3 shift = State.PropShift[_boardProps[i][p]];
                if (MeetsBox(origin, direction, prop.Min + shift, prop.Max + shift, out float at) && at < reach)
                {
                    (reach, hit, piece) = (at, i, p);
                }
            }
        }

        if (hit < 0)
        {
            return false;
        }

        Vector3 point = origin + direction * reach;
        // Flat on whichever face of the board it is nearest, and it goes with the board (Gavin: "the bullet impact holes stay floating").
        int struck = _boardProps[hit][piece];
        PropDef painted = Level.Props[struck].Def;
        Vector3 half = (painted.Max - painted.Min) / 2f, off = (point - State.PropShift[struck] - (painted.Min + painted.Max) / 2f) / half;
        Vector3 size = Vector3.Abs(off);
        Vector3 face = size.Z >= size.X && size.Z >= size.Y ? new Vector3(0f, 0f, MathF.Sign(off.Z)) : size.X >= size.Y ? new Vector3(MathF.Sign(off.X), 0f, 0f) : new Vector3(0f, MathF.Sign(off.Y), 0f);
        Events.Add(new SimEvent(SimEventKind.BulletHit, -1, point, reach, face, (int)SurfaceKind.Wood, Prop: struck));
        _boardHit = true;
        if (piece == 1)
        {
            _boardLeft[hit] = 0f;
            _boardShot[hit] = true;
            BoardsDown++;
            Mission.Stats.NoteHit(HitZone.Head);
            Events.Add(new SimEvent(SimEventKind.BoardDown, hit, point));
            if (RoundShown is not null)
            {
                ShowRound();
            }
        }
        else if (!_headsOnlySaid)
        {
            _headsOnlySaid = true;
            Messages.Add("ONLY THE HEAD COUNTS");
        }

        return true;
    }

    /// <summary>Where a ray first meets a box standing square, if it does.</summary>
    private static bool MeetsBox(Vector3 origin, Vector3 direction, Vector3 min, Vector3 max, out float at)
    {
        float near = 0f, far = float.MaxValue;
        for (int axis = 0; axis < 3; axis++)
        {
            float o = origin[axis], d = direction[axis];
            if (MathF.Abs(d) < 1e-7f)
            {
                if (o < min[axis] || o > max[axis])
                {
                    at = 0f;
                    return false;
                }

                continue;
            }

            float a = (min[axis] - o) / d, b = (max[axis] - o) / d;
            near = MathF.Max(near, MathF.Min(a, b));
            far = MathF.Min(far, MathF.Max(a, b));
        }

        at = near;
        return near <= far;
    }
}
