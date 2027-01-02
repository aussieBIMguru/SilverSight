using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>FACTORY (R67): that the works is whole, that there are two ways through each part of it, and that nobody and nothing is where it can't be.</summary>
public sealed class FactoryTests
{
    internal static readonly LevelDef Def = Factory.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static bool CanWalk(Vector3 from, Vector3 to, params string[] without)
    {
        Level world = without.Length == 0 ? World : Level.Build(Def with { Portals = [.. Def.Portals.Where(portal => !without.Contains(portal.RoomA) && !without.Contains(portal.RoomB))] });
        RoutePlanner planner = new(world, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp) { KeepsOff = true });
        return planner.Plan(from, world.FindRoom(from + Vector3.UnitY * 0.3f), to, world.FindRoom(to + Vector3.UnitY * 0.3f), new RoutePath());
    }

    private static Vector3 Pad(string id) => Def.Pads.Single(pad => pad.Id == id).Position;

    private static Vector3 At(float x, float z) => new(x, 0f, z);

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Factory.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(World.Problems.Count == 0, string.Join("\n", World.Problems));
        string[] found = [.. LevelCheck.Problems(Def).Where(problem => problem.Severity == CheckSeverity.Error).Select(problem => problem.Text).Where(text => !text.Contains("'start'", StringComparison.Ordinal) && !text.Contains("'jet'", StringComparison.Ordinal))];
        Assert.True(found.Length == 0, string.Join("\n", found));
    }

    [Fact]
    public void EverythingIndoorsCanBeWalkedTo()
    {
        Vector3 start = Pad("crate.out");
        (string Name, Vector3 At)[] places =
        [
            ("dispatch", At(6f, -2f)), ("the machining hall", At(-3f, -45f)), ("the lockers", At(-28f, -25f)), ("the canteen", At(-29f, -36f)), ("the tools", At(-29f, -52f)), ("inspection", At(30.7f, -37f)), ("the plant", At(29.5f, -52f)),
            ("the passage", At(-3f, -68f)), ("the stores", At(-30f, -74f + 2f)), ("the assembly hall", At(0f, -108f)), ("the drawings", At(-27f, -97f)), ("the laboratory", At(27f, -104f)),
        ];
        string[] wrong = [.. places.Where(place => !CanWalk(start, place.At) || !CanWalk(place.At, start)).Select(place => place.Name)];
        Assert.True(wrong.Length == 0, "no way to or from " + string.Join(", ", wrong));
    }

    [Fact]
    public void ThereAreTwoWaysThroughEachPart()
    {
        Vector3 goods = Pad("crate.out"), hall = At(-10.4f, -25f), far = At(-3f, -58f), assembly = At(-3f, -79f);
        Assert.True(CanWalk(goods, hall, Factory.Lockers), "by the hall's own door");
        Assert.True(CanWalk(goods, At(-22f, -30f), Factory.Machining), "through the lockers");
        Assert.True(CanWalk(At(-22f, -30f), At(-22f, -51f), Factory.Machining), "by the canteen and the tools");
        Assert.True(CanWalk(assembly, far, Factory.Tunnel, Factory.Stores, Factory.Clean), "back along the passage");
        Assert.True(CanWalk(assembly, far, Factory.Spine, Factory.Tunnel), "back through the stores");

        // The line is the one way in, and runs the whole way without a gap in it.
        PropDef[] line = [.. ((string[])[Factory.LineIn, Factory.LineThrough, Factory.LineOut]).Select(id => Def.Props.Single(prop => prop.Id == id))];
        Assert.Equal(line[0].Min.Z, line[1].Max.Z, 3);
        Assert.Equal(line[1].Min.Z, line[2].Max.Z, 3);
    }

    /// <summary>"Can we make it that you have to take the belt upward to the main area, the door locks from the inside": from every side but the hall's own, and with the hint for it.</summary>
    [Fact]
    public void TheAssemblyHallIsShutFromOutside_AndOpensFromInside_AndQuillSaysHowElseToGetIn()
    {
        Assert.Equal(Factory.InnerDoors.Count, World.Portals.Count(portal => portal.Door >= 0 && (portal.A.Y + portal.B.Y) / 2f is > -76.5f and < -75.2f));
        foreach (Vector2 doorway in Factory.InnerDoors)
        {
            GameSim sim = Playing();
            sim.Guards.Frozen = true;
            sim.Mission.FinishForPicture(Factory.FirstTalk);
            List<string> said = [];
            void Run(int steps, CommandButtons buttons = CommandButtons.None)
            {
                for (int i = 0; i < steps; i++)
                {
                    sim.Step(PlayerCommand.Idle with { Buttons = buttons }, 1f / 60f);
                    said.AddRange(sim.Messages);
                    sim.Messages.Clear();
                }
            }

            Run(60 * 5);
            int door = SilverSight.Sim.Gear.Devices.DoorNear(World, doorway, 0f);
            sim.Player.Place(World, At(doorway.X, doorway.Y + 1f), 0f);
            Run(30);
            Run(1, CommandButtons.Use);
            Run(60);
            Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(door));
            Assert.Contains("LOCKED FROM THE INSIDE", said);
            Run(60 * 60);
            Assert.True(said.Any(line => line.Contains("BEING A BOX AGAIN", StringComparison.Ordinal)), $"{doorway}: {string.Join("\n", said)}");

            sim.Player.Place(World, At(doorway.X, doorway.Y - 1f), MathF.PI);
            Run(30);
            Run(1, CommandButtons.Use);
            Run(10);
            Assert.NotEqual(DoorPhase.Closed, sim.Doors.Phase(door));

            // And it is a way back in from then on, shut or not.
            sim.Player.Place(World, At(doorway.X, doorway.Y + 1f), 0f);
            Run(120);
            if (sim.Doors.Phase(door) == DoorPhase.Open)
            {
                Run(1, CommandButtons.Use);
            }

            Run(60 * 6);
            Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(door));
            Run(1, CommandButtons.Use);
            Run(10);
            Assert.NotEqual(DoorPhase.Closed, sim.Doors.Phase(door));
        }
    }

    /// <summary>Two of Quill's lines waited for an objective that was not given until after they were wanted, and were lost: one on the machines, and one on the ring for whoever takes the line first.</summary>
    [Theory]
    [InlineData(-10.4f, -25f, "THOUSANDTH OF A HAIR")]
    [InlineData(-9f, -79.8f, "IT'S A RING")]
    public void QuillSaysWhatHeSees_WhoeverHasYetToTakeThePart(float x, float z, string words)
    {
        GameSim sim = Playing();
        sim.Guards.Frozen = true;
        sim.Player.Place(World, At(x, z), 0f);
        bool said = false;
        for (int i = 0; i < 60 * 60 && !said; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            said = sim.Messages.Any(line => line.Contains(words, StringComparison.Ordinal));
            sim.Messages.Clear();
        }

        Assert.True(said);
    }

    /// <summary>"If I turn around in the box at the start the box clips out and I can't see it": it was drawn with a room the player had yet to come to.</summary>
    [Fact]
    public void TheCrateIsInTheRoomThePlayerIsIn_AllTheWay()
    {
        GameSim sim = Bays.NewSim(World, Factory.Bay, Difficulty.Find("agent"), seed: 1u);
        int[] crate = [.. Enumerable.Range(0, World.Props.Count).Where(prop => World.Props[prop].Def.Id.StartsWith(Factory.Crate, StringComparison.Ordinal))];
        Assert.NotEmpty(crate);
        sim.Step(PlayerCommand.Idle, 1f / 60f);
        Assert.Equal(Factory.Intake, World.Rooms[sim.Player.Room].Def.Id);
        for (int i = 0; i < 60 * 20 && sim.Stow == StowStage.Carried; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            float x = sim.Player.Position.X;
            if (MathF.Abs(x + 20f) > 0.8f)
            {
                Assert.All(crate, prop => Assert.Equal(sim.Player.Room, World.RoomOfProp(sim.State, prop)));
            }
        }

        Assert.Equal(StowStage.Arrived, sim.Stow);
    }

    /// <summary>
    /// "There's still a crate at the end of the conveyor when you come in that you clash with" (Gavin): the one left behind was hidden until
    /// then in the rules, but built into the room's own mesh, which is drawn whole whatever the rules say.
    /// </summary>
    [Fact]
    public void WhatIsLeftOfTheCrate_IsNotSeenUntilThePlayerIsOutOfIt()
    {
        PropDef left = Def.Props.Single(prop => prop.Id == Factory.OpenCrate);
        Assert.True(left.Breaks > 0, "Baked into its room, it can't be hidden.");
        GameSim sim = Bays.NewSim(World, Factory.Bay, Difficulty.Find("agent"), seed: 1u);
        int index = Enumerable.Range(0, World.Props.Count).Single(prop => World.Props[prop].Def.Id == Factory.OpenCrate);
        for (int i = 0; i < 60 * 30 && sim.Stow != StowStage.Arrived; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            Assert.True(sim.State.PropGone[index]);
        }

        for (int i = 0; i < 60 * 5; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i % 2 == 0 ? CommandButtons.Use : CommandButtons.None }, 1f / 60f);
        }

        Assert.Equal(StowStage.None, sim.Stow);
        Assert.False(sim.State.PropGone[index]);
    }

    /// <summary>What covers the end of the line is under a rider's eyes, not round them.</summary>
    [Fact]
    public void NothingAtTheEndOfTheLineIsAsHighAsARider()
    {
        PropDef line = Def.Props.Single(prop => prop.Id == Factory.LineOut);
        PropDef[] there = [.. Def.Props.Where(prop => !prop.Id.StartsWith(Factory.LineOut, StringComparison.Ordinal) && prop.Max.X > line.Min.X + 0.3f && prop.Min.X < line.Max.X - 0.3f && prop.Max.Z > line.Min.Z - 2f && prop.Min.Z < line.Max.Z - 0.1f && prop.Min.Y < 2f)];
        Assert.All(there, prop => Assert.True(prop.Max.Y <= line.Max.Y + 0.2f, $"{prop.Id} is {prop.Max.Y:0.00} m high"));
    }

    /// <summary>Each talk can be heard from behind something, and the glass office from the floor: nobody has to stand in the open for it.</summary>
    [Fact]
    public void BothTalksCanBeHeard_FromBehindCover()
    {
        LevelState state = new(World);
        foreach ((string who, Vector3 from) in ((string, Vector3)[])[(Factory.ManagerOnTheFloor, At(8.2f, -56.9f)), (Factory.ManagerOnTheFloor, At(-4.2f, -50f)), (Factory.ManagerAtTheWindow, At(0f, -88.2f)), (Factory.ManagerAtTheWindow, At(11.9f, -83.3f))])
        {
            FigureDef one = Def.Figures.Single(figure => figure.Id == who);
            ListenDef talk = Def.Mission!.Listening.Single(listen => listen.Who == who);
            Vector3 eye = from + Vector3.UnitY * 1.6f, mouth = one.Position + Vector3.UnitY * 1.6f;
            Assert.InRange(Vector3.Distance(eye, mouth), 0f, talk.Metres);
            Assert.True(World.HasClearSight(state, eye, mouth, World.FindRoom(eye)) || World.HasLineOfSight(state, eye, mouth, World.FindRoom(eye)), $"{who} from {from}");
        }
    }

    [Fact]
    public void WhoeverComesByRope_LandsWhereTheyCanWalkFrom()
    {
        foreach (DropDef drop in Def.Mission!.Drops)
        {
            bool outside = drop.Helicopter is not null;
            Assert.All(drop.Lines, line => Assert.True(CanWalk(Pad(line.Landing), outside ? At(4f, 2f) : Pad("crate.out")), line.Landing));
        }
    }

    [Fact]
    public void EveryoneGetsOutByARoomToTheSide_ThatCanBeWalkedTo()
    {
        Assert.All(Def.Mission!.FleeTo, pad => Assert.True(CanWalk(Pad("crate.out"), Pad(pad)), pad));
    }

    /// <summary>Somebody at work two steps from a button could be stopped by nothing.</summary>
    [Fact]
    public void NobodyAtWorkStandsBesideAnAlarm()
    {
        foreach (FigureDef one in Def.Figures.Where(figure => figure.Guard is { Unarmed: true }))
        {
            Assert.All(Def.Buttons.Where(button => button.Action == ButtonAction.Alarm && button.Room == one.Room), button =>
                Assert.True(Vector3.Distance(button.Position, one.Position) >= 8f, $"{one.Id} is {Vector3.Distance(button.Position, one.Position):0.0} m from {button.Id}"));
        }
    }

    /// <summary>There is always a way by on the strip, whichever lorry is next, and time to take it.</summary>
    [Fact]
    public void TheStripCanBeSteered()
    {
        JetDef jet = Def.Mission!.Jet!;
        PropDef[] way = [.. Def.Props.Where(prop => prop.Id.StartsWith(Factory.OnTheStrip, StringComparison.Ordinal) && !prop.Scenery).OrderBy(prop => prop.Min.Z)];
        Assert.NotEmpty(way);
        foreach (PropDef lorry in way)
        {
            Assert.True(lorry.Min.X - jet.HalfWide > -jet.SteersMetres || lorry.Max.X + jet.HalfWide < jet.SteersMetres, lorry.Id);
            Assert.InRange(lorry.Min.Z, Factory.JetZ + 60f, Factory.JetZ + Factory.RunMetres);
        }
    }

    /// <summary>The jet went through a block of concrete three metres after it set off.</summary>
    [Fact]
    public void NothingStandsWhereTheJetGoes_ButWhatIsSteeredRound()
    {
        float half = Def.Mission!.Jet!.HalfWide;
        PropDef hull = Def.Props.Single(prop => prop.Id == Factory.JetHull);
        Assert.DoesNotContain(Def.Props, prop => !prop.Scenery && !prop.Ghost && prop.Texture != "clear" && prop.Id != Factory.JetHull && !prop.Id.StartsWith(Factory.OnTheStrip, StringComparison.Ordinal)
            && prop.Max.Z > hull.Max.Z && prop.Min.X < half && prop.Max.X > -half);
    }

    /// <summary>Each way into a room that the player may come by: the doorway, and a step inside it.</summary>
    private static readonly (string Into, float X, float Z, float InX, float InZ)[] WaysIn =
    [
        (Factory.Lockers, -20.15f, -14f, -1f, 0f), (Factory.Lockers, -20.15f, -25f, -1f, 0f), (Factory.Canteen, -29f, -28.15f, 0f, -1f), (Factory.Canteen, -20.15f, -43f, -1f, 0f), (Factory.Tools, -29f, -44.15f, 0f, -1f), (Factory.Tools, -20.15f, -50f, -1f, 0f),
        (Factory.Dispatch, -4f, -12.6f, 1f, 0f), (Factory.Dispatch, -4f, -2.6f, 1f, 0f), (Factory.Machining, -12f, -16.15f, 0f, -1f), (Factory.Machining, 10f, -16.15f, 0f, -1f), (Factory.Machining, -20.15f, -25f, 1f, 0f), (Factory.Machining, -20.15f, -43f, 1f, 0f),
        (Factory.Inspection, 20.15f, -13.4f, 1f, 0f), (Factory.Inspection, 20.15f, -27.4f, 1f, 0f), (Factory.Inspection, 29f, -40.15f, 0f, 1f), (Factory.Plant, 20.15f, -52f, 1f, 0f), (Factory.Plant, 29f, -40.15f, 0f, -1f),
        (Factory.Spine, -3f, -60.15f, 0f, -1f), (Factory.Stores, -26f, -60.15f, 0f, -1f), (Factory.Clean, 0.15f, -66f, 1f, 0f), (Factory.Clean, 14f, -75.85f, 0f, 1f),
        (Factory.Assembly, -3f, -75.85f, 0f, -1f), (Factory.Assembly, -20f, -75.85f, 0f, -1f), (Factory.Drawing, -24.15f, -88f, -1f, 0f), (Factory.Laboratory, 24.15f, -102f, 1f, 0f),
    ];

    /// <summary>As in CARRIER, where "some guards are facing doors from the get go".</summary>
    [Fact]
    public void NobodyStartsOutFacingAWayIn()
    {
        const float within = 18f, leastDegrees = 60f;
        LevelState state = new(World);
        List<string> wrong = [];
        foreach ((string into, float x, float z, float inX, float inZ) in WaysIn)
        {
            Vector3 eye = new(x + inX * 0.6f, 1.2f, z + inZ * 0.6f);
            int room = World.FindRoom(eye);
            Assert.Equal(into, World.Rooms[room].Def.Id);
            foreach (FigureDef one in Def.Figures.Where(figure => figure.Guard is { Hidden: false } && !Factory.Meridian.Contains(figure.Id)))
            {
                Vector3 head = one.Position + Vector3.UnitY * 1.55f, to = eye - head;
                float yaw = one.YawDegrees * MathF.PI / 180f;
                float off = MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(new Vector2(to.X, to.Z)), new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw))), -1f, 1f)) * 180f / MathF.PI;
                if (to.Length() < within && off < leastDegrees && World.HasLineOfSight(state, eye, head, room))
                {
                    wrong.Add($"{one.Id} faces the way into {into} at {x:0.0},{z:0.0}: {to.Length():0.0} m off, {off:0} degrees");
                }
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>People keep off belts, and the tunnel is all belt: the shortest way between the halls, and no way for them.</summary>
    [Fact]
    public void NobodyIsSentThroughTheTunnel()
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp) { KeepsOff = true });
        RoutePath path = new();
        Vector3 from = At(-16f, -84f), to = At(-10f, -50f);
        Assert.True(planner.Plan(from, World.FindRoom(from + Vector3.UnitY * 0.3f), to, World.FindRoom(to + Vector3.UnitY * 0.3f), path));
        int tunnel = World.FindRoom(new Vector3(-12f, 1f, -68f));
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 point = path.Point(i);
            Assert.True(point.X < -13.1f || point.X > -10.9f || point.Z > -60f || point.Z < -76f, $"{point}");
            Assert.NotEqual(tunnel, World.FindRoom(point + Vector3.UnitY * 0.5f));
        }
    }

    /// <summary>Crouched on the belt at the right moment, somebody gets to the other hall without meeting anything; at the wrong one they don't.</summary>
    [Fact]
    public void TheLineCanBeRidden_ByWhoeverPicksTheirMoment()
    {
        int through = 0, met = 0;
        for (int moment = 0; moment < 24; moment++)
        {
            GameSim sim = Bays.NewSim(World, Factory.Bay, Difficulty.Find("agent"), seed: 1u);
            sim.Guards.Frozen = true;
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            sim.Player.Place(sim.Level, new Vector3(-12f, 0.4f, -52f - moment * 0.25f), 0f);
            for (int i = 0; i < 60 * 24 && sim.MachinesMet == 0 && sim.Player.Position.Z > -79f; i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, 1f / 60f);
            }

            met += sim.MachinesMet > 0 ? 1 : 0;
            through += sim.MachinesMet == 0 && sim.Player.Position.Z <= -79f ? 1 : 0;
        }

        Assert.Equal(24, through + met);
        Assert.InRange(through, 2, 16);
    }

    private static GameSim Playing(string clearance = "agent")
    {
        GameSim sim = Bays.NewSim(World, Factory.Bay, Difficulty.Find(clearance), seed: 1u);

        // With nobody moving at the first step there is no crate to ride in.
        sim.Guards.Frozen = true;
        sim.Step(PlayerCommand.Idle, 1f / 60f);
        sim.Guards.Frozen = false;
        return sim;
    }

    /// <summary>Somebody put to sleep by the line and sent along it lay inside the tray at the end.</summary>
    [Fact]
    public void ABodyOffTheEndOfTheLine_LiesOnWhatIsThere()
    {
        GameSim sim = Playing();
        sim.Guards.Frozen = true;
        int figure = Enumerable.Range(0, World.Figures.Count).First(i => World.Figures[i].Def.Id == "crew.stores.1");
        sim.Figures.KnockOut(figure, sim.Seconds, null);
        for (int i = 0; i < 400; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }

        sim.Figures.Place(figure, new Vector3(-12f, 0.4f, -80.5f), 0f, World.FindRoom(new Vector3(-12f, 1f, -80.5f)));
        for (int i = 0; i < 240; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }

        Vector3 at = sim.Figures.States[figure].Position;
        Assert.DoesNotContain(Def.Props, prop => !prop.Scenery && !prop.Ghost && at.X > prop.Min.X && at.X < prop.Max.X && at.Z > prop.Min.Z && at.Z < prop.Max.Z && at.Y > prop.Min.Y - 0.01f && at.Y < prop.Max.Y - 0.02f);
        Assert.True(at.Z < -80.5f, $"{at}");
    }

    /// <summary>A jam inside the tunnel promised somebody who could not get there: they come to the end of it and look in.</summary>
    [Theory]
    [InlineData(-61.5f, -59f)]
    [InlineData(-72.15f, -77f)]
    public void AJamInTheTunnel_BringsSomebodyToTheNearerEndOfIt(float z, float lookZ)
    {
        // Under the bar, or where the arm swings, until they have been met.
        GameSim sim = Playing();
        for (int i = 0; i < 60 * 12 && sim.MachinesMet == 0; i++)
        {
            if (i % 120 == 0 || z < -70f)
            {
                sim.Player.Place(World, new Vector3(-12f, 0.4f, z), 0f);
                sim.Player.Land(0.4f);
            }

            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }

        Assert.True(sim.MachinesMet == 1, $"{sim.MachinesMet} met, at {sim.Player.Position}, {sim.Stow}, dead {sim.PlayerDead}, {sim.Mission.Outcome}, line {sim.LineRuns}");

        float nearest = float.MaxValue;
        for (int i = 0; i < 60 * 40; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, 1f / 60f);
            nearest = MathF.Min(nearest, sim.Guards.All.Where(guard => guard.Mind != GuardMind.Reserve).Min(guard => Vector2.Distance(new Vector2(-10.2f, lookZ), new Vector2(sim.Figures.States[guard.Figure].Position.X, sim.Figures.States[guard.Figure].Position.Z))));
        }

        // Near enough to look in: nobody was within a dozen metres before.
        Assert.InRange(nearest, 0f, 5f);
    }

    /// <summary>"N of M got out" counted the guards who stood and fought among those who had run.</summary>
    [Fact]
    public void OnlyThoseWhoRun_AreCountedAsRunning()
    {
        GameSim sim = Playing("covert");
        sim.BeginTruceForPicture();
        Assert.InRange(sim.TruceRan, 10, 40);
        Assert.Equal(sim.Guards.All.Count(guard => guard.LeavesFor is not null), sim.TruceRan);
    }

    /// <summary>The hum of the line went on after it had stopped for good.</summary>
    [Fact]
    public void WhenTheWorksIsClosed_TheLineIsHeardToStop()
    {
        GameSim sim = Playing();
        foreach (string done in (string[])[Factory.FirstTalk, Factory.Part, Factory.Loud])
        {
            sim.Mission.FinishForPicture(done);
        }

        bool stopped = false;
        for (int i = 0; i < 60; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            stopped |= sim.Events.Any(happened => happened.Kind == SimEventKind.LineStopped);
        }

        Assert.True(stopped);
        Assert.False(sim.LineRuns);
    }

    [Fact]
    public void ThereIsAlwaysARifleToBeHad_OnTheWayOut()
    {
        foreach (string room in (string[])[Factory.Dispatch, Factory.Apron])
        {
            Assert.Contains(Def.Items, item => item.Room == room && item.Weapon == "krieg" && item.BackAfterSeconds > 0f);
        }
    }

    /// <summary>What stands for the works being in the Meridian's pay is on no sign, and no line of the quiet half says it aloud but Eagle's briefing.</summary>
    [Fact]
    public void QuillNeverSaysWhatHeThinksItIs()
    {
        string all = string.Join(" ", Def.Mission!.Cues.Select(cue => cue.Line).Concat(Def.Mission.Listening.SelectMany(talk => talk.Said).Select(line => line.Text))).ToLowerInvariant();
        foreach (string word in (string[])["space", "satellite", "orbit", "rocket", "sunlight", "undersea"])
        {
            Assert.DoesNotContain(word, all, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void MoreOfThemComeAtEachClearance_AndAHelmetIsMetOnEveryOne()
    {
        FigureDef[] meridian = [.. Def.Figures.Where(figure => Factory.Meridian.Contains(figure.Id))];
        int On(params string[] from) => meridian.Count(one => from.Contains(one.Guard!.From));
        int agent = On("agent"), secret = On("agent", "secret"), covert = On("agent", "secret", "covert");
        Assert.True(agent < secret && secret < covert, $"{agent}, {secret}, {covert}");
        Assert.Contains(meridian, one => one.Outfit == "helmet_guard" && one.Guard!.From == "agent");
    }
}
