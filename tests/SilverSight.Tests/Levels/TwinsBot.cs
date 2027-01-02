using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// A player for the twins (HOTEL, R70): it takes the vest, drops into the ballroom, shoots while either stands to shoot, backs away from Yin,
/// steps out of Yang's way, and shoots again when they are open. How quick and how true it is comes from the same record as every other bot's.
/// </summary>
internal sealed class TwinsBot
{
    private const float Step = FighterBot.Step, FireWithinDegrees = 2.2f;

    /// <summary>Steps between one pull of the trigger and the next: four a second.</summary>
    private const int TriggerSteps = 15;

    private readonly GameSim _sim;
    private readonly BotSkill _skill;
    private readonly SimRandom _random;
    private readonly Matrix4x4[] _parts = new Matrix4x4[Skeleton.PartCount];
    private readonly Vector3 _vest, _window;
    private Vector2 _error;
    private float _errorLeft, _strafeLeft, _side = 1f, _sinceAct;
    private TwinAct _act;
    private bool _dressed;

    public TwinsBot(GameSim sim, BotSkill skill, uint seed)
    {
        (_sim, _skill) = (sim, skill);
        _random = new SimRandom(seed * 2654435761u + 99u);
        _vest = sim.Level.Def.Items.Single(item => item.Id == TwinsBay.Vest).Position;
        _window = new Vector3(0f, 0f, Ballroom.Depth - 1.2f);
    }

    /// <summary>The bot's command for this step.</summary>
    public PlayerCommand Next()
    {
        Vector3 feet = _sim.Player.Position;
        if (_sim.Twins == TwinsStage.None)
        {
            _dressed |= Flat(_vest - feet).Length() < 0.3f;
            Vector3 to = _dressed ? _window with { Y = feet.Y } : _vest;
            return Command(Flat(to - feet), to + Vector3.UnitY * 1.5f, CommandButtons.None, out _);
        }

        if (!_sim.TwinsFight)
        {
            return PlayerCommand.Idle;
        }

        TwinState twin = _sim.Guards.Twins[_sim.Twins == TwinsStage.YinFights ? 0 : 1];
        FigureState body = _sim.Figures.States[_sim.Guards.All[twin.Guard].Figure];
        _sinceAct = twin.Act == _act ? _sinceAct + Step : 0f;
        _act = twin.Act;
        bool noticed = _sinceAct >= _skill.ReactionSeconds * 0.5f;

        Vector3 away = feet - body.Position;
        Vector2 flat = Flat(away), from = flat.LengthSquared() > 0.01f ? Vector2.Normalize(flat) : Vector2.UnitY;
        Vector2 go = Vector2.Zero;
        switch (twin.Act)
        {
            case TwinAct.Warning or TwinAct.Charging or TwinAct.Striking when !twin.IsYang && noticed:
                go = Clear(feet, from);
                break;
            case TwinAct.Charging when twin.IsYang && noticed:
                Vector2 across = new(-twin.Way.Y, twin.Way.X);
                go = across * (RoomTo(feet, across) >= RoomTo(feet, -across) ? 1f : -1f);
                break;
            case TwinAct.Moving or TwinAct.Aiming or TwinAct.Firing or TwinAct.Evading or TwinAct.Turning:
                _strafeLeft -= Step;
                if (_strafeLeft <= 0f)
                {
                    (_strafeLeft, _side) = (0.5f + _random.NextFloat(), -_side);
                }

                go = Clear(feet, new Vector2(-from.Y, from.X) * _side);
                break;
        }

        _sim.Figures.PlaceParts(_sim.Guards.All[twin.Guard].Figure, _sim.Seconds, _parts);
        Vector3 chest = _parts[(int)BodyPart.Torso].Translation + Vector3.UnitY * 0.2f;
        bool seen = _sim.Level.HasLineOfSight(_sim.State, _sim.ViewEye, chest, _sim.Player.Room);
        bool shoots = seen && noticed && twin.Act is TwinAct.Open or TwinAct.Firing or TwinAct.Aiming or TwinAct.Moving;
        bool ready = _sim.Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Firing && _sim.Weapons.Current is { Magazine: > 0 };
        PlayerCommand command = Command(go, chest, CommandButtons.None, out float off);
        bool fires = shoots && ready && off < FireWithinDegrees && _sim.Tick % TriggerSteps == 0;
        return command with { Buttons = fires ? CommandButtons.Fire : CommandButtons.None };
    }

    private Vector2 Clear(Vector3 feet, Vector2 way) => Clear(_sim, feet, way);

    /// <summary>The way to go to get off in a direction: that one, or one near it with more floor ahead, as anybody glances round for.</summary>
    internal static Vector2 Clear(GameSim sim, Vector3 feet, Vector2 way)
    {
        Vector2 best = way;
        float most = float.MinValue;
        for (int i = 0; i < 16; i++)
        {
            Vector2 turned = Vector2.Transform(way, Matrix3x2.CreateRotation(i * MathF.PI / 8f)), across = new Vector2(-turned.Y, turned.X) * 0.35f;
            float room = MathF.Min(RoomTo(sim, feet, turned), MathF.Min(RoomTo(sim, feet + new Vector3(across.X, 0f, across.Y), turned), RoomTo(sim, feet - new Vector3(across.X, 0f, across.Y), turned)));
            float worth = Vector2.Dot(turned, way) * 3f + room * 0.7f - (room < 1f ? 5f : 0f);
            if (worth > most)
            {
                (most, best) = (worth, turned);
            }
        }

        return best;
    }

    private float RoomTo(Vector3 feet, Vector2 way) => RoomTo(_sim, feet, way);

    private static float RoomTo(GameSim sim, Vector3 feet, Vector2 way) =>
        sim.Level.RayCast(sim.State, feet + Vector3.UnitY * 0.5f, new Vector3(way.X, 0f, way.Y), 6f, sim.Player.Room, out RayHit hit) ? hit.Distance : 6f;

    /// <summary>A way over the ground as the player's own stick would have it.</summary>
    internal static Vector2 Stick(float yaw, Vector2 go)
    {
        (float sin, float cos) = MathF.SinCos(yaw);
        return new Vector2(go.X * cos - go.Y * sin, -go.X * sin - go.Y * cos);
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private PlayerCommand Command(Vector2 go, Vector3 look, CommandButtons buttons, out float off)
    {
        _errorLeft -= Step;
        if (_errorLeft <= 0f)
        {
            _errorLeft = 0.5f;
            _error = _random.NextInDisc() * (_skill.AimErrorDegrees * MathF.PI / 180f);
        }

        Vector3 to = look - _sim.ViewEye, aim = _sim.Aim.Direction(_sim.Player.Yaw, _sim.Player.Pitch);
        float wantYaw = MathF.Atan2(-to.X, -to.Z) + _error.X, wantPitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) + _error.Y;
        float yaw = MathF.IEEERemainder(wantYaw - MathF.Atan2(-aim.X, -aim.Z), MathF.Tau), pitch = wantPitch - MathF.Asin(Math.Clamp(aim.Y, -1f, 1f));
        off = MathF.Sqrt(yaw * yaw + pitch * pitch) * 180f / MathF.PI;
        float most = _skill.TurnDegreesPerSecond * MathF.PI / 180f * Step;

        // The way to go is over the ground; the command's is the player's own.
        Vector2 move = Vector2.Zero;
        if (go.LengthSquared() > 1e-4f)
        {
            move = Stick(_sim.Player.Yaw, Vector2.Normalize(go));
        }

        return new PlayerCommand(move, Math.Clamp(yaw, -most, most), Math.Clamp(pitch, -most, most), buttons);
    }
}
