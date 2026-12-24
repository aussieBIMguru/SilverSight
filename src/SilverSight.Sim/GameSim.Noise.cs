using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The sound of the player's feet: what guards and microphones hear of them, and each footfall for the
// player's own ears.
public sealed partial class GameSim
{
    /// <summary>How often the player's footsteps and gunfire are passed to the guards' ears, in seconds.</summary>
    public const float NoiseEverySeconds = 0.25f;

    /// <summary>Metres between footfalls at a slow walk, and how much longer the stride gets for each metre a second.</summary>
    public const float StrideMetres = 0.62f;

    /// <inheritdoc cref="StrideMetres"/>
    public const float StridePerSpeed = 0.13f;

    /// <summary>How far above the floor the noise of a footstep is made, in metres.</summary>
    private const float FootNoiseHeight = 0.2f;

    private float _strideLeft = StrideMetres;

    private float PlanSpeed => new Vector2(Player.Velocity.X, Player.Velocity.Z).Length();

    /// <summary>
    /// The noise of the player's feet, a few times a second: running carries, walking carries a little,
    /// crouching makes none (the round's hearing table).
    /// </summary>
    private void MakeFootstepNoise(float stepSeconds)
    {
        StepFootfalls(stepSeconds);
        _shotNoiseIn -= stepSeconds;
        _footNoiseIn -= stepSeconds;
        if (_footNoiseIn > 0f)
        {
            return;
        }

        _footNoiseIn = NoiseEverySeconds;
        float speed = PlanSpeed;
        GuardTuning tuning = Guards.Tuning;
        float metres = !Player.Grounded || Player.Crouched || speed < SpeedCountsAsMoving ? 0f
            : speed > tuning.RunningAbove ? tuning.RunStepMetres
            : tuning.WalkStepMetres;
        if (metres > 0f)
        {
            Vector3 at = Player.Position + Vector3.UnitY * FootNoiseHeight;
            // In a cover that still holds, with nothing odd about what you are doing, your feet are a
            // colleague's or a guest's among many: nobody turns to look. (A party where every step of
            // yours drew the room's security was no cover at all: EMBASSY, on Covert. And on TRAIN the
            // player's ordinary pace is a run, and soldiers left their seats for every passenger who went by.)
            bool unremarkable = Guards.Disguised && Guards.Fault is DisguiseFault.None or DisguiseFault.TooClose;
            if (!unremarkable)
            {
                Guards.OnNoise(at, Player.Room, metres, gunshot: false, NoiseEverySeconds);
            }

            // Nor does a microphone in a room where staff walk send a man for a member of staff walking.
            // (ARCHIVE's hall has one: every step under cover fetched the nearest guard to look round
            // where you stood. Gavin: "they should be chill on lower levels unless youre hostile".)
            if (!unremarkable)
            {
                Devices.OnNoise(at, Player.Room, metres);
            }

            // Feet on a thin roof are heard in the room beneath it, as if they were in it.
            Vector3 under = Player.Position - Vector3.UnitY * HeardBelowMetres;
            int below = Player.Room >= 0 && Level.Rooms[Player.Room].Def.HeardBelow ? Level.FindRoom(under, Player.Room) : -1;
            if (below >= 0 && below != Player.Room)
            {
                Guards.OnNoise(under, below, metres, gunshot: false, NoiseEverySeconds);
            }
        }
    }

    /// <summary>How far under the feet the room that hears them through a thin roof is looked for, in metres.</summary>
    public const float HeardBelowMetres = 1.5f;

    /// <summary>
    /// Reports each of the player's footfalls, for the sound of it: one every stride, by what the floor is
    /// made of. Crouched feet are placed, not dropped, and report nothing. (What guards hear of your feet is
    /// the noise above; this is only for your own ears.)
    /// </summary>
    private void StepFootfalls(float stepSeconds)
    {
        float speed = PlanSpeed;
        if (!Player.Grounded || Player.Crouched || speed < SpeedCountsAsMoving || Player.Room < 0)
        {
            return;
        }

        _strideLeft -= speed * stepSeconds;
        if (_strideLeft > 0f)
        {
            return;
        }

        _strideLeft = StrideMetres + StridePerSpeed * speed;
        Events.Add(new SimEvent(
            SimEventKind.Footstep, -1, Player.Position, MathF.Min(1f, speed / Player.Tuning.RunSpeed),
            Detail: (int)RoomSound.FloorOf(Level.Rooms[Player.Room])));
    }
}
