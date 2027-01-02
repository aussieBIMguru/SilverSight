using System.Numerics;

namespace SilverSight.Sim.Actors;

// A duellist who is not trying to win (R50; UNDERWORKS's Sparrow; DuelDef.PullsShots and Withdraws). They fight as
// any other does (Guards.Duel.cs), but their rounds land where the player has just been, and never go through
// where the player is; and when they have taken all the fight is to take from them they are gone, alive and
// still armed. Nobody says so in the game: it is there to be noticed.
public sealed partial class Guards
{
    /// <summary>How wide of the player a pulled shot passes at the least, and at the most, in metres. First guesses.</summary>
    public const float PullClearMetres = 0.8f, PullMostMetres = 2.4f;

    private const float StepsPerSecond = 60f;

    private bool _duelPulls, _duelKeepsUp, _duelGone;
    private Vector3[] _duelTrail = [];
    private long _duelTrailAt;

    /// <summary>True once a duellist who withdraws when beaten has done so: out of the fight for good.</summary>
    public bool DuellistGone => _duelGone;

    /// <summary>How this duellist fights, where it is not to win. Call before <see cref="PlaceDuellist"/>.</summary>
    /// <param name="pulls">Whether the rounds not aimed true go where the player has just been.</param>
    /// <param name="behindSeconds">How long ago that is.</param>
    /// <param name="withdraws">Whether nothing puts them down or disarms them, and beaten they leave.</param>
    public void SetDuelManner(bool pulls, float behindSeconds, bool withdraws)
    {
        _duelPulls = pulls;
        _duelKeepsUp = withdraws;
        _duelTrail = pulls ? new Vector3[Math.Max(1, (int)MathF.Round(behindSeconds * StepsPerSecond))] : [];
        _duelTrailAt = 0;
    }

    /// <summary>Beaten, a duellist who does not yield goes: back by one of their ways, and not seen again.</summary>
    public void RetireDuellist()
    {
        if (_duellist >= 0 && !_duelGone)
        {
            _duelGone = true;
            WithdrawDuellist();
        }
    }

    /// <summary>Whether a guard is one whom no blow, blast or shot puts down or disarms.</summary>
    private bool NeverPutDown(int index) => (index == _duellist && _duelKeepsUp) || IsTwin(index);

    /// <summary>
    /// Whether a guard is such a one before the fight has begun: they walk on and say their piece whatever is fired at
    /// them. (A hit used to clear the way they were walking, and they never came out of the shadows.) The twins always are: what a hit
    /// does to one is settled before it lands (Guards.Twins.cs).
    /// </summary>
    private bool InTheScene(int index) => IsTwin(index) || (NeverPutDown(index) && !_duelBegun);

    /// <summary>Remembers where the player is, for the shots that go where they were.</summary>
    private void NoteTrail(Vector3 feet)
    {
        if (_duelTrail.Length > 0)
        {
            if (_duelTrailAt == 0)
            {
                Array.Fill(_duelTrail, feet);
            }

            _duelTrail[_duelTrailAt++ % _duelTrail.Length] = feet;
        }
    }

    /// <summary>
    /// The aim of a pulled shot: at the place the player was a moment ago, and always at least
    /// <see cref="PullClearMetres"/> to that side of where they are, seen from the muzzle.
    /// </summary>
    private Vector3 PulledAim(Vector3 muzzle, Vector3 target, Vector3 playerFeet)
    {
        // The oldest of the places remembered is the next to be written over.
        Vector3 was = _duelTrail[_duelTrailAt % _duelTrail.Length];
        Vector2 to = new(playerFeet.X - muzzle.X, playerFeet.Z - muzzle.Z);
        to = to.LengthSquared() > 1e-4f ? Vector2.Normalize(to) : Vector2.UnitX;
        Vector2 across = new(-to.Y, to.X);
        float behind = Vector2.Dot(new Vector2(was.X - playerFeet.X, was.Z - playerFeet.Z), across);
        float side = MathF.Abs(behind) < 0.05f ? (_random.NextFloat() < 0.5f ? -1f : 1f) : MathF.Sign(behind);
        float wide = side * Math.Clamp(MathF.Abs(behind), PullClearMetres, PullMostMetres);
        return Vector3.Normalize(target + new Vector3(across.X * wide, 0f, across.Y * wide) - muzzle);
    }
}
