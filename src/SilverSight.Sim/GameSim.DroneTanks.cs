using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Drone guns on tracks (DroneGunDef.Round; R63, ACT3 §6): the guard that can't be taken out. One goes its round until it sees
// somebody, and then it is a drone gun like any other, except that it turns on its tracks to follow them. Every number is a
// first guess.
public sealed partial class GameSim
{
    /// <summary>A tank sets off only when its hull points this near the way it is going, in radians (about 15°).</summary>
    private const float TankFacing = 0.26f;

    /// <summary>How far off the guards come from when a tank opens fire, in metres.</summary>
    public const float TankCallsMetres = 30f;

    private bool _plateSaid;

    /// <summary>The point one turns about at this step, when it is out: where it was built, or wherever its tracks have taken it.</summary>
    public Vector3 DroneGunPivot(int gun) => DroneGunDefs[gun].Pivot + DroneGuns[gun].Moved;

    /// <summary>The room one is in.</summary>
    public int DroneGunRoom(int gun) => DroneGuns.Count > gun ? _droneRooms[gun] : -1;

    /// <summary>Takes a tank along its round, or turns it to whoever it has seen.</summary>
    private void StepTracks(int index, DroneGunDef def, DroneGunState gun, bool sees, Vector3 at, float stepSeconds)
    {
        if (!def.IsTank)
        {
            return;
        }

        Vector3 pivot = DroneGunPivot(index), to = (sees ? at : def.Round[gun.RoundAt]) - pivot;
        float left = new Vector2(to.X, to.Z).Length();
        gun.Rolling = false;
        if (left < 0.05f)
        {
            gun.RoundAt = (gun.RoundAt + 1) % def.Round.Length;
            return;
        }

        float want = MathF.Atan2(-to.X, -to.Z);
        gun.Heading = TurnTowards(gun.Heading, want, def.HullDegreesPerSecond * MathF.PI / 180f * stepSeconds);
        bool lined = MathF.Abs(MathF.IEEERemainder(want - gun.Heading, MathF.Tau)) < TankFacing;
        if (sees || gun.Stage != DroneGunStage.Watching || !lined)
        {
            return;
        }

        gun.Rolling = true;
        gun.Moved += to * MathF.Min(1f, def.MetresPerSecond * stepSeconds / left);
        int room = Level.FindRoom(DroneGunPivot(index), _droneRooms[index]);
        _droneRooms[index] = room >= 0 ? room : _droneRooms[index];
    }

    /// <summary>Whether a tank's plate stops this much harm. Said once, so that nobody empties a gun at it to find out.</summary>
    private bool PlateStops(DroneGunDef def, float damage)
    {
        if (damage <= 0f || damage >= def.PlateDamage)
        {
            return false;
        }

        if (!_plateSaid)
        {
            _plateSaid = true;
            Messages.Add("ITS PLATE STOPS THAT");
        }

        return true;
    }
}
