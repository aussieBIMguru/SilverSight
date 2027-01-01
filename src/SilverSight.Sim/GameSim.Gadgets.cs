using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// ARCHIVE's gadgets, after Gavin played it (24 Dec 2026). The Clockwork Cricket is thrown at a spot,
// whistles where it lands, chirps for a while and can be picked up and thrown again. The Nightcap puts
// whoever is in front of it to sleep. The Blinker blinds the camera it is pointed at. The last two never
// run out and wind themselves up again (WeaponDefinition.RechargeSeconds). And someone who hands the
// player something when the player comes to them.
public sealed partial class GameSim
{
    /// <summary>Seconds between the cricket coming to rest (and whistling) and its first chirp; how long it chirps; how far it carries. First guesses.</summary>
    public const float LureDelaySeconds = 1.5f;

    /// <inheritdoc cref="LureDelaySeconds"/>
    public const float LureSeconds = 12f;

    /// <inheritdoc cref="LureDelaySeconds"/>
    public const float LureMetres = 16f;

    /// <summary>Seconds between chirps.</summary>
    public const float LureEverySeconds = 1f;

    /// <summary>Seconds a cricket must have lain before it can be picked up: so one thrown at your feet is not back in your hand at once. A first guess.</summary>
    public const float LurePickUpAfterSeconds = 2f;

    /// <summary>How much the cricket is tipped up from where you look when thrown, as a share of the throw.</summary>
    public const float LureLoft = 0.18f;

    /// <summary>How far the Nightcap reaches, in metres, and how far off the line of aim someone may be, as a cosine (about 20°). First guesses.</summary>
    public const float StunMetres = 5f;

    /// <inheritdoc cref="StunMetres"/>
    public const float StunConeCosine = 0.94f;

    /// <summary>How far the Blinker reaches, how far off the line a camera may be as a cosine (about 14°), and how long the camera stays blind. First guesses.</summary>
    public const float BlinkerMetres = 22f;

    /// <inheritdoc cref="BlinkerMetres"/>
    public const float BlinkerConeCosine = 0.97f;

    /// <inheritdoc cref="BlinkerMetres"/>
    public const float BlinkerSeconds = 15f;

    private float _lureClock = -1f;
    private float _lureChirpIn;
    private Vector3 _lureAt;
    private int _lureRoom = -1;
    private bool _lureSent;
    private bool[]? _handedOver;

    /// <summary>Where the cricket lies, once it has come to rest; null while it is in the hand or in the air.</summary>
    public Vector3? LureAt => _lureClock >= 0f ? _lureAt : null;

    /// <summary>True while the cricket is chirping: after its whistle and before it runs down.</summary>
    public bool LureChirping => _lureClock >= LureDelaySeconds && _lureClock <= LureDelaySeconds + LureSeconds;

    /// <summary>The cricket leaves the hand, tipped up a little from where you look.</summary>
    private void ThrowLure()
    {
        if (PlayerDead || Player.Room < 0)
        {
            Weapons.SetUses(Arsenal.Cricket.Id, 1);
            return;
        }

        Vector3 aim = Vector3.Normalize(Aim.Direction(Player.Yaw, Player.Pitch) + Vector3.UnitY * LureLoft);
        Vector3 from = HandAhead(aim, GrenadeHandDrop);
        _thrown.Add(new ThrownThing(WeaponKind.Tool, from, aim * Arsenal.Cricket.ThrowSpeed, Level.FindRoom(from, Player.Room), 0f, false, false, 0f, true));
        Events.Add(new SimEvent(SimEventKind.Thrown, -1, from, Direction: aim, Detail: (int)WeaponKind.Tool));
    }

    /// <summary>
    /// One step of a cricket in the world, once it has flown: where it comes to rest it starts up; lying
    /// there long enough, with the player standing over it, it is back in the hand. Returns true when it
    /// has been taken and should be removed.
    /// </summary>
    private bool StepLureThing(in ThrownThing thing)
    {
        if (!thing.Resting)
        {
            return false;
        }

        if (_lureClock < 0f)
        {
            // Down. A whistle to say it is working, then the chirping.
            _lureAt = thing.Position;
            _lureRoom = thing.Room;
            _lureClock = 0f;
            _lureChirpIn = LureDelaySeconds;
            _lureSent = false;
            Events.Add(new SimEvent(SimEventKind.LureWhistle, -1, _lureAt));
            Guards.OnNoise(_lureAt, _lureRoom, LureMetres, gunshot: false, LureEverySeconds);
            Messages.Add("THE CRICKET IS DOWN");
            return false;
        }

        bool near = !PlayerDead && _lureClock >= LurePickUpAfterSeconds
            && MathF.Abs(thing.Position.Y - Player.Position.Y) < 1.2f
            && Vector2.Distance(new Vector2(thing.Position.X, thing.Position.Z), new Vector2(Player.Position.X, Player.Position.Z)) < KnifePickUpMetres;
        if (!near)
        {
            return false;
        }

        _lureClock = -1f;
        Weapons.SetUses(Arsenal.Cricket.Id, 1);
        Events.Add(new SimEvent(SimEventKind.GunPickedUp, -1, Player.Position, 1f, Detail: Weapons.SlotOf(Arsenal.Cricket.Id)));
        Messages.Add("CRICKET PICKED UP");
        return true;
    }

    /// <summary>One step of the cricket where it lies: silent after its whistle, then chirping, then run down until it is picked up.</summary>
    private void StepLure(float stepSeconds)
    {
        if (_lureClock < 0f)
        {
            return;
        }

        _lureClock += stepSeconds;
        _lureChirpIn -= stepSeconds;
        if (_lureClock > LureDelaySeconds + LureSeconds || _lureChirpIn > 0f)
        {
            return;
        }

        _lureChirpIn = LureEverySeconds;
        Events.Add(new SimEvent(SimEventKind.LureChirp, -1, _lureAt));
        Guards.OnNoise(_lureAt, _lureRoom, LureMetres, gunshot: false, LureEverySeconds);
        if (!_lureSent)
        {
            // Whatever else they make of it, one of them comes to see.
            _lureSent = Guards.SendNearestToLook(_lureAt, _lureRoom);
            LuredGuard = _lureSent ? Guards.LastSentToLook : LuredGuard;
        }
    }

    /// <summary>
    /// The Nightcap is worked: whoever on their feet is nearest the line of aim, within its reach and in
    /// plain sight, goes down asleep, whether or not they saw it coming. With nobody there the use is
    /// given back.
    /// </summary>
    private void UseStun()
    {
        Vector3 eye = ViewEye, aim = Aim.Direction(Player.Yaw, Player.Pitch);
        int eyeRoom = Level.FindRoom(eye, Player.Room), best = -1;
        float bestCosine = StunConeCosine;
        for (int i = 0; i < Figures.States.Count && !PlayerDead; i++)
        {
            FigureState figure = Figures.States[i];
            if (figure.IsDown || figure.Absent)
            {
                continue;
            }

            Vector3 to = Figures.StrikePoint(i) - eye;
            float distance = to.Length();
            if (distance > StunMetres || distance < 0.05f)
            {
                continue;
            }

            float cosine = Vector3.Dot(to / distance, aim);
            if (cosine > bestCosine && Level.HasLineOfSight(State, eye, Figures.StrikePoint(i), eyeRoom))
            {
                bestCosine = cosine;
                best = i;
            }
        }

        if (best < 0)
        {
            Weapons.SetUses(Arsenal.Nightcap.Id, 1);
            Messages.Add("NOBODY IN REACH");
            return;
        }

        Events.Add(new SimEvent(SimEventKind.StunBuzz, best, Figures.StrikePoint(best)));
        Strike(best, certain: true);
        Guards.OnNoise(eye, eyeRoom, Arsenal.Nightcap.NoiseMetres, gunshot: false, LandNoiseSeconds);
        Messages.Add($"NIGHTCAP: READY AGAIN IN {Arsenal.Nightcap.RechargeSeconds:0} SECONDS");
    }

    /// <summary>The Blinker is worked: the camera it is pointed at goes blind for a while. With none there the use is given back.</summary>
    private void UseJammer()
    {
        Vector3 eye = ViewEye;
        if (PlayerDead || !Devices.JamCameraAhead(eye, Aim.Direction(Player.Yaw, Player.Pitch), Level.FindRoom(eye, Player.Room), BlinkerMetres, BlinkerConeCosine, BlinkerSeconds, Events, Messages))
        {
            Weapons.SetUses(Arsenal.Blinker.Id, 1);
            Messages.Add("NO CAMERA IN ITS SIGHT");
            return;
        }

        BlinkerTick = Tick;
    }

    /// <summary>
    /// People who hand the player something: the first time the player stands near one of them, in the
    /// same room and in plain sight, with them alive and not on the floor, they say their line and it is
    /// the player's.
    /// </summary>
    private void StepHandovers()
    {
        HandoverDef[] handovers = Level.Def.Mission?.Handovers ?? [];
        if (handovers.Length == 0 || PlayerDead)
        {
            return;
        }

        _handedOver ??= new bool[handovers.Length];
        if (_thenOf >= 0 && Seconds >= _thenAt)
        {
            // The rest of what they had to say, if they are still there to say it.
            FigureState speaker = Figures.States[_thenFigure];
            if (!speaker.IsDown && !speaker.Absent)
            {
                Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(_thenFigure), handovers[_thenOf].Then, speaker.Position + Vector3.UnitY * 1.2f, Shout: false, Story: true));
            }

            _thenOf = -1;
        }

        for (int h = 0; h < handovers.Length; h++)
        {
            // One that waits on a siege's waves is on offer only while the siege lasts.
            if (_handedOver[h] || handovers[h].AfterWaves > SiegeWavesOut || (handovers[h].AfterWaves > 0 && SiegeOver))
            {
                continue;
            }

            HandoverDef handover = handovers[h];
            for (int i = 0; i < Level.Figures.Count; i++)
            {
                FigureState body = Figures.States[i];
                if (Level.Figures[i].Def.Id != handover.Who || body.IsDown || body.Absent || body.Room != Player.Room
                    || Vector3.Distance(body.Position, Player.Position) > handover.Metres
                    || !Level.HasLineOfSight(State, Player.Eye, Figures.StrikePoint(i), Player.Room))
                {
                    continue;
                }

                _handedOver[h] = true;
                if (handover.Then.Length > 0 && !LastWordToCome)
                {
                    (_thenOf, _thenFigure, _thenAt) = (h, i, Seconds + handover.ThenSeconds);
                }

                Vector3 mouth = body.Position + Vector3.UnitY * 1.2f;
                Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(i), handover.Line, mouth, Shout: false, Story: true));
                if (handover.Card != CardLevel.None)
                {
                    Devices.Give(ItemKind.Card, handover.Card);
                    Events.Add(new SimEvent(SimEventKind.ItemPickedUp, -1, body.Position, Detail: (int)ItemKind.Card));
                    Messages.Add("GIVEN: " + Gear.Devices.NameOf(ItemKind.Card, handover.Card));
                }

                if (handover.Item is string item)
                {
                    Devices.HandOver(item, body.Position, Events, Messages);
                }

                if (handover.Weapon is string gun)
                {
                    // Not carried here: the step hands it to the player's guns, as it does a dead drop.
                    Devices.Give(ItemKind.Weapon, key: gun);
                }
            }
        }
    }

    private int _thenOf = -1, _thenFigure;
    private double _thenAt;

    /// <summary>True while someone who is to have the last word (<see cref="HandoverDef.LastWord"/>) has said their first line and not yet their second.</summary>
    public bool LastWordToCome => CourseClosing || (_thenOf >= 0 && Level.Def.Mission is { } mission && mission.Handovers[_thenOf].LastWord);

    /// <summary>Whether a handover has happened yet, by its place in the mission's list.</summary>
    public bool HandedOver(int index) => _handedOver is not null && index >= 0 && index < _handedOver.Length && _handedOver[index];
}
