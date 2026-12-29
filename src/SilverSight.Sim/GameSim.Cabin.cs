using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where a side door that has been let go has got to (<see cref="BlowoutDef"/>).</summary>
public enum BlowoutStage
{
    /// <summary>Shut, and not let go yet.</summary>
    Shut,
    /// <summary>Let go: about to open.</summary>
    Warned,
    /// <summary>Open, with everything loose on its way out.</summary>
    Open,
    /// <summary>Shut again, for good.</summary>
    Over,
}

// What is different about a fight in an aeroplane (CabinDef; PLANE, R52): the side door that takes whoever is loose, a grenade
// being the end of everybody, a copy that has to be stayed with (StayDef), and being taken at the end of it all (TakenDef).
public sealed partial class GameSim
{
    /// <summary>How near the middle of the hole somebody must come to have gone out of it, in metres.</summary>
    private const float OutMetres = 0.9f;

    /// <summary>How high off the floor somebody is lifted on the way: over the backs of seats.</summary>
    private const float CarriedHigh = 1.35f;

    private float _blowoutFor;
    private int _blowoutRoom = -1, _blowoutProp = -1;
    private bool[]? _uprooted;
    private float _strayedFor;
    private int _strayedTimes;
    private int _takenLine;
    private int _takenSpeaker = -1;

    /// <summary>Where the side door has got to.</summary>
    public BlowoutStage Blowout { get; private set; }

    /// <summary>How hard the air is going out of the side door just now, 0 to 1: for the sound, and for what is loose.</summary>
    public float BlowoutPull => Blowout == BlowoutStage.Open && Level.Def.Mission?.Cabin?.Blowout is BlowoutDef def ? Math.Clamp(_blowoutFor / def.BuildSeconds, 0f, 1f) : 0f;

    /// <summary>How many went out of it.</summary>
    public int BlownOut { get; private set; }

    /// <summary>How many times the player has left a copy that had to be stayed with, and it began again.</summary>
    public int CopyRestarts { get; private set; }

    /// <summary>True once the player has come to where they are taken; and once nothing they press does anything.</summary>
    public bool TakenBegun { get; private set; }

    /// <inheritdoc cref="TakenBegun"/>
    public bool Taken { get; private set; }

    /// <summary>True once it has all been said: the mission's <see cref="ObjectiveKind.Taken"/> is then done.</summary>
    public bool TakenOver { get; private set; }

    /// <summary>Seconds since the player came to where they are taken.</summary>
    public float TakenSeconds { get; private set; }

    private void StepCabin(float stepSeconds)
    {
        StepLosingThePlane(stepSeconds);
        StepStay(stepSeconds);
        StepTaken(stepSeconds);
        if (Level.Def.Mission?.Cabin is { Holders.Length: > 0 } dugIn)
        {
            Guards.TellHolders(SeenPlayer(), !Guards.Frozen && Player.Room >= 0 && Array.IndexOf(dugIn.HoldersWakeIn, Level.Rooms[Player.Room].Def.Id) >= 0);
        }

        if (Level.Def.Mission?.Cabin?.Blowout is BlowoutDef def)
        {
            StepBlowout(def, stepSeconds);
        }
    }

    /// <summary>The pin is out, in a place where that is everybody's business.</summary>
    private void NotePin()
    {
        if (Level.Def.Mission?.Cabin is { ShoutsAtPin: true } cabin)
        {
            Guards.ShoutAtPin(SeenPlayer(), cabin.ShoutMetres);
        }
    }

    private void StepBlowout(BlowoutDef def, float stepSeconds)
    {
        if (Blowout == BlowoutStage.Over)
        {
            return;
        }

        if (Blowout == BlowoutStage.Shut)
        {
            if (Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                return;
            }

            _blowoutRoom = Level.RoomIndex(def.Room);
            _blowoutProp = PropIndex(def.Door);
            _uprooted = new bool[Figures.States.Count];
            (Blowout, _blowoutFor) = (BlowoutStage.Warned, 0f);
            Say(def.Warning, 1);
            return;
        }

        _blowoutFor += stepSeconds;
        if (Blowout == BlowoutStage.Warned)
        {
            if (_blowoutFor >= def.WarnSeconds)
            {
                (Blowout, _blowoutFor) = (BlowoutStage.Open, 0f);
                Say(string.Empty, 2);
            }

            return;
        }

        float slid = MathF.Min(1f, MathF.Min(_blowoutFor, def.OpenSeconds - _blowoutFor) / def.SlideSeconds);
        if (_blowoutProp >= 0)
        {
            State.PropShift[_blowoutProp] = def.Slides * MathF.Max(0f, slid);
        }

        if (_blowoutFor >= def.OpenSeconds)
        {
            Blowout = BlowoutStage.Over;
            Say(def.ShutMessage, 3);

            // Anybody still on the way when it shut is as gone as the rest: nobody is left floating.
            for (int i = 0; i < Figures.States.Count; i++)
            {
                if (_uprooted![i] && !Figures.States[i].Absent)
                {
                    GoesOut(i);
                }
            }

            return;
        }

        float speed = def.PullSpeed * BlowoutPull;
        PullFigures(def, speed, stepSeconds);
        PullPlayer(def, speed, stepSeconds);

        void Say(string message, int detail)
        {
            Events.Add(new SimEvent(SimEventKind.SideDoor, -1, def.Hole + Vector3.UnitY, Detail: detail));
            if (message.Length > 0)
            {
                Messages.Add(message);
            }
        }
    }

    private void PullFigures(BlowoutDef def, float speed, float stepSeconds)
    {
        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            if (body.Absent || (body.Room != _blowoutRoom && !_uprooted![i]))
            {
                continue;
            }

            if (!_uprooted![i])
            {
                _uprooted[i] = true;
                if (Guards.GuardOf(i) is >= 0 and int guard && !body.IsDown)
                {
                    Guards.Uproot(guard);
                }
            }

            // Up off the floor and over the seats, straight for the hole.
            Vector3 to = def.Hole + Vector3.UnitY * 0.5f - body.Position;
            float left = new Vector2(to.X, to.Z).Length();
            if (left < OutMetres)
            {
                GoesOut(i);
                continue;
            }

            float rise = MathF.Min(CarriedHigh, left * 0.6f) + def.Hole.Y - body.Position.Y;
            Vector3 way = new(to.X / left * speed, Math.Clamp(rise * 4f, -3f, 3f), to.Z / left * speed);
            Figures.Place(i, body.Position + way * stepSeconds, body.Yaw + stepSeconds * 3f, _blowoutRoom);
        }
    }

    /// <summary>Somebody has gone out of the door. Not the player's kill: the plane did it.</summary>
    private void GoesOut(int figure)
    {
        FigureState body = Figures.States[figure];
        bool living = !body.IsDown;
        if (living)
        {
            BlownOut++;
            Events.Add(new SimEvent(SimEventKind.FallScream, figure, body.Position));
            KillFigure(figure);
        }

        body.Absent = true;
    }

    private void PullPlayer(BlowoutDef def, float speed, float stepSeconds)
    {
        if (PlayerDead || Player.Room != _blowoutRoom || !InTheOpen(def, Player.Position))
        {
            return;
        }

        Vector2 at = new(Player.Position.X, Player.Position.Z), hole = new(def.Hole.X, def.Hole.Z);
        if (Vector2.Distance(at, hole) < OutMetres)
        {
            KillPlayer(def.TakenOut, Vector3.UnitY, DeathCauses.Fall);
            return;
        }

        // Along the aisle to the door, and then across to it: there are seats in the straight line between.
        Vector2 to = MathF.Abs(hole.X - at.X) > 0.25f ? new Vector2(hole.X - at.X, 0f) : hole - at;
        Player.Nudge(Level, State, Vector2.Normalize(to) * MathF.Min(speed * stepSeconds, to.Length()));
    }

    private static bool InTheOpen(BlowoutDef def, Vector3 at)
    {
        foreach (float[] box in def.Open)
        {
            if (at.X >= box[0] && at.Z >= box[1] && at.X <= box[2] && at.Z <= box[3])
            {
                return true;
            }
        }

        return false;
    }

    private void StepStay(float stepSeconds)
    {
        if (Level.Def.Mission?.Stay is not StayDef def || PlayerDead)
        {
            return;
        }

        for (int i = 0; i < Level.Def.Devices.Count; i++)
        {
            DeviceDef device = Level.Def.Devices[i];
            DeviceStatus status = Devices.Status[i];
            if (device.Id != def.Device)
            {
                continue;
            }

            if (!status.Planted || status.Ready || PlayerIn(def.Room))
            {
                _strayedFor = 0f;
                return;
            }

            // Back to the beginning, and it stays there until the player is with it again.
            float before = _strayedFor;
            _strayedFor += stepSeconds;
            if (_strayedFor < def.GraceSeconds)
            {
                return;
            }

            status.Timer = device.CopySeconds;
            if (before < def.GraceSeconds)
            {
                CopyRestarts++;
                Messages.Add("THE COPY HAS STARTED AGAIN");
                if (def.Radio.Length > 0)
                {
                    SayOnTheAir(def.Radio[Math.Min(_strayedTimes++, def.Radio.Length - 1)]);
                }
            }

            return;
        }
    }

    /// <summary>Seconds a copy that has to be stayed with has run this time; −1 with none running, or nobody with it.</summary>
    private float CopyRunFor(StayDef stay)
    {
        for (int i = 0; i < Level.Def.Devices.Count; i++)
        {
            if (Level.Def.Devices[i].Id == stay.Device)
            {
                DeviceStatus status = Devices.Status[i];
                return status.Planted && !status.Ready && _strayedFor <= 0f ? Level.Def.Devices[i].CopySeconds - status.Timer : -1f;
            }
        }

        return -1f;
    }

    /// <summary>How fast the view is brought round to the front, in degrees a second. A first guess.</summary>
    private const float TakenTurnDegreesPerSecond = 220f;

    /// <summary>How hard they walk to where they are to stand (1 is a run), and how near is there, in metres. First guesses.</summary>
    private const float TakenWalk = 0.5f, TakenThereMetres = 0.12f;

    /// <summary>What the body does once the player has come in to be taken, in place of what they press: walks to the spot, and stands.</summary>
    private PlayerCommand WalkedIn()
    {
        if (Taken || Level.Def.Mission?.Taken is not TakenDef def)
        {
            return PlayerCommand.Idle;
        }

        Vector2 to = def.Stand - new Vector2(Player.Position.X, Player.Position.Z);
        if (to.Length() < TakenThereMetres)
        {
            return PlayerCommand.Idle;
        }

        // Turned from the world's directions to the player's own: right, and ahead.
        to = Vector2.Normalize(to) * TakenWalk;
        (float sin, float cos) = MathF.SinCos(Player.Yaw);
        return PlayerCommand.Idle with { Move = new Vector2(to.X * cos - to.Y * sin, -to.X * sin - to.Y * cos) };
    }

    private void StepTaken(float stepSeconds)
    {
        if (Level.Def.Mission?.Taken is not TakenDef def || TakenOver || PlayerDead)
        {
            return;
        }

        if (_takenSpeaker < 0)
        {
            for (int i = 0; i < Level.Figures.Count; i++)
            {
                _takenSpeaker = Level.Figures[i].Def.Id == def.Speaker ? i : _takenSpeaker;
            }

            // Heard, never seen.
            if (_takenSpeaker >= 0)
            {
                Figures.States[_takenSpeaker].Absent = true;
            }
        }

        if (!TakenBegun)
        {
            if (!PlayerIn(def.Room) || !Mission.OnlyLeft(ObjectiveKind.Taken))
            {
                return;
            }

            TakenBegun = true;
            Events.Add(new SimEvent(SimEventKind.TakenBegan, -1, Player.Position));
        }

        TakenSeconds += stepSeconds;

        // Eyes front from the moment they are in: whoever is behind them is never seen.
        TurnPlayerTo(def.LooksAt, TakenTurnDegreesPerSecond, stepSeconds);

        // Shut as soon as the player is out of the doorway, and not to be opened again.
        int door = Gear.Devices.DoorNear(Level, def.Door, Player.Position.Y);
        if (door >= 0)
        {
            State.DoorLocked[door] = true;
            if (Doors.Phase(door) == DoorPhase.Open)
            {
                Doors.Use(door, Events);
            }
        }

        if (!Taken && TakenSeconds >= def.HoldsSeconds)
        {
            Taken = true;
            Weapons.StartHolstered();
            Guards.EveryoneGivesUp(Events);
            Events.Add(new SimEvent(SimEventKind.TakenHeld, -1, Player.Position));
        }

        while (_takenLine < def.Lines.Length && TakenSeconds >= def.Lines[_takenLine].At)
        {
            // From just behind the player's shoulder, wherever they are looking.
            Vector3 behind = Player.Eye - Player.Forward with { Y = 0f } * 1.2f;
            Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(_takenSpeaker), def.Lines[_takenLine].Text, behind, Shout: false, Story: true));
            _takenLine++;
        }

        TakenOver = TakenSeconds >= def.EndSeconds;
    }
}
