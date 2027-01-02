using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>How something the player has plugged in for somebody on the radio is getting on (<see cref="PlugDef"/>).</summary>
public enum PlugStage
{
    /// <summary>Not plugged in yet, or there is nothing of the kind.</summary>
    Nothing,
    /// <summary>It is running.</summary>
    Running,
    /// <summary>It is in, and the player is too far off.</summary>
    TooFar,
    /// <summary>The player was found, and it was pulled out.</summary>
    Pulled,
    /// <summary>Done.</summary>
    Done,
}

// Something plugged in that has to be left running while the player hides by it (PlugDef; CARRIER, R66).
public sealed partial class GameSim
{
    /// <summary>How near it somebody who has found the player must be to put a stop to it, in metres. A first guess.</summary>
    public const float PlugFoundMetres = 24f;

    /// <summary>How far through it is, 0 to 1, when the patrol comes even if the player is looking at where it comes from. A first guess.</summary>
    private const float PatrolWaitsUntil = 0.5f;

    private int _plugDevice = -2;
    private float _plugWorked;
    private bool _plugPatrolSent, _plugBegun, _plugFarSaid;

    /// <summary>How it is getting on.</summary>
    public PlugStage PlugStage { get; private set; }

    /// <summary>How far through it is, 0 to 1.</summary>
    public float PlugProgress { get; private set; }

    /// <summary>How many times it has been pulled out.</summary>
    public int PlugPulls { get; private set; }

    private void StepPlug(float stepSeconds)
    {
        if (Level.Def.Mission?.Plug is not PlugDef def || PlayerDead || PlugStage == PlugStage.Done)
        {
            return;
        }

        if (_plugDevice == -2)
        {
            _plugDevice = DeviceNamed(def.Device);
        }

        if (_plugDevice < 0 || !Devices.Status[_plugDevice].Opened)
        {
            return;
        }

        Vector3 at = Level.Def.Devices[_plugDevice].Position;
        if (!def.UnderFire && FoundNear(at))
        {
            Devices.Status[_plugDevice].Opened = false;
            PlugStage = PlugStage.Pulled;
            Messages.Add("THEY PULLED IT OUT. LOSE THEM, AND PLUG IT BACK IN");
            SayOnTheAir(def.Pulled.Length > 0 ? def.Pulled[Math.Min(PlugPulls, def.Pulled.Length - 1)] : string.Empty);
            PlugPulls++;
            return;
        }

        if (!_plugBegun)
        {
            _plugBegun = true;
            SayOnTheAir(def.Begins);
        }

        bool near = Vector3.DistanceSquared(at, Player.Position) <= def.Metres * def.Metres && (def.Room is not string inside || (Player.Room >= 0 && Level.Rooms[Player.Room].Def.Id == inside));
        PlugStage = near ? PlugStage.Running : PlugStage.TooFar;
        if (!near)
        {
            if (!_plugFarSaid)
            {
                _plugFarSaid = true;
                SayOnTheAir(def.TooFar);
            }

            return;
        }

        _plugWorked += stepSeconds;
        PlugProgress = Math.Clamp(_plugWorked / MathF.Max(1f, Of(def.Seconds)), 0f, 1f);
        if (!_plugPatrolSent && def.Patrol > 0 && PlugProgress >= def.PatrolAt && (PlugProgress >= PatrolWaitsUntil || !PartyInView(def.Patrol)))
        {
            // Not out of thin air while the player is looking at the place, unless they look at it half the time there is.
            _plugPatrolSent = true;
            Guards.PostUnwarned(def.Patrol);
            SayOnTheAir(def.PatrolComes);
        }

        if (PlugProgress >= 1f)
        {
            PlugStage = PlugStage.Done;
            _heldOutByScene.Add(def.Objective);
        }
    }

    private int DeviceNamed(string id)
    {
        for (int i = 0; i < Level.Def.Devices.Count; i++)
        {
            if (Level.Def.Devices[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Whether somebody near a place is sure of the player, and has them in sight.</summary>
    private bool FoundNear(Vector3 at)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState guard = Guards.All[g];
            if (guard.Def.Unarmed && Guards.AlarmOn)
            {
                // On the floor with his hands over his head: he still sees the player, and pulls nothing out.
                continue;
            }

            if (guard is { SeesPlayer: true, HasSpotted: true, Senseless: false } && guard.Mind is not (GuardMind.HandsUp or GuardMind.Down or GuardMind.Reserve)
                && Vector3.DistanceSquared(Guards.BodyOf(g).Position, at) < PlugFoundMetres * PlugFoundMetres)
            {
                return true;
            }
        }

        return false;
    }
}
