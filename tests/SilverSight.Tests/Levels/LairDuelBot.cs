using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A player for the duel with Corvane (R34). The usual fighting bot fires at a man's chest and counts
/// him seen when his chest is; Corvane fights from behind a balustrade, with his head and shoulders
/// over it, so this one aims at whatever of him shows: the chest if it does, else the head. It holds
/// its ground and waits for him to show himself, as the usual one was made to here. Its skill is the
/// same record (<see cref="BotSkill"/>), with the same form on the day.
/// <para>
/// R36, the fight in rounds: it shoots his house guard too, whoever is nearest and shows, and leaves
/// Corvane alone while he is withdrawn, as the screen tells a player to.
/// </para>
/// </summary>
internal sealed class LairDuelBot
{
    private const float Step = FighterBot.Step, FireWithinDegrees = 1.6f, StrafeEverySeconds = 0.8f;

    /// <summary>Steps between one pull of the trigger and the next with a gun that wants one a round: four a second, an easy pace.</summary>
    private const int TriggerSteps = 15;

    /// <summary>Fewer rounds than this in all its guns and it goes for a dropped one; how far from its stand it will go; how near counts as there.</summary>
    private const int LowRounds = 100;
    private const float FetchMetres = 20f, ThereMetres = 0.35f;
    private readonly RoutePath _path = new();
    private readonly Vector3 _stand;
    private Vector3 _bound;
    private float _replanIn;
    private bool _walks;
    private readonly GameSim sim;
    private readonly BotSkill skill;
    private readonly SimRandom _random;
    private readonly Matrix4x4[] _parts = new Matrix4x4[Skeleton.PartCount];
    private readonly int _guard;
    private bool _armed;
    private int _target = -1;
    private float _reactionLeft, _restLeft, _strafeLeft, _strafe = 1f;
    private Vector2 _error;
    private int _burst;

    public LairDuelBot(GameSim sim, BotSkill skill, uint seed, int guard)
    {
        this.sim = sim;
        _guard = guard;
        _stand = sim.Player.Position;
        _random = new SimRandom(seed * 2654435761u + 99u);
        float form = MathF.Exp(skill.GoodAndBadDays * 1.2f * (_random.NextFloat() + _random.NextFloat() - 1f));
        this.skill = skill with { ReactionSeconds = skill.ReactionSeconds * form, AimErrorDegrees = skill.AimErrorDegrees * form, TurnDegreesPerSecond = skill.TurnDegreesPerSecond / form };
    }

    /// <summary>Seconds in which some part of him, or of one of his house guard, was in view.</summary>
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

        // Whoever of them is nearest and shows any of himself.
        int target = -1;
        float nearest = float.MaxValue;
        Vector3 aimAt = default;
        for (int g = 0; g < sim.Guards.All.Count; g++)
        {
            GuardState guard = sim.Guards.All[g];
            FigureState body = sim.Figures.States[guard.Figure];
            bool him = g == _guard;
            float metres = Vector3.Distance(body.Position, sim.Player.Position);
            if (body.Absent || body.IsDown || metres >= nearest || (him ? sim.Guards.DuellistAway : guard.Mind is GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve))
            {
                continue;
            }

            sim.Figures.PlaceParts(guard.Figure, sim.Seconds, _parts);
            Vector3 chest = _parts[(int)BodyPart.Torso].Translation + Vector3.UnitY * 0.25f, head = _parts[(int)BodyPart.Head].Translation + Vector3.UnitY * 0.12f;
            bool chestSeen = sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room), headSeen = sim.Level.HasLineOfSight(sim.State, sim.ViewEye, head, sim.Player.Room);
            if (chestSeen || headSeen)
            {
                (target, nearest, aimAt) = (g, metres, skill.HeadShots && headSeen || !chestSeen ? head : chest);
            }
        }

        bool seen = target >= 0;
        if (target != _target)
        {
            _target = target;
            _reactionLeft = skill.ReactionSeconds;
            NewError();
        }

        _strafeLeft -= Step;
        if (_strafeLeft <= 0f)
        {
            _strafeLeft = StrafeEverySeconds * (0.6f + 0.8f * _random.NextFloat());
            _strafe = -_strafe;
        }

        // Nobody to shoot at, or nothing to shoot with.
        if (!seen || sim.Weapons.Slots.All(slot => slot.Definition.Kind != WeaponKind.Gun || slot.Magazine + slot.Reserve == 0))
        {
            return Resupply();
        }

        SeenSeconds += Step;
        _reactionLeft -= Step;
        _restLeft -= Step;
        (float yaw, float pitch, float off) = Towards(aimAt);
        CommandButtons buttons = skill.Aims ? CommandButtons.Aim : CommandButtons.None;
        bool gunReady = sim.Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing && sim.Weapons.Current is { Magazine: > 0 };
        if (_reactionLeft <= 0f && _restLeft <= 0f && gunReady && off < FireWithinDegrees)
        {
            // A gun that fires once a pull wants the trigger let go between rounds. (R36: held down, the
            // pistol fired one round and no more, and with the Krieg dry this bot was as good as unarmed.)
            bool pull = sim.Weapons.Current!.Definition.Mode == FireMode.Automatic || sim.Tick % TriggerSteps == 0;
            buttons |= pull ? CommandButtons.Fire : CommandButtons.None;
            if (skill.BurstShots > 0 && ++_burst >= skill.BurstShots * 6)
            {
                _burst = 0;
                _restLeft = 0.22f;
                NewError();
            }
        }

        return new PlayerCommand(skill.Strafes ? new Vector2(_strafe, 0f) : Vector2.Zero, yaw, pitch, buttons);
    }

    /// <summary>
    /// With nobody in view and rounds running low, it walks over to the nearest gun one of them has
    /// dropped on this floor, for what is in it, and then back to where it stood (R36: there were no
    /// helpers to drop any before). Anybody showing himself on the way is dealt with first.
    /// </summary>
    private PlayerCommand Resupply()
    {
        int rounds = 0;
        foreach (WeaponSlot slot in sim.Weapons.Slots)
        {
            rounds += slot is { Definition.Kind: WeaponKind.Gun } gun ? gun.Magazine + gun.Reserve : 0;
        }

        // What one of them has dropped, or the level has left lying (R50: UNDERWORKS leaves two on the player's side of the drop for just this).
        Vector3 feet = sim.Player.Position;
        IEnumerable<Vector3> guns = rounds >= LowRounds ? [] : sim.Guards.LooseGuns.ToArray().AsEnumerable().Where(gun => gun.There).Select(gun => gun.Position)
            .Concat(sim.Level.Def.Items.Where((item, i) => item.Kind == ItemKind.Weapon && !sim.Devices.ItemTaken[i]).Select(item => item.Position))
            .Where(at => MathF.Abs(at.Y - feet.Y) < 1f && Vector3.Distance(at, _stand) < FetchMetres).OrderBy(at => Vector3.Distance(at, _stand));

        _replanIn -= Step;
        if (_replanIn <= 0f || _bound != _stand && !guns.Contains(_bound))
        {
            // The nearest there is a way to: one across a chasm is no use, and it stood wishing for it (R50). Failing any, back to its stand.
            _replanIn = 1f;
            _walks = false;
            foreach (Vector3 to in guns.Append(_stand).ToArray())
            {
                _bound = to;
                _path.Next = 0;
                int room = sim.Level.FindRoom(to + Vector3.UnitY * 0.5f, sim.Player.Room);
                _walks = room >= 0 && Vector2.Distance(new Vector2(to.X, to.Z), new Vector2(feet.X, feet.Z)) > ThereMetres
                    && sim.Guards.Planner.Plan(feet, sim.Player.Room, to, room, _path);
                if (_walks)
                {
                    break;
                }
            }
        }

        while (_walks && !_path.Done && Vector2.Distance(new Vector2(_path.Point(_path.Next).X, _path.Point(_path.Next).Z), new Vector2(feet.X, feet.Z)) < ThereMetres)
        {
            _path.Next++;
        }

        if (!_walks || _path.Done)
        {
            return PlayerCommand.Idle;
        }

        Vector3 point = _path.Point(_path.Next) - feet;
        float most = skill.TurnDegreesPerSecond * MathF.PI / 180f * Step;
        float yaw = MathF.IEEERemainder(MathF.Atan2(-point.X, -point.Z) - sim.Player.Yaw, MathF.Tau);
        return new PlayerCommand(MathF.Abs(yaw) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero, Math.Clamp(yaw, -most, most), Math.Clamp(-sim.Player.Pitch, -most, most), CommandButtons.None);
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
