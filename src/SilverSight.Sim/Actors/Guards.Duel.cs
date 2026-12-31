using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// One man who fights alone and will not stand still (DuelDef; LAIR's Corvane). The sim says when he is
// there, when the fight begins and when he is let go (GameSim.Duel.cs); this is what he does meanwhile.
//
// He has places to fire from, each at something solid, and behind each a place to wait where he is out
// of sight (R34). He waits, steps out, fires for a moment, and steps back; then goes to another, by ways
// that do not cross the open floor. A hit makes him flinch, hold his fire and get back at once. He is
// never killed in the fight: when he has taken all he can, or his gun has been shot out of his hand, he
// is beaten, and from then on he only stands, or walks away.
public sealed partial class Guards
{
    /// <summary>
    /// Health a duellist has under what the fight takes from him, so that no hit in the fight is his
    /// last: he is beaten when only this is left.
    /// </summary>
    public const float DuelReserveHealth = 1_000_000f;

    /// <summary>What a beaten duellist has left: any shot finishes him.</summary>
    public const float DuelBeatenHealth = 1f;

    /// <summary>The longest he takes over one move before he stops where he is, in seconds.</summary>
    public const float DuelMoveMostSeconds = 14f;

    /// <summary>How near the player a place may be and still be gone to, in metres.</summary>
    public const float DuelKeepOffMetres = 5f;

    /// <summary>How long a flinch holds him, and how long after it before he fires again, in seconds. First guesses.</summary>
    public const float DuelFlinchSeconds = 0.28f, DuelFlinchHoldsFireSeconds = 0.7f;

    /// <summary>The longest from stepping out at his cover to his first shot from it, in seconds.</summary>
    public const float DuelOutShotSeconds = 0.3f;

    /// <summary>How long he waits out of sight when there is nowhere to go just now, before he shows himself where he is, in seconds.</summary>
    public const float DuelWaitSeconds = 0.9f;

    /// <summary>
    /// A beaten man straightening his cuffs: one wrist brought up and the other hand to it, then the
    /// other. A first guess, not yet seen moving.
    /// </summary>
    public static PoseClip Cuffs { get; } = BuildCuffs();

    /// <summary>What the duellist is doing between one shot and the next.</summary>
    private enum DuelPhase
    {
        /// <summary>Stood at his cover, firing if he can see.</summary>
        Standing,
        /// <summary>Stepping back out of sight.</summary>
        In,
        /// <summary>Out of sight, on his way to the next place.</summary>
        Moving,
        /// <summary>Stepping out to his cover.</summary>
        Out,
        /// <summary>A fight in rounds: on his way out of reach, by one of his back ways (Guards.DuelRounds.cs).</summary>
        Leaving,
        /// <summary>A fight in rounds: out of reach, and gone once nobody is looking, until he is brought out again.</summary>
        Away,
    }

    private int _duellist = -1;
    private Vector3[] _duelCovers = [], _duelBacks = [], _duelWays = [];
    private bool[] _duelOpen = [];
    private float _duelStandMin, _duelStandMax, _duelSpeed, _duelFull, _duelStandLeft, _duelMoveLeft, _duelShotGap, _duelHealth, _duelSinceHit = 999f;
    private float _duelHitScale = 1f, _duelDamageScale = 1f, _duelFlinchEvery = 1.4f, _duelSinceFlinch = 999f;
    private int _duelAt = -1;
    private DuelPhase _duelPhase;
    private Vector3? _duelThen;

    /// <summary>The surest a duellist's shot ever is: however good, he is not a machine.</summary>
    public const float DuelMostHitChance = 0.8f;
    private bool _duelBegun, _duelYielded, _duelLeaving, _duelShowing, _duelDuck;

    /// <summary>The guard who is the mission's duellist, or −1.</summary>
    public int Duellist => _duellist;

    /// <summary>True once the duellist has taken anything at all.</summary>
    public bool DuellistHurt => _duellist >= 0 && BodyOf(_duellist).Health < _duelFull + DuelReserveHealth - 0.5f;

    /// <summary>True when the duellist has taken all he can, or has lost his gun: he should now yield.</summary>
    /// <remarks>
    /// In a fight in rounds only the last round can beat him: one great hit in an earlier one takes him
    /// under for a step, before the round's floor gives back what it could not cost him (Guards.DuelRounds.cs).
    /// </remarks>
    public bool DuellistBeaten => _duellist >= 0 && _duelBegun && !_duelYielded
        && ((BodyOf(_duellist).Health <= DuelReserveHealth && _duelFloor <= DuelReserveHealth) || !_guards[_duellist].Armed);

    /// <summary>True once the duellist has given up the fight.</summary>
    public bool DuellistYielded => _duelYielded;

    /// <summary>True while the duellist is anywhere but stood at his cover: stepping out or back, or on his way to the next.</summary>
    public bool DuellistMoving => _duelBegun && !_duelYielded && _duelPhase != DuelPhase.Standing;

    /// <summary>True while the duellist is out of sight on his way from one place to the next.</summary>
    public bool DuellistHidden => _duelBegun && !_duelYielded && _duelPhase == DuelPhase.Moving;

    /// <summary>Which of his places the duellist is at or making for, as an index into the list he was given; −1 before his first move.</summary>
    public int DuellistPlace => _duelAt;

    /// <summary>What the duellist can still take before he is beaten; 0 with none, or once he is.</summary>
    public float DuellistLeft => _duellist >= 0 && !_duelYielded ? MathF.Max(0f, BodyOf(_duellist).Health - DuelReserveHealth) : 0f;

    /// <summary>How many times the duellist has flinched at a hit.</summary>
    public int DuellistFlinches { get; private set; }

    /// <summary>
    /// Puts the duellist where the level has him, waiting: there to be seen, doing nothing yet.
    /// </summary>
    /// <param name="guard">Which guard.</param>
    /// <param name="healthScale">How many times an ordinary guard's health the fight takes.</param>
    public void PlaceDuellist(int guard, float healthScale)
    {
        _duellist = guard;
        FigureState body = BodyOf(guard);
        body.Absent = false;
        _duelFull = Figures.FullHealth * Tuning.HealthScale * healthScale;
        body.Health = _duelFull + DuelReserveHealth;
        body.HeadProof = true;
    }

    /// <summary>The ground of the fight, beyond his places themselves. Call before <see cref="BeginDuel"/>.</summary>
    /// <param name="backs">Where he waits out of sight at each place, in the places' order; empty where each is its own.</param>
    /// <param name="open">For each room of the level, whether it is open floor he will not cross.</param>
    /// <param name="ways">Places on the ways round the open floor.</param>
    /// <param name="flinchEvery">The least time between one flinch and the next, in seconds.</param>
    public void SetDuelGround(IReadOnlyList<Vector3> backs, IReadOnlyList<bool> open, IReadOnlyList<Vector3> ways, float flinchEvery)
    {
        _duelBacks = [.. backs];
        _duelOpen = [.. open];
        _duelWays = [.. ways];
        _duelFlinchEvery = flinchEvery;
    }

    /// <summary>The fight begins: he knows the player is there, and starts to move.</summary>
    /// <param name="guard">Which guard: the one given to <see cref="PlaceDuellist"/>.</param>
    /// <param name="covers">The places he fires from.</param>
    /// <param name="standMin">The least he stands at one, in seconds.</param>
    /// <param name="standMax">The most.</param>
    /// <param name="speed">How fast he goes between them.</param>
    /// <param name="shotGap">The most he waits between one shot and the next while he stands with the player in view, in seconds.</param>
    /// <param name="hitScale">How much likelier his shot is to be aimed true than a guard's.</param>
    /// <param name="damageScale">How much harder his round hits than a guard's.</param>
    public void BeginDuel(int guard, IReadOnlyList<Vector3> covers, float standMin, float standMax, float speed, float shotGap, float hitScale = 1f, float damageScale = 1f)
    {
        if (guard != _duellist || _duelBegun)
        {
            return;
        }

        _duelBegun = true;
        _duelEntering = false;
        (_duelHitScale, _duelDamageScale) = (hitScale, damageScale);
        _duelCovers = [.. covers];
        if (_duelBacks.Length != _duelCovers.Length)
        {
            _duelBacks = [];
        }

        (_duelStandMin, _duelStandMax, _duelSpeed, _duelShotGap) = (standMin, MathF.Max(standMin, standMax), speed, shotGap);
        _duelHealth = BodyOf(guard).Health;
        GuardState state = _guards[guard];
        state.Wave = 0;
        state.Mind = GuardMind.Post;
        state.Alert = state.HasSpotted = true;
        state.Notice = 1f;
        SetMind(guard, GuardMind.Spotted);
        StartFight(guard);
        _duelStandLeft = standMin;
        _duelPhase = DuelPhase.Standing;

        // If the level stood him at one of his places, that is the one he is at.
        Vector3 at = BodyOf(guard).Position;
        for (int i = 0; i < _duelCovers.Length; i++)
        {
            _duelAt = Vector3.Distance(_duelCovers[i], at) < 1f ? i : _duelAt;
        }

        // A moment before his first shot, as any man takes; and that one goes wide, as any man's does.
        _duelShotIn = Tuning.ReactionSeconds;
    }

    /// <summary>He is beaten: the gun falls, and he stands and straightens his cuffs. Any shot now is his last.</summary>
    public void YieldDuel(List<SimEvent> events)
    {
        if (_duellist < 0 || _duelYielded)
        {
            return;
        }

        _duelYielded = true;
        GuardState guard = _guards[_duellist];
        FigureState body = BodyOf(_duellist);
        Halt(_duellist);
        StopFiring(guard);
        DropGun(_duellist, new Vector2(-MathF.Cos(body.Yaw), MathF.Sin(body.Yaw)), nearby: true, events);
        body.Health = DuelBeatenHealth;
        body.HeadProof = false;

        // Nobody is hunting anybody now.
        SetMind(_duellist, GuardMind.Post);
        guard.HasSpotted = guard.SeesPlayer = guard.Alert = false;
        guard.Notice = 0f;
        guard.KneeLeft = 0f;
        guard.ReactionLeft = 0f;
        _figures.SetArms(guard.Figure, null);

        // Beaten out of sight, he comes out to where he can be seen: it is the player's to decide, and
        // they cannot decide about a man behind a wall.
        _duelShowing = _duelAt >= 0 && _duelAt < _duelCovers.Length && Vector3.Distance(body.Position, _duelCovers[_duelAt]) > 0.4f
            && GoTo(_duellist, _duelCovers[_duelAt], Tuning.WarySpeed);
        guard.Stance = _duelShowing ? null : Cuffs;
    }

    /// <summary>Let go, he walks to a place and is gone. With no way there he stays where he stands.</summary>
    public void LeaveDuel(Vector3 exit)
    {
        if (_duellist < 0 || !_duelYielded || _duelLeaving || BodyOf(_duellist).IsDown)
        {
            return;
        }

        _duelShowing = false;
        _guards[_duellist].Stance = null;
        _duelLeaving = GoTo(_duellist, exit, Tuning.WarySpeed);
        if (!_duelLeaving)
        {
            _guards[_duellist].Stance = Cuffs;
        }
    }

    /// <summary>One step of the duellist, in place of what any other guard thinks.</summary>
    private void StepDuellist(int index, in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (_duelYielded)
        {
            bool arrived = guard.Path.Done || guard.WishSpeed <= 0f;
            if (_duelLeaving)
            {
                // Out by the way he was given, and not seen again: gone once he is there and nobody is looking.
                if (arrived)
                {
                    Halt(index);
                    body.Absent = !_level.HasLineOfSight(_state, player.Eye, body.Position + Vector3.UnitY * 1.3f, player.Room);
                }
            }
            else if (!_duelShowing || arrived)
            {
                _duelShowing = false;
                Halt(index);
                Face(index, player.Feet);
                guard.Stance = Cuffs;
            }

            return;
        }

        if (!_duelBegun)
        {
            // Walking in ahead of the player (EnterDuellist): there, he stands and waits.
            if (_duelEntering && (guard.Path.Done || guard.WishSpeed <= 0f))
            {
                _duelEntering = false;
                Halt(index);
            }

            if (!_duelEntering && _duelKeepsUp)
            {
                // Somebody who has come to be seen looks at whom they have come to meet.
                Face(index, player.Feet);
            }

            return;
        }

        NoteTrail(player.Feet);

        // In a fight in rounds nothing hurts him while he is out of it, and no round costs him more
        // than its share: what a hit took beyond that is given back, and the round is lost.
        if (DuellistAway && body.Health < _duelHealth)
        {
            body.Health = _duelHealth;
        }

        if (_duelRounds && body.Health < _duelFloor)
        {
            body.Health = _duelFloor;
            _duelRoundLost = true;
        }

        // A hit in a burst stops any other man for as long as the burst lasts, and then this is no fight
        // at all. A hit only starts a reaction when some time has gone by since the last
        // (Guards.React.cs): so between his steps that clock reads nothing, and no hit lames him or
        // takes the gun out of his hand. What a hit does to him is here: a short flinch, no more often
        // than he is allowed, his fire held a moment, and back out of sight.
        bool hit = body.Health < _duelHealth;
        _duelSinceHit = hit ? 0f : _duelSinceHit + stepSeconds;
        _duelSinceFlinch += stepSeconds;
        _duelHealth = body.Health;
        if (hit && _duelSinceFlinch >= _duelFlinchEvery && body.Health > DuelReserveHealth)
        {
            guard.SinceReaction = 999f;
            if (StartReaction(index, ReactionKind.Chest, -1, events))
            {
                // Short, and nothing interrupts it: a round in the leg while he flinches does not put him on one knee.
                guard.ReactionLeft = MathF.Min(guard.ReactionLeft, DuelFlinchSeconds);
                guard.ReactionWeight = int.MaxValue;
                _duelSinceFlinch = 0f;
                _duelShotIn = MathF.Max(_duelShotIn, DuelFlinchHoldsFireSeconds);
                _duelDuck = true;
                DuellistFlinches++;
            }
        }

        guard.SinceReaction = _duelSinceHit;
        StepDuellistFight(index, guard, body, player, stepSeconds, seconds, events);
        guard.SinceReaction = 0f;
    }

    /// <summary>Where he waits out of sight at one of his places: its back, or the place itself if it has none.</summary>
    private Vector3 DuelBack(int place) => place < _duelBacks.Length ? _duelBacks[place] : _duelCovers[place];

    /// <summary>The fight itself: out to his cover, a shot or two, back, and on to the next place.</summary>
    private void StepDuellistFight(int index, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        Sense(index, player, stepSeconds, seconds);
        guard.Notice = 1f;
        guard.HasSpotted = true;
        if (guard.Mind != GuardMind.Spotted)
        {
            SetMind(index, GuardMind.Spotted);
        }

        if (_duelPhase is DuelPhase.Leaving or DuelPhase.Away)
        {
            // Out of the fight for the moment: no gun, no places (Guards.DuelRounds.cs).
            StepDuellistAway(index, guard, body, player, stepSeconds);
            return;
        }

        // He fires whenever he has the player in view, wherever he is: one aimed round at a time.
        StepDuellistGun(index, guard, body, player, stepSeconds, events);
        bool arrived = guard.Path.Done || guard.WishSpeed <= 0f;
        float speed = guard.Limping ? Tuning.LimpSpeed : _duelSpeed;
        switch (_duelPhase)
        {
            case DuelPhase.Standing:
                Face(index, player.Feet);
                _duelStandLeft -= stepSeconds;
                if (!guard.SeesPlayer)
                {
                    // Nothing to fire at from here: he does not wait long.
                    _duelStandLeft = MathF.Min(_duelStandLeft, DuelBlindStandSeconds);
                }

                if ((_duelStandLeft <= 0f || _duelDuck) && guard.KneeLeft <= 0f && player.Alive)
                {
                    _duelDuck = false;
                    StopFiring(guard);
                    if (_duelAt >= 0 && GoTo(index, DuelBack(_duelAt), speed))
                    {
                        _duelPhase = DuelPhase.In;
                        _duelMoveLeft = DuelMoveMostSeconds;
                    }
                    else if (!MoveDuellist(index, player))
                    {
                        _duelStandLeft = _duelStandMin;
                    }
                }

                break;

            case DuelPhase.In:
                _duelMoveLeft -= stepSeconds;
                if (arrived || _duelMoveLeft <= 0f)
                {
                    Halt(index);
                    _duelDuck = false;
                    if (!MoveDuellist(index, player))
                    {
                        // Nowhere to go just now: he keeps out of sight a moment, and tries again.
                        (_duelPhase, _duelThen, _duelWaitLeft, _duelMoveLeft) = (DuelPhase.Moving, null, DuelWaitSeconds, DuelMoveMostSeconds);
                    }
                }

                break;

            case DuelPhase.Moving:
                _duelMoveLeft -= stepSeconds;
                if (arrived || _duelMoveLeft <= 0f)
                {
                    // Round by the back way, and now on to the place itself; or there, and out to fire.
                    if (_duelThen is Vector3 then && _duelMoveLeft > 0f && GoTo(index, then, speed))
                    {
                        _duelThen = null;
                        break;
                    }

                    _duelThen = null;
                    Halt(index);
                    if (_duelWaitLeft > 0f)
                    {
                        // Waiting out of sight: when the wait is up, somewhere else if there is anywhere,
                        // and if not, out again at the place he has.
                        _duelWaitLeft -= stepSeconds;
                        if (_duelWaitLeft > 0f || MoveDuellist(index, player))
                        {
                            break;
                        }
                    }

                    _duelDuck = false;
                    _duelPhase = _duelAt >= 0 && GoTo(index, _duelCovers[_duelAt], speed) ? DuelPhase.Out : DuelPhase.Standing;
                    _duelMoveLeft = DuelMoveMostSeconds;
                    _duelStandLeft = _duelStandMin + (_duelStandMax - _duelStandMin) * _random.NextFloat();
                }
                else if (guard.SeesPlayer)
                {
                    // GoTo lets him face the way he runs; with the player in view he keeps his eyes on them.
                    Face(index, player.Feet);
                }

                break;

            default:
                Face(index, player.Feet);
                _duelMoveLeft -= stepSeconds;
                if (arrived || _duelMoveLeft <= 0f)
                {
                    // At his cover: he came out to fire, and does so as soon as he has his aim.
                    Halt(index);
                    _duelPhase = DuelPhase.Standing;
                    _duelStandLeft = _duelStandMin + (_duelStandMax - _duelStandMin) * _random.NextFloat();
                    _duelShotIn = MathF.Min(_duelShotIn, DuelOutShotSeconds);
                }

                break;
        }
    }

    /// <summary>
    /// His gun: a round as often as his gap allows while he can see the player, slower and wilder on the
    /// move (<see cref="GuardTuning.MovingHitScale"/>), and a reload when the magazine is out. Each is a
    /// real shot like any guard's (<see cref="Fire"/>), so a pillar stops it.
    /// </summary>
    private void StepDuellistGun(int index, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        int full = guard.FullMagazine;
        if (guard.ReloadLeft > 0f)
        {
            guard.ReloadLeft -= stepSeconds;
            if (guard.ReloadLeft <= 0f)
            {
                guard.Magazine = full;
                events.Add(new SimEvent(SimEventKind.GuardReloaded, guard.Figure, body.Position));
            }

            return;
        }

        _duelShotIn -= stepSeconds;
        if (_duelShotIn > 0f || !player.Alive || !guard.SeesPlayer || !guard.Armed)
        {
            return;
        }

        Fire(index, player, Vector3.Distance(body.Position, player.Feet), events);
        _duelShotIn = _duelShotGap * (_duelPhase == DuelPhase.Standing ? 1f : DuelRunningGapScale) * (0.75f + 0.5f * _random.NextFloat());
        if (--guard.Magazine <= 0)
        {
            guard.ReloadLeft = Tuning.ReloadSeconds;
            events.Add(new SimEvent(SimEventKind.GuardReloading, guard.Figure, body.Position));
        }
    }

    /// <summary>How much longer he waits between shots on the move than standing.</summary>
    public const float DuelRunningGapScale = 1.7f;

    private float _duelShotIn, _duelWaitLeft;

    /// <summary>
    /// Sends him to another of his places that is not beside the player, by a way that does not cross
    /// the open floor: straight there if the straight way does not, else round by one of the ways he
    /// was given, else not at all. He wants a place he can fire from, so one with the player in view
    /// counts for much more than one without. Most moves are short: to one of the few that are the least
    /// walk away, so he works along a gallery or an aisle. Every few moves the walk does not matter,
    /// which is how he changes floor or side.
    /// </summary>
    /// <returns>True if he has set off; false if there is nowhere to go just now.</returns>
    private bool MoveDuellist(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];

        // (In a fight in rounds every move is a short one: he changes sides behind the scenes, by the way
        // he comes out, and once out he is out. R36.)
        bool far = !_duelRounds && ++_duelMoves % DuelFarMoveEvery == 0;
        Span<int> best = stackalloc int[DuelNearChoices], bestWay = stackalloc int[DuelNearChoices];
        Span<float> cost = stackalloc float[DuelNearChoices];
        int found = 0;
        for (int i = 0; i < _duelCovers.Length; i++)
        {
            if (!DuelPlaceWillDo(i, player.Feet) || !DuelWalkTo(body, DuelBack(i), out float walk, out int way))
            {
                continue;
            }

            int room = _level.FindRoom(_duelCovers[i] + Vector3.UnitY * 0.5f, body.Room);
            bool sees = room >= 0 && _level.HasLineOfSight(_state, _duelCovers[i] + Vector3.UnitY * Tuning.EyeHeight, player.Eye, room);
            float worth = (far ? _random.NextFloat() * DuelBlindCountsAs : walk) + (sees ? 0f : DuelBlindCountsAs);
            int at = found < DuelNearChoices ? found++ : (worth < cost[found - 1] ? found - 1 : -1);
            for (; at > 0 && cost[at - 1] > worth; at--)
            {
                (best[at], cost[at], bestWay[at]) = (best[at - 1], cost[at - 1], bestWay[at - 1]);
            }

            if (at >= 0)
            {
                (best[at], cost[at], bestWay[at]) = (i, worth, way);
            }
        }

        // Of the best few (the best come first), one that he can see from if there is one; among those, any.
        int seeing = 0;
        for (int i = 0; i < found; i++)
        {
            seeing += cost[i] < DuelBlindCountsAs ? 1 : 0;
        }

        // Oftenest the best of them (on a short move, the least walk), sometimes the next, now and then the third.
        int count = seeing > 0 ? seeing : found;
        float pick = _random.NextFloat();
        int start = count == 0 ? 0 : Math.Min(count - 1, pick < DuelBestShare ? 0 : pick < DuelBestShare + (1f - DuelBestShare) * 0.7f ? 1 : 2);
        float speed = guard.Limping ? Tuning.LimpSpeed : _duelSpeed;
        for (int tries = 0; tries < count; tries++)
        {
            int choice = (start + tries) % count, next = best[choice];
            Vector3 back = DuelBack(next);
            bool round = bestWay[choice] >= 0;
            if (!GoTo(index, round ? _duelWays[bestWay[choice]] : back, speed))
            {
                continue;
            }

            StopFiring(guard);
            guard.Stance = null;
            _duelAt = next;
            _duelThen = round ? back : null;
            _duelPhase = DuelPhase.Moving;
            _duelMoveLeft = DuelMoveMostSeconds;
            _duelWaitLeft = 0f;
            return true;
        }

        return false;
    }

    /// <summary>How many of his best places a move chooses among, and how often a move is to anywhere at all.</summary>
    public const int DuelNearChoices = 3, DuelFarMoveEvery = 4;

    /// <summary>How many metres of walking a place he cannot see the player from counts as worse than one he can.</summary>
    public const float DuelBlindCountsAs = 60f;

    /// <summary>The share of his moves that are to the best place there is; the rest are to the next best, or the one after.</summary>
    public const float DuelBestShare = 0.6f;

    /// <summary>The longest he stands at a place he cannot see the player from, in seconds.</summary>
    public const float DuelBlindStandSeconds = 0.5f;

    private readonly RoutePath _duelScratch = new();
    private int _duelMoves;

    /// <summary>Whether one of his places is worth going to: not the one he is at, and neither it nor its waiting place beside the player.</summary>
    private bool DuelPlaceWillDo(int place, Vector3 player) =>
        place != _duelAt && Vector3.Distance(_duelCovers[place], player) >= DuelKeepOffMetres && Vector3.Distance(DuelBack(place), player) >= DuelKeepOffMetres;

    /// <summary>
    /// How far he must walk to a place without crossing the open floor: straight there, or round by the
    /// shortest of his ways (<paramref name="way"/> says which, or −1). False if there is no such walk.
    /// </summary>
    private bool DuelWalkTo(FigureState body, Vector3 place, out float walk, out int way)
    {
        way = -1;
        if (DuelHiddenWalk(body.Position, body.Room, place, out walk))
        {
            return true;
        }

        float least = float.MaxValue;
        for (int i = 0; i < _duelWays.Length; i++)
        {
            int room = _level.FindRoom(_duelWays[i] + Vector3.UnitY * 0.5f, body.Room);
            if (DuelHiddenWalk(body.Position, body.Room, _duelWays[i], out float first) && DuelHiddenWalk(_duelWays[i], room, place, out float second) && first + second < least)
            {
                (least, way) = (first + second, i);
            }
        }

        walk = least;
        return way >= 0;
    }

    /// <summary>Whether there is a walk from one place to another that goes through no opening onto the open floor, and how long it is.</summary>
    private bool DuelHiddenWalk(Vector3 from, int fromRoom, Vector3 to, out float walk)
    {
        walk = 0f;
        int room = _level.FindRoom(to + Vector3.UnitY * 0.5f, fromRoom);
        if (room < 0 || fromRoom < 0 || !_planner.Plan(from, fromRoom, to, room, _duelScratch))
        {
            return false;
        }

        // How far it is on foot, which is not how far it is: the gallery opposite is a long way round.
        Vector3 at = from;
        for (int point = 0; point < _duelScratch.Count; point++)
        {
            int portal = _duelScratch.Portal(point);
            if (portal >= 0 && (IsDuelOpen(_level.Portals[portal].RoomA) || IsDuelOpen(_level.Portals[portal].RoomB)))
            {
                return false;
            }

            walk += Vector3.Distance(at, _duelScratch.Point(point));
            at = _duelScratch.Point(point);
        }

        return true;
    }

    private bool IsDuelOpen(int room) => room >= 0 && room < _duelOpen.Length && _duelOpen[room];

    private static PoseClip BuildCuffs()
    {
        Pose left = new Pose()
            .Turn(BodyPart.Head, pitch: 14f, yaw: 12f)
            .Turn(BodyPart.UpperArmLeft, pitch: 34f, roll: 8f).Turn(BodyPart.LowerArmLeft, pitch: 96f, roll: 26f)
            .Turn(BodyPart.UpperArmRight, pitch: 40f, roll: -22f).Turn(BodyPart.LowerArmRight, pitch: 78f, roll: -44f);
        return new PoseClip("cuffs", 3.6f, loops: true, (0f, left), (1.8f, left.Mirrored()));
    }
}
