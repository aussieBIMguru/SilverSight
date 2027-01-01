using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>What a guard with a sword (<see cref="GuardDef.Sword"/>) is doing with it.</summary>
public enum SwordStage
{
    /// <summary>It is put away, and he fights as anybody does.</summary>
    None,
    /// <summary>He has shouted and is running at the player with it out.</summary>
    Charging,
    /// <summary>It is over his head: the time to shoot him, block, or step back.</summary>
    WindingUp,
    /// <summary>It has come down, and he is getting it up again.</summary>
    Recovering,
}

/// <summary>A sword that has just come down, for the sim to settle what it met.</summary>
/// <param name="Guard">Whose.</param>
/// <param name="Damage">What it does to the player, after difficulty.</param>
public readonly record struct GuardSwing(int Guard, float Damage);

// Guards who carry a sword as well as a gun (R62; ACT3 §3). Further off than a few metres they fight as
// anybody does; nearer, they come for you. Any hit that staggers him stops him. Every number is a first guess.
public sealed partial class Guards
{
    /// <summary>How near the player must be, in metres, before he puts up his gun and comes.</summary>
    public const float SwordChargeMetres = 6f;

    /// <summary>How near he gets before he draws back to strike, in metres.</summary>
    public const float SwordStrikeMetres = 1.6f;

    /// <summary>How far the blade reaches when it comes down, in metres: step back out of this and it misses.</summary>
    public const float SwordReachMetres = 2.1f;

    /// <summary>Seconds it is over his head, and the last of them in which he can no longer turn to follow.</summary>
    public const float SwordWindUpSeconds = 0.6f;

    /// <inheritdoc cref="SwordWindUpSeconds"/>
    public const float SwordCommitSeconds = 0.2f;

    /// <summary>Seconds he needs after a swing, and before he will come again after one that was stopped.</summary>
    public const float SwordRecoverSeconds = 0.9f;

    /// <inheritdoc cref="SwordRecoverSeconds"/>
    public const float SwordAgainSeconds = 2f;

    /// <summary>The longest he runs before he thinks better of it, in seconds.</summary>
    public const float SwordChargeSeconds = 4f;

    /// <summary>What it does, before difficulty: about three of a rifle's rounds.</summary>
    public const float SwordDamage = 40f;

    /// <summary>How many may come at once: one to face and one to mind.</summary>
    public const int MostSwords = 2;

    /// <summary>How far off the way he faces it still strikes, as a cosine (about 50°).</summary>
    public const float SwordArcCosine = 0.64f;

    /// <summary>Seconds out of his sight after which he gives a charge up.</summary>
    private const float SwordLosesSeconds = 0.8f;

    /// <summary>Seconds between one look at where the player has got to and the next, as he runs.</summary>
    private const float SwordReplanSeconds = 0.2f;

    /// <summary>The most the floors may differ, in metres, for him to come at all.</summary>
    private const float SwordStepMetres = 1.2f;

    /// <summary>Swords that came down this step, for the sim to settle and then empty.</summary>
    public List<GuardSwing> Swings { get; } = new(2);

    /// <summary>One step of a man with a sword. Returns true while it is his sword he is busy with.</summary>
    private bool ThinkSword(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        if (!guard.Def.Sword)
        {
            return false;
        }

        FigureState body = _figures.States[guard.Figure];
        Vector2 to = new(player.Feet.X - body.Position.X, player.Feet.Z - body.Position.Z);
        float metres = to.Length();
        bool sameFloor = MathF.Abs(player.Feet.Y - body.Position.Y) < SwordStepMetres;
        guard.SwordLeft -= stepSeconds;
        switch (guard.SwordStage)
        {
            case SwordStage.None:
                if (guard.SwordLeft > 0f || guard.ReactionDelay > 0f || !guard.SeesPlayer || !sameFloor || metres > SwordChargeMetres
                    || guard.KneeLeft > 0f || guard.Limping || SwordsOut() >= MostSwords || !GoTo(index, player.Feet, Tuning.RunSpeed))
                {
                    return false;
                }

                StopFiring(guard);
                SetSword(guard, SwordStage.Charging, SwordChargeSeconds);
                guard.ReplanIn = SwordReplanSeconds;
                _figures.SetArms(guard.Figure, GuardClips.SwordCarriedArms);
                Say(index, Pick(GuardLines.Spotted), shout: true);
                events.Add(new SimEvent(SimEventKind.SwordDrawn, guard.Figure, body.Position));
                return true;

            case SwordStage.Charging:
                if (guard.SwordLeft <= 0f || guard.UnseenSeconds > SwordLosesSeconds || !sameFloor)
                {
                    PutSwordAway(index);
                    return false;
                }

                if (metres <= SwordStrikeMetres && guard.SeesPlayer)
                {
                    Halt(index);
                    Face(index, player.Feet);
                    SetSword(guard, SwordStage.WindingUp, SwordWindUpSeconds);
                    _figures.SetArms(guard.Figure, GuardClips.SwordRaisedArms);
                    events.Add(new SimEvent(SimEventKind.SwordRaised, guard.Figure, body.Position, SwordWindUpSeconds));
                    return true;
                }

                if (guard.ReplanIn <= 0f)
                {
                    guard.ReplanIn = SwordReplanSeconds;
                    if (!GoTo(index, player.Feet, Tuning.RunSpeed))
                    {
                        PutSwordAway(index);
                        return false;
                    }
                }

                return true;

            case SwordStage.WindingUp:
                if (guard.SwordLeft > SwordCommitSeconds)
                {
                    Face(index, player.Feet);
                }

                if (guard.SwordLeft <= 0f)
                {
                    SetSword(guard, SwordStage.Recovering, SwordRecoverSeconds);
                    _figures.SetArms(guard.Figure, GuardClips.SwordSwungArms);
                    Swings.Add(new GuardSwing(index, SwordDamage * Tuning.DamageScale));
                    events.Add(new SimEvent(SimEventKind.SwordSwung, guard.Figure, body.Position));
                }

                return true;

            default:
                if (guard.SwordLeft > 0f)
                {
                    return true;
                }

                // Straight at them again if they are still there; if not, his gun.
                PutSwordAway(index);
                guard.SwordLeft = 0f;
                return true;
        }
    }

    /// <summary>Whether a swing would meet somebody at a point: near enough, in front of him, and on his floor.</summary>
    public bool SwingMeets(int index, Vector3 feet)
    {
        FigureState body = _figures.States[_guards[index].Figure];
        Vector2 to = new(feet.X - body.Position.X, feet.Z - body.Position.Z);
        float metres = to.Length();
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        return metres <= SwordReachMetres && MathF.Abs(feet.Y - body.Position.Y) < SwordStepMetres
            && (metres < 0.2f || Vector2.Dot(to / metres, forward) >= SwordArcCosine);
    }

    /// <summary>His blade has met another: he is thrown back on his heels, and open.</summary>
    public void OnSwordBlocked(int index, Vector3 from, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.SinceReaction = Tuning.ReactionLockSeconds;
        if (StartReaction(index, ReactionKind.Struck, -1, events))
        {
            Vector2 push = new(body.Position.X - from.X, body.Position.Z - from.Z);
            guard.Knock += push.LengthSquared() > 1e-6f ? Vector2.Normalize(push) * (Tuning.KnockMetres * 2f) : Vector2.Zero;
        }
    }

    /// <summary>He gives up with his sword, or is made to, and has his gun in his hands again. It is a while before he comes again.</summary>
    private void PutSwordAway(int index)
    {
        GuardState guard = _guards[index];
        if (guard.SwordStage == SwordStage.None)
        {
            return;
        }

        SetSword(guard, SwordStage.None, SwordAgainSeconds);
        Halt(index);
        guard.MoveLeft = 0f;
        CarryGunFor(index);
    }

    private void SetSword(GuardState guard, SwordStage stage, float seconds)
    {
        _figures.States[guard.Figure].SwordOut = stage != SwordStage.None;
        guard.SwordStage = stage;
        guard.SwordLeft = seconds;
    }

    private int SwordsOut()
    {
        int count = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            count += _guards[i].SwordStage != SwordStage.None && !_figures.States[_guards[i].Figure].IsDown ? 1 : 0;
        }

        return count;
    }
}
