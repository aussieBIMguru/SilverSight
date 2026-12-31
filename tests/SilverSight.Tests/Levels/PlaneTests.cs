using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Plane = SilverSight.Sim.Levels.Plane;

namespace SilverSight.Tests.Levels;

/// <summary>PLANE's ground (R52): that it is one place, that there is a way through it, that nobody stands in a seat, and that there is one vest.</summary>
public sealed class PlaneTests
{
    private static readonly LevelDef Def = Plane.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static bool CanWalk(Vector3 from, string room, Vector3 to, string toRoom)
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(from, World.RoomIndex(room), to, World.RoomIndex(toRoom), new RoutePath());
    }

    [Theory]
    [InlineData(Plane.Bay)]
    [InlineData(Plane.GrenadeBay)]
    public void NothingWentWrongLayingItOut(string bay)
    {
        Plane.Build(out IReadOnlyList<string> problems, bay == Plane.GrenadeBay);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Level level = Bays.BuildRig(bay, RigTime.Day, -1, []);
        Assert.True(level.Problems.Count == 0, string.Join("\n", level.Problems));
        foreach (string clearance in (string[])["agent", "secret", "covert"])
        {
            GameSim sim = Bays.NewSim(level, bay, Difficulty.Find(clearance));
            Assert.True(sim.Mission.Problems.Count == 0, clearance + ": " + string.Join("\n", sim.Mission.Problems));
            Assert.Equal(Plane.Ramp, level.Rooms[sim.Player.Room].Def.Id);
        }
    }

    /// <summary>Nobody stands, waits, fights or is sent inside a thing.</summary>
    [Fact]
    public void NobodyIsPutInsideAThing()
    {
        List<string> stuck = [];
        IEnumerable<(string Id, Vector3 At)> places =
        [
            .. Def.Figures.Where(figure => figure.Id != Plane.VoiceBehind).Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Select(pad => (pad.Id, pad.Position)),
            .. Def.Mission!.Cabin!.Posts.Select((post, i) => ($"post {i} in {post.Room}", post.At)),
            .. Def.Mission.Cabin.Posts.Where(post => post.Beside is not null).Select((post, i) => ($"beside post {i} in {post.Room}", new Vector3(post.Beside!.Value.X, post.At.Y, post.Beside.Value.Y))),
        ];
        foreach ((string id, Vector3 at) in places)
        {
            foreach (PropDef prop in Def.Props.Where(prop => !prop.Scenery && at.Y + 1.7f > prop.Min.Y && at.Y + 0.35f < prop.Max.Y))
            {
                if (at.X > prop.Min.X - 0.25f && at.X < prop.Max.X + 0.25f && at.Z > prop.Min.Z - 0.25f && at.Z < prop.Max.Z + 0.25f)
                {
                    stuck.Add($"{id} at {at} is in {prop.Id}, {prop.Min} to {prop.Max}");
                }
            }
        }

        Assert.True(stuck.Count == 0, string.Join("\n", stuck));
    }

    /// <summary>Everybody can get to where the player will be, every man in a bay to every place in it he might fight from, and every man in the hold round his round.</summary>
    [Fact]
    public void EverybodyCanGetWhereTheyMayBeSent()
    {
        List<string> cut = [];
        PadDef start = World.FindPad(Plane.StartPad)!;
        foreach (FigureDef figure in Def.Figures.Where(figure => figure.Id != Plane.VoiceBehind))
        {
            if (figure.Position.Y > 1f)
            {
                // The computer, or the panel: nearest to where he is.
                (Vector3 at, string room) = figure.Room is Plane.Bunks or Plane.Landing ? (new Vector3(40.2f, Plane.UpperY, 0f), Plane.Cabin) : (new Vector3(104.4f, Plane.UpperY, 1f), Plane.Service);
                if (!CanWalk(figure.Position, figure.Room, at, room))
                {
                    cut.Add($"{figure.Id} to the player");
                }
            }
            else if (!CanWalk(start.Position, start.Room, figure.Position, figure.Room))
            {
                cut.Add($"the player to {figure.Id}");
            }

            foreach (CoverPostDef post in Def.Mission!.Cabin!.Posts.Where(post => post.Room == figure.Room))
            {
                if (!CanWalk(figure.Position, figure.Room, post.At, post.Room) || (post.Beside is Vector2 beside && !CanWalk(post.At, post.Room, new Vector3(beside.X, post.At.Y, beside.Y), post.Room)))
                {
                    cut.Add($"{figure.Id} to the place at {post.At}");
                }
            }
        }

        Assert.True(cut.Count == 0, "no way for: " + string.Join("; ", cut));
    }

    /// <summary>The cabin cannot be had until the boxes are open, nor the flight deck until the side door has gone.</summary>
    [Fact]
    public void TheStairIsShut_AndSoIsTheFlightDeck()
    {
        GameSim sim = Bays.NewSim(World, Plane.Bay, Difficulty.Find("agent"));
        foreach (Vector2 at in (Vector2[])[Plane.StairDoor, Plane.DeckDoor])
        {
            int door = SilverSight.Sim.Gear.Devices.DoorNear(World, at, at == Plane.StairDoor ? 0f : Plane.UpperY);
            Assert.True(door >= 0 && sim.State.DoorLocked[door], $"the door at {at}");
        }
    }

    /// <summary>Gavin: "body armor only given once between zones 1 and 2".</summary>
    [Fact]
    public void ThereIsOneVest_BetweenTheFirstBayAndTheSecond()
    {
        ItemDef vest = Assert.Single(Def.Items, item => item.Kind == ItemKind.Armour);
        Assert.Equal(Plane.Galley, vest.Room);
    }

    /// <summary>He leaves with one grenade or none, and a plane without it has nothing of the sort lying about in it.</summary>
    [Fact]
    public void TheOnlyGrenadeAboard_IsOneYouBrought()
    {
        Assert.DoesNotContain(Def.Items, item => item.Weapon == "grenade");
        Assert.DoesNotContain(Def.Mission!.Loadout, item => item.Weapon == "grenade");
        LoadoutItem brought = Assert.Single(Plane.Build(out _, grenade: true).Mission!.Loadout, item => item.Weapon == "grenade");
        GameSim sim = Bays.NewSim(Bays.BuildRig(Plane.GrenadeBay, RigTime.Day, -1, []), Plane.GrenadeBay, Difficulty.Find("agent"));
        SilverSight.Sim.Weapons.WeaponSlot slot = sim.Weapons.Slots[sim.Weapons.SlotOf(brought.Weapon)];
        Assert.Equal(1, slot.Magazine + slot.Reserve);
    }
}
