using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Someone the attackers come for who is not the player (SnatchDef; WORKSHOP, R34). Some waves make for
// that person; while one of them stands over them a clock runs at the top of the screen, and when it
// runs out they are dead. It is fair because it is said: the level warns of the wave, the screen says
// when the first of them gets there, and the clock is in plain view and runs back when they are driven off.
public sealed partial class GameSim
{
    /// <summary>Seconds between reminders to the men who have come for somebody of where that person is.</summary>
    public const float SnatchPressSeconds = 0.5f;

    private int _snatchFigure = -2;
    private bool[]? _snatchPassed;
    private float _snatchPressIn, _snatchHeld;
    private bool _snatchDone;

    /// <summary>Seconds one of them has stood over the person they came for: at <see cref="SnatchDef.Seconds"/> that person is dead.</summary>
    public float SnatchHeldSeconds => _snatchHeld;

    /// <summary>True once the person they came for has been killed by them standing over them long enough.</summary>
    public bool SnatchDone => _snatchDone;

    /// <summary>The figure they have come for, or -1 if the level has nobody or that person is dead, gone or not yet there.</summary>
    private int SnatchTarget()
    {
        if (Level.Def.Snatch is not SnatchDef snatch)
        {
            return -1;
        }

        if (_snatchFigure == -2)
        {
            _snatchFigure = -1;
            for (int f = 0; f < Level.Figures.Count; f++)
            {
                _snatchFigure = Level.Figures[f].Def.Id == snatch.Who ? f : _snatchFigure;
            }

            if (_snatchFigure >= 0 && snatch.Health > 0f && Figures.States[_snatchFigure].IsAlive)
            {
                Figures.States[_snatchFigure].Health = snatch.Health;
            }
        }

        if (_snatchFigure < 0)
        {
            return -1;
        }

        FigureState who = Figures.States[_snatchFigure];
        return who.IsAlive && !who.Absent && !People.IsOut(_snatchFigure) ? _snatchFigure : -1;
    }

    /// <summary>
    /// Whether a round fired by one of the attackers does nothing to a figure: true only for the person
    /// they have come for, where the level says so (<see cref="SnatchDef.SparedByTheirFire"/>).
    /// </summary>
    private bool SnatchSpares(int figure) => Level.Def.Snatch is { SparedByTheirFire: true } && figure == _snatchFigure;

    /// <summary>Where a wave is sent as it sets out: to the person it has come for (by its place on the way), or to the player.</summary>
    private (Vector3 To, int Room) WaveGoal(int wave)
    {
        if (Level.Def.Snatch is SnatchDef snatch && Array.IndexOf(snatch.Waves, wave) >= 0 && SnatchTarget() is >= 0 and int figure)
        {
            foreach (SnatchVia via in snatch.Via)
            {
                if (via.Wave == wave && Level.RoomIndex(via.Room) is >= 0 and int room)
                {
                    return (via.At, room);
                }
            }

            return (Figures.States[figure].Position, Figures.States[figure].Room);
        }

        return (Player.Position, Player.Room);
    }

    /// <summary>The clock for the top of the screen while one of them stands over the person they came for; null otherwise.</summary>
    private Countdown? SnatchShown => Level.Def.Snatch is SnatchDef snatch && _snatchHeld > 0f && !_snatchDone
        ? new Countdown(snatch.Label, MathF.Max(0f, snatch.Seconds - _snatchHeld))
        : null;

    /// <summary>One step: keeps them going to that person, and runs the clock while one of them is there.</summary>
    private void StepSnatch(float stepSeconds)
    {
        if (Level.Def.Snatch is not SnatchDef snatch || _snatchDone)
        {
            return;
        }

        // (Asked every step from the first, so that what the person can take is set before anything is fired.)
        int figure = SnatchTarget();
        if (PlayerDead)
        {
            return;
        }

        if (figure < 0)
        {
            _snatchHeld = 0f;
            return;
        }

        FigureState who = Figures.States[figure];
        _snatchPassed ??= new bool[Guards.All.Count];
        _snatchPressIn -= stepSeconds;
        if (_snatchPressIn <= 0f)
        {
            _snatchPressIn = SnatchPressSeconds;
            Guards.PressFor(snatch, _snatchPassed, who.Position, who.Room);
        }

        if (!Guards.AnyOfWavesAt(snatch.Waves, who.Position + Vector3.UnitY * 0.9f, snatch.Metres))
        {
            _snatchHeld = MathF.Max(0f, _snatchHeld - stepSeconds);
            return;
        }

        if (_snatchHeld <= 0f && snatch.Reached.Length > 0)
        {
            Messages.Add(snatch.Reached);
        }

        _snatchHeld += stepSeconds;
        if (_snatchHeld >= snatch.Seconds)
        {
            _snatchDone = true;
            if (snatch.Lost.Length > 0)
            {
                Messages.Add(snatch.Lost);
            }

            Figures.Hurt(figure, MathF.Max(Figures.FullHealth, snatch.Health) * 100f, Seconds, Events);
        }
    }
}
