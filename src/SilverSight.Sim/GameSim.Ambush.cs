using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// One staged moment a mission can have (VIENNA: the quay, the shot, the hat). The player comes near
// someone, or gives them a word they were sent with; a shot from someone else kills them; the one who
// fired stands a moment and goes; and a little later men are called out to look for whoever was standing
// over the body. Nothing in it is aimed at the player, and none of it counts as the player's doing.
public sealed partial class GameSim
{
    /// <summary>How squarely the player must face someone to speak to them: the cosine of the widest angle off.</summary>
    public const float TalkConeCosine = 0.5f;

    private bool _ambushFired, _ambushShot, _ambushSpoken, _ambushToldNoWord;
    private float _ambushSeconds, _ambushWait;
    private int _ambushCalls, _ambushVictim = -2, _ambushShooter = -2;

    /// <summary>True once the mission's staged shot has been fired.</summary>
    public bool AmbushFired => _ambushFired;

    /// <summary>True once the player has given the word to the one who is to be shot.</summary>
    public bool AmbushSpoken => _ambushSpoken;

    /// <summary>What Use would do about the mission's staged moment: give the word, when it can be given.</summary>
    public UsePrompt AmbushPrompt { get; private set; } = UsePrompt.None;

    /// <summary>One step of the mission's staged moment, if it has one. Returns true if it used this step's press of Use.</summary>
    /// <param name="usePressed">True if Use went down this step and nothing nearer has taken it.</param>
    private bool StepAmbush(bool usePressed, float stepSeconds)
    {
        AmbushPrompt = UsePrompt.None;
        if (Level.Def.Mission?.Ambush is not AmbushDef ambush)
        {
            return false;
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
            return false;
        }

        ShooterStrollDef? stroll = ambush.Stroll;
        if (stroll is not null)
        {
            StepShooter(ambush, stroll, shooter, victim, stepSeconds);
        }

        if (!_ambushFired)
        {
            // Until it happens one who does not come on foot is not there to be seen or shot, and nobody
            // in the level has any reason to look at the player twice.
            FigureState target = Figures.States[victim];
            Figures.States[shooter].Absent |= stroll is null;
            Guards.Unsuspecting = true;
            if (!target.IsAlive || (target.KnockedOut && ambush.Word is not null && !_ambushSpoken))
            {
                // The player has done it themselves, or put him past being told anything. No shot; but a body on the quay brings the police all the same.
                _ambushFired = true;
                Guards.Unsuspecting = false;
                return false;
            }

            if (PlayerDead)
            {
                return false;
            }

            float distance = Vector3.Distance(target.Position, Player.Position);
            if (ambush.Word is null)
            {
                if (stroll is null && distance <= ambush.TriggerMetres)
                {
                    FireAmbush(ambush, victim, shooter);
                }

                return false;
            }

            // A word to be given first: he is nobody to you, and you to him, until it is said.
            if (_ambushSpoken)
            {
                _ambushWait += stepSeconds;
                if (stroll is null && _ambushWait >= ambush.ShotAfterSeconds)
                {
                    FireAmbush(ambush, victim, shooter);
                }

                return false;
            }

            if (!Carries(ambush.Word))
            {
                if (distance <= ambush.TriggerMetres && !_ambushToldNoWord && ambush.NoWordMessage.Length > 0)
                {
                    _ambushToldNoWord = true;
                    Messages.Add(ambush.NoWordMessage);
                }

                return false;
            }

            Vector3 to = target.Position - Player.Position;
            to.Y = 0f;
            bool facing = to.LengthSquared() < 0.01f || Vector3.Dot(Vector3.Normalize(to), Spectator.Forward(Player.Yaw, 0f)) >= TalkConeCosine;
            if (distance > ambush.TalkMetres || !facing)
            {
                return false;
            }

            AmbushPrompt = new UsePrompt(ambush.TalkPrompt, 0f, true);
            if (!usePressed)
            {
                return false;
            }

            _ambushSpoken = true;
            AmbushPrompt = UsePrompt.None;
            if (ambush.Reply is string reply)
            {
                Devices.HandOver(reply, target.Position, Events, Messages, ambush.TalkMessage);
            }
            else if (ambush.TalkMessage.Length > 0)
            {
                Messages.Add(ambush.TalkMessage);
            }

            return true;
        }

        _ambushSeconds += stepSeconds;
        if (stroll is null && (!_ambushShot || _ambushSeconds >= ambush.ShooterLeavesSeconds))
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

        return false;
    }

    /// <summary>The shot itself: the one across the way is there to be seen, fires, and the victim falls.</summary>
    private void FireAmbush(AmbushDef ambush, int victim, int shooter)
    {
        FigureState target = Figures.States[victim];
        _ambushFired = true;
        _ambushShot = true;
        Guards.Unsuspecting = false;
        Figures.States[shooter].Absent = false;
        Vector3 from = Figures.States[shooter].Position + Vector3.UnitY * 1.5f, to = target.Position + Vector3.UnitY * 1.3f;
        Vector3 flight = to - from;
        Events.Add(new SimEvent(SimEventKind.GuardFired, -1, from, Detail: 1));
        Events.Add(new SimEvent(SimEventKind.Tracer, -1, from, flight.Length(), Vector3.Normalize(flight), Detail: 1));
        Mission.NoteGuardHit(victim, Tick);

        // Knocked out by the player since he was given the word, he is shot where he lies: left alive, the mission could be neither won nor lost (2 Jan 2027).
        if (!Figures.FinishOff(victim))
        {
            Figures.Hurt(victim, 1000f, Seconds, Events);
        }

        if (ambush.Message.Length > 0)
        {
            Messages.Add(ambush.Message);
        }

        // Everyone in earshot hears a rifle: people take fright, and it is not the player's shot.
        Guards.OnNoise(to, target.Room, ambush.NoiseMetres, gunshot: true, seconds: 0.5f);
    }

    /// <summary>Whether the player carries a quest item by name.</summary>
    private bool Carries(string name)
    {
        IReadOnlyList<string> quest = Devices.Quest;
        for (int i = 0; i < quest.Count; i++)
        {
            if (quest[i] == name)
            {
                return true;
            }
        }

        return false;
    }
}
