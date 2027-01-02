using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>A grenade a guard has just thrown, for the sim to put into the world.</summary>
/// <param name="Guard">Who threw it.</param>
/// <param name="From">Where it leaves his hand.</param>
/// <param name="Velocity">How it leaves, in metres a second.</param>
/// <param name="Fuse">Seconds until it goes off.</param>
public readonly record struct GuardThrow(int Guard, Vector3 From, Vector3 Velocity, float Fuse);

// What R9's weapons mean to a guard: the knife, a grenade landing near him, and one of his own.
public sealed partial class Guards
{
    /// <summary>How near a grenade must land for a guard who can see it to run, in metres.</summary>
    public const float GrenadeScareMetres = 8f;

    /// <summary>How far he tries to get from it, in metres, and for how long he thinks of nothing else.</summary>
    public const float GrenadeFleeMetres = 7f;

    /// <inheritdoc cref="GrenadeFleeMetres"/>
    public const float GrenadeFleeSeconds = 2.2f;

    /// <summary>Seconds between a guard's shout and his grenade leaving his hand: your warning.</summary>
    public const float ThrowWarningSeconds = 0.9f;

    /// <summary>The fuse on a guard's grenade from the moment it is thrown, in seconds. Longer than it need be: it is there to move you.</summary>
    public const float GuardFuseSeconds = 2.8f;

    /// <summary>The nearest and furthest a guard will throw, in metres.</summary>
    public const float ThrowNearest = 7f;

    /// <inheritdoc cref="ThrowNearest"/>
    public const float ThrowFurthest = 20f;

    /// <summary>Seconds after any guard's grenade before another may be thrown.</summary>
    public const float ThrowEverySeconds = 14f;

    /// <summary>How long you must have been out of his sight before he thinks of a grenade, in seconds.</summary>
    public const float ThrowAfterUnseen = 1.6f;

    private double _lastThrowAt = -1000;

    /// <summary>Grenades guards threw this step, for the sim to put into the world and then empty.</summary>
    public List<GuardThrow> Throws { get; } = new(2);

    /// <summary>
    /// A blade has reached a figure: a slash, or a thrown knife. Someone who hasn't seen the attacker, or has
    /// his hands up, dies of it without a sound. Someone who has is cut, and fights on.
    /// </summary>
    /// <param name="figure">The figure cut.</param>
    /// <param name="from">Where the attacker stands.</param>
    /// <param name="damage">What it does to someone who saw it coming.</param>
    /// <param name="seconds">Sim time.</param>
    /// <param name="events">Where to report what happens.</param>
    /// <param name="unawareDamage">What it does to someone who didn't: enough to kill, by default.</param>
    /// <returns>True if it killed.</returns>
    public bool OnSlashed(int figure, Vector3 from, float damage, double seconds, List<SimEvent> events, float unawareDamage = 1000f)
    {
        FigureState body = _figures.States[figure];
        if (body.IsDown)
        {
            return false;
        }

        int index = GuardOf(figure);
        if (index < 0)
        {
            return _figures.Hurt(figure, unawareDamage, seconds, events);
        }

        if (TwinStruckByHand(index, events))
        {
            return false;
        }

        GuardState guard = _guards[index];
        Vector2 push = new(body.Position.X - from.X, body.Position.Z - from.Z);
        push = push.LengthSquared() > 1e-6f ? Vector2.Normalize(push) : Vector2.Zero;
        bool unaware = !guard.HasSpotted || guard.Blind || guard.Lost || guard.Mind == GuardMind.HandsUp;
        if (!unaware)
        {
            NoteHurt(index, from);
        }

        if (_figures.Hurt(figure, unaware ? unawareDamage : damage, seconds, events))
        {
            // He folds where he stands. Nobody hears it; the body is there to be found.
            _figures.Play(figure, ReactionClips.DeathCrumple, 0.08f);
            DropGun(index, push, nearby: true, events);
            return true;
        }

        if (unaware)
        {
            NoteHurt(index, from);
        }

        if (StartReaction(index, ReactionKind.Struck, -1, events))
        {
            guard.Knock += push * Tuning.KnockMetres;
        }

        return false;
    }

    /// <summary>
    /// A grenade has landed. Every guard near enough who can see it shouts and runs from it for a couple of
    /// seconds, whatever he was doing; then he knows someone is about.
    /// </summary>
    public void OnGrenade(Vector3 position, int room, List<SimEvent> events)
    {
        bool shouted = false;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (body.IsDown || guard.Senseless || guard.Posed || guard.Mind is GuardMind.Reserve or GuardMind.HandsUp
                || Vector3.Distance(body.Position, position) > GrenadeScareMetres
                || guard.Blind || !_level.HasClearSight(_state, EyeOf(i), position + Vector3.UnitY * 0.15f, body.Room))
            {
                continue;
            }

            if (!shouted)
            {
                Say(i, Pick(GuardLines.GrenadeSeen), shout: true);
                shouted = true;
            }

            EndChat(i);
            guard.Alert = true;
            guard.Notice = MathF.Max(guard.Notice, Suspicious);
            if (!guard.HasSpotted)
            {
                guard.Interest = position;
                guard.InterestRoom = room;
                guard.Searches = true;
            }

            RunFrom(i, position);
        }
    }

    /// <summary>
    /// Sends a guard running from a point: straight away from it if there is a way, else to one side or the
    /// other. If there is nowhere to go he stays and takes his chances.
    /// </summary>
    private void RunFrom(int index, Vector3 danger)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        Vector2 away = new(body.Position.X - danger.X, body.Position.Z - danger.Z);
        away = away.LengthSquared() > 1e-4f ? Vector2.Normalize(away) : new Vector2(MathF.Sin(body.Yaw), MathF.Cos(body.Yaw));
        Vector2 side = new(-away.Y, away.X);
        float speed = guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed;
        for (int attempt = 0; attempt < 4; attempt++)
        {
            Vector2 way = attempt switch
            {
                0 => away,
                1 => Vector2.Normalize(away + side),
                2 => Vector2.Normalize(away - side),
                _ => side,
            };
            float metres = attempt == 0 ? GrenadeFleeMetres : GrenadeFleeMetres * 0.7f;
            Vector3 to = body.Position + new Vector3(way.X, 0f, way.Y) * metres;
            if (_level.FindRoom(to + Vector3.UnitY * 0.5f, body.Room) >= 0 && GoTo(index, to, speed))
            {
                StopFiring(guard);
                guard.FleeLeft = GrenadeFleeSeconds;
                return;
            }
        }
    }

    /// <summary>
    /// While a guard is running from a grenade he does nothing else. Returns true if that is what he is
    /// doing this step.
    /// </summary>
    private bool StepFlee(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        if (guard.FleeLeft <= 0f)
        {
            return false;
        }

        guard.FleeLeft -= stepSeconds;
        if (guard.FleeLeft <= 0f || guard.Path.Done)
        {
            guard.FleeLeft = 0f;
            guard.ReplanIn = 0f;
            guard.MoveLeft = 0f;
        }

        return guard.FleeLeft > 0f;
    }

    /// <summary>Set by the sim while the player is shut in somewhere with nowhere to go (a lift): nobody throws a grenade in.</summary>
    public bool HoldGrenades { get; set; }

    /// <summary>
    /// In a fight, with you out of sight behind something: now and then one soldier shouts and throws a
    /// grenade at where you were last seen, to move you (R9; rarely, and never on the easiest difficulty).
    /// Returns true while he is busy with it.
    /// </summary>
    private bool ThinkAboutGrenade(int index, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.ThrowIn > 0f)
        {
            guard.ThrowIn -= stepSeconds;
            Halt(index);
            Face(index, _lastKnownPlayer);
            if (guard.ThrowIn <= 0f)
            {
                Throw(index, events);
            }

            return true;
        }

        float distance = Vector3.Distance(body.Position, _lastKnownPlayer);
        if (HoldGrenades || guard.Grenades <= 0 || guard.Def.Kind == GuardKind.Officer || !guard.Armed
            || guard.UnseenSeconds < ThrowAfterUnseen || _now - _lastThrowAt < ThrowEverySeconds
            || distance < ThrowNearest || distance > ThrowFurthest || _lastKnownRoom < 0)
        {
            return false;
        }

        // One chance each time the question comes up; the wait between throws keeps it rare.
        _lastThrowAt = _now;
        if (_random.NextFloat() >= Tuning.GrenadeChance)
        {
            return false;
        }

        // Not into a wall at arm's length: the first few metres of the throw must be clear.
        Vector3 hand = body.Position + Vector3.UnitY * 1.5f;
        Vector3 velocity = ThrowVelocity(hand, _lastKnownPlayer);
        if (_level.RayCast(_state, hand, Vector3.Normalize(velocity), 3f, body.Room, out _))
        {
            return false;
        }

        Say(index, Pick(GuardLines.GrenadeOut), shout: true);
        guard.ThrowIn = ThrowWarningSeconds;
        return true;
    }

    /// <summary>How far a lobbed grenade runs on after it lands, in metres: a throw is aimed this much short.</summary>
    public const float LobRollMetres = 3f;

    /// <summary>
    /// The velocity that lobs a grenade from a hand so that it ends up at a point, taking a second or so to
    /// get there. It is aimed a little short, because it bounces and rolls on.
    /// </summary>
    public static Vector3 ThrowVelocity(Vector3 from, Vector3 onto)
    {
        Vector3 to = onto - from;
        Vector2 flat = new(to.X, to.Z);
        float metres = flat.Length();
        if (metres > LobRollMetres * 2f)
        {
            float shorter = (metres - LobRollMetres) / metres;
            to = new Vector3(to.X * shorter, to.Y, to.Z * shorter);
        }

        float flight = Math.Clamp(new Vector2(to.X, to.Z).Length() / 10f, 0.8f, 1.6f);
        return to / flight + Vector3.UnitY * (0.5f * GameSim.ThrownGravity * flight);
    }

    private void Throw(int index, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (body.IsDown || guard.Grenades <= 0)
        {
            return;
        }

        guard.Grenades--;
        Vector3 hand = body.Position + Vector3.UnitY * 1.5f;
        Throws.Add(new GuardThrow(index, hand, ThrowVelocity(hand, _lastKnownPlayer), GuardFuseSeconds));
    }
}
