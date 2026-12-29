using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>RETREAT's ground (R53): that it is one place, that there is a way through it and back, and that nobody stands in a tree.</summary>
public sealed class RetreatTests
{
    private static readonly LevelDef Def = Retreat.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static readonly RoutePlanner Planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));

    private static bool CanWalk(Vector3 from, string room, Vector3 to, string toRoom) =>
        Planner.Plan(from, World.RoomIndex(room), to, World.RoomIndex(toRoom), new RoutePath());

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Retreat.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Level level = Bays.BuildRig(Retreat.Bay, RigTime.Day, -1, []);
        Assert.True(level.Problems.Count == 0, string.Join("\n", level.Problems));
        foreach (string clearance in (string[])["agent", "secret", "covert"])
        {
            GameSim sim = Bays.NewSim(level, Retreat.Bay, Difficulty.Find(clearance));
            Assert.True(sim.Mission.Problems.Count == 0, clearance + ": " + string.Join("\n", sim.Mission.Problems));
            Assert.Equal(Retreat.Living, level.Rooms[sim.Player.Room].Def.Id);
            Assert.Empty(sim.Weapons.Slots);
        }
    }

    /// <summary>Nobody stands, walks to, or is put down inside a thing, nor does anything to be picked up lie in one.</summary>
    [Fact]
    public void NobodyIsPutInsideAThing()
    {
        List<string> stuck = [];
        IEnumerable<(string Id, Vector3 At)> places =
        [
            .. Def.Figures.Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Select(pad => (pad.Id, pad.Position)),
            .. Def.Mission!.Taken!.Cast.Select(one => (one.Who + "'s mark", new Vector3(one.Mark.X, Retreat.ValleyY, one.Mark.Y))),
        ];
        foreach ((string id, Vector3 at) in places)
        {
            foreach (PropDef prop in Def.Props.Where(prop => !prop.Scenery && at.Y + 1.7f > prop.Min.Y && at.Y + 0.35f < prop.Max.Y))
            {
                if (at.X > prop.Min.X - 0.3f && at.X < prop.Max.X + 0.3f && at.Z > prop.Min.Z - 0.3f && at.Z < prop.Max.Z + 0.3f)
                {
                    stuck.Add($"{id} at {at} is in {prop.Id}, {prop.Min} to {prop.Max}");
                }
            }
        }

        Assert.True(stuck.Count == 0, string.Join("\n", stuck));
    }

    /// <summary>Everyone, and everything there is to pick up or work, can be got to from the clearing; and the clearing from there, so nothing missed is lost.</summary>
    [Fact]
    public void EverythingCanBeReached_AndComeBackFrom()
    {
        List<string> cut = [];
        PadDef start = World.FindPad(Retreat.StartPad)!;
        foreach ((string id, Vector3 at, string room) in Def.Figures.Where(figure => !figure.Id.StartsWith("offer.", StringComparison.Ordinal)).Select(figure => (figure.Id, figure.Position, figure.Room))
            .Concat(Def.Pads.Select(pad => (pad.Id, pad.Position, pad.Room))).Concat(Def.Items.Where(item => item.Kind == ItemKind.Charge).Select(item => (item.Id, item.Position with { Z = item.Position.Z + 0.9f }, item.Room))))
        {
            if (!CanWalk(start.Position, start.Room, at, room))
            {
                cut.Add("to " + id);
            }
            else if (!CanWalk(at, room, start.Position, start.Room))
            {
                cut.Add("back from " + id);
            }
        }

        Assert.True(cut.Count == 0, "no way " + string.Join("; ", cut));
    }

    /// <summary>The gun room, the back gate and the long room are shut until there is a reason.</summary>
    [Fact]
    public void TheCupboard_TheGate_AndTheLongRoom_AreShut()
    {
        GameSim sim = Bays.NewSim(World, Retreat.Bay, Difficulty.Find("agent"));
        foreach ((Vector2 at, float y) in ((Vector2, float)[])[(Retreat.GunDoor, Retreat.ShelfY), (Retreat.BackGate, Retreat.ShelfY), (Retreat.HallDoor, Retreat.ValleyY)])
        {
            int door = SilverSight.Sim.Gear.Devices.DoorNear(World, at, y);
            Assert.True(door >= 0 && sim.State.DoorLocked[door], $"the door at {at}");
        }
    }

    /// <summary>Gavin: "Sparrows pistol only and body armor at home". One vest, there; and no gun lying anywhere else.</summary>
    [Fact]
    public void ThereIsOnePistol_AndOneVest_AtHome()
    {
        Assert.Equal(Retreat.GunRoom, Assert.Single(Def.Items, item => item.Kind == ItemKind.Armour).Room);
        Assert.Equal("wren9", Assert.Single(Def.Items, item => item.Kind == ItemKind.Weapon && item.Weapon != "coconut").Weapon);
        Assert.Equal(4, Def.Items.Count(item => item.Kind == ItemKind.Charge));
    }

    /// <summary>Nothing hangs over the place a helicopter puts its men down but the helicopter.</summary>
    [Fact]
    public void TheRopes_HangInClearAir()
    {
        foreach (Vector2 at in (Vector2[])[Retreat.BeachDrop, Retreat.TrackDrop, Retreat.StreamDrop])
        {
            PropDef? over = Def.Props.FirstOrDefault(prop => !prop.Id.StartsWith("heli.", StringComparison.Ordinal) && prop.Min.X < at.X + 2f && prop.Max.X > at.X - 2f && prop.Min.Z < at.Y + 0.6f && prop.Max.Z > at.Y - 0.6f);
            Assert.True(over is null, $"{over?.Id} is under or over the ropes at {at}");
        }
    }
}
