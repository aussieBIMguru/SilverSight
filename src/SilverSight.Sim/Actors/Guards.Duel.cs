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
    public const float DuelMoveMostSeconds = 7f;

    /// <summary>How near the player a place may be and still be gone to, in metres.</summary>
    public const float DuelKeepOffMetres = 5f;

    /// <summary>
    /// A beaten man straightening his cuffs: one wrist brought up and the other hand to it, then the
    /// other. A first guess, not yet seen moving.
    /// </summary>
    public static PoseClip Cuffs { get; } = BuildCuffs();

    private int _duellist = -1;
    private Vector3[] _duelCovers = [];
    private float _duelStandMin, _duelStandMax, _duelSpeed, _duelFull, _duelStandLeft, _duelMoveLeft;
    private int _duelAt = -1;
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
    public void BeginDuel(int guard, IReadOnlyList<Vector3> covers, float standMin, float standMax, float speed)
    {
        if (guard != _duellist || _duelBegun)
        {
            return;
        }

        _duelBegun = true;
        _duelCovers = [.. covers];
        (_duelStandMin, _duelStandMax, _duelSpeed) = (standMin, MathF.Max(standMin, standMax), speed);
        GuardState state = _guards[guard];
        state.Wave = 0;
        state.Mind = GuardMind.Post;
        state.Alert = state.HasSpotted = true;
        state.Notice = 1f;
        SetMind(guard, GuardMind.Spotted);
        StartFight(guard);
        _duelStandLeft = standMin;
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

        Sense(index, player, stepSeconds, seconds);
        guard.Notice = 1f;
        guard.HasSpotted = true;
        if (guard.Mind != GuardMind.Spotted)
        {
            SetMind(index, GuardMind.Spotted);
        }

        if (_duelMoving)
        {
            // Between two places he only runs.
            StopFiring(guard);
            _duelMoveLeft -= stepSeconds;
            if (guard.Path.Done || guard.WishSpeed <= 0f || _duelMoveLeft <= 0f)
            {
                Halt(index);
                _duelMoving = false;
                _duelStandLeft = _duelStandMin + (_duelStandMax - _duelStandMin) * _random.NextFloat();
            }

            return;
        }

        Face(index, player.Feet);
        _duelStandLeft -= stepSeconds;
        if (player.Alive && guard.SeesPlayer && guard.Armed)
        {
            // Stood where he is, he fires as anyone does; where he goes next is not his fight's to choose.
            guard.Move = FightMove.Stand;
            guard.MoveLeft = 1f;
            ThinkFight(index, player, stepSeconds, events);
        }
        else
        {
            StopFiring(guard);
            if (guard.ReloadLeft > 0f)
            {
                guard.ReloadLeft -= stepSeconds;
                guard.Magazine = guard.ReloadLeft <= 0f ? (guard.Def.Kind == GuardKind.Officer ? PistolRounds : RifleRounds) : guard.Magazine;
            }
        }

        if (_duelStandLeft <= 0f && guard.BurstLeft == 0 && guard.KneeLeft <= 0f && player.Alive)
        {
            MoveDuellist(index, player);
        }
    }

    /// <summary>
    /// Sends him to another of his places that is not beside the player. Most moves are short: to one of
    /// the nearest few, counting a floor's height as a long way, so he works along a gallery or among the
    /// pillars. Every few moves he goes anywhere at all, which is how he changes floor or side.
    /// </summary>
    private void MoveDuellist(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        bool far = ++_duelMoves % DuelFarMoveEvery == 0;
        Span<int> near = stackalloc int[DuelNearChoices];
        int found = 0;
        if (!far)
        {
            // The nearest few that will do, nearest first.
            Span<float> metres = stackalloc float[DuelNearChoices];
            for (int i = 0; i < _duelCovers.Length; i++)
            {
                if (!DuelPlaceWillDo(i, body.Position, player.Feet))
                {
                    continue;
                }

                Vector3 to = _duelCovers[i] - body.Position;
                float away = MathF.Sqrt(to.X * to.X + to.Z * to.Z) + MathF.Abs(to.Y) * DuelFloorCountsAs;
                int at = found < DuelNearChoices ? found++ : (away < metres[found - 1] ? found - 1 : -1);
                for (; at > 0 && metres[at - 1] > away; at--)
                {
                    (near[at], metres[at]) = (near[at - 1], metres[at - 1]);
                }

                if (at >= 0)
                {
                    (near[at], metres[at]) = (i, away);
                }
            }
        }

        int count = far ? _duelCovers.Length : found;
        int start = count > 0 ? (int)(_random.NextFloat() * count) % count : 0;
        for (int tries = 0; tries < count; tries++)
        {
            int next = far ? (start + tries) % count : near[(start + tries) % count];
            if (!DuelPlaceWillDo(next, body.Position, player.Feet) || !GoTo(index, _duelCovers[next], guard.Limping ? Tuning.LimpSpeed : _duelSpeed))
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

    /// <summary>How many of his nearest places a short move chooses among, and how often a move is to anywhere at all.</summary>
    public const int DuelNearChoices = 3, DuelFarMoveEvery = 5;

    /// <summary>How many metres along the floor one metre of height counts as, when he looks for a place near him.</summary>
    public const float DuelFloorCountsAs = 6f;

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
