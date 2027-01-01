namespace SilverSight.Sim.World;

/// <summary>The parts of a level that change while it runs: how far each door is open and which lamps still work.</summary>
public sealed class LevelState
{
    /// <summary>Creates the starting state for a level.</summary>
    public LevelState(Level level)
    {
        DoorOpen = new float[level.Doors.Count];
        for (int i = 0; i < DoorOpen.Length; i++)
        {
            DoorOpen[i] = level.Portals[level.Doors[i]].Def.Door!.StartsOpen ? 1f : 0f;
        }

        LampLit = new bool[level.Lamps.Count];
        Array.Fill(LampLit, true);

        // Emergency lighting is there to be seen, and dark until it is wanted.
        foreach (PowerCutDef cut in level.Def.Mission?.PowerCuts ?? [])
        {
            for (int i = 0; i < LampLit.Length && cut.Emergency is not null; i++)
            {
                LampLit[i] &= Array.IndexOf(cut.Emergency.Lamps, level.Lamps[i].Def.Id) < 0;
            }
        }

        DoorLocked = new bool[level.Doors.Count];
        for (int i = 0; i < DoorLocked.Length; i++)
        {
            DoorLocked[i] = level.Portals[level.Doors[i]].Def.Door!.Locked;
        }

        DoorBarred = new bool[level.Doors.Count];
        DoorOffTheLatch = new bool[level.Doors.Count];
        BarForced = new float[level.Doors.Count];
        PropGone = new bool[level.Props.Count];
        PropHits = new int[level.Props.Count];
        RoomGone = new bool[level.Rooms.Count];
        AmbientShare = new float[level.Rooms.Count];
        Array.Fill(AmbientShare, 1f);
        Steam = new float[level.Rooms.Count];
        Smoke = new float[level.Rooms.Count];
        Gas = new float[level.Rooms.Count];
        MovingLightOff = new bool[level.MovingLights.Count];
        PropShift = new System.Numerics.Vector3[level.Props.Count];
        PropLift = new float[level.Props.Count];
        PropTilt = new float[level.Props.Count];
        PropHingeY = new float[level.Props.Count];

        // Nor is what goes a piece at a time (SpreadDef) there until it does, nor its light.
        SpreadDef[] spreads = level.Def.Mission?.Destruct?.Spreads ?? [];
        if (spreads.Length > 0)
        {
            HashSet<string> late = [.. spreads.SelectMany(piece => piece.Shows)], dark = [.. spreads.Select(piece => piece.Lamp ?? string.Empty)];
            for (int prop = 0; prop < PropGone.Length; prop++)
            {
                PropGone[prop] = late.Contains(level.Props[prop].Def.Id);
            }

            for (int lamp = 0; lamp < LampLit.Length; lamp++)
            {
                LampLit[lamp] &= !dark.Contains(level.Lamps[lamp].Def.Id);
            }
        }

        // What a mission has come down later (FallDef) is not there until it does.
        foreach (FallDef fall in level.Def.Mission?.Falls ?? [])
        {
            for (int prop = 0; prop < PropGone.Length; prop++)
            {
                PropGone[prop] |= level.Props[prop].Def.Id == fall.Prop;
            }
        }
    }

    /// <summary>
    /// How far each prop is above where it stands, in metres (below, if negative): a missile on its
    /// way up, a floor on its way down, a rock on its way to the ground (R34). Only turned props and
    /// crates are drawn one by one and so can be seen to move.
    /// </summary>
    public float[] PropLift { get; }

    /// <summary>How far from its place a prop may be and still be met there by bodies and bullets, in metres.</summary>
    public const float PropAwayMetres = 0.5f;

    /// <summary>Whether each one-way door has been opened from its near side and left off the latch, so that it opens from both (<see cref="DoorDef.OffTheLatch"/>).</summary>
    public bool[] DoorOffTheLatch { get; }

    /// <summary>True while a prop is far enough from where it stands that nothing meets it there.</summary>
    public bool PropAway(int prop) => MathF.Abs(PropLift[prop]) > PropAwayMetres;

    /// <summary>
    /// How far each prop is drawn from where the level put it: for scenery the sim moves (LAIR's car on
    /// its line; FREIGHTER's boat going down its falls, <see cref="SceneChangeDef.Moves"/>). Only looked
    /// at: rays and bodies know a prop where it was built, unlike <see cref="PropLift"/>, which takes a
    /// prop out of the way of bodies and bullets once it has gone far enough. WORKSHOP's car and falling
    /// load (<see cref="MoverDef"/>) use it too: three sessions each added this, and it is one.
    /// </summary>
    public System.Numerics.Vector3[] PropShift { get; }

    /// <summary>
    /// How far each prop is swung over about a line east to west at <see cref="PropHingeY"/>, in radians: a painted
    /// board lying back (TRIAL). Only drawn, and only for a prop drawn by itself.
    /// </summary>
    public float[] PropTilt { get; }

    /// <summary>The height each prop swings about, where <see cref="PropTilt"/> is set.</summary>
    public float[] PropHingeY { get; }

    /// <summary>Whether each door is locked: Use does nothing to a locked door.</summary>
    public bool[] DoorLocked { get; }

    /// <summary>Whether each door has a bar dropped across it: nobody opens it, though it can be forced.</summary>
    public bool[] DoorBarred { get; }

    /// <summary>How many seconds each barred door has been forced for: at the bar's limit it breaks.</summary>
    public float[] BarForced { get; }

    /// <summary>Whether each prop has been destroyed: a broken pane of glass is gone for rays, bodies and the eye.</summary>
    public bool[] PropGone { get; }

    /// <summary>How many bullets each prop has taken: a crate bursts at the number its definition gives.</summary>
    public int[] PropHits { get; }

    /// <summary>
    /// Rooms that are no longer part of the level: carriages uncoupled and left behind. Nothing walks,
    /// sees or shoots into one, and it is not drawn.
    /// </summary>
    public bool[] RoomGone { get; }

    /// <summary>Seconds of steam left in each room: nobody sees into, out of or through a room full of it.</summary>
    public float[] Steam { get; }

    /// <summary>
    /// Seconds of a smoke bomb's smoke left in each room (R40). Unlike steam it stays in the one room and is
    /// thick enough that nobody sees through it from the far side: see <see cref="Level.HasClearSight"/>.
    /// </summary>
    public float[] Smoke { get; }

    /// <summary>How full each room is of what was in a broken tank (<see cref="TanksDef"/>), 0 to 1. Only looked at: it kills by the clock.</summary>
    public float[] Gas { get; }

    /// <summary>With this many seconds or fewer left, smoke is thin enough to be seen through. First guess.</summary>
    public const float SmokeThinSeconds = 2f;

    /// <summary>Whether a room's smoke still hides what is in it and beyond it. While it thins away at the end, it doesn't.</summary>
    public bool SmokeHides(int room) => Smoke[room] > SmokeThinSeconds;

    /// <summary>
    /// For a level meant to be moving: how far the land has gone by so far, in metres, and how fast the
    /// level is going as a share of its full speed (1 until something brakes it).
    /// </summary>
    public double LandTravelled { get; set; }

    /// <inheritdoc cref="LandTravelled"/>
    public float Speed { get; set; } = 1f;

    /// <summary>How far behind the rooms that were left behind have fallen, in metres: they are drawn there until they are out of sight.</summary>
    public float LeftBehindMetres { get; set; }

    /// <summary>
    /// The box each train on its line fills now (<see cref="TrainDef"/>): nobody sees or shoots through one. The
    /// sim fills it each step.
    /// </summary>
    public List<(System.Numerics.Vector3 Min, System.Numerics.Vector3 Max)> Trains { get; } = new(4);

    /// <summary>Whether each moving light is dark: its lamp shot out, or its power cut.</summary>
    public bool[] MovingLightOff { get; }

    /// <summary>How far each door is open: 0 shut, 1 fully open.</summary>
    public float[] DoorOpen { get; }

    /// <summary>
    /// How much of its own light (<see cref="RoomDef.Ambient"/>) each room has: 1 as it was built, a few
    /// hundredths with the building's power cut (<see cref="PowerCutDef"/>).
    /// </summary>
    public float[] AmbientShare { get; }

    /// <summary>Whether each lamp still works.</summary>
    public bool[] LampLit { get; }

    /// <summary>True while the alarm is ringing. Lights marked as alarm beacons shine only then.</summary>
    public bool AlarmOn { get; set; }
}
