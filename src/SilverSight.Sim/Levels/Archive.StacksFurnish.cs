using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the stacks: sixty metres of shelving a tier, the tables and trolleys of the people
// who work it by day, and in the cage the cabinet with the WARDEN file in it, behind the grid.
public static partial class Archive
{
    /// <summary>The cabinet's three numbers, for anyone without the shelf mark and with the patience.</summary>
    private static readonly int[] CabinetNumbers = [22, 6, 31];

    /// <summary>Seconds the file takes to find and read with the shelf mark in hand. A first guess.</summary>
    public const float ReadSeconds = 2.5f;

    /// <summary>Seconds a curtain of the grid takes to cross the cage and come back. A first guess.</summary>
    public const float CurtainSeconds = 6f;

    /// <summary>Where the two curtains stand, as distances south of the cage's north wall, and how far each slides, in metres.</summary>
    public const float CurtainAZ = CageZ0 + 1.2f, CurtainBZ = CageZ0 + 2.5f, CurtainTravel = 2.6f;

    /// <summary>South of this line inside the cage no beam ever comes: where the cabinet is opened and the file read.</summary>
    public const float GridClearZ = CurtainBZ + 0.45f;

    private static void FurnishStacks(Plan plan)
    {
        LevelBuilder b = plan.Builder;

        // Shelving. On the two upper tiers it stands in bays at right angles to the rail, with a walk
        // along the rail; along the north side it runs back under the street.
        static string Files(int n) => n % 2 == 0 ? "box_files" : "books";
        float[] bays = [2f, 4.5f, 7f, 9.5f, 12f, 14.5f];
        for (int k = 0; k < bays.Length; k++)
        {
            float z = bays[k];
            b.Prop($"{TopWest}.shelf.{k + 1}", TopWest, new Vector3(0.3f, TopTierY, z - 0.3f), new Vector3(3f, TopTierY + 2.3f, z + 0.3f), Files(k), 1.15f);
            if (k > 0)
            {
                // The lift's hatch is where the first bay would be.
                b.Prop($"{TopEast}.shelf.{k + 1}", TopEast, new Vector3(27f, TopTierY, z - 0.3f), new Vector3(29.7f, TopTierY + 2.3f, z + 0.3f), Files(k + 1), 1.15f);
            }
        }

        float[] runs = [5.5f, 8f, 10.5f, 13f, 15.5f];
        for (int k = 0; k < runs.Length; k++)
        {
            float z = runs[k];
            b.Prop($"{MiddleWest}.shelf.{k + 1}", MiddleWest, new Vector3(4.7f, MiddleTierY, z - 0.3f), new Vector3(6.6f, MiddleTierY + 2.3f, z + 0.3f), Files(k + 1), 1.15f);
            b.Prop($"{MiddleEast}.shelf.{k + 1}", MiddleEast, new Vector3(23.4f, MiddleTierY, z - 0.3f), new Vector3(25.3f, MiddleTierY + 2.3f, z + 0.3f), Files(k), 1.15f);
        }

        for (int k = 0; k < 7; k++)
        {
            float x = 6f + k * 3f;
            b.Prop($"{TopNorth}.shelf.{k + 1}", TopNorth, new Vector3(x - 0.3f, TopTierY, -3.3f), new Vector3(x + 0.3f, TopTierY + 2.3f, -1.4f), Files(k), 1.15f);
            if (k is > 0 and < 6)
            {
                b.Prop($"{MiddleNorth}.shelf.{k}", MiddleNorth, new Vector3(x - 0.3f, MiddleTierY, 0.2f), new Vector3(x + 0.3f, MiddleTierY + 2.3f, 2f), Files(k + 1), 1.15f);
            }
        }

        // The floor: sorting tables north of the cage, low racks either side of it, trolleys left where
        // the day ended, and the tube station on the south wall.
        float f = StacksY;
        Stand(b, FloorNorth, f, 8.6f, 4f, 11f, 4.9f, 0.85f, "wood_dark", 1.2f);
        On(b, FloorNorth, f + 0.85f, 8.9f, 4.2f, 9.6f, 4.7f, 0.25f, "box_files", 0.7f);
        Stand(b, FloorNorth, f, 18.4f, 4f, 20.8f, 4.9f, 0.85f, "wood_dark", 1.2f);
        On(b, FloorNorth, f + 0.85f, 19.5f, 4.2f, 19.7f, 4.4f, 0.42f, "brass", 0.3f);
        b.BareLamp("stacks.table.lamp", FloorNorth, new Vector3(19.6f, f + 1.35f, 4.3f), GreenLamp, 4.5f);
        Stand(b, FloorWest, f, 8.3f, 6.8f, 8.9f, 11f, 1.6f, "box_files", 1.15f);
        Stand(b, FloorEast, f, 21.1f, 6.8f, 21.7f, 11f, 1.6f, "books", 1.15f);
        Stand(b, FloorSouth, f, 9f, 14.2f, 9.9f, 15.3f, 0.9f, "crate_metal", 0.9f);
        Stand(b, FloorSouth, f, 19.6f, 12.6f, 20.5f, 13.7f, 0.9f, "crate_metal", 0.9f);
        Stand(b, FloorSouth, f, 17.2f, 17.3f, 21.4f, 17.85f, 1.3f, "console", 1.3f);
        Hang(b, FloorSouth, "pipes", new Vector3(17.2f, f + 1.3f, 17.86f), new Vector3(21.4f, f + 2.6f, 17.96f), 1.3f);
        Stand(b, FloorSouth, f, 8.4f, 16.4f, 11.6f, 17.6f, 0.85f, "wood_dark", 1.2f);
        On(b, FloorSouth, f + 0.85f, 8.8f, 16.6f, 9.8f, 17.3f, 0.3f, "box_files", 0.7f);
        Stand(b, TopEast, TopTierY, 28.8f, 16.2f, 29.6f, 17.2f, 0.9f, "crate_metal", 0.9f);
        Stand(b, MiddleWest, MiddleTierY, 4.8f, 16.6f, 5.7f, 17.6f, 0.9f, "crate_metal", 0.9f);
        Microphone(b, "mic.stacks", FloorSouth, new Vector3(12.4f, f + 2.4f, 17.95f));
        // The cage: the cabinet against its south side, a second beside it, a reading stand.
        Stand(b, Cage, f, 14.3f, 10.75f, 15.7f, 11.35f, 1.5f, "filing_cabinet", 1.5f);
        Stand(b, Cage, f, 12.7f, 10.75f, 13.9f, 11.35f, 1.5f, "filing_cabinet", 1.5f);
        Stand(b, Cage, f, 16.4f, 10.6f, 17.2f, 11.3f, 1.05f, "wood_dark", 0.8f);
        b.Device(new DeviceDef
        {
            Id = Cabinet, Room = Cage, Position = new Vector3(15f, f + 1.1f, 10.72f), Kind = DeviceKind.Safe, Combination = CabinetNumbers, Key = ShelfMark,
            Holds = WardenFile, UseSeconds = ReadSeconds, Needed = true,
        });

        // The grid: two curtains of upright beams across the way in. Each is five beams half a metre
        // apart, floor to head height, and slides from one side of the cage to the other and back; the
        // second is half a turn behind the first, so when one stands west the other stands east. Past
        // the first there is a clear strip to wait in; past the second there is nothing: the cabinet
        // and the reading stand are in the clear. Nothing lies along the floor.
        for (int i = 0; i < 2 * CurtainBeams; i++)
        {
            bool second = i >= CurtainBeams;
            float x = CageX0 + 0.2f + (i % CurtainBeams) * CurtainSpacing, z = second ? CurtainBZ : CurtainAZ;
            b.Laser(new LaserDef
            {
                Id = Grid[i], Room = Cage, From = new Vector3(x, f + 0.05f, z), To = new Vector3(x, f + 2.6f, z),
                Pattern = LaserPattern.Sweep, Travel = new Vector3(CurtainTravel, 0f, 0f), PeriodSeconds = CurtainSeconds, Phase = second ? 0.5f : 0f,
            });
        }

        // The camera in the stacks, on a post in the nave's north-west corner: it looks south down the
        // west side of the floor, not at the cage's door. (It used to watch the door, and rang the alarm
        // on anyone stood at the reader with the right card in his hand. Gavin: "the alarm to the cage
        // tripped when I used the card, that's quite confusing".) The east side of the floor is its blind side.
        Stand(b, FloorNorth, f, 8.15f, 3.65f, 8.45f, 3.95f, 2.95f, "metal_panel", 1f);
        b.Device(new DeviceDef
        {
            Id = CageCamera, Room = FloorNorth, Position = new Vector3(8.6f, f + 3f, 4.1f), Kind = DeviceKind.Camera,
            YawDegrees = 176f, SweepDegrees = 26f, RangeMetres = 10f, ConeDegrees = 24f, PeriodSeconds = 9f,
        });
    }
}
