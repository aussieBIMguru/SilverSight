using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>The house as it was laid out again after Gavin's play-test (R49): its cards, its barred doors, the way through its bedrooms, and its lit floor.</summary>
public sealed class MansionHouseTests
{
    private const float Step = 1f / 60f;

    private static readonly Level Built = Bays.BuildRig(Mansion.Bay, RigTime.Day, -1, []);

    private static GameSim Begin()
    {
        GameSim sim = Bays.NewSim(Built, Mansion.Bay, Difficulty.Agent, seed: 7u);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    private static void Run(GameSim sim, float seconds, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }

    private static int DoorAt(Vector2 plan) => Enumerable.Range(0, Built.Doors.Count)
        .Single(door => Vector2.Distance((Built.Portals[Built.Doors[door]].A + Built.Portals[Built.Doors[door]].B) / 2f, plan) < 0.6f);

    private static PlayerCommand Towards(GameSim sim, Vector3 at, CommandButtons buttons)
    {
        Vector3 to = Vector3.Normalize(at - sim.ViewEye);
        return new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), MathF.Asin(to.Y) - sim.Player.Pitch, buttons);
    }

    /// <summary>Stands in front of a card reader and holds Use on it; true if its door is unlocked after.</summary>
    private static bool Swipe(GameSim sim, string reader, Vector3 feet)
    {
        int index = Enumerable.Range(0, sim.Level.Def.Devices.Count).Single(i => sim.Level.Def.Devices[i].Id == reader);
        Assert.True(sim.State.DoorLocked[sim.Devices.Status[index].Door], "it was open already");
        sim.Player.Place(sim.Level, feet, 0f);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(Towards(sim, sim.Level.Def.Devices[index].Position, i > 10 ? CommandButtons.Use : CommandButtons.None), Step);
        }

        return !sim.State.DoorLocked[sim.Devices.Status[index].Door];
    }

    /// <summary>Each of the two doors wants its own card, and the card lying in the house for it is one the player can pick up.</summary>
    [Theory]
    [InlineData("security.reader", Mansion.SecurityCard, 31f, Mansion.UpperY, 11f)]
    [InlineData("study.reader", Mansion.StudyCard, 7f, 0f, 13.4f)]
    public void ADoorWithAReader_OpensToItsCard_AndNotWithout(string reader, string card, float x, float y, float z)
    {
        Vector3 feet = new(x, y, z);
        Assert.False(Swipe(Begin(), reader, feet), "it opened to nobody's card");

        GameSim sim = Begin();
        Vector3 lies = sim.Level.Def.Items.Single(item => item.Id == card).Position;
        foreach (Vector2 beside in (Vector2[])[new(0.9f, 0f), new(-0.9f, 0f), new(0f, 0.9f), new(0f, -0.9f)])
        {
            Vector3 stands = new(lies.X + beside.X, Mansion.UpperY, lies.Z + beside.Y);
            if (Built.FindRoom(stands + Vector3.UnitY, -1) < 0)
            {
                continue;
            }

            sim.Player.Place(sim.Level, stands, 0f);
            for (int i = 0; i < 30; i++)
            {
                sim.Step(Towards(sim, lies, CommandButtons.Crouch | (i > 5 ? CommandButtons.Use : CommandButtons.None)) with { Move = new Vector2(0f, 0.6f) }, Step);
            }
        }

        Assert.NotEqual(CardLevel.None, sim.Devices.Card);
        Assert.True(Swipe(sim, reader, feet), $"holding {sim.Devices.Card}, it stayed shut");
    }

    /// <summary>"maybe just keycards in bedrooms": each lies in reach of somebody asleep, and nobody on his feet has one.</summary>
    [Fact]
    public void EveryCard_LiesByASleeper_AndNobodyCarriesOne()
    {
        ItemDef[] cards = [.. Built.Def.Items.Where(item => item.Kind == ItemKind.Card)];
        Assert.Equal([Mansion.SecurityCard, Mansion.StudyCard], cards.Select(card => card.Id));
        Assert.All(cards, card => Assert.Contains(Built.Def.Figures, figure => figure.Clip == "asleep" && figure.Room == card.Room && Vector3.Distance(figure.Position, card.Position) < 2.5f));
        Assert.DoesNotContain(Built.Def.Figures, figure => figure.Guard is { Carries: not CardLevel.None });
    }

    /// <summary>To the card and away again on crouched feet, and the sleeper never stirs. At a walk they wake, and at a run sooner.</summary>
    [Theory]
    [InlineData(Mansion.SecurityCard, 0, 9f, 5.6f)]
    [InlineData(Mansion.StudyCard, 1, 35f, 13.9f)]
    public void ACardByABed_IsTakenCrouched_AndWalkingWakesTheSleeper(string card, int sleeper, float fromX, float fromZ)
    {
        (float Most, bool Took, double At) Try(CommandButtons gait)
        {
            GameSim sim = Begin();
            Vector3 lies = sim.Level.Def.Items.Single(item => item.Id == card).Position;
            sim.Player.Place(sim.Level, new Vector3(fromX, Mansion.UpperY, fromZ), 0f);
            Run(sim, 0.5f, gait);
            double from = sim.Seconds;
            float most = 0f;
            bool Took() => sim.Devices.Card != CardLevel.None;
            for (int i = 0; i < 60 * 12 && most < 1f; i++)
            {
                // There, and then about beside the bed for as long as it takes.
                float left = Vector2.Distance(new Vector2(sim.Player.Position.X, sim.Player.Position.Z), new Vector2(lies.X, lies.Z));
                Vector2 move = !Took() && left > 0.8f ? new Vector2(0f, 1f) : Took() ? new Vector2(0f, i / 45 % 2 == 0 ? -1f : 1f) : Vector2.Zero;
                sim.Step(Towards(sim, lies, gait | (left < 1.3f && i % 2 == 0 ? CommandButtons.Use : CommandButtons.None)) with { Move = move }, Step);
                most = MathF.Max(most, sim.WakingOf(sleeper));
            }

            Assert.Equal(most >= 1f, sim.Messages.Contains(GameSim.WokeMessage));
            return (most, Took(), sim.Seconds - from);
        }

        (float most, bool took, _) = Try(CommandButtons.Crouch);
        Assert.True(took, "it was never in reach");
        Assert.True(most < 0.4f, $"stirred: {most}");
        (float walked, _, double walking) = Try(CommandButtons.Walk);
        Assert.True(walked >= 1f, $"walking only got to {walked}");
        (float ran, _, double running) = Try(CommandButtons.None);
        Assert.True(ran >= 1f && running < walking, $"running: {ran} after {running}");
    }

    /// <summary>"sleeping people face the wrong way around": heads on the pillow, feet at the foot.</summary>
    [Fact]
    public void Sleepers_LieWithTheirHeadsOnThePillow()
    {
        GameSim sim = Begin();
        foreach (string id in Mansion.Sleepers)
        {
            int figure = LairRun.Figure(sim.Level, id);
            Matrix4x4[] parts = new Matrix4x4[Enum.GetValues<SilverSight.Sim.Bodies.BodyPart>().Length];
            sim.Figures.PlaceParts(figure, sim.Seconds, parts);
            Vector3 head = parts[(int)SilverSight.Sim.Bodies.BodyPart.Head].Translation;
            Assert.True(Built.Props.Any(prop => prop.Def.Texture == "cloth_white" && prop.Def.Max.Y - prop.Def.Min.Y is > 0.1f and < 0.2f && MathF.Abs(prop.Def.Min.Y - Mansion.UpperY - 0.55f) < 0.01f
                && prop.Def.Min.X - 0.1f <= head.X && prop.Def.Max.X + 0.1f >= head.X && prop.Def.Min.Z <= head.Z && prop.Def.Max.Z >= head.Z), $"{id}'s head is at {head}");
        }
    }

    /// <summary>"they should get out of bed and run to the entry as well, and once theyre out of their room they set off an alarm": and not a moment before.</summary>
    [Theory]
    [InlineData(0, 6f, 5.6f)]
    [InlineData(1, 38f, 16.4f)]
    [InlineData(2, 6f, 17.4f)]
    public void AWokenSleeper_GetsUp_RunsOut_AndOnlyThenRaisesTheAlarm(int sleeper, float x, float z)
    {
        GameSim sim = Begin();
        FigureState body = sim.Figures.States[LairRun.Figure(sim.Level, Mansion.Sleepers[sleeper])];
        int bedroom = body.Room;
        WakeBy(sim, sleeper, x, z);
        double woke = sim.Seconds;
        while (body.Room == bedroom && sim.Seconds - woke < 15.0)
        {
            Assert.False(sim.Guards.AlarmOn, "it rang while they were still in the room");
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
        }

        Assert.InRange(sim.Seconds - woke, 2.0, 8.0);
        Run(sim, 0.2f);
        Assert.True(sim.Guards.AlarmOn);
        Assert.Equal(Mansion.UpperY, body.Position.Y, 1);
        for (int i = 0; i < 60 * 40 && Built.Rooms[body.Room].Def.Id != Mansion.Vestibule; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
        }

        Assert.Equal(Mansion.Vestibule, Built.Rooms[body.Room].Def.Id);
    }

    /// <summary>A blow before they are out of the door stops them, and nobody has been hurt; a bullet is another matter.</summary>
    [Fact]
    public void AWokenSleeper_CanBePutBackToSleep()
    {
        GameSim sim = Begin();
        int figure = LairRun.Figure(sim.Level, Mansion.Sleepers[0]);
        WakeBy(sim, 0, 6f, 5.6f);
        Run(sim, 2f, CommandButtons.Crouch);
        Assert.True(sim.Guards.OnStruck(figure, sim.Player.Position, sim.Seconds, sim.Events));
        Run(sim, 10f, CommandButtons.Crouch);
        Assert.False(sim.Guards.AlarmOn);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("guests"));

        sim = Begin();
        sim.Guards.OnStruck(figure, sim.Player.Position, sim.Seconds, sim.Events);
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("guests"));
    }

    private static void WakeBy(GameSim sim, int sleeper, float x, float z)
    {
        sim.Player.Place(sim.Level, new Vector3(x, Mansion.UpperY, z), 0f);
        for (int i = 0; i < 600 && sim.WakingOf(sleeper) < 1f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, i / 12 % 2 == 0 ? 1f : -1f) }, Step);
        }

        Assert.Equal(1f, sim.WakingOf(sleeper));
    }

    /// <summary>There is a warning before a sleeper wakes, and time to stop; and somebody who has stopped is forgotten.</summary>
    [Fact]
    public void ASleeperStirsFirst_AndSettles()
    {
        GameSim sim = Begin();
        sim.Player.Place(sim.Level, new Vector3(4f, Mansion.UpperY, 5.6f), MathF.PI / 2f);
        for (int i = 0; i < 600 && !sim.Messages.Contains(GameSim.StirsMessage); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Walk, Move = new Vector2(0f, i / 30 % 2 == 0 ? 1f : -1f) }, Step);
        }

        Assert.Contains(GameSim.StirsMessage, sim.Messages);
        Assert.InRange(sim.WakingOf(0), 0.1f, 0.6f);
        Run(sim, new SleepersDef([]).SettleSeconds);
        Assert.Equal(0f, sim.WakingOf(0));
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>A silenced shot on the landing wakes nobody in a bedroom; nor one from the far end of the room; one near the bed does.</summary>
    [Theory]
    [InlineData(14f, 9f, false)]
    [InlineData(5f, 5.6f, true)]
    [InlineData(11f, 6.2f, false)]
    public void ASilencedShot_WakesOnlyWhoIsNearIt(float x, float z, bool wakes)
    {
        GameSim sim = Begin();
        sim.Player.Place(sim.Level, new Vector3(x, Mansion.UpperY, z), MathF.PI);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Special }, Step);
        for (int i = 0; i < 240; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i == 200 ? CommandButtons.Fire : CommandButtons.None }, Step);
        }

        Assert.True(sim.Weapons.LastShotNoiseMetres is > 0f and <= 15f, $"not silenced: {sim.Weapons.LastShotNoiseMetres}");
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.ShotFired);
        Assert.Equal(wakes, sim.WakingOf(0) >= 1f);
    }

    /// <summary>"the bust line triggered on 1F, we need it to happen in that specific room": it is a joke about what is in front of you.</summary>
    [Theory]
    [InlineData(Mansion.BedNorth, 1.6f, Mansion.UpperY, 7.2f, false)]
    [InlineData(Mansion.Morning, 2f, 0f, 13f, false)]
    [InlineData(Mansion.Study, 3f, 0f, 7f, true)]
    public void TheBustIsRemarkedOn_OnlyInTheStudy(string room, float x, float y, float z, bool said)
    {
        GameSim sim = Begin();
        sim.Player.Place(sim.Level, new Vector3(x, y, z), 0f);
        Assert.Equal(room, Built.Rooms[sim.Player.Room].Def.Id);
        bool heard = false;
        for (int i = 0; i < 60 * 20; i++)
        {
            sim.Messages.Clear();
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            heard |= sim.Messages.Any(line => line.Contains("BUST", StringComparison.OrdinalIgnoreCase));
        }

        Assert.Equal(said, heard);
    }

    /// <summary>"forced to route through it more intentionally by barred doors": no card the player can hold opens an iron gate, from either side.</summary>
    [Fact]
    public void TheIronGates_NeverOpenToThePlayer()
    {
        GameSim sim = Begin();
        sim.Devices.Give(ItemKind.Card, CardLevel.Blue);
        sim.Devices.Give(ItemKind.Card, CardLevel.Amber);
        int[] gates = [.. Enumerable.Range(0, Built.Doors.Count).Where(door => Built.Portals[Built.Doors[door]].Def.Door!.Texture == "gate_iron" && Built.Portals[Built.Doors[door]].A.Y < 32f)];
        Assert.Equal(3, gates.Length);
        foreach (int gate in gates)
        {
            Portal portal = Built.Portals[Built.Doors[gate]];
            foreach (int room in (int[])[portal.RoomA, portal.RoomB])
            {
                Assert.False(sim.Devices.MayOpen(gate, room, Built.Rooms[room].Centre, out string _), $"opens from {Built.Rooms[room].Def.Id}");
            }
        }
    }

    /// <summary>"rooms quite dead end in nature, maybe they interconnect a bit more": the bedrooms run from one to the next through their bathrooms, and never touch the landing.</summary>
    [Fact]
    public void TheBedroomsRunOneIntoTheNext_WithoutTheLanding()
    {
        HashSet<int> landing = [.. new[] { Mansion.UpperNorth, Mansion.UpperSouth, Mansion.UpperWest, Mansion.UpperEast }.Select(Built.RoomIndex)];
        HashSet<int> reached = [Built.RoomIndex(Mansion.Dressing)];
        Queue<int> next = new(reached);
        while (next.TryDequeue(out int room))
        {
            foreach (Portal portal in Built.Portals.Where(portal => (portal.RoomA == room || portal.RoomB == room) && portal.Def.Door is not { Locked: true }))
            {
                int other = portal.RoomA == room ? portal.RoomB : portal.RoomA;
                if (Built.Rooms[other].Def.FloorY == Mansion.UpperY && !landing.Contains(other) && reached.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }

        Assert.All(new[] { Mansion.BathWest, Mansion.BedWest, Mansion.Sitting, Mansion.Master, Mansion.MasterBath, Mansion.Linen, Mansion.GuestBath, Mansion.Guest }, id => Assert.Contains(Built.RoomIndex(id), reached));
    }

    /// <summary>The lit joints lie in every wired room until the alarms are off, and in none after.</summary>
    [Fact]
    public void TheFloorGlows_UntilTheAlarmsAreOff()
    {
        GameSim sim = Begin();
        int[] sheets = [.. Enumerable.Range(0, Built.Props.Count).Where(i => Built.Props[i].Def.Id.StartsWith("live.", StringComparison.Ordinal))];
        Assert.Equal(Mansion.Wired.Length, sheets.Length);
        Assert.All(sheets, i => Assert.False(sim.State.PropGone[i]));
        sim.Player.Place(sim.Level, new Vector3(41.9f, Mansion.UpperY, 4f), -MathF.PI / 2f);
        Run(sim, 0.2f);
        Run(sim, Mansion.AlarmsSeconds + 0.5f, CommandButtons.Use);
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("alarms"));
        Assert.All(sheets, i => Assert.True(sim.State.PropGone[i]));
    }

    /// <summary>"security cameras to take out as well with shots on the way to the security room": the pistol you bring breaks one, from along the wall as well as from in front (it used to pass through), and the house stays quiet.</summary>
    [Theory]
    [InlineData(0, 14f, 12.5f)]
    [InlineData(1, 15.5f, 24f)]
    [InlineData(2, 30f, 17.5f)]
    public void ACameraOverTheLanding_IsShotOut_WithNoAlarm(int camera, float x, float z)
    {
        GameSim sim = Begin();
        int index = Enumerable.Range(0, Built.Def.Devices.Count).Single(i => Built.Def.Devices[i].Id == Mansion.Cameras[camera]);
        sim.Player.Place(sim.Level, new Vector3(x, Mansion.UpperY, z), 0f);
        for (int i = 0; i < 60 * 6 && sim.Devices.Status[index].State != DeviceState.Broken; i++)
        {
            sim.Step(Towards(sim, Built.Def.Devices[index].Position, CommandButtons.Aim | (i > 60 && i % 40 == 0 ? CommandButtons.Fire : CommandButtons.None)), Step);
        }

        Assert.Equal(DeviceState.Broken, sim.Devices.Status[index].State);
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>What is drawn only with its room has to be in it, or it vanishes from outside; and no tree stands on another: every board of firs is one tile high.</summary>
    [Fact]
    public void AnythingDrawnWithItsRoom_IsInIt_AndTheFirsAreOneRowHigh()
    {
        const float spill = 0.4f;
        foreach (Prop prop in Built.Props.Where(prop => prop.Def.Scenery && Built.Rooms[prop.Room].Def.SceneryInside))
        {
            Room room = Built.Rooms[prop.Room];
            Vector2 low = new(room.Def.Outline.Min(corner => corner.X) - spill, room.Def.Outline.Min(corner => corner.Y) - spill), high = new(room.Def.Outline.Max(corner => corner.X) + spill, room.Def.Outline.Max(corner => corner.Y) + spill);
            Assert.True(prop.Def.Min.X >= low.X && prop.Def.Min.Z >= low.Y && prop.Def.Max.X <= high.X && prop.Def.Max.Z <= high.Y, $"{prop.Def.Id} is outside {room.Def.Id}");
        }

        PropDef[] firs = [.. Built.Props.Select(prop => prop.Def).Where(prop => prop.Texture == "treeline")];
        Assert.NotEmpty(firs);
        Assert.All(firs, board => Assert.Equal(board.TextureMetres, board.Max.Y - board.Min.Y, 2));
        Assert.DoesNotContain(Built.Rooms, room => room.Def.Look.Wall == "treeline");
    }

    /// <summary>The voice breaks in on the handler part way through a sentence, never before the slip it corrects, and says all it came to say once.</summary>
    [Fact]
    public void AtTheLongTable_TheVoiceCorrectsTheHandler_AndThenWarnsYou()
    {
        GameSim sim = Begin();
        sim.Player.Place(sim.Level, new Vector3(19.5f, Mansion.BaseY, 30f), 0f);
        List<(double At, string Line)> said = [];
        for (int i = 0; i < 60 * 60; i++)
        {
            sim.Messages.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            said.AddRange(sim.Messages.Select(line => (sim.Seconds, line)));
        }

        int slip = said.FindIndex(line => line.Line.Contains("IT'S THEM WHO SENT", StringComparison.Ordinal));
        string all = string.Join("\n", said);
        Assert.True(slip >= 0, all);
        string[] after = ["'THEY' WHO SENT", "LITTLE BIRD", "ONE OF OUR VERY BEST", "GIVE YOURSELF UP", "DON'T ANSWER HIM"];
        for (int i = 0; i < after.Length; i++)
        {
            Assert.True(slip + 1 + i < said.Count && said[slip + 1 + i].Line.Contains(after[i], StringComparison.Ordinal), $"{after[i]} is not where it should be:\n{all}");
        }

        Assert.InRange(said[slip + 1].At - said[slip].At, 3.0, 7.0);
        Assert.Equal(1, said.Count(line => line.Line.Contains("LITTLE BIRD", StringComparison.Ordinal)));
    }

    /// <summary>"files should go in logical places": every paper and card in the house lies on top of a piece of furniture.</summary>
    [Fact]
    public void EveryPaperAndCard_LiesOnAPieceOfFurniture()
    {
        ItemDef[] papers = [.. Built.Def.Items.Where(item => item.Kind is ItemKind.Card or ItemKind.Quest && item.CarriedBy is null)];
        Assert.NotEmpty(papers);
        Assert.All(papers, paper => Assert.True(Built.Props.Any(prop => prop.Def.Min.X <= paper.Position.X && prop.Def.Max.X >= paper.Position.X && prop.Def.Min.Z <= paper.Position.Z && prop.Def.Max.Z >= paper.Position.Z
            && paper.Position.Y - prop.Def.Max.Y is > -0.05f and < 0.12f && prop.Def.Max.Y - Built.Rooms[Built.RoomIndex(paper.Room)].Def.FloorY > 0.3f), $"{paper.Id} hangs in the air, or is on the floor"));
    }
}