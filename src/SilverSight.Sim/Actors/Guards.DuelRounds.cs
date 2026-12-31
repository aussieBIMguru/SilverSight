using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// A duel fought in rounds (R36; Gavin, of LAIR: "the battle vs Corvane was a bit too easy/basic, maybe he
// spawns minions then comes out and shoots at you then retreats in a few rounds"). The sim says which
// round it is and when he comes out and goes back (GameSim.DuelRounds.cs); this is the man himself: how
// he walks in ahead of the player before the fight, how he withdraws out of reach by his back ways, how
// he comes out again, and what a hit can and cannot do to him meanwhile.
public sealed partial class Guards
{
    /// <summary>The longest he takes to get out of reach before he tries another way, in seconds.</summary>
    public const float DuelWithdrawMostSeconds = 16f;

    /// <summary>How near one of his back ways counts as there, in metres.</summary>
    public const float DuelAwayMetres = 1.2f;

    private bool _duelEntering, _duelRounds, _duelRoundLost;
    private float _duelFloor;
    private int _duelWayAt = -1;

    /// <summary>True while the duellist is walking in to his first place, before the fight has begun.</summary>
    public bool DuellistEntering => _duelEntering;

    /// <summary>True while the duellist is withdrawing or withdrawn: out of the fight for the moment, and nothing hurts him.</summary>
    public bool DuellistAway => _duelBegun && !_duelYielded && _duelPhase is DuelPhase.Leaving or DuelPhase.Away;

    /// <summary>True once the duellist has lost all that the round in hand can cost him: he should withdraw, and the next begin.</summary>
    public bool DuellistRoundLost => _duelRoundLost;

    /// <summary>All that the duellist can take in the fight, from the first hit to the last.</summary>
    public float DuellistFull => _duelFull;

    /// <summary>
    /// Sends on any man of one wave who has gone back to standing about, having lost the player or
    /// never found them, to where the player is now.
    /// </summary>
    public void PressOnWave(int wave, Vector3 towards, int room)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (guard.Wave == wave && guard.Drop == DropStage.None && guard.Mind is GuardMind.Post or GuardMind.Patrol && !_figures.States[guard.Figure].IsDown)
            {
                Hunt(i, towards, room);
            }
        }
    }

    /// <summary>
    /// The duel is over: whoever is left of one wave of its helpers lays down his gun and puts his hands
    /// up, and stays that way. What becomes of the beaten man is then decided with nobody shooting.
    /// </summary>
    public void WaveGivesUp(int wave, List<SimEvent> events)
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            if (_guards[i].Wave == wave && i != _duellist && GivesUp(i, events))
            {
                _guards[i].GaveUpForGood = true;
                CarryGunFor(i);
            }
        }
    }

    /// <summary>
    /// Before the fight: he walks from where the level put him to a place, in plain view, as anyone
    /// would who got there first. False if there is no way there (he then stays where he is).
    /// </summary>
    /// <param name="guard">Which guard: the one given to <see cref="PlaceDuellist"/>.</param>
    /// <param name="to">Where he walks to.</param>
    /// <param name="speed">How fast, in metres a second.</param>
    public bool EnterDuellist(int guard, Vector3 to, float speed)
    {
        if (guard != _duellist || _duelBegun)
        {
            return false;
        }

        // Out of reserve, or he would not be stepped at all; he still thinks of nothing but his walk.
        GuardState state = _guards[guard];
        state.Mind = GuardMind.Post;
        _duelEntering = GoTo(guard, to, speed);
        return _duelEntering;
    }

    /// <summary>
    /// A round of a fight in rounds begins: from now he can lose no more than brings him down to
    /// <paramref name="left"/> of what he can take, and losing that loses him the round.
    /// </summary>
    public void SetDuelRound(float left)
    {
        if (!_duelRounds && _duellist >= 0)
        {
            // The first round: whatever was put into him as he walked in is forgiven. He was not out.
            _duelHealth = BodyOf(_duellist).Health = _duelFull + DuelReserveHealth;
        }

        _duelRounds = true;
        _duelFloor = DuelReserveHealth + MathF.Max(0f, left);
        _duelRoundLost = false;
    }

    /// <summary>
    /// He withdraws out of reach: to the nearest of his back ways, by a walk that does not cross the
    /// open floor if there is one, and there he is gone once nobody is looking.
    /// </summary>
    public void WithdrawDuellist()
    {
        if (_duellist < 0 || !_duelBegun || _duelYielded)
        {
            return;
        }

        GuardState guard = _guards[_duellist];
        FigureState body = BodyOf(_duellist);
        StopFiring(guard);
        guard.Stance = null;
        _duelDuck = false;
        _duelThen = null;
        _duelPhase = DuelPhase.Leaving;
        _duelMoveLeft = DuelWithdrawMostSeconds;
        float speed = guard.Limping ? Tuning.LimpSpeed : _duelSpeed;

        // Out of sight all the way if he can; if not (caught on the open floor as the fight began), the short way.
        int best = -1;
        float least = float.MaxValue;
        for (int i = 0; i < _duelWays.Length; i++)
        {
            if (DuelHiddenWalk(body.Position, body.Room, _duelWays[i], out float walk) && walk < least)
            {
                (best, least) = (i, walk);
            }
        }

        for (int i = 0; i < _duelWays.Length && best < 0; i++)
        {
            float metres = Vector3.Distance(body.Position, _duelWays[i]);
            if (metres < least)
            {
                (best, least) = (i, metres);
            }
        }

        _duelWayAt = best;
        if (best < 0 || !GoTo(_duellist, _duelWays[best], speed))
        {
            // Nowhere to go: he is out of it where he stands.
            Halt(_duellist);
            _duelPhase = DuelPhase.Away;
        }
    }

    /// <summary>
    /// He comes out again: from any of his back ways that the player is not watching, by chance, and on
    /// to one of his places near it to fire. False if he was not withdrawn.
    /// </summary>
    public bool ComeOutDuellist(in PlayerSeen player)
    {
        if (!DuellistAway)
        {
            return false;
        }

        GuardState guard = _guards[_duellist];
        FigureState body = BodyOf(_duellist);
        if (body.Absent && _duelWays.Length > 0)
        {
            // Any of them that nobody is looking at, by chance: which side he comes from is not to be
            // known. If all are being looked at, the one he went in by.
            int way = -1, first = Math.Min(_duelWays.Length - 1, (int)(_random.NextFloat() * _duelWays.Length));
            for (int i = 0; i < _duelWays.Length && way < 0; i++)
            {
                int at = (first + i) % _duelWays.Length;
                way = _level.HasLineOfSight(_state, player.Eye, _duelWays[at] + Vector3.UnitY * 1.3f, player.Room) ? -1 : at;
            }

            way = way >= 0 ? way : Math.Max(_duelWayAt, 0);
            int room = _level.FindRoom(_duelWays[way] + Vector3.UnitY * 0.5f, body.Room);
            if (room >= 0)
            {
                _figures.Place(guard.Figure, _duelWays[way], body.Yaw, room);
            }
        }

        body.Absent = false;
        _duelHealth = body.Health;
        _duelShotIn = MathF.Max(_duelShotIn, Tuning.ReactionSeconds);
        if (!MoveDuellist(_duellist, player))
        {
            // Nowhere to go just now: he waits where he is a moment, and tries again.
            (_duelPhase, _duelThen, _duelWaitLeft, _duelMoveLeft) = (DuelPhase.Moving, null, DuelWaitSeconds, DuelMoveMostSeconds);
        }

        return true;
    }

    /// <summary>What a withdrawn man does: gets to his back way, and is gone from there once nobody is looking.</summary>
    private void StepDuellistAway(int index, GuardState guard, FigureState body, in PlayerSeen player, float stepSeconds)
    {
        if (_duelPhase == DuelPhase.Leaving)
        {
            _duelMoveLeft -= stepSeconds;
            bool arrived = guard.Path.Done || guard.WishSpeed <= 0f;
            if (!arrived && _duelMoveLeft > 0f)
            {
                return;
            }

            Halt(index);
            if (_duelWayAt >= 0 && Vector3.Distance(body.Position, _duelWays[_duelWayAt]) > DuelAwayMetres)
            {
                // Held up on the way (a body in a doorway, a door): again, by whatever way there is.
                _duelMoveLeft = DuelWithdrawMostSeconds;
                if (GoTo(index, _duelWays[_duelWayAt], guard.Limping ? Tuning.LimpSpeed : _duelSpeed))
                {
                    return;
                }
            }

            _duelPhase = DuelPhase.Away;
        }

        if (!body.Absent)
        {
            body.Absent = !_level.HasLineOfSight(_state, player.Eye, body.Position + Vector3.UnitY * 1.3f, player.Room);
        }
    }
}
