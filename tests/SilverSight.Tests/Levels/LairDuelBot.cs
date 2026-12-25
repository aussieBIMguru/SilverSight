using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A player for the duel with Corvane (R34). The usual fighting bot fires at a man's chest and counts
/// him seen when his chest is; Corvane fights from behind a balustrade, with his head and shoulders
/// over it, so this one aims at whatever of him shows: the chest if it does, else the head. It holds
/// its ground and waits for him to show himself, as the usual one was made to here. Its skill is the
/// same record (<see cref="BotSkill"/>), with the same form on the day.
/// </summary>
internal sealed class LairDuelBot
{
    private const float Step = FighterBot.Step, FireWithinDegrees = 1.6f, StrafeEverySeconds = 0.8f;
    private readonly GameSim sim;
    private readonly BotSkill skill;
    private readonly SimRandom _random;
    private readonly Matrix4x4[] _parts = new Matrix4x4[Skeleton.PartCount];
    private readonly int _guard;
    private bool _armed, _seen;
    private float _reactionLeft, _restLeft, _strafeLeft, _strafe = 1f;
    private Vector2 _error;
    private int _burst;

    public LairDuelBot(GameSim sim, BotSkill skill, uint seed, int guard)
    {
        this.sim = sim;
        _guard = guard;
        _random = new SimRandom(seed * 2654435761u + 99u);
        float form = MathF.Exp(skill.GoodAndBadDays * 1.2f * (_random.NextFloat() + _random.NextFloat() - 1f));
        this.skill = skill with { ReactionSeconds = skill.ReactionSeconds * form, AimErrorDegrees = skill.AimErrorDegrees * form, TurnDegreesPerSecond = skill.TurnDegreesPerSecond / form };
    }

    /// <summary>Seconds in which some part of him was in view.</summary>
    public float SeenSeconds { get; private set; }

    /// <summary>The bot's command for this step.</summary>
    public PlayerCommand Next()
    {
        if (!_armed)
        {
            _armed = true;

            // The rifle, if one has been taken up on the way (off a soldier, or from the landing, where
            // one is left for this): across this room it is the better gun than the Krieg that is issued (R35).
            int rifle = sim.Weapons.SlotOf(Arsenal.KoltVarga74.Id);
            return PlayerCommand.Idle with { SelectWeapon = rifle >= 0 ? rifle + 1 : 1 };
        }

        // Out of rounds in this gun: the next one that has any.
        if (sim.Weapons.Current is { Magazine: 0, Reserve: 0 } && sim.Weapons.Phase == WeaponPhase.Ready)
        {
            for (int slot = 0; slot < sim.Weapons.Slots.Count; slot++)
            {
                if (sim.Weapons.Slots[slot] is { Definition.Kind: WeaponKind.Gun } gun && gun.Magazine + gun.Reserve > 0)
                {
                    return PlayerCommand.Idle with { SelectWeapon = slot + 1 };
                }
            }
        }

        GuardState guard = sim.Guards.All[_guard];
        sim.Figures.PlaceParts(guard.Figure, sim.Seconds, _parts);
        Vector3 chest = _parts[(int)BodyPart.Torso].Translation + Vector3.UnitY * 0.25f, head = _parts[(int)BodyPart.Head].Translation + Vector3.UnitY * 0.12f;
        bool chestSeen = sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room), headSeen = sim.Level.HasLineOfSight(sim.State, sim.ViewEye, head, sim.Player.Room);
        bool seen = !sim.Figures.States[guard.Figure].Absent && (chestSeen || headSeen);
        if (seen != _seen)
        {
            _seen = seen;
            _reactionLeft = skill.ReactionSeconds;
            NewError();
        }

        _strafeLeft -= Step;
        if (_strafeLeft <= 0f)
        {
            _strafeLeft = StrafeEverySeconds * (0.6f + 0.8f * _random.NextFloat());
            _strafe = -_strafe;
        }

        if (!seen)
        {
            return PlayerCommand.Idle;
        }

        SeenSeconds += Step;
        _reactionLeft -= Step;
        _restLeft -= Step;
        Vector3 aimAt = skill.HeadShots && headSeen || !chestSeen ? head : chest;
        (float yaw, float pitch, float off) = Towards(aimAt);
        CommandButtons buttons = skill.Aims ? CommandButtons.Aim : CommandButtons.None;
        bool gunReady = sim.Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing && sim.Weapons.Current is { Magazine: > 0 };
        if (_reactionLeft <= 0f && _restLeft <= 0f && gunReady && off < FireWithinDegrees)
        {
            buttons |= CommandButtons.Fire;
            if (skill.BurstShots > 0 && ++_burst >= skill.BurstShots * 6)
            {
                _burst = 0;
                _restLeft = 0.22f;
                NewError();
            }
        }

        return new PlayerCommand(skill.Strafes ? new Vector2(_strafe, 0f) : Vector2.Zero, yaw, pitch, buttons);
    }

    private void NewError() => _error = _random.NextInDisc() * (skill.AimErrorDegrees * MathF.PI / 180f);

    private (float Yaw, float Pitch, float OffDegrees) Towards(Vector3 point)
    {
        Vector3 to = point - sim.ViewEye;
        float wantYaw = MathF.Atan2(-to.X, -to.Z) + _error.X, wantPitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) + _error.Y;
        Vector3 aim = sim.Aim.Direction(sim.Player.Yaw, sim.Player.Pitch);
        float yaw = MathF.IEEERemainder(wantYaw - MathF.Atan2(-aim.X, -aim.Z), MathF.Tau), pitch = wantPitch - MathF.Asin(Math.Clamp(aim.Y, -1f, 1f));
        float most = skill.TurnDegreesPerSecond * MathF.PI / 180f * Step;
        return (Math.Clamp(yaw, -most, most), Math.Clamp(pitch, -most, most), MathF.Sqrt(yaw * yaw + pitch * pitch) * 180f / MathF.PI);
    }
}
