using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Fighters on the player's side (JUNGLE's commandos): how they stand, walk and hold a gun on someone.
// Who they shoot at, and who shoots at them, is the sim's business (GameSim.Allies.cs); here they only
// go where they are sent, by the same rooms, portals and planner as everyone else.
public sealed partial class People
{
    /// <summary>How near where he was sent an ally stops, in metres, and seconds between working out the way afresh.</summary>
    public const float AllyArriveMetres = 1.1f;

    /// <inheritdoc cref="AllyArriveMetres"/>
    public const float AllyReplanSeconds = 1f;

    /// <summary>How near a soldier must be for an ally on his way somewhere to stop and shoot, in metres. A first guess.</summary>
    public const float AllyHaltMetres = 14f;

    /// <summary>True once the allies have been brought in.</summary>
    public bool AlliesIn { get; private set; }

    /// <summary>
    /// Brings the allies in: each appears where the level put him, on his feet, with his gun. They give
    /// way to the player as a freed hostage does, so a gateway full of them is not a wall.
    /// </summary>
    /// <param name="gun">The id of the gun they carry.</param>
    /// <param name="health">What each can take: a figure's usual is <see cref="Figures.FullHealth"/>.</param>
    /// <param name="helmets">True if a round in the head is only as bad as one anywhere else.</param>
    public void BringInAllies(string gun, float health, bool helmets = false)
    {
        if (AlliesIn)
        {
            return;
        }

        AlliesIn = true;
        for (int i = 0; i < _people.Length; i++)
        {
            Person person = _people[i];
            if (person.State != PersonState.Ally)
            {
                continue;
            }

            FigureState body = _figures.States[person.Figure];
            body.Absent = false;
            body.GivesWay = true;
            body.Health = health;
            body.HeadProof = helmets;
            _figures.SetGun(person.Figure, gun);
            _figures.Play(person.Figure, Idle, 0f);
        }
    }

    /// <summary>Sends an ally to a place: he runs there and stands. Somewhere outside the rooms is ignored.</summary>
    public void SendAlly(Person person, Vector3 goal)
    {
        if (Vector3.DistanceSquared(goal, person.AllyGoal) < 0.01f && person.AllyGoalRoom >= 0)
        {
            return;
        }

        int room = _level.FindRoom(goal + Vector3.UnitY * 0.5f, _figures.States[person.Figure].Room);
        if (room >= 0)
        {
            person.AllyGoal = goal;
            person.AllyGoalRoom = room;
            person.ReplanIn = 0f;
        }
    }

    /// <summary>Has an ally stand and keep his gun on a point until a time: he does not walk while he does.</summary>
    public void AimAlly(Person person, Vector3 at, double untilSeconds)
    {
        person.AllyAim = at;
        person.AllyAimUntil = untilSeconds;
    }

    private void StepAlly(Person person, FigureState body, float stepSeconds, double seconds, List<SimEvent> events)
    {
        if (!AlliesIn || body.Absent || person.Led)
        {
            return;
        }

        float gap = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(person.AllyGoal.X, person.AllyGoal.Z));
        bool arrived = person.AllyGoalRoom < 0 || gap < AllyArriveMetres;
        bool aiming = seconds < person.AllyAimUntil;

        // He stops to shoot where he was sent, or at a man near enough to be worth stopping for. Short
        // of his place and at long range he keeps coming, gun up: six men who halt in the trees at the
        // first sight of a soldier two hundred feet off never get through the gate.
        if (aiming && (arrived || Vector3.Distance(person.AllyAim, body.Position) < AllyHaltMetres))
        {
            // Stood, turned to what he is shooting at, gun up.
            Walk(person, body, 0f, stepSeconds, events);
            Vector3 to = person.AllyAim - body.Position;
            if (to.X * to.X + to.Z * to.Z > 1e-4f)
            {
                float turn = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - body.Yaw, MathF.Tau);
                float yaw = body.Yaw + Math.Clamp(turn, -TurnRadiansPerSecond * 2f * stepSeconds, TurnRadiansPerSecond * 2f * stepSeconds);
                _figures.Place(person.Figure, body.Position, yaw, body.Room);
            }

            _figures.SetArms(person.Figure, GuardClips.AimArms);
            return;
        }

        _figures.SetArms(person.Figure, aiming ? GuardClips.AimArms : null);
        if (arrived)
        {
            person.Path.Clear();
            Walk(person, body, 0f, stepSeconds, events);
            if (person.AllyFacing is float facing)
            {
                float turn = MathF.IEEERemainder(facing - body.Yaw, MathF.Tau), most = TurnRadiansPerSecond * stepSeconds;
                _figures.Place(person.Figure, body.Position, body.Yaw + Math.Clamp(turn, -most, most), body.Room);
            }

            return;
        }

        person.ReplanIn -= stepSeconds;
        if (person.ReplanIn <= 0f || person.Path.Done)
        {
            person.ReplanIn = AllyReplanSeconds;
            if (!_planner.Plan(body.Position, body.Room, person.AllyGoal, person.AllyGoalRoom, person.Path))
            {
                person.Path.Clear();
            }
        }

        Walk(person, body, person.AllySpeed, stepSeconds, events);
    }
}
