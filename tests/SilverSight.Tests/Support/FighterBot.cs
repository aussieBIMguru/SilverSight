using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;

namespace SilverSight.Tests.Support;

/// <summary>How good a fighting bot is.</summary>
/// <param name="Name">What to call it.</param>
/// <param name="ReactionSeconds">Seconds from a target coming into view to the first shot at it.</param>
/// <param name="AimErrorDegrees">How far off its aim wanders.</param>
/// <param name="TurnDegreesPerSecond">How fast it can swing its view.</param>
/// <param name="Strafes">Whether it keeps moving side to side while it fires.</param>
/// <param name="BurstShots">Shots it fires before letting the rifle settle; 0 holds the trigger down.</param>
/// <param name="HeadShots">Whether it aims for the head.</param>
/// <param name="Aims">Whether it uses precision aim, which steadies the gun and slows the feet.</param>
/// <param name="GoodAndBadDays">
/// How much its form varies from one fight to the next: 0 is a machine. People have fights where nothing
/// goes in and fights where everything does, and without that a bot wins all of them or none.
/// </param>
internal sealed record BotSkill(
    string Name, float ReactionSeconds, float AimErrorDegrees, float TurnDegreesPerSecond, bool Strafes, int BurstShots, bool HeadShots,
    bool Aims, float GoodAndBadDays)
{
    /// <summary>An ordinary player: a beat slow, sprays from the hip at the body, stands still.</summary>
    public static BotSkill Average { get; } = new("average", 0.7f, 3.2f, 130f, false, 0, false, false, 0.25f);

    /// <summary>A regular player: quick, aims, fires in short bursts, but plants his feet to do it. Not always on form.</summary>
    public static BotSkill Good { get; } = new("good", 0.4f, 1.6f, 240f, false, 4, false, true, 0.6f);

    /// <summary>As good as a person gets: near-instant, near-exact, one round to the head, every time.</summary>
    public static BotSkill NearPerfect { get; } = new("near-perfect", 0.1f, 0.2f, 720f, true, 1, true, true, 0.1f);

    /// <summary>All three, weakest first.</summary>
    public static IReadOnlyList<BotSkill> All { get; } = [Average, Good, NearPerfect];
}

/// <summary>
/// A player who fights: it picks the nearest guard it can see, swings onto him, and fires the rifle. It finds
/// fights that are unfair by the numbers. It can't tell whether they are fun (R6).
/// </summary>
internal sealed class FighterBot
{
    private readonly GameSim sim;
    private readonly BotSkill skill;

    /// <summary>Creates a bot for one fight. Its form on the day is drawn from its seed.</summary>
    /// <param name="sim">The sim it plays.</param>
    /// <param name="skill">How good it is.</param>
    /// <param name="seed">Its form on the day.</param>
    /// <param name="weapon">The number key of the gun it fights with: the rifle unless told otherwise.</param>
    public FighterBot(GameSim sim, BotSkill skill, uint seed, int weapon = 3)
    {
        this.sim = sim;
        _weapon = weapon;
        _random = new SimRandom(seed * 2654435761u + 99u);

        // Form on the day: both worse and better than usual, by up to about twice at the widest setting.
        float form = MathF.Exp(skill.GoodAndBadDays * 1.2f * (_random.NextFloat() + _random.NextFloat() - 1f));
        this.skill = skill with
        {
            ReactionSeconds = skill.ReactionSeconds * form,
            AimErrorDegrees = skill.AimErrorDegrees * form,
            TurnDegreesPerSecond = skill.TurnDegreesPerSecond / form,
        };
    }

    public const float Step = 1f / 60f;
    private const float StrafeEverySeconds = 0.8f;
    private const float FireWithinDegrees = 1.6f;

    private readonly SimRandom _random;
    private readonly Matrix4x4[] _parts = new Matrix4x4[Skeleton.PartCount];
    private int _target = -1;
    private float _reactionLeft;
    private Vector2 _error;
    private float _strafeLeft;
    private float _strafe = 1f;
    private int _burst;
    private float _restLeft;
    private bool _armed;
    private readonly int _weapon;

    /// <summary>Anybody it is not to shoot at yet, whatever they do.</summary>
    public Func<GuardState, bool>? LeavesAlone { get; init; }

    /// <summary>
    /// If given, it aims afresh when it has fired at the same man for so many seconds, as anybody does who sees their rounds going wide. Without
    /// it an ordinary player misses by the same amount for as long as he stands there. The older missions' numbers were measured without.
    /// </summary>
    public float AimsAfreshSeconds { get; init; } = float.MaxValue;

    private float _sameAimFor;

    /// <summary>True when a guard who could fight is in plain sight at this moment.</summary>
    public bool SeesSomeone => NearestVisible() >= 0;

    /// <summary>How far off the nearest guard in plain sight is, in metres; no number is larger when there is none.</summary>
    public float NearestMetres => NearestVisible() is >= 0 and int nearest ? Vector3.Distance(sim.Figures.States[sim.Guards.All[nearest].Figure].Position, sim.Player.Position) : float.MaxValue;

    /// <summary>True when every guard is down or has his hands up.</summary>
    public bool Won => sim.Guards.All.All(OutOfIt);

    /// <summary>Not someone to fight: down, hands up, held in reserve, following quietly as one of the crowd, or one of the deaf dummies in the drill room.</summary>
    private static bool OutOfIt(GuardState guard) =>
        guard.Def.Dummy || guard.Tailing || guard.Mind is GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve;

    /// <summary>Plays until the fight is won or lost, or time runs out. True for a win.</summary>
    public bool Fight(float atMostSeconds)
    {
        for (int i = 0; i < (int)(atMostSeconds / Step); i++)
        {
            sim.Step(Next(), Step);
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
            if (sim.PlayerDead)
            {
                return false;
            }

            if (Won)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The bot's command for this step.</summary>
    public PlayerCommand Next()
    {
        if (!_armed)
        {
            // Its gun, first thing.
            _armed = true;
            return PlayerCommand.Idle with { SelectWeapon = _weapon };
        }

        int nearest = NearestVisible();
        if (nearest != _target)
        {
            _target = nearest;
            _reactionLeft = skill.ReactionSeconds;
            NewError();
        }

        _strafeLeft -= Step;
        if (_strafeLeft <= 0f)
        {
            _strafeLeft = StrafeEverySeconds * (0.6f + 0.8f * _random.NextFloat());
            _strafe = -_strafe;
        }

        Vector2 move = skill.Strafes ? new Vector2(_strafe, 0f) : Vector2.Zero;
        CommandButtons buttons = skill.Aims && _target >= 0 ? CommandButtons.Aim : CommandButtons.None;
        if (_target < 0)
        {
            // Nobody in sight: go and find the nearest one still standing.
            int hunt = NearestStanding();
            if (hunt < 0)
            {
                return PlayerCommand.Idle;
            }

            (float turn, float tilt, _) = Towards(sim.Figures.States[sim.Guards.All[hunt].Figure].Position + Vector3.UnitY * 1.2f, Vector2.Zero);
            return new PlayerCommand(new Vector2(0f, 1f), turn, tilt, CommandButtons.None);
        }

        _reactionLeft -= Step;
        _restLeft -= Step;

        // Where his head or chest really is at this moment: he may be kneeling, rolling or doubled over.
        sim.Figures.PlaceParts(sim.Guards.All[_target].Figure, sim.Seconds, _parts);
        Vector3 aimAt = skill.HeadShots
            ? _parts[(int)BodyPart.Head].Translation + Vector3.UnitY * 0.14f
            : _parts[(int)BodyPart.Torso].Translation + Vector3.UnitY * 0.25f;
        (float yaw, float pitch, float off) = Towards(aimAt, _error);

        bool gunReady = sim.Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing && sim.Weapons.Current is { Magazine: > 0 };
        if (_reactionLeft <= 0f && _restLeft <= 0f && gunReady && off < FireWithinDegrees)
        {
            buttons |= CommandButtons.Fire;
            _sameAimFor += Step;
            if (_sameAimFor >= AimsAfreshSeconds)
            {
                NewError();
            }

            if (skill.BurstShots > 0 && ++_burst >= skill.BurstShots * 6)
            {
                // About six steps a round at ten rounds a second: let the spread settle, and aim afresh.
                _burst = 0;
                _restLeft = 0.22f;
                NewError();
            }
        }

        return new PlayerCommand(move, yaw, pitch, buttons);
    }

    private void NewError()
    {
        float radians = skill.AimErrorDegrees * MathF.PI / 180f;
        _error = _random.NextInDisc() * radians;
        _sameAimFor = 0f;
    }

    /// <summary>The look needed this step to swing towards a point, no faster than the bot can turn, and how far off it still is.</summary>
    private (float Yaw, float Pitch, float OffDegrees) Towards(Vector3 point, Vector2 error)
    {
        Vector3 to = point - sim.ViewEye;
        float wantYaw = MathF.Atan2(-to.X, -to.Z) + error.X;
        float wantPitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) + error.Y;

        // Measured from where the gun points, which in precision aim is the crosshair, not the view's centre.
        Vector3 aim = sim.Aim.Direction(sim.Player.Yaw, sim.Player.Pitch);
        float yaw = MathF.IEEERemainder(wantYaw - MathF.Atan2(-aim.X, -aim.Z), MathF.Tau);
        float pitch = wantPitch - MathF.Asin(Math.Clamp(aim.Y, -1f, 1f));
        float most = skill.TurnDegreesPerSecond * MathF.PI / 180f * Step;
        float off = MathF.Sqrt(yaw * yaw + pitch * pitch) * 180f / MathF.PI;
        return (Math.Clamp(yaw, -most, most), Math.Clamp(pitch, -most, most), off);
    }

    private int NearestVisible()
    {
        int nearest = -1;
        float best = float.MaxValue;
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            FigureState body = sim.Figures.States[guard.Figure];
            if (OutOfIt(guard) || LeavesAlone?.Invoke(guard) == true)
            {
                continue;
            }

            Vector3 chest = body.Position + Vector3.UnitY * 1.15f;
            float distance = Vector3.DistanceSquared(chest, sim.ViewEye);
            if (distance < best && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, chest, sim.Player.Room))
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }

    private int NearestStanding()
    {
        int nearest = -1;
        float best = float.MaxValue;
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            float distance = Vector3.DistanceSquared(sim.Figures.States[guard.Figure].Position, sim.Player.Position);
            if (!OutOfIt(guard) && distance < best)
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }
}
