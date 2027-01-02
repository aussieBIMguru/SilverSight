using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where a mission's ride has got to (<see cref="RideDef"/>).</summary>
public enum RideStage
{
    /// <summary>Not begun: the car stands at its platform.</summary>
    Waiting,
    /// <summary>Under way: the doors are shut and the land is going by.</summary>
    Riding,
    /// <summary>Over: the car stands at the far platform and the door ahead is open.</summary>
    Arrived,
}

// A ride in a car that stands still while the land goes by (RideDef; LAIR's monorail across the crater).
public sealed partial class GameSim
{
    private int _rideCar = -2, _rideIn = -1, _rideOut = -1, _rideSpeaker = -1, _rideLine, _rideShots;

    /// <summary>Where the mission's ride has got to. Always <see cref="RideStage.Waiting"/> where there is none.</summary>
    public RideStage Ride { get; private set; }

    /// <summary>Seconds the ride has been under way.</summary>
    public float RideSeconds { get; private set; }

    /// <summary>True once everything the speaker had to say on the ride has been said.</summary>
    public bool RideOfferHeard { get; private set; }

    /// <summary>True if the player fired on the ride before the speaker had finished: the rest was never said.</summary>
    public bool RideShotFired { get; private set; }

    private void StepRide(float stepSeconds)
    {
        if (Level.Def.Mission?.Ride is not RideDef ride)
        {
            return;
        }

        if (_rideCar == -2)
        {
            _rideCar = Level.RoomIndex(ride.Car);
            _rideIn = Devices.DoorNear(Level, ride.InDoor, ride.Y + Devices.WallThingHeight);
            _rideOut = Devices.DoorNear(Level, ride.OutDoor, ride.Y + Devices.WallThingHeight);
            for (int i = 0; i < Level.Figures.Count && ride.Speaker is not null; i++)
            {
                _rideSpeaker = Level.Figures[i].Def.Id == ride.Speaker ? i : _rideSpeaker;
            }

            if (_rideSpeaker >= 0)
            {
                Figures.States[_rideSpeaker].Absent = true;
            }
        }

        if (_rideCar < 0)
        {
            return;
        }

        switch (Ride)
        {
            case RideStage.Waiting:
                // Stood inside with the door shut behind: it goes. Until then the land has not moved at all.
                State.Speed = 0f;
                State.LandTravelled = 0.0;
                if (PlayerDead || Player.Room != _rideCar || (_rideIn >= 0 && State.DoorOpen[_rideIn] > 0f))
                {
                    return;
                }

                Ride = RideStage.Riding;
                RideSeconds = 0f;
                _rideShots = Mission.Stats.Shots;
                if (_rideIn >= 0)
                {
                    State.DoorLocked[_rideIn] = true;
                }

                if (ride.LeavesBehind)
                {
                    LeaveEveryoneBehind();
                }

                Events.Add(new SimEvent(SimEventKind.RideMoved, -1, Player.Position, 1f));
                if (ride.StartMessage.Length > 0)
                {
                    Messages.Add(ride.StartMessage);
                }

                return;

            case RideStage.Riding:
                RideSeconds += stepSeconds;
                float ramp = MathF.Max(ride.RampSeconds, 0.01f);
                float share = Math.Clamp(MathF.Min(RideSeconds, ride.Seconds - RideSeconds) / ramp, 0f, 1f);
                State.Speed = share * share * (3f - 2f * share);
                StepRideTalk(ride, stepSeconds);
                if (RideSeconds < ride.Seconds)
                {
                    return;
                }

                Ride = RideStage.Arrived;
                State.Speed = 0f;
                RideFacing = false;
                if (_rideSpeaker >= 0 && !ride.SpeakerStays)
                {
                    Figures.States[_rideSpeaker].Absent = true;
                }

                if (_rideOut >= 0)
                {
                    State.DoorLocked[_rideOut] = false;
                    if (Doors.Phase(_rideOut) is DoorPhase.Closed or DoorPhase.Closing)
                    {
                        Doors.Use(_rideOut, Events);
                    }
                }

                Events.Add(new SimEvent(SimEventKind.RideMoved, -1, Player.Position, 0f));
                if (ride.ArriveMessage.Length > 0)
                {
                    Messages.Add(ride.ArriveMessage);
                }

                return;

            default:
                State.Speed = 0f;
                return;
        }
    }

    /// <summary>Whoever rides alongside comes into view and says their piece, unless the player fires first.</summary>
    private void StepRideTalk(RideDef ride, float stepSeconds)
    {
        RideFacing = false;
        if (_rideSpeaker < 0)
        {
            return;
        }

        FigureState speaker = Figures.States[_rideSpeaker];
        if (RideSeconds >= ride.SpeakerAtSeconds)
        {
            speaker.Absent = false;
        }

        if (speaker.Absent || speaker.IsDown)
        {
            return;
        }

        Vector3 mouth = speaker.Position + Vector3.UnitY * 1.6f;
        if (!RideShotFired && Mission.Stats.Shots > _rideShots && _rideLine < ride.Lines.Length)
        {
            // A shot is an answer. Nothing more is offered.
            RideShotFired = true;
            _rideLine = ride.Lines.Length;
            if (ride.ShotLine.Length > 0)
            {
                Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(_rideSpeaker), ride.ShotLine, mouth, Shout: false, Story: true));
            }
        }

        while (_rideLine < ride.Lines.Length && RideSeconds >= ride.Lines[_rideLine].At)
        {
            Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(_rideSpeaker), ride.Lines[_rideLine].Text, mouth, Shout: false, Story: true));
            _rideSaidUntil = RideSeconds + RideDef.SaidInSeconds(ride.Lines[_rideLine].Text);
            _rideTurnLeft = RideTurnSeconds;
            _rideLine++;
            RideOfferHeard = _rideLine == ride.Lines.Length;
        }

        // While he is speaking the player is turned to him, and held near him (R36): they may look a
        // little either way, and may draw and fire, since a shot is an answer. After a shot, nothing holds them.
        RideFacing = ride.FacesSpeaker && !RideShotFired && !PlayerDead && RideSeconds < _rideSaidUntil;
        if (RideFacing)
        {
            // As each line begins, all the way round to him; and then the player has their little either way.
            // (With the slack from the first they were left with him at the edge of the view.)
            bool turning = _rideTurnLeft > 0f;
            _rideTurnLeft -= stepSeconds;
            TurnPlayerTo(speaker.Position + Vector3.UnitY * RideFaceHeight, ride.FaceDegreesPerSecond, stepSeconds,
                turning ? 0f : ride.FaceFreeDegrees, turning ? 0f : ride.FaceFreePitchDegrees);
        }
    }

    /// <summary>How long the player is turned squarely to a speaker as a line begins, in seconds, before the slack: enough to come right round at the usual rate. A first guess.</summary>
    public const float RideTurnSeconds = 1.6f;

    private float _rideTurnLeft;

    /// <summary>How far above a speaker's feet the player is turned to look, in metres: his face.</summary>
    public const float RideFaceHeight = 1.6f;

    private float _rideSaidUntil;

    /// <summary>True while the player's view is being held near whoever speaks on the ride (<see cref="RideDef.FacesSpeaker"/>).</summary>
    public bool RideFacing { get; private set; }

    /// <summary>Everyone on duty who is not in the car is out of the mission: the car has left them.</summary>
    /// <param name="aboveY">Only those whose feet are higher than this: the cradle leaves behind whoever is above it (<see cref="CradleDef"/>).</param>
    private void LeaveEveryoneBehind(float aboveY = float.NegativeInfinity)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState guard = Guards.All[g];
            FigureState body = Figures.States[guard.Figure];
            if (!body.IsDown && !body.Absent && guard.Mind != GuardMind.Reserve && body.Room != _rideCar && body.Position.Y > aboveY)
            {
                Guards.CarryAway(g);

                // Out of a car nobody sees them again. From an open cradle the player would, stood at a window like a statue.
                body.Absent |= !float.IsNegativeInfinity(aboveY);
            }
        }
    }
}
