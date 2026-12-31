using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What a shooter who comes on foot is doing (<see cref="ShooterStrollDef"/>).</summary>
public enum ShooterStage
{
    /// <summary>Not there yet.</summary>
    Away,
    /// <summary>Walking to and fro, like anybody.</summary>
    Strolling,
    /// <summary>The word is given: going to his mark.</summary>
    ToMark,
    /// <summary>Stopped, turned, the gun up.</summary>
    Aiming,
    /// <summary>He has fired, and the gun comes down.</summary>
    Lowering,
    /// <summary>His hat, to the player.</summary>
    Hat,
    /// <summary>Running for his door.</summary>
    Running,
    /// <summary>Gone.</summary>
    Gone,
}

// The one across the water, seen to come and to go. He used to be there at the shot and not before it: Gavin, 31 Dec 2026, "a
// generic guy just appear out of nowhere".
public sealed partial class GameSim
{
    /// <summary>How fast he turns, in radians a second. A first guess.</summary>
    private const float ShooterTurnSpeed = 5f;

    /// <summary>How near a place he has to be to have come to it, in metres.</summary>
    private const float ShooterArrivesMetres = 0.06f;

    private float _shooterSeconds;
    private bool _shooterGoesBack;

    /// <summary>What the mission's shooter is doing, if he comes on foot.</summary>
    public ShooterStage ShooterStage { get; private set; }

    private void EnterShooterStage(ShooterStage stage)
    {
        ShooterStage = stage;
        _shooterSeconds = 0f;
    }

    /// <summary>One step of a shooter who comes on foot. Call it every step, before and after the shot.</summary>
    private void StepShooter(AmbushDef ambush, ShooterStrollDef stroll, int shooter, int victim, float stepSeconds)
    {
        FigureState body = Figures.States[shooter];
        Figures.RememberPlace(shooter);
        _shooterSeconds += stepSeconds;
        Vector3 mark = Level.Figures[shooter].Def.Position;
        if (_ambushFired && !_ambushShot && ShooterStage is ShooterStage.Strolling or ShooterStage.ToMark or ShooterStage.Aiming)
        {
            // Somebody has done it for him: he does not stay to be asked about it.
            EnterShooterStage(ShooterStage.Running);
        }

        switch (ShooterStage)
        {
            case ShooterStage.Away:
                body.Absent = true;
                if (!_ambushFired && (ambush.Word is null || Carries(ambush.Word)))
                {
                    body.Absent = false;
                    body.Unhurt = true;
                    PutShooter(shooter, stroll.Door, YawTo(stroll.To - stroll.Door));
                    Figures.RememberPlace(shooter);
                    EnterShooterStage(ShooterStage.Strolling);
                }

                break;

            case ShooterStage.Strolling:
                if (WalkShooter(shooter, _shooterGoesBack ? stroll.From : stroll.To, stroll.StrollSpeed, GuardClips.Walk, stepSeconds))
                {
                    _shooterGoesBack = !_shooterGoesBack;
                }

                if (_ambushSpoken || ambush.Word is null)
                {
                    EnterShooterStage(ShooterStage.ToMark);
                }

                break;

            case ShooterStage.ToMark:
                if (WalkShooter(shooter, mark, stroll.StrollSpeed, GuardClips.Walk, stepSeconds) && _ambushWait >= ambush.ShotAfterSeconds)
                {
                    Figures.SetGun(shooter, stroll.Gun);
                    Figures.SetArms(shooter, GuardClips.AimArms);
                    EnterShooterStage(ShooterStage.Aiming);
                }

                break;

            case ShooterStage.Aiming:
                FaceShooter(shooter, Figures.States[victim].Position, stepSeconds);
                if (_shooterSeconds >= stroll.AimSeconds)
                {
                    FireAmbush(ambush, victim, shooter);
                    EnterShooterStage(ShooterStage.Lowering);
                }

                break;

            case ShooterStage.Lowering:
                FaceShooter(shooter, Player.Position, stepSeconds);
                if (_shooterSeconds >= stroll.LowerSeconds)
                {
                    Figures.SetArms(shooter, null);
                    Figures.SetGun(shooter, null);
                    Figures.Play(shooter, StoryClips.TipHat);
                    if (stroll.HatMessage.Length > 0)
                    {
                        Messages.Add(stroll.HatMessage);
                    }

                    EnterShooterStage(ShooterStage.Hat);
                }

                break;

            case ShooterStage.Hat:
                FaceShooter(shooter, Player.Position, stepSeconds);
                if (_shooterSeconds >= StoryClips.TipHat.Length)
                {
                    EnterShooterStage(ShooterStage.Running);
                }

                break;

            case ShooterStage.Running:
                Figures.SetArms(shooter, null);
                Figures.SetGun(shooter, null);
                if (WalkShooter(shooter, stroll.Door, stroll.RunSpeed, GuardClips.Run, stepSeconds))
                {
                    body.Absent = true;
                    EnterShooterStage(ShooterStage.Gone);
                }

                break;
        }
    }

    /// <summary>Takes him a step towards a place, his feet keeping up with the ground. True once he is there, stood still.</summary>
    private bool WalkShooter(int shooter, Vector3 to, float speed, Gait gait, float stepSeconds)
    {
        FigureState body = Figures.States[shooter];
        Vector3 way = to - body.Position;
        way.Y = 0f;
        float left = way.Length();
        if (left <= ShooterArrivesMetres)
        {
            Figures.Play(shooter, Poses.Find("idle"), restart: false);
            return true;
        }

        Figures.Play(shooter, gait.Clip, restart: false);
        Figures.SetClipRate(shooter, speed / gait.StrideMetres * gait.Clip.Length);
        PutShooter(shooter, body.Position + way * (MathF.Min(speed * stepSeconds, left) / left), Turned(body.Yaw, YawTo(way), stepSeconds));
        return false;
    }

    private void FaceShooter(int shooter, Vector3 at, float stepSeconds)
    {
        FigureState body = Figures.States[shooter];
        PutShooter(shooter, body.Position, Turned(body.Yaw, YawTo(at - body.Position), stepSeconds));
    }

    private void PutShooter(int shooter, Vector3 at, float yaw)
    {
        int room = Level.FindRoom(at + Vector3.UnitY, Figures.States[shooter].Room);
        Figures.Place(shooter, at, yaw, room >= 0 ? room : Figures.States[shooter].Room);
    }

    private static float YawTo(Vector3 way) => MathF.Atan2(-way.X, -way.Z);

    private static float Turned(float yaw, float to, float stepSeconds)
    {
        float most = ShooterTurnSpeed * stepSeconds;
        return yaw + Math.Clamp(MathF.IEEERemainder(to - yaw, MathF.Tau), -most, most);
    }
}
