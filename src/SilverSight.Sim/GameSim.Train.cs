using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What TRAIN brought (R16): steam from the Travelling Kettle, carriages uncoupled and left behind, land
// that goes by and bars over the line that sweep the roofs, and a brake that stops it all.
public sealed partial class GameSim
{
    /// <summary>Seconds a carriage stays full of steam, and how far from where it was let off it spreads, in metres. First guesses.</summary>
    public const float SteamSeconds = 25f;

    /// <inheritdoc cref="SteamSeconds"/>
    public const float SteamMetres = 11f;

    /// <summary>How far the kettle's hiss carries to a guard's ears, in metres.</summary>
    public const float KettleNoiseMetres = 6f;

    /// <summary>Seconds a braked train takes to stop; and how fast what was left behind falls away, in metres a second squared, up to the train's own speed.</summary>
    public const float BrakeSeconds = 7f;

    /// <inheritdoc cref="BrakeSeconds"/>
    public const float LeftBehindAcceleration = 1.6f;

    /// <summary>How far off an overhead bar is when you are warned of it, in metres. About a second and a half at full speed.</summary>
    public const float BarWarnMetres = 36f;

    /// <summary>How far off a bar is when a man on a roof gets down for it, in metres, and how long he stays down.</summary>
    public const float BarDuckMetres = 16f;

    /// <inheritdoc cref="BarDuckMetres"/>
    public const float BarDuckSeconds = 1.3f;

    private CommandButtons _previousKettle;
    private int _uncouplings;
    private float _leftBehindSpeed;
    private double _landBefore;
    private int _barWarned = -1;

    /// <summary>
    /// One step of everything a moving level does. The Gadget button, or the trigger with the kettle in
    /// hand, lets off steam. Anyone aboard a carriage that has been uncoupled goes with it, and it falls
    /// away behind. The land goes by, slower once the brake is on; and a bar over the line strikes whoever
    /// is standing tall on a roof as it passes.
    /// </summary>
    private void StepSteamAndCouplings(in PlayerCommand input, float stepSeconds)
    {
        for (int i = 0; i < State.Steam.Length; i++)
        {
            State.Steam[i] = MathF.Max(0f, State.Steam[i] - stepSeconds);
            State.Smoke[i] = MathF.Max(0f, State.Smoke[i] - stepSeconds);
        }

        bool pressed = input.IsHeld(CommandButtons.Gadget) && (_previousKettle & CommandButtons.Gadget) == 0;
        _previousKettle = input.Buttons;
        if (pressed)
        {
            UseKettle();
        }

        // The kettle in the hand shows what the kettle holds: a tap fills it, a use empties it.
        Weapons.SetUses(Arsenal.Kettle.Id, Devices.KettleFull ? 1 : 0);

        if (Devices.Uncouplings != _uncouplings)
        {
            _uncouplings = Devices.Uncouplings;

            // What was let go is there to be seen from this moment, even on a train that has stopped
            // and will not leave it behind; and a coupling dropping is not quiet.
            State.LeftBehindMetres = MathF.Max(State.LeftBehindMetres, 0.01f);
            Guards.OnNoise(Player.Position, Player.Room, ClankNoiseMetres, gunshot: false, seconds: ClankNoticeSeconds);
            for (int i = 0; i < Figures.States.Count; i++)
            {
                FigureState figure = Figures.States[i];
                if (figure.Room >= 0 && State.RoomGone[figure.Room] && !figure.CarriedAway)
                {
                    // Whoever could be seen aboard is still seen, riding away; everyone aboard is out of it.
                    figure.CarriedAway = !figure.Absent;
                    figure.Absent = true;
                    if (Guards.GuardOf(i) is >= 0 and int guard)
                    {
                        Guards.CarryAway(guard);
                    }
                }
            }
        }

        // A coupling that would carry off something still wanted says so once before it goes.
        Devices.CouplingCaution = _uncouplings == 0 && Mission.WantsSomethingAboard(this) ? "SOMETHING YOU STILL NEED IS BACK THERE: PULL AGAIN TO DROP IT" : string.Empty;

        if (Level.Def.Passing is not PassingDef passing)
        {
            return;
        }

        // The brake brings it down evenly to a stop, and everyone near hears it go on.
        if (Devices.BrakePulled)
        {
            if (!_brakeHeard)
            {
                _brakeHeard = true;
                Guards.OnNoise(Player.Position, Player.Room, ClankNoiseMetres, gunshot: false, seconds: ClankNoticeSeconds);
            }

            State.Speed = MathF.Max(0f, State.Speed - stepSeconds / BrakeSeconds);
            StepBrakeDoor();
        }

        _landBefore = State.LandTravelled;
        State.LandTravelled += passing.Speed * State.Speed * stepSeconds;

        // What was let go keeps rolling but drops back, faster and faster, until it is going by with the land.
        if (_uncouplings > 0)
        {
            _leftBehindSpeed = MathF.Min(passing.Speed, _leftBehindSpeed + LeftBehindAcceleration * stepSeconds);
            State.LeftBehindMetres += _leftBehindSpeed * State.Speed * stepSeconds;

            // Dropped at a stand it still rolls back a few metres on the slack and stops, so the gap is seen.
            if (State.LeftBehindMetres < StandRollMetres)
            {
                State.LeftBehindMetres = MathF.Min(StandRollMetres, State.LeftBehindMetres + StandRollSpeed * stepSeconds);
            }
        }

        StepBars(passing);
    }

    /// <summary>How far a coupling dropping or a brake going on is heard, in metres.</summary>
    public const float ClankNoiseMetres = 18f;

    /// <summary>
    /// How much of a noise that is, in seconds of footsteps: enough that whoever hears it is suspicious
    /// and comes to look. At 0.6 the soldier sat two metres from the lever stayed in his seat.
    /// </summary>
    public const float ClankNoticeSeconds = 3f;

    /// <summary>How far, and how fast, what was uncoupled rolls back when the train is standing. Metres, metres a second.</summary>
    public const float StandRollMetres = 7f;

    /// <inheritdoc cref="StandRollMetres"/>
    public const float StandRollSpeed = 1.1f;

    private bool _brakeHeard, _brakeDoorOpen, _brakeToldLeft;

    /// <summary>
    /// The door the brake lets you out by opens only when the train has stopped and nothing is left to
    /// do aboard: stepping down into the snow with the rear still coupled on left no way back and no
    /// way to finish (first review, 24 Dec 2026). Until then it says what is left.
    /// </summary>
    private void StepBrakeDoor()
    {
        int door = Devices.BrakeDoor;
        if (door < 0 || _brakeDoorOpen)
        {
            return;
        }

        int left = Mission.RemainingBeforeLeaving;
        if (left > 0)
        {
            if (!_brakeToldLeft && State.Speed <= 0f)
            {
                _brakeToldLeft = true;
                Messages.Add(Mission.CanBeCompleted ? $"THE DOOR STAYS SHUT: {left} STILL TO DO" : "THE MISSION HAS FAILED");
            }

            return;
        }

        if (State.Speed <= 0f)
        {
            _brakeDoorOpen = true;
            State.DoorLocked[door] = false;
            Messages.Add("STOPPED: THE SIDE DOOR IS UNLOCKED");
        }
    }

    /// <summary>Empties the kettle where the player stands, if there is one and anything in it.</summary>
    private void UseKettle()
    {
        if (PlayerDead || Player.Room < 0 || !Devices.EmptyKettle())
        {
            return;
        }

        KettleUsed = true;
        LetOffSteam(Player.Room, Player.Position);
        Messages.Add("STEAM");
        Guards.OnNoise(Player.Position, Player.Room, KettleNoiseMetres, gunshot: false, seconds: 0.5f);
    }

    /// <summary>
    /// The bars over the line. Each comes from ahead at the land's speed; anyone whose head is above its
    /// underside when it reaches them is struck. A warning is given while it is still coming.
    /// </summary>
    private void StepBars(PassingDef passing)
    {
        float top = Player.Position.Y + Player.Height;
        bool exposed = !PlayerDead && Player.Room >= 0 && Level.Rooms[Player.Room].Def.OpenSky && Player.Position.Y + Player.Tuning.StandHeight > passing.BarClearY;
        if (!exposed)
        {
            _barWarned = -1;
        }

        // The men on the roofs know the line: each goes down on a knee as a bar reaches him.
        for (int g = 0; g < Guards.All.Count; g++)
        {
            FigureState body = Figures.States[Guards.All[g].Figure];
            if (body.Absent || body.Room < 0 || !Level.Rooms[body.Room].Def.OpenSky || body.Position.Y + Player.Tuning.StandHeight <= passing.BarClearY)
            {
                continue;
            }

            for (int i = 0; i < passing.Bars.Length; i++)
            {
                float ahead = body.Position.X - passing.Where(passing.Bars[i], State.LandTravelled);
                if (ahead > 0f && ahead < BarDuckMetres)
                {
                    Guards.Duck(g, BarDuckSeconds);
                }
            }
        }

        for (int i = 0; i < passing.Bars.Length && exposed; i++)
        {
            float before = passing.Where(passing.Bars[i], _landBefore), now = passing.Where(passing.Bars[i], State.LandTravelled);
            float ahead = Player.Position.X - now;
            if (ahead > 0f && ahead < BarWarnMetres && _barWarned != i && top > passing.BarClearY)
            {
                _barWarned = i;
                Messages.Add("GANTRY AHEAD: GET DOWN");
            }

            // It crossed where the player is during this step (and didn't just come round again).
            if (before < Player.Position.X && now >= Player.Position.X && now - before < passing.Span / 2f)
            {
                _barWarned = -1;
                if (top > passing.BarClearY)
                {
                    HurtPlayer(passing.BarDamage, -Vector3.UnitX, new Vector3(Player.Position.X, passing.BarClearY, Player.Position.Z), cause: DeathCauses.Gantry);
                    Messages.Add("STRUCK BY A GANTRY");
                }
            }
        }
    }

    /// <summary>Fills a room with steam, and every room joined to it by an open way within reach.</summary>
    private void LetOffSteam(int room, Vector3 from)
    {
        Span<int> queue = stackalloc int[32];
        int head = 0, tail = 0;
        queue[tail++] = room;
        State.Steam[room] = SteamSeconds;
        while (head < tail)
        {
            Room here = Level.Rooms[queue[head++]];
            foreach (int index in here.Portals)
            {
                Portal portal = Level.Portals[index];
                int next = portal.Other(here.Index);
                Vector2 middle = (portal.A + portal.B) / 2f;
                bool open = portal.Door < 0 || State.DoorOpen[portal.Door] > 0.5f;
                bool near = Vector2.Distance(middle, new Vector2(from.X, from.Z)) < SteamMetres;
                if (open && near && !portal.Def.Fence && !Level.Rooms[next].Def.OpenSky && State.Steam[next] < SteamSeconds && tail < queue.Length)
                {
                    State.Steam[next] = SteamSeconds;
                    queue[tail++] = next;
                }
            }
        }
    }
}
