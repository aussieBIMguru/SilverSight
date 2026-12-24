using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What ARCHIVE brought (R21). Being caught by guards who are colleagues: walked back to a desk, the clock
// charged, everyone stood down; or, once, spoken for by someone who was near. And the Clockwork
// Cricket: set down, it chirps a few seconds later and the nearest guard goes to look.
public sealed partial class GameSim
{
    /// <summary>Seconds between setting the cricket down and its first chirp, how long it goes on, and how far it carries. First guesses.</summary>
    public const float LureDelaySeconds = 4f;

    /// <inheritdoc cref="LureDelaySeconds"/>
    public const float LureSeconds = 8f;

    /// <inheritdoc cref="LureDelaySeconds"/>
    public const float LureMetres = 16f;

    /// <summary>Seconds between chirps.</summary>
    public const float LureEverySeconds = 1f;

    private float _lureClock = -1f;
    private float _lureChirpIn;
    private Vector3 _lureAt;
    private int _lureRoom = -1;
    private bool _lureSent;

    /// <summary>How many times the player has been caught and walked back.</summary>
    public int TimesCaught { get; private set; }

    /// <summary>True once the mission's voucher has spoken for the player: they do it once.</summary>
    public bool Vouched { get; private set; }

    /// <summary>Where the cricket was set down and whether it is chirping now: for the view. Null when it isn't out.</summary>
    public Vector3? LureAt => _lureClock >= 0f ? _lureAt : null;

    /// <summary>The cricket goes down where the player stands.</summary>
    private void SetLure()
    {
        if (PlayerDead || Player.Room < 0)
        {
            return;
        }

        _lureAt = Player.Position + Vector3.UnitY * 0.1f;
        _lureRoom = Player.Room;
        _lureClock = 0f;
        _lureChirpIn = LureDelaySeconds;
        _lureSent = false;
        Messages.Add($"CRICKET SET: {LureDelaySeconds:0} SECONDS");
    }

    /// <summary>One step of the cricket: silent, then chirping, then run down.</summary>
    private void StepLure(float stepSeconds)
    {
        if (_lureClock < 0f)
        {
            return;
        }

        _lureClock += stepSeconds;
        _lureChirpIn -= stepSeconds;
        if (_lureClock > LureDelaySeconds + LureSeconds)
        {
            _lureClock = -1f;
            return;
        }

        if (_lureChirpIn > 0f)
        {
            return;
        }

        _lureChirpIn = LureEverySeconds;
        Events.Add(new SimEvent(SimEventKind.DecoderBeep, -1, _lureAt));
        Guards.OnNoise(_lureAt, _lureRoom, LureMetres, gunshot: false, LureEverySeconds);
        if (!_lureSent)
        {
            // Whatever else they make of it, one of them comes to see.
            _lureSent = Guards.SendNearestToLook(_lureAt, _lureRoom);
        }
    }

    /// <summary>
    /// Where the guards catch and never shoot: the step someone reaches the player. Near the mission's
    /// voucher, the first time, they are spoken for and nothing is counted. Otherwise it is counted,
    /// the clock is charged, the player is stood at the pad and everyone goes back to his round.
    /// Whether that is one time too many is the mission's rule to judge.
    /// </summary>
    private void StepEscort()
    {
        int by = Guards.CaughtBy;
        Guards.CaughtBy = -1;
        if (by < 0 || PlayerDead || Level.Def.Mission?.Escort is not EscortDef escort)
        {
            return;
        }

        if (!Vouched && escort.Voucher is string who && VoucherIsNear(who, escort.VouchMetres))
        {
            Vouched = true;
            Guards.StandDown(Events);
            Messages.Add(escort.VouchLine);
            return;
        }

        TimesCaught++;
        Mission.Stats.Seconds += escort.PenaltySeconds;
        Guards.StandDown(Events);
        if (Level.FindPad(escort.Pad) is PadDef pad)
        {
            Player.Place(Level, pad.Position, pad.YawDegrees * MathF.PI / 180f);
        }

        Weapons.StartHolstered();
        Messages.Add(escort.Message);
    }

    /// <summary>Whether the voucher is on their feet or in their chair, alive, within reach of the player.</summary>
    private bool VoucherIsNear(string id, float metres)
    {
        for (int i = 0; i < Level.Figures.Count; i++)
        {
            if (Level.Figures[i].Def.Id == id)
            {
                FigureState body = Figures.States[i];
                return !body.IsDown && MathF.Abs(body.Position.Y - Player.Position.Y) < 1.5f && Vector3.Distance(body.Position, Player.Position) <= metres;
            }
        }

        return false;
    }
}