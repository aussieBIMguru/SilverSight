namespace SilverSight.Sim;

/// <summary>What the form says killed the player (<see cref="GameSim.CauseOfDeath"/>), in a word or two.</summary>
public static class DeathCauses
{
    /// <summary>A bullet: what it is unless something else is named.</summary>
    public const string Gunfire = "GUNFIRE";

    /// <summary>A grenade, a bomb, a barrel, or the place itself going up.</summary>
    public const string Blast = "BLAST";

    /// <summary>The aeroplane they were in, brought down by a grenade (Gavin's words).</summary>
    public const string PlaneExplosion = "PLANE EXPLOSION";

    /// <summary>Fuel the player set off, and the place with it (Gavin's words; COUNTDOWN's second gantry).</summary>
    public const string FuelExplosion = "FUEL EXPLOSION";

    /// <summary>A train on its line, and the works car on LAIR's rail.</summary>
    public const string Train = "TRAIN", WorksCar = "WORKS CAR";

    /// <summary>A floor that kills, and a room on fire.</summary>
    public const string Lava = "LAVA", Fire = "FIRE";

    /// <summary>Too long a drop, and the sea.</summary>
    public const string Fall = "FALL", Drowning = "DROWNING";

    /// <summary>A jet that went off the end of the deck and didn't fly (R66).</summary>
    public const string MissedTakeoff = "MISSED TAKEOFF";

    /// <summary>The jet caught one thing too many on the way down the strip (FACTORY).</summary>
    public const string JetWrecked = "WRECKED ON THE RUNWAY";

    /// <summary>Something heavy coming down, and a gantry over a moving train.</summary>
    public const string Crushed = "CRUSHED", Gantry = "GANTRY";

    /// <summary>A snowmobile with somebody else on it.</summary>
    public const string RunDown = "SNOWMOBILE";

    /// <summary>A guard who got close enough (R62).</summary>
    public const string Sword = "SWORD";

    /// <summary>A gun that works itself.</summary>
    public const string DroneGun = "DRONE GUN";

    /// <summary>What was in a tank the player broke (Gavin's words).</summary>
    public const string TanksCompromised = "TANKS COMPROMISED";
}
