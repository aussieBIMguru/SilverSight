using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// The Registry hurt: papers over every floor, scorch where doors were blown, plaster down, one small fire
// in the typing pool; and the two things nobody points out, the operatives' plan of the house and what is
// scratched inside the book lift.
public static partial class Siege
{
    /// <summary>
    /// The mission's hidden evidence (ACT2_STORY, mission 1): an operative's floor plan of the building, on a
    /// crate at the back of the dead files. It is right as of Act One, and in Ellery's hand.
    /// </summary>
    public const string Plan = "siege.plan";

    /// <summary>What is scratched inside the book lift: the circle cut by a line.</summary>
    public const string Scratched = "lift.scratched";

    /// <summary>The fire in the typing pool, in front of its stationery cupboard between two rows of desks: west, north, east, south.</summary>
    internal static readonly float[] PoolFire = [0.8f, 6.35f, 1.9f, 7.55f];

    private static void BuildDressing(LevelBuilder b)
    {
        const float skin = 0.012f;
        int papers = 0, marks = 0;

        // Papers and marks lie on a floor a hair above it, each at its own height so that no two fight.
        void Papers(string room, float x0, float z0, float x1, float z1, float y) =>
            b.Scenery($"papers.{++papers}", room, new Vector3(x0, y, z0), new Vector3(x1, y + skin + papers % 5 * 0.002f, z1), "papers_loose", 2f);
        void Mark(string room, float x, float z, float y, float size = 1.6f) =>
            b.Scenery($"scorch.{++marks}", room, new Vector3(x - size / 2f, y, z - size / 2f), new Vector3(x + size / 2f, y + skin * 2f, z + size / 2f), "scorch", size);
        void Lump(string id, string room, float x, float z, float y, float size) =>
            b.Scenery("lump." + id, room, new Vector3(x - size / 2f, y, z - size / 2f), new Vector3(x + size / 2f, y + size * 0.45f, z + size / 2f), Rubble, 1f, x * 37f % 80f);

        // The second floor.
        Papers(Reading, 5.8f, 3.6f, 9.2f, 8.6f, SecondY);
        Papers(SecondWest, 2.4f, 11.6f, 6.6f, 13.4f, SecondY);
        Papers(Archive.Index, 12.4f, 1.4f, 14.2f, 8.4f, SecondY);
        Papers(Archive.Index, 15.8f, 4f, 17.4f, 10.4f, SecondY);
        Papers(Chief, 21.6f, 7.4f, 27.6f, 10.6f, SecondY);
        Mark(SecondWest, 8f, 12.5f, SecondY);
        Lump("second.1", SecondWest, 8.5f, 11.9f, SecondY, 0.5f);
        Lump("second.2", SecondWest, 8.3f, 13.2f, SecondY, 0.35f);
        Lump("second.3", SecondEast, 11.5f, 13.1f, SecondY, 0.45f);
        Mark(SecondEast, 28.2f, 12.6f, SecondY);

        // The first floor, and its fire. A desk stood on end by the typing pool's door is the first cover from its windows.
        Papers(FirstWest, 1.4f, 11.6f, 7f, 13.4f, FirstY);
        Papers(Typing, 2.6f, 5.8f, 3.8f, 9.4f, FirstY);
        Papers(Typing, 5.3f, 2f, 9.4f, 4.6f, FirstY);
        Papers(MarshRoom, 15.4f, 4.6f, 18.8f, 7.2f, FirstY);
        Papers(HaskRoom, 21.4f, 5.6f, 25.4f, 9.8f, FirstY);
        Papers(FirstEast, 14f, 11.6f, 22f, 13.4f, FirstY);
        Lump("first.1", FirstWest, 9.9f, 12f, FirstY, 0.5f);
        Lump("first.2", FirstEast, 13f, 13f, FirstY, 0.5f);
        Mark(Typing, (PoolFire[0] + PoolFire[2]) / 2f + 0.3f, (PoolFire[1] + PoolFire[3]) / 2f, FirstY, 2.4f);
        b.Scenery("scorch.wall", Typing, new Vector3(0.015f, FirstY + 0.1f, 5.9f), new Vector3(0.05f, FirstY + 2.4f, 7.9f), "scorch", 2.2f);
        b.Scenery("fire.heap", Typing, new Vector3(PoolFire[0] + 0.1f, FirstY, PoolFire[1] + 0.2f), new Vector3(PoolFire[2] - 0.15f, FirstY + 0.22f, PoolFire[3] - 0.2f), "paper_burnt", 0.6f);
        b.Prop("cover.typing", Typing, new Vector3(3f, FirstY, 9f), new Vector3(4.3f, FirstY + 0.95f, 9.12f), "wood_dark", 1f);
        Mark("bs.1", 20.9f, 14.5f, FirstY, 1.2f);

        // The ground floor: more of the same, and benches pulled over in the hall.
        Papers(GroundCorridor, 12f, 11.6f, 20f, 13.4f, 0f);
        Papers(Hall, 11.4f, 4f, 16.4f, 9.6f, 0f);
        Papers(Counter, 1.4f, 2f, 7f, 5.4f, 0f);
        Mark(Hall, 18.2f, 5.4f, 0f);

        // Below stairs they have been more careful. It is only the files that are all over the floor.
        Papers(DeadFiles, 12f, 1f, 13.2f, 8f, BelowY);
        Papers(Watch, 2f, 14.4f, 7f, 15.4f, BelowY);
        Papers(FloorSouth, 12f, 14f, 18f, 17f, StacksY);

        b.Item(Plan, DeadFiles, new Vector3(12.55f, BelowY + 0.92f, 10.05f), ItemKind.Quest);
        b.Scenery("plan.sheet", DeadFiles, new Vector3(12.25f, BelowY + 0.9f, 9.7f), new Vector3(12.85f, BelowY + 0.912f, 10.4f), "floor_plan", 0.7f);

        // On the shaft's west wall, at the height of somebody's hands who had waited there.
        b.Scenery(Scratched, "lift.1", new Vector3(30.32f, BelowY + 1.5f, 2.9f), new Vector3(30.335f, BelowY + 1.85f, 3.25f), "symbol_scratched", 0.35f);
    }
}
