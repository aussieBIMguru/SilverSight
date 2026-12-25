using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// One man who fights alone and will not stand still (DuelDef; LAIR's Corvane). The sim says when he is
// there, when the fight begins and when he is let go (GameSim.Duel.cs); this is what he does meanwhile.
// He goes from one place of cover to the next, stands there a moment and fires as any guard does if he
// can see the player, and goes on. He is never killed in the fight: when he has taken all he can, or his
// gun has been shot out of his hand, he is beaten, and from then on he only stands, or walks away.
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
    public const float DuelMoveMostSeconds = 12f;

    /// <summary>How near the player a place may be and still be gone to, in metres.</summary>
    public const float DuelKeepOffMetres = 5f;

    /// <summary>
    /// A beaten man straightening his cuffs: one wrist brought up and the other hand to it, then the
    /// other. A first guess, not yet seen moving.
    /// </summary>
    public static PoseClip Cuffs { get; } = BuildCuffs();

    private int _duellist = -1;
    private Vector3[] _duelCovers = [];
    private float _duelStandMin, _duelStandMax, _duelSpeed, _duelFull, _duelStandLeft, _duelMoveLeft, _duelShotGap, _duelHealth, _duelSinceHit = 999f;
    private float _duelHitScale = 1f, _duelDamageScale = 1f;
    private int _duelAt = -1;

    /// <summary>The surest a duellist's shot ever is: however good, he is not a machine.</summary>
    public const float DuelMostHitChance = 0.8f;
    private bool _duelBegun, _duelMoving, _duelYielded, _duelLeaving;

    /// <summary>The guard who is the mission's duellist, or −1.</summary>
    public int Duellist => _duellist;

    /// <summary>True once the duellist has taken anything at all.</summary>
    public bool DuellistHurt => _duellist >= 0 && BodyOf(_duellist).Health < _duelFull + DuelReserveHealth - 0.5f;

    /// <summary>True when the duellist has taken all he can, or has lost his gun: he should now yield.</summary>
    public bool DuellistBeaten => _duellist >= 0 && _duelBegun && !_duelYielded && (BodyOf(_duellist).Health <= DuelReserveHealth || !_guards[_duellist].Armed);

    /// <summary>True once the duellist has given up the fight.</summary>
    public bool DuellistYielded => _duelYielded;

    /// <summary>True while the duellist is on his way from one place to the next.</summary>
    public bool DuellistMoving => _duelMoving;

    /// <summary>Which of his places the duellist is at or making for, as an index into the list he was given; −1 before his first move.</summary>
    public int DuellistPlace => _duelAt;

    /// <summary>What the duellist can still take before he is beaten; 0 with none, or once he is.</summary>
    public float DuellistLeft => _duellist >= 0 && !_duelYielded ? MathF.Max(0f, BodyOf(_duellist).Health - DuelReserveHealth) : 0f;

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

    /// <summary>The fight begins: he knows the player is there, and starts to move.</summary>
    /// <param name="guard">Which guard: the one given to <see cref="PlaceDuellist"/>.</param>
    /// <param name="covers">The places he goes between.</param>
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
        (_duelHitScale, _duelDamageScale) = (hitScale, damageScale);
        _duelCovers = [.. covers];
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
        _duelMoving = false;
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
        guard.Stance = Cuffs;
        _figures.SetArms(guard.Figure, null);
    }

    /// <summary>Let go, he walks to a place and is gone. With no way there he stays where he stands.</summary>
    public void LeaveDuel(Vector3 exit)
    {
        if (_duellist < 0 || !_duelYielded || _duelLeaving || BodyOf(_duellist).IsDown)
        {
            return;
        }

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
            if (!_duelLeaving)
            {
                Halt(index);
                Face(index, player.Feet);
            }
            else if (guard.Path.Done || guard.WishSpeed <= 0f)
            {
                // Out by the way he was given, and not seen again.
                Halt(index);
                body.Absent = true;
            }

            return;
        }

        if (!_duelBegun)
        {
            return;
        }

        // He does not flinch. Any other man hit in a burst is stopped by it, for as long as the burst
        // lasts, and then this is no fight at all. A hit only starts a reaction when some time has gone
        // by since the last (Guards.React.cs): so between his steps that clock reads nothing, and no hit
        // moves him, lames him, or takes the gun out of his hand. While he acts it reads true, since a
        // man just hit shoots worse.
        _duelSinceHit = body.Health < _duelHealth ? 0f : _duelSinceHit + stepSeconds;
        _duelHealth = body.Health;
        guard.SinceReaction = _duelSinceHit;
        StepDuellistFight(index, guard, body, player, stepSeconds, seconds, events);
        guard.SinceReaction = 0f;
    }

    /// <summary>The fight itself: from one place to the next, and a shot whenever he stands with the player in view.</summary>
    private void StepDuellistFight(int index, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
        Sense(index, player, stepSeconds, seconds);
        guard.Notice = 1f;
        guard.HasSpotted = true;
        if (guard.Mind != GuardMind.Spotted)
        {
            SetMind(index, GuardMind.Spotted);
        }

        // He fires whenever he has the player in view, standing or on the run: one aimed round at a time.
        StepDuellistGun(index, guard, body, player, stepSeconds, events);
        if (_duelMoving)
        {
            _duelMoveLeft -= stepSeconds;
            if (guard.Path.Done || guard.WishSpeed <= 0f || _duelMoveLeft <= 0f)
            {
                Halt(index);
                _duelMoving = false;
                _duelStandLeft = _duelStandMin + (_duelStandMax - _duelStandMin) * _random.NextFloat();
            }

            // GoTo lets him face the way he runs; with the player in view he keeps his eyes on them.
            if (guard.SeesPlayer)
            {
                Face(index, player.Feet);
            }

            return;
        }

        Face(index, player.Feet);
        _duelStandLeft -= stepSeconds;
        if (!guard.SeesPlayer)
        {
            // Nothing to fire at from here: he does not wait long.
            _duelStandLeft = MathF.Min(_duelStandLeft, DuelBlindStandSeconds);
        }

        if (_duelStandLeft <= 0f && guard.KneeLeft <= 0f && player.Alive)
        {
            MoveDuellist(index, player);
        }
    }

    /// <summary>
    /// His gun: a round as often as his gap allows while he can see the player, slower and wilder on the
    /// run (<see cref="GuardTuning.MovingHitScale"/>), and a reload when the magazine is out. Each is a
    /// real shot like any guard's (<see cref="Fire"/>), so a pillar stops it.
    /// </summary>
    private void StepDuellistGun(int index, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        int full = guard.Def.Kind == GuardKind.Officer ? PistolRounds : RifleRounds;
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
        _duelShotIn = _duelShotGap * (_duelMoving ? DuelRunningGapScale : 1f) * (0.75f + 0.5f * _random.NextFloat());
        if (--guard.Magazine <= 0)
        {
            guard.ReloadLeft = Tuning.ReloadSeconds;
            events.Add(new SimEvent(SimEventKind.GuardReloading, guard.Figure, body.Position));
        }
    }

    /// <summary>How much longer he waits between shots on the run than standing.</summary>
    public const float DuelRunningGapScale = 1.7f;

    private float _duelShotIn;

    /// <summary>
    /// Sends him to another of his places that is not beside the player. He wants a place he can fire
    /// from, so one with the player in view counts for much more than one without. Most moves are short:
    /// to one of the few that are the least walk away, so he works along a gallery or among the pillars.
    /// Every few moves the walk does not matter, which is how he changes floor or side.
    /// </summary>
    private void MoveDuellist(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        bool far = ++_duelMoves % DuelFarMoveEvery == 0;
        Span<int> best = stackalloc int[DuelNearChoices];
        Span<float> cost = stackalloc float[DuelNearChoices];
        int found = 0;
        for (int i = 0; i < _duelCovers.Length; i++)
        {
            Vector3 place = _duelCovers[i];
            int room = DuelPlaceWillDo(i, body.Position, player.Feet) ? _level.FindRoom(place + Vector3.UnitY * 0.5f, body.Room) : -1;
            if (room < 0 || !_planner.Plan(body.Position, body.Room, place, room, _duelScratch))
            {
                continue;
            }

            // How far it is on foot, which is not how far it is: the gallery opposite is a long way round.
            float walk = 0f;
            Vector3 from = body.Position;
            for (int point = 0; point < _duelScratch.Count; point++)
            {
                walk += Vector3.Distance(from, _duelScratch.Point(point));
                from = _duelScratch.Point(point);
            }

            bool sees = _level.HasLineOfSight(_state, place + Vector3.UnitY * Tuning.EyeHeight, player.Eye, room);
            float worth = (far ? _random.NextFloat() * DuelBlindCountsAs : walk) + (sees ? 0f : DuelBlindCountsAs);
            int at = found < DuelNearChoices ? found++ : (worth < cost[found - 1] ? found - 1 : -1);
            for (; at > 0 && cost[at - 1] > worth; at--)
            {
                (best[at], cost[at]) = (best[at - 1], cost[at - 1]);
            }

            if (at >= 0)
            {
                (best[at], cost[at]) = (i, worth);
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
        for (int tries = 0; tries < count; tries++)
        {
            int next = best[(start + tries) % count];
            if (!GoTo(index, _duelCovers[next], guard.Limping ? Tuning.LimpSpeed : _duelSpeed))
            {
                continue;
            }

            StopFiring(guard);
            guard.Stance = null;
            _duelAt = next;
            _duelMoving = true;
            _duelMoveLeft = DuelMoveMostSeconds;
            return;
        }

        // Nowhere to go just now: he stays, and tries again shortly.
        _duelStandLeft = _duelStandMin;
    }

    /// <summary>How many of his best places a move chooses among, and how often a move is to anywhere at all.</summary>
    public const int DuelNearChoices = 3, DuelFarMoveEvery = 5;

    /// <summary>How many metres of walking a place he cannot see the player from counts as worse than one he can.</summary>
    public const float DuelBlindCountsAs = 60f;

    /// <summary>The share of his moves that are to the best place there is; the rest are to the next best, or the one after.</summary>
    public const float DuelBestShare = 0.6f;

    /// <summary>The longest he stands at a place he cannot see the player from, in seconds.</summary>
    public const float DuelBlindStandSeconds = 0.5f;

    private readonly RoutePath _duelScratch = new();
    private int _duelMoves;

    /// <summary>Whether one of his places is worth going to: not the one he is at, and not beside the player.</summary>
    private bool DuelPlaceWillDo(int place, Vector3 from, Vector3 player) =>
        place != _duelAt && Vector3.Distance(_duelCovers[place], from) >= 1.2f && Vector3.Distance(_duelCovers[place], player) >= DuelKeepOffMetres;

    private static PoseClip BuildCuffs()
    {
        Pose left = new Pose()
            .Turn(BodyPart.Head, pitch: 14f, yaw: 12f)
            .Turn(BodyPart.UpperArmLeft, pitch: 34f, roll: 8f).Turn(BodyPart.LowerArmLeft, pitch: 96f, roll: 26f)
            .Turn(BodyPart.UpperArmRight, pitch: 40f, roll: -22f).Turn(BodyPart.LowerArmRight, pitch: 78f, roll: -44f);
        return new PoseClip("cuffs", 3.6f, loops: true, (0f, left), (1.8f, left.Mirrored()));
    }
}
