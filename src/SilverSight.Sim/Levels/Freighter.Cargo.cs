using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The deck cargo (stage 3), relaid in R34. The hatch lets you out under the hood amidships; the way up
// onto the cargo is at the far forward end of the deck, a stair of crates in the port corner, and from
// its head you go aft along the tops of a row of containers lashed down the port rail, with the sea
// under your left hand, onto the stack that crosses the whole of her. So the whole of the cargo deck is
// gone through, not six metres of it. From the stack a gangway is lowered to the house.
public static partial class Freighter
{
    /// <summary>Where the stair of crates begins along X, where the row of containers it leads onto begins, how far in from the port rail the row reaches, and where the stack begins.</summary>
    public const float RampX = 67.2f, RowX = 71.4f, RowZ = 3.2f, StackX = 86f;

    /// <summary>
    /// The deck cargo: the hood the stair comes up under, containers lashed about the deck, a stair of
    /// crates in the fore port corner up onto a row of them, and across the whole of her aft a stack one
    /// container high. From its top a gangway crosses to the house, hoisted until its winch is worked.
    /// </summary>
    private static void BuildCargo(Site s)
    {
        LevelBuilder b = s.Builder;
        Yard yard = s.Cargo;
        yard.Solid("aft.hood", CargoX, 9f, 76.4f, 11.6f, "ship_house");
        yard.Solid("ramp", RampX, 0f, RowX, RowZ, "container_rust");
        yard.Solid("row.a", RowX, 0f, 76.4f, RowZ, "container_green");
        yard.Solid("row.b", 76.4f, 0f, 81.2f, RowZ, "container_rust");
        yard.Solid("row.c", 81.2f, 0f, StackX, RowZ, "container_blue");
        yard.Solid("box.a", 78.6f, 5.6f, 84.6f, 8.2f, "container_red");
        yard.Solid("box.b", 69.4f, 13.4f, 75.4f, Beam, "container_blue");
        yard.Solid("box.c", 78.6f, 13.4f, 84.6f, Beam, "container_green");
        yard.Solid("stack.n", StackX, 0f, GapX, 5.6f, "container_green");
        yard.Solid("stack.m", StackX, 5.6f, GapX, 11.6f, "container_rust");
        yard.Solid("stack.s", StackX, 11.6f, GapX, Beam, "container_blue");
        yard.Build();
        s.RailTheSides(yard);
        foreach (string deck in s.Along(yard, x: CargoX))
        {
            b.Link(Well, deck, fence: true);
        }

        // Under the hood: the stair up from the second hold, and the hatch at its head.
        RoomDef Shaft(RoomDef room) => Below(room) with { Ambient = new Vector3(0.2f, 0.19f, 0.17f) };
        string foot = b.Box(AftFoot, CargoX + Wall, 9f + Wall, 67.5f, 11.6f - Wall, HoldY, MainY + 2.3f, ShaftLook, Shaft);
        IReadOnlyList<string> steps = b.Steps("aft.stair", new Vector2(67.5f, 9f + Wall), Vector2.UnitX, Vector2.UnitY, 2f, 24, 0.3f, HoldY, 0.2f, MainY + 2.3f, ShaftLook, Shaft);
        string head = b.Box(AftHead, 74.7f, 9f + Wall, 76.4f - Wall, 11.6f - Wall, MainY, MainY + 2.3f, ShaftLook, Shaft);
        b.Link(foot, steps[0]);
        b.Link(steps[^1], head);
        b.Doorway(HoldTwo, foot, new Vector2(CargoX + Wall / 2f, 10.3f), 1.2f, 2.1f, Frame);
        string outside = s.At(76.8f, HatchAt.Y);
        if (b.Doorway(head, outside, HatchAt, 1.2f, 2.1f, Frame, HatchDoor).Count == 0)
        {
            s.Trouble.Add("The hatch at the head of the stair could not be cut.");
        }

        b.Lamp("aft.stair.lamp", steps[12], new Vector3(71.25f, MainY + 2.15f, 10.3f), WarmLamp, 9f);
        b.Lamp("aft.hatch.lamp", outside, new Vector3(76.6f, MainY + 2.5f, HatchAt.Y), RedLamp, 6f);

        // The stair of crates in the fore port corner, between the rail and a container's side, and the
        // row of containers it leads onto: railed to seaward, and looked down from on the inboard side.
        IReadOnlyList<string> ramp = b.Steps("ramp", new Vector2(RampX, 0f), Vector2.UnitX, Vector2.UnitY, RowZ, 14, 0.3f, MainY, 0.2f, UpperY + 1.1f, new RoomLook("container_rust", "crate_wood", "container_rust"),
            room => Open(room) with { RailEdges = [0, 2], TextureMetres = 1.4f });
        b.Link(s.At(RampX - 0.5f, 1.6f), ramp[0]);
        string row = b.Box(CargoRow, RowX, 0f, StackX, RowZ, UpperY, UpperY + 1.1f, TopLook, room => Open(room) with { RailEdges = [North], TextureMetres = 2.6f });
        b.Link(ramp[^1], row);
        foreach (string deck in s.Beside(yard, RowX, 0f, StackX, RowZ))
        {
            b.Link(row, deck, fence: true);
        }

        // The top of the stack: railed all round, and seen and shot over on every side. The deck forward
        // of it and the gap aft of it are joined to it through its rails, so that no side of it is a
        // rail with an opening in it (which is drawn as a wall).
        string top = b.Box(CargoTop, StackX, 0f, GapX, Beam, UpperY, UpperY + 1.1f, TopLook, room => Open(room) with { RailEdges = [North, South], TextureMetres = 2.6f });
        b.Link(row, top);
        foreach (string deck in s.Along(yard, x: StackX, east: true))
        {
            b.Link(deck, top, fence: true);
        }

        // The strip of deck between the cargo and the house: nobody gets down to it. It is there so that
        // from the gallery, and from the bridge's windows, the whole length of her is seen over the rails.
        RoomDef GapDeck(RoomDef room, int side) => Open(room) with { RailEdges = [side], EdgeTextures = ["ship_house", "ship_house", "ship_house", "ship_house"] };
        string gapPort = b.Box(GapPort, GapX, 0f, HouseX, 7f, MainY, MainY + 1.1f, DeckLook, room => GapDeck(room, North));
        string gapStarboard = b.Box(GapStarboard, GapX, 9f, HouseX, Beam, MainY, MainY + 1.1f, DeckLook, room => GapDeck(room, South));
        b.Link(top, gapPort, fence: true);
        b.Link(top, gapStarboard, fence: true);

        // The gangway's place: a room that is always there and is not drawn. What is seen is the
        // gangway itself (DressGangway), which hangs over it until the winch is worked. The gate at its
        // head lets go when the gangway has landed.
        string gangway = b.Box(Gangway, GapX + Wall, 7f, HouseX, 9f, UpperY, UpperY + 1.1f, new RoomLook("clear", "clear", "clear"), room => Open(room) with { RailHeight = 1f });
        if (b.Doorway(top, gangway, GangwayGate, 1.6f, 2.2f, GratingLook, GateDoor).Count == 0)
        {
            s.Trouble.Add("The gangway's gate could not be cut.");
        }

        b.Prop("gangway.winch.drum", top, new Vector3(94.6f, UpperY, 4.4f), new Vector3(95.6f, UpperY + 1.1f, 5.6f), "hull_rust", 0.8f);
        b.Device(new DeviceDef
        {
            Id = GangwayWinch, Room = top, Position = new Vector3(94.56f, UpperY + 0.9f, 5f), Kind = DeviceKind.Recorder, UseSeconds = WinchSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("LOWER THE GANGWAY", "LOWERED", GangwayComing),
        });
        b.Lamp("gangway.lamp", top, new Vector3(95.4f, UpperY + 2.6f, 6.6f), RedLamp, 7f);
        b.Prop("gangway.lamp.post", top, new Vector3(95.3f, UpperY, 6.5f), new Vector3(95.5f, UpperY + 2.55f, 6.7f), "hull_rust", 1f);
    }

    /// <summary>
    /// The gangway and what it hangs from: a frame of two posts against the house's front with a boom
    /// out over the gap, a fall from the boom, and in a sling on the fall the gangway itself, hoisted.
    /// Working the winch brings it down (<see cref="MissionDef.Changes"/>).
    /// </summary>
    private static void DressGangway(Site s)
    {
        LevelBuilder b = s.Builder;
        const float postX0 = FrontX - 1f, postX1 = FrontX - 0.78f, boomY = UpperY + 6.2f, mid = 98.15f;
        s.Put("gangway.post.n", GalleryPort, postX0, 6.78f, postX1, 7f, boomY + 0.2f - UpperY, "hull_rust");
        s.Put("gangway.post.s", GalleryStarboard, postX0, 9f, postX1, 9.22f, boomY + 0.2f - UpperY, "hull_rust");
        b.Scenery("gangway.frame", Gallery, new Vector3(postX0, boomY, 6.78f), new Vector3(postX1, boomY + 0.2f, 9.22f), "hull_rust", 1f);
        b.Scenery("gangway.boom", Gallery, new Vector3(GapX + 0.6f, boomY, 7.9f), new Vector3(postX0, boomY + 0.2f, 8.1f), "hull_rust", 1f);

        // Hoisted: everything that comes down is put where it hangs, and travels from there.
        float up = GangwayHoist, floor = UpperY, railTop = floor + 1f, spreader = floor + 1.8f;
        b.Staged(GangwaySpan[0], Gangway, new Vector3(GapX + 0.05f, floor - 0.14f + up, 7.02f), new Vector3(HouseX, floor - 0.01f + up, 8.98f), "grating", 1f);
        b.Staged(GangwaySpan[1], Gangway, new Vector3(GapX + Wall, floor - 0.01f + up, 7f), new Vector3(HouseX, railTop + up, 7.04f), "railing", 1f);
        b.Staged(GangwaySpan[2], Gangway, new Vector3(GapX + Wall, floor - 0.01f + up, 8.96f), new Vector3(HouseX, railTop + up, 9f), "railing", 1f);
        b.Staged(GangwaySpan[3], Gangway, new Vector3(mid - 0.03f, railTop + up, 7f), new Vector3(mid + 0.03f, spreader + up, 7.06f), "gun_steel", 1f);
        b.Staged(GangwaySpan[4], Gangway, new Vector3(mid - 0.03f, railTop + up, 8.94f), new Vector3(mid + 0.03f, spreader + up, 9f), "gun_steel", 1f);
        b.Staged(GangwaySpan[5], Gangway, new Vector3(mid - 0.05f, spreader + up, 7f), new Vector3(mid + 0.05f, spreader + 0.1f + up, 9f), "gun_steel", 1f);

        // The fall: what is always there, from the boom to where the sling hangs hoisted; and the
        // length paid out below that, which is there once the gangway has landed.
        b.Scenery("gangway.fall.up", Gangway, new Vector3(mid - 0.03f, spreader + 0.1f + up, 7.97f), new Vector3(mid + 0.03f, boomY, 8.03f), "gun_steel", 1f);
        b.Staged(GangwayFall, Gangway, new Vector3(mid - 0.03f, spreader + 0.1f, 7.97f), new Vector3(mid + 0.03f, spreader + 0.1f + up, 8.03f), "gun_steel", 1f);
    }
}
