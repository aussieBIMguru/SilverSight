namespace SilverSight.Sim.World;

/// <summary>
/// A speedboat (RETREAT; Gavin, 29 Dec 2026: "the boats are a bit lame, can they be more like speed boats"). In the sim it is one box, a
/// prop, which stops bodies and rounds, can be blown up and may be moved by a <see cref="MoverDef"/>; what is drawn in its place is
/// the game's own model, pointing the way it is going, with its bow up and a wake behind while it goes.
/// </summary>
/// <param name="Hull">The id of the prop that stands for it.</param>
/// <param name="RestYawDegrees">The way its bow points once it has stopped: 0 is −Z, positive turns left.</param>
public sealed record SpeedboatDef(string Hull, float RestYawDegrees)
{
    /// <summary>Whether a prop is the box that stands for one of a level's speedboats, and so isn't drawn itself.</summary>
    public static bool Hides(LevelDef level, string propId)
    {
        foreach (SpeedboatDef boat in level.Speedboats)
        {
            if (boat.Hull == propId)
            {
                return true;
            }
        }

        return false;
    }
}
