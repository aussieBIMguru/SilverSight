using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Taking a seat (TRAIN; Gavin, 24 Dec 2026: "you can take a seat when guards haven't seen you and they
// can walk by you"). Facing a free seat with nothing in your hands, Use sits you in it. Your view goes to
// the seat; your body stays where it stood, out of the aisle. While you pass for one of the crowd, a man
// who walks by someone sitting has no reason to look twice, however near he comes. Moving, drawing a
// weapon, Use again, or being seen for what you are gets you up.
public sealed partial class GameSim
{
    /// <summary>How near a seat must be to sit in it, in metres, and how squarely you must face it. First guesses.</summary>
    public const float SitReach = 1.6f;

    /// <inheritdoc cref="SitReach"/>
    public const float SitConeCosine = 0.5f;

    /// <summary>How high the eye is above the floor when sat, and the seconds the view takes to get there.</summary>
    public const float SitEyeHeight = 1.15f;

    /// <inheritdoc cref="SitEyeHeight"/>
    public const float SitEaseSeconds = 0.35f;

    /// <summary>How near a seat someone must be for it to count as taken, in metres.</summary>
    public const float SeatTakenMetres = 0.45f;

    /// <summary>How hard the stick must be pushed to get up, 0 to 1.</summary>
    public const float StandUpPush = 0.5f;

    private int[]? _seatRooms;
    private float _seatShare, _seatSeconds;
    private Vector3 _seatEye;

    /// <summary>Which of the level's seats the player is sat in, or −1.</summary>
    public int SeatedAt { get; private set; } = -1;

    /// <summary>True while the player is sat down.</summary>
    public bool PlayerSeated => SeatedAt >= 0;

    /// <summary>What Use would do about a seat: sit in the one ahead, or get up.</summary>
    public UsePrompt SitPrompt { get; private set; } = UsePrompt.None;

    /// <summary>How far the eye is moved by being sat down: from where the body stands to the seat.</summary>
    public Vector3 SeatOffset { get; private set; }

    /// <summary>True when what is in the player's hands would not trouble a fellow passenger: nothing, or the kettle.</summary>
    private bool HandsInnocent => Weapons.Phase == WeaponPhase.Holstered || Weapons.Current?.Definition.Kind == WeaponKind.Tool;

    /// <summary>Holds the body still while sat; a push on the stick or a jump gets the player up instead.</summary>
    private PlayerCommand SeatedCommand(in PlayerCommand acted)
    {
        if (!PlayerSeated)
        {
            return acted;
        }

        if (acted.Move.Length() > StandUpPush || acted.IsHeld(CommandButtons.Jump))
        {
            SeatedAt = -1;
            return acted;
        }

        return acted with { Move = Vector2.Zero, Buttons = acted.Buttons & ~(CommandButtons.Jump | CommandButtons.Crouch) };
    }

    /// <summary>One step of sitting and standing. Returns true if it used this step's press of Use.</summary>
    /// <param name="usePressed">True if Use went down this step and nothing nearer has taken it.</param>
    private bool StepSitting(bool usePressed, float stepSeconds)
    {
        SitPrompt = UsePrompt.None;
        bool took = false;
        if (PlayerSeated)
        {
            if (usePressed || !HandsInnocent || PlayerDead || AnyoneHasSpotted())
            {
                SeatedAt = -1;
                took = usePressed;
            }
            else
            {
                SitPrompt = new UsePrompt("STAND UP", 0f, true);
            }
        }
        else if (!PlayerDead && HandsInnocent && Player.Grounded && SeatAhead() is int seat and >= 0 && !AnyoneHasSpotted())
        {
            SitPrompt = new UsePrompt("SIT DOWN", 0f, true);
            if (usePressed)
            {
                SeatedAt = seat;
                _seatEye = Level.Def.Seats[seat].Position + Vector3.UnitY * SitEyeHeight;
                took = true;
            }
        }

        // The view eases over to the seat and back, so sitting down is a movement and not a cut.
        float change = stepSeconds / SitEaseSeconds;
        _seatShare = PlayerSeated ? MathF.Min(1f, _seatShare + change) : MathF.Max(0f, _seatShare - change);
        float eased = _seatShare * _seatShare * (3f - 2f * _seatShare);
        SeatOffset = _seatShare > 0f ? (_seatEye - Player.Eye) * eased : Vector3.Zero;
        Guards.PlayerSeated = PlayerSeated;

        // A seat where sitting gets you something: sat there long enough, it is handed over.
        bool counts = PlayerSeated && (Level.Def.Seats[SeatedAt].GivesAfter is not string first || Mission.StateOf(first) == Missions.ObjectiveState.Done);
        _seatSeconds = counts ? _seatSeconds + stepSeconds : 0f;
        if (PlayerSeated && Level.Def.Seats[SeatedAt] is { Gives: string given } seatDef && _seatSeconds >= seatDef.GivesSeconds)
        {
            Devices.HandOver(given, seatDef.Position, Events, Messages, seatDef.GivesMessage);
        }

        return took;
    }

    /// <summary>The nearest free seat in the player's room that is within reach and ahead, or −1.</summary>
    private int SeatAhead()
    {
        IReadOnlyList<SeatDef> seats = Level.Def.Seats;
        if (seats.Count == 0 || Player.Room < 0)
        {
            return -1;
        }

        if (_seatRooms is null)
        {
            _seatRooms = new int[seats.Count];
            for (int i = 0; i < seats.Count; i++)
            {
                _seatRooms[i] = Level.RoomIndex(seats[i].Room);
            }
        }

        Vector3 forward = Spectator.Forward(Player.Yaw, 0f);
        int best = -1;
        float nearest = SitReach;
        for (int i = 0; i < seats.Count; i++)
        {
            Vector3 to = seats[i].Position - Player.Position;
            to.Y = 0f;
            float distance = to.Length();
            if (_seatRooms[i] != Player.Room || distance >= nearest || distance < 0.05f || Vector3.Dot(to / distance, forward) < SitConeCosine || SeatTaken(seats[i].Position))
            {
                continue;
            }

            nearest = distance;
            best = i;
        }

        return best;
    }

    private bool SeatTaken(Vector3 seat)
    {
        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState figure = Figures.States[i];
            Vector3 apart = figure.Position - seat;
            if (!figure.Absent && apart.X * apart.X + apart.Z * apart.Z < SeatTakenMetres * SeatTakenMetres && MathF.Abs(apart.Y) < 1f)
            {
                return true;
            }
        }

        return false;
    }

    private bool AnyoneHasSpotted()
    {
        for (int i = 0; i < Guards.All.Count; i++)
        {
            if (Guards.All[i].HasSpotted && !Figures.States[Guards.All[i].Figure].IsDown)
            {
                return true;
            }
        }

        return false;
    }
}
