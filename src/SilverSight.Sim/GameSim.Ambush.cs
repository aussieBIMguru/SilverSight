using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// One staged moment a mission can have (VIENNA: the quay, the shot, the hat). The player comes near
// someone; a shot from someone else kills them; the one who fired stands a moment and goes; and a little
// later men are called out to look for whoever was standing over the body. Nothing in it is aimed at the
// player, and none of it counts as the player's doing.
public sealed partial class GameSim
{
    private bool _ambushFired, _ambushShot;
    private float _ambushSeconds;
    private int _ambushCalls, _ambushVictim = -2, _ambushShooter = -2;

    /// <summary>True once the mission's staged shot has been fired.</summary>
    public bool AmbushFired => _ambushFired;

    /// <summary>One step of the mission's staged moment, if it has one.</summary>
    private void StepAmbush(float stepSeconds)
    {
        if (Level.Def.Mission?.Ambush is not AmbushDef ambush)
        {
            return;
        }

        if (_ambushVictim == -2)
        {
            _ambushVictim = _ambushShooter = -1;
            for (int i = 0; i < Level.Figures.Count; i++)
            {
                _ambushVictim = Level.Figures[i].Def.Id == ambush.Victim ? i : _ambushVictim;
                _ambushShooter = Level.Figures[i].Def.Id == ambush.Shooter ? i : _ambushShooter;
            }
        }

        int victim = _ambushVictim, shooter = _ambushShooter;
        if (victim < 0 || shooter < 0)
        {
            return;
        }

        if (!_ambushFired)
        {
            // Until it happens the one who fires is not there to be seen or shot, and nobody in the
            // level has any reason to look at the player twice.
            FigureState target = Figures.States[victim];
            Figures.States[shooter].Absent = true;
            Guards.Unsuspecting = true;
            if (!target.IsAlive)
            {
                // The player has done it themselves. No shot; but a body on the quay brings the police all the same.
                _ambushFired = true;
                Guards.Unsuspecting = false;
                return;
            }

            if (PlayerDead || Vector3.Distance(target.Position, Player.Position) > ambush.TriggerMetres)
            {
                return;
            }

            _ambushFired = true;
            _ambushShot = true;
            Guards.Unsuspecting = false;
            Figures.States[shooter].Absent = false;
            Vector3 from = Figures.States[shooter].Position + Vector3.UnitY * 1.5f, to = target.Position + Vector3.UnitY * 1.3f;
            Vector3 flight = to - from;
            Events.Add(new SimEvent(SimEventKind.GuardFired, -1, from, Detail: 1));
            Events.Add(new SimEvent(SimEventKind.Tracer, -1, from, flight.Length(), Vector3.Normalize(flight), Detail: 1));
            Mission.NoteGuardHit(victim, Tick);
            Figures.Hurt(victim, 1000f, Seconds, Events);
            if (ambush.Message.Length > 0)
            {
                Messages.Add(ambush.Message);
            }

            // Everyone in earshot hears a rifle: people take fright, and it is not the player's shot.
            Guards.OnNoise(to, target.Room, ambush.NoiseMetres, gunshot: true, seconds: 0.5f);
            return;
        }

        _ambushSeconds += stepSeconds;
        if (!_ambushShot || _ambushSeconds >= ambush.ShooterLeavesSeconds)
        {
            Figures.States[shooter].Absent = true;
        }

        // The men sent to look come out in turns, each from where the level left them.
        while (_ambushCalls < ambush.CallOuts.Length && _ambushSeconds >= ambush.CallOuts[_ambushCalls].AfterSeconds)
        {
            Guards.CallOut(ambush.CallOuts[_ambushCalls].Wave);
            if (_ambushCalls == 0 && ambush.CalledMessage.Length > 0)
            {
                Messages.Add(ambush.CalledMessage);
            }

            _ambushCalls++;
        }
    }
}
