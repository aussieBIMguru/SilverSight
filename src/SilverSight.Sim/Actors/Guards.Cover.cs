using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>What a man who fights from behind something is doing about it.</summary>
public enum CoverStage
{
    /// <summary>Nothing: he fights in the open, like anybody.</summary>
    None,
    /// <summary>On his way to a place.</summary>
    Going,
    /// <summary>Down behind it.</summary>
    Down,
    /// <summary>Up, firing over it.</summary>
    Over,
    /// <summary>Out past the end of it, firing.</summary>
    Beside,
}

// Men who use the seats (PLANE, R52; Gavin: "fight between the seats and aisles, using seats for cover and ducking above/beside
// them to suit"). Only where a level says where there is cover (CabinDef.Posts): everywhere else guards fight as they always have.
public sealed partial class Guards
{
    /// <summary>Seconds he stays down, up over it, and out beside it: at least, and how much more there may be. First guesses.</summary>
    public const float DownLeast = 0.7f, DownMore = 1.3f, OverLeast = 1.3f, OverMore = 1.2f, BesideLeast = 1.5f, BesideMore = 1f;

    /// <summary>How often he goes out beside it and not up over it, where he can do either. A first guess.</summary>
    public const float BesideShare = 0.4f;

    /// <summary>The furthest he will go for cover, the nearest to the player he will take it, and how far on his own side of it the player must be, in metres. First guesses.</summary>
    public const float CoverReachMetres = 9f, CoverNearestMetres = 2.6f, CoverSideMetres = 1.2f;

    /// <summary>How many times he comes up to find nobody there before he goes to look.</summary>
    public const int EmptyLooks = 3;

    /// <summary>Seconds before he thinks of cover again once he has left it, and how long he may take to get to it. First guesses.</summary>
    public const float CoverAgainSeconds = 3f, CoverGoingSeconds = 5f;

    private const float CoverArriveMetres = 0.35f;

    private struct CoverState
    {
        public CoverStage Stage;
        public int Post;
        public float Left, AgainIn;
        public int Empty;
        public bool Saw;
    }

    private CoverPostDef[] _posts = [];
    private int[] _postRooms = [];
    private CoverState[] _covers = [];

    /// <summary>What a guard is doing about cover.</summary>
    public CoverStage CoverOf(int guard) => guard < _covers.Length ? _covers[guard].Stage : CoverStage.None;

    private bool[] _digsIn = [];
    private bool _firesBlind;

    /// <summary>The men who dig in are told where the player is, and whether they are to fire at them unseen.</summary>
    internal void TellHolders(in PlayerSeen player, bool there)
    {
        _firesBlind = there && player.Alive;
        for (int i = 0; _firesBlind && i < _digsIn.Length; i++)
        {
            GuardState guard = _guards[i];
            if (_digsIn[i] && !guard.HasSpotted && !guard.Posed && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve) && !_figures.States[guard.Figure].IsDown)
            {
                (guard.Interest, guard.InterestRoom) = (player.Feet, player.Room);
                Spot(i);
            }
        }
    }

    /// <summary>Tells the guards where there is cover to be had, and who of them never leaves it.</summary>
    internal void SetCover(CoverPostDef[] posts, string[] holders)
    {
        _posts = posts;
        _digsIn = [.. _guards.Select(guard => Array.IndexOf(holders, guard.Id) >= 0)];
        _postRooms = [.. posts.Select(post => _level.RoomIndex(post.Room))];
        _covers = new CoverState[posts.Length > 0 ? _guards.Length : 0];
    }

    /// <summary>One step of a fight from behind something. False if he has no cover and there is none to be had: he fights as anybody does.</summary>
    private bool FightsFromCover(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        if (_posts.Length == 0)
        {
            return false;
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        ref CoverState cover = ref _covers[index];
        cover.AgainIn -= stepSeconds;
        if (guard.SeesPlayer)
        {
            (_lastKnownPlayer, _lastKnownRoom) = (player.Feet, player.Room);
        }

        Vector3 threat = guard.SeesPlayer || _lastKnownRoom < 0 ? guard.Interest : _lastKnownPlayer;
        if (guard.KneeLeft > 0f || guard.Limping)
        {
            LeaveCover(index);
            return false;
        }

        // Somebody has come round to his side of it: it is no use to him now.
        if (cover.Stage != CoverStage.None && !Covers(_posts[cover.Post], threat))
        {
            LeaveCover(index);
        }

        if (cover.Stage == CoverStage.None)
        {
            if (cover.AgainIn > 0f)
            {
                return false;
            }

            int post = PostFor(index, threat);
            if (post < 0 || !GoTo(index, _posts[post].At, Tuning.RunSpeed))
            {
                cover.AgainIn = 1f;
                return false;
            }

            StopFiring(guard);
            cover = new CoverState { Stage = CoverStage.Going, Post = post, Left = CoverGoingSeconds };
        }

        CoverPostDef at = _posts[cover.Post];
        cover.Left -= stepSeconds;
        guard.ReactionDelay -= stepSeconds;
        guard.Move = FightMove.Stand;
        guard.UnseenSeconds = MathF.Min(guard.UnseenSeconds, Tuning.LoseSeconds * 0.5f);
        switch (cover.Stage)
        {
            case CoverStage.Going:
                if (guard.Path.Done || Flat(body.Position, at.At) < CoverArriveMetres)
                {
                    GetDown(index, ref cover);
                }
                else if (cover.Left <= 0f)
                {
                    LeaveCover(index);
                    return false;
                }

                break;

            case CoverStage.Down:
                Face(index, body.Position + new Vector3(at.Towards.X, 0f, at.Towards.Y));
                if (cover.Left <= 0f && guard.ReloadLeft <= 0f)
                {
                    ComeOut(index, ref cover, at);
                }

                break;

            default:
                Face(index, guard.SeesPlayer ? player.Feet : threat);
                cover.Saw |= guard.SeesPlayer;
                bool there = cover.Stage == CoverStage.Over || guard.Path.Done;
                bool blind = _digsIn[index] && _firesBlind;
                cover.Saw |= _digsIn[index];
                if (there && (guard.SeesPlayer || blind) && guard.ReactionDelay <= 0f && guard.ReloadLeft <= 0f)
                {
                    FireInBursts(index, player, Vector3.Distance(body.Position, player.Feet), stepSeconds, events);
                }

                if ((cover.Left <= 0f && guard.BurstLeft == 0) || guard.ReloadLeft > 0f)
                {
                    cover.Empty = cover.Saw ? 0 : cover.Empty + 1;
                    if (cover.Empty >= EmptyLooks)
                    {
                        // Nobody has shown for a while: he goes to where they were, as he would have from the open.
                        LeaveCover(index);
                        guard.Interest = threat;
                        guard.ReplanIn = 0f;
                        return false;
                    }

                    if (cover.Stage == CoverStage.Beside)
                    {
                        GoTo(index, at.At, Tuning.RunSpeed);
                        cover.Stage = CoverStage.Going;
                        cover.Left = CoverGoingSeconds;
                        StopFiring(guard);
                    }
                    else
                    {
                        GetDown(index, ref cover);
                    }
                }

                break;
        }

        return true;
    }

    /// <summary>He gives up whatever he was behind.</summary>
    private void LeaveCover(int index)
    {
        ref CoverState cover = ref _covers[index];
        if (cover.Stage != CoverStage.None)
        {
            _guards[index].Stance = null;
            StopFiring(_guards[index]);
        }

        cover = new CoverState { AgainIn = CoverAgainSeconds };
    }

    private void GetDown(int index, ref CoverState cover)
    {
        GuardState guard = _guards[index];
        Halt(index);
        StopFiring(guard);
        guard.Stance = CoverClips.Duck;
        cover.Stage = CoverStage.Down;
        cover.Left = DownLeast + DownMore * _random.NextFloat();
    }

    private void ComeOut(int index, ref CoverState cover, CoverPostDef at)
    {
        GuardState guard = _guards[index];
        guard.Stance = null;
        cover.Saw = false;
        if (at.Beside is Vector2 beside && _random.NextFloat() < BesideShare
            && NobodyAt(guard.Figure, beside) && GoTo(index, new Vector3(beside.X, at.At.Y, beside.Y), Tuning.WarySpeed))
        {
            cover.Stage = CoverStage.Beside;
            cover.Left = BesideLeast + BesideMore * _random.NextFloat();
            return;
        }

        cover.Stage = CoverStage.Over;
        cover.Left = OverLeast + OverMore * _random.NextFloat();
    }

    /// <summary>The nearest free place that is between him and the player, near enough to be worth going to; or −1.</summary>
    private int PostFor(int index, Vector3 threat)
    {
        Vector3 from = _figures.States[_guards[index].Figure].Position;
        int best = -1;
        float nearest = CoverReachMetres;
        for (int i = 0; i < _posts.Length; i++)
        {
            CoverPostDef post = _posts[i];
            float metres = Flat(from, post.At);
            if (metres < nearest && _postRooms[i] >= 0 && MathF.Abs(post.At.Y - from.Y) < 1f && Covers(post, threat)
                && Flat(post.At, threat) > CoverNearestMetres && Flat(post.At, threat) > metres * 0.6f && !IsHeld(i, index))
            {
                best = i;
                nearest = metres;
            }
        }

        return best;
    }

    /// <summary>Whether what a place is behind is between it and somebody.</summary>
    private static bool Covers(CoverPostDef post, Vector3 threat) =>
        (threat.X - post.At.X) * post.Towards.X + (threat.Z - post.At.Z) * post.Towards.Y > CoverSideMetres;

    private bool IsHeld(int post, int by)
    {
        for (int i = 0; i < _covers.Length; i++)
        {
            if (i != by && _covers[i].Stage != CoverStage.None && _covers[i].Post == post && _guards[i].Mind == GuardMind.Spotted)
            {
                return true;
            }
        }

        return false;
    }

    private bool NobodyAt(int figure, Vector2 at)
    {
        for (int i = 0; i < _figures.States.Count; i++)
        {
            FigureState other = _figures.States[i];
            if (i != figure && other.Solid && Vector2.DistanceSquared(new Vector2(other.Position.X, other.Position.Z), at) < 0.64f)
            {
                return false;
            }
        }

        return true;
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    /// <summary>
    /// The pin of a grenade has come out where one ought not to: the nearest man who can see who has it says so. He is sure of
    /// them from then on, whatever he thought before.
    /// </summary>
    /// <returns>Whether there was anybody to.</returns>
    internal bool ShoutAtPin(in PlayerSeen player, float within)
    {
        int nearest = -1;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            float metres = Vector3.Distance(body.Position, player.Feet);
            if (!body.IsDown && !body.Absent && !guard.Senseless && !guard.Asleep && guard.Mind is not (GuardMind.Reserve or GuardMind.Down)
                && metres < within && _level.HasClearSight(_state, EyeOf(i), player.Eye, body.Room))
            {
                nearest = i;
                within = metres;
            }
        }

        if (nearest < 0)
        {
            return false;
        }

        (_guards[nearest].Interest, _guards[nearest].InterestRoom) = (player.Feet, player.Room);
        if (!_guards[nearest].HasSpotted)
        {
            // This is what is heard, and not what he would have shouted at anybody else.
            int before = Spoken.Count;
            Spot(nearest);
            Spoken.RemoveRange(before, Spoken.Count - before);
        }

        Say(nearest, Pick(GuardLines.PinPulled), shout: true);
        return true;
    }

    /// <summary>Takes a guard off his feet, or puts him back on them: while he is off them he does nothing, and somebody else moves him.</summary>
    internal void Uproot(int index)
    {
        GuardState guard = _guards[index];
        StopFiring(guard);
        Halt(index);
        guard.Posed = true;
        guard.Knock = default;
        _figures.SetArms(guard.Figure, null);
        _figures.Play(guard.Figure, BreachClips.LongFall, 0.2f);
    }
}
