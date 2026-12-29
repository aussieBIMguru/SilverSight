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
using Xunit.Abstractions;
using Plane = SilverSight.Sim.Levels.Plane;

namespace SilverSight.Tests.Missions;

/// <summary>What is new in PLANE (R52), a rule at a time: men behind seats, the side door, a grenade in an aeroplane, a copy to stay with, and being taken.</summary>
public sealed class PlaneSystemsTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    private static readonly Level Built = Bays.BuildRig(Plane.Bay, RigTime.Day, -1, []), WithGrenade = Bays.BuildRig(Plane.GrenadeBay, RigTime.Day, -1, []);

    internal static GameSim NewSim(string clearance = "agent", uint seed = 7u, bool grenade = false) =>
        Bays.NewSim(grenade ? WithGrenade : Built, grenade ? Plane.GrenadeBay : Plane.Bay, Difficulty.Find(clearance), seed: seed);

    internal static void Put(GameSim sim, float x, float z, float yaw = -90f, float y = Plane.UpperY) => sim.Player.Place(sim.Level, new Vector3(x, y, z), yaw * MathF.PI / 180f);

    /// <summary>Lets time go by. With <paramref name="heals"/> the player is mended every step, and so is there to be fought for as long as it takes.</summary>
    internal static void Wait(GameSim sim, float seconds, Action? each = null, bool heals = false)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            if (heals)
            {
                sim.Vitals.Heal(100f);
            }

            each?.Invoke();
        }
    }

    /// <summary>How high the middle of somebody's head is over the cabin's floor, as they are drawn and hit.</summary>
    private static float HeadHeight(GameSim sim, int figure)
    {
        Span<Matrix4x4> parts = stackalloc Matrix4x4[Enum.GetValues<SilverSight.Sim.Bodies.BodyPart>().Length];
        sim.Figures.PlaceParts(figure, sim.Seconds, parts);
        return parts[(int)SilverSight.Sim.Bodies.BodyPart.Head].Translation.Y - Plane.UpperY;
    }

    private static int Guard(GameSim sim, string id) => sim.Guards.All.ToList().FindIndex(guard => guard.Id == id);

    /// <summary>Does what there is to do up to and including the panel, without playing it.</summary>
    internal static void HackTheDoor(GameSim sim)
    {
        sim.Guards.Frozen = true;
        foreach ((string id, float x, float z, float yaw) in ((string, float, float, float)[])[(Plane.Boxes[0], 26.7f, 3.4f, 180f), (Plane.Boxes[1], 46.7f, -3.4f, 0f), (Plane.Boxes[2], 55f, -2.6f, -90f), (Plane.CaseSpot, 37.3f, -2.5f, 0f)])
        {
            Put(sim, x, z, yaw, 0f);
            Work(sim, id);
        }

        Put(sim, 57f, 1.5f);
        Wait(sim, 0.1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("up"));
        Put(sim, 104.4f, 1.3f, 0f);
        Work(sim, Plane.DoorPanel);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("door"));
    }

    /// <summary>Looks at a thing from where the player stands and holds Use until it is worked, as a person does.</summary>
    internal static void Work(GameSim sim, string device)
    {
        int index = sim.Level.Def.Devices.ToList().FindIndex(one => one.Id == device);
        DeviceStatus status = sim.Devices.Status[index];
        Vector3 to = Vector3.Normalize(sim.Level.Def.Devices[index].Position - sim.Player.Eye);
        sim.Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Asin(to.Y), 10f);
        string prompt = string.Empty;
        for (int i = 0; i < 60 * 8 && !status.Planted && !Worked(); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
            sim.Vitals.Heal(100f);
            prompt = sim.Devices.Prompt.Text.Length > 0 ? sim.Devices.Prompt.Text : prompt;
        }

        Assert.True(status.Planted || Worked(), $"{device} was never worked from {sim.Player.Position}: {prompt}, {status.State} {status.Progress:0.00}");
        Wait(sim, 2f * Step);

        bool Worked() => status.Opened || (device == Plane.CaseSpot && sim.Mission.StateOf("canister") == ObjectiveState.Done);
    }

    /// <summary>He is down behind the back of the seat, out of sight; he comes up over it or out past it to fire; and he goes down again.</summary>
    [Fact]
    public void AManInTheSeats_GetsDown_ComesUpToFire_AndGoesDownAgain()
    {
        GameSim sim = NewSim();
        Put(sim, 63.2f, -2.1f);
        Dictionary<CoverStage, float> spent = [];
        HashSet<string> down = [], shot = [];
        float lowest = 9f;
        Wait(sim, 30f, () =>
        {
            for (int i = 0; i < sim.Guards.All.Count; i++)
            {
                CoverStage stage = sim.Guards.CoverOf(i);
                GuardState guard = sim.Guards.All[i];
                spent[stage] = spent.GetValueOrDefault(stage) + Step;
                if (stage == CoverStage.Down)
                {
                    down.Add(guard.Id);
                    lowest = MathF.Min(lowest, HeadHeight(sim, guard.Figure));
                }

                if (stage is CoverStage.Over or CoverStage.Beside && guard.BurstLeft > 0)
                {
                    shot.Add(guard.Id);
                }
            }
        }, heals: true);
        output.WriteLine($"down {spent.GetValueOrDefault(CoverStage.Down):0.0}, over {spent.GetValueOrDefault(CoverStage.Over):0.0}, beside {spent.GetValueOrDefault(CoverStage.Beside):0.0}, going {spent.GetValueOrDefault(CoverStage.Going):0.0}; {string.Join(",", down)}; fired {string.Join(",", shot)}; head {lowest:0.00}");
        Assert.True(down.Count >= 3, $"only {down.Count} ever got down");
        Assert.True(shot.Count >= 3, $"only {shot.Count} ever fired from cover");
        Assert.True(spent.GetValueOrDefault(CoverStage.Over) > 1f && spent.GetValueOrDefault(CoverStage.Beside) > 1f);
        Assert.True(lowest < Plane.SeatHigh - 0.12f, $"the middle of his head is {lowest:0.00} up behind a back of {Plane.SeatHigh}");
    }

    /// <summary>A man who is down cannot be hit over the seat, from as near as the next row but one.</summary>
    [Fact]
    public void AManWhoIsDown_IsBehindTheSeat()
    {
        GameSim sim = NewSim();
        Put(sim, 63.2f, -2.1f);
        int seen = 0, looked = 0;
        int[] been = new int[sim.Guards.All.Count];
        Wait(sim, 30f, () =>
        {
            for (int i = 0; i < sim.Guards.All.Count; i++)
            {
                // Once he has got down: that takes him a moment, and he can be shot in it.
                been[i] = sim.Guards.CoverOf(i) == CoverStage.Down ? been[i] + 1 : 0;
                if (been[i] < 25 || sim.Figures.States[sim.Guards.All[i].Figure].IsDown)
                {
                    continue;
                }

                FigureState body = sim.Figures.States[sim.Guards.All[i].Figure];
                looked++;
                seen += sim.Level.HasLineOfSight(sim.State, sim.ViewEye, body.Position + Vector3.UnitY * HeadHeight(sim, sim.Guards.All[i].Figure), sim.Player.Room) ? 1 : 0;
            }
        }, heals: true);
        output.WriteLine($"{seen} of {looked}");
        Assert.True(looked > 300 && seen < looked * 0.15f, $"in the open for {seen} of {looked} steps spent down");
    }

    /// <summary>Come round to his side of it, and he does not stay crouching there with his back to the seat.</summary>
    [Fact]
    public void OnceSomebodyIsRoundHisSide_HeLeavesIt()
    {
        GameSim sim = NewSim();
        Put(sim, 63.2f, -2.1f);
        int who = -1;
        for (int i = 0; i < 60 * 30 && who < 0; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
            who = Enumerable.Range(0, sim.Guards.All.Count).FirstOrDefault(one => sim.Guards.CoverOf(one) == CoverStage.Down, -1);
        }

        Assert.True(who >= 0);
        Vector3 at = sim.Figures.States[sim.Guards.All[who].Figure].Position;
        Put(sim, at.X + 2.4f, at.Z < 0f ? -Plane.Aisle : Plane.Aisle, 90f);
        Wait(sim, 2.5f, heals: true);
        Assert.Equal(CoverStage.None, sim.Guards.CoverOf(who));
    }

    /// <summary>Gavin: "a series of henchmen laying down heavy fire". They are up as soon as you are in there, and they do not come out from behind it.</summary>
    [Fact]
    public void TheMenDugIn_WakeAtOnce_AndStayWhereTheyAre()
    {
        GameSim sim = NewSim();
        Put(sim, 107.6f, 0f);
        int shots = 0;
        Wait(sim, 25f, () => { shots += sim.Events.Count(e => e.Kind == SimEventKind.GuardFired); sim.Events.Clear(); }, heals: true);
        output.WriteLine($"{shots} shots in 25 s");
        Assert.True(shots > 60, $"only {shots} shots");
        foreach (string id in Plane.Holders)
        {
            int guard = Guard(sim, id);
            if (guard >= 0 && sim.Guards.All[guard].Mind != GuardMind.Reserve && !sim.Figures.States[sim.Guards.All[guard].Figure].Absent)
            {
                Assert.True(sim.Figures.States[sim.Guards.All[guard].Figure].Position.X > 117f, $"{id} came out to {sim.Figures.States[sim.Guards.All[guard].Figure].Position}");
            }
        }
    }

    /// <summary>Nobody aboard throws one, for as long as you like to stand there.</summary>
    [Fact]
    public void NobodyThrowsAGrenade()
    {
        foreach (float x in (float[])[63.2f, 107.6f])
        {
            GameSim sim = NewSim("covert");
            Put(sim, x, -2.1f);
            Wait(sim, 40f, heals: true);
            Assert.False(sim.PlayerDead, string.Join(" / ", sim.Messages));
            Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.Explosion);
            Assert.True(sim.Guards.HoldGrenades);
        }
    }

    /// <summary>The door goes a few seconds after the panel, and everybody dug in goes out of it. Behind the bulkhead you feel nothing.</summary>
    [Fact]
    public void TheSideDoor_TakesEveryManInTheBay_AndNotSomebodyBehindTheBulkhead()
    {
        GameSim sim = NewSim("covert");
        HackTheDoor(sim);
        sim.Guards.Frozen = false;
        Vector3 stood = sim.Player.Position;
        List<int> details = [];
        Wait(sim, 12f, () => { details.AddRange(sim.Events.Where(e => e.Kind == SimEventKind.SideDoor).Select(e => e.Detail)); sim.Events.Clear(); }, heals: true);
        Assert.Equal(BlowoutStage.Over, sim.Blowout);
        Assert.Equal([1, 2, 3], details);
        Assert.False(sim.PlayerDead);
        Assert.True(Vector3.Distance(stood, sim.Player.Position) < 0.2f);
        Assert.True(sim.BlownOut >= 8, $"{sim.BlownOut} went out");
        Assert.All(Plane.Holders, id => Assert.True(sim.Figures.States[sim.Guards.All[Guard(sim, id)].Figure].Absent, id));

        // It is shut again, and not a wall short of one.
        Assert.All(sim.State.PropShift, shift => Assert.Equal(Vector3.Zero, shift));
    }

    /// <summary>In the aisle you go out with them, and the screen says so; a row in from it, you do not.</summary>
    [Theory]
    [InlineData(110.9f, 2.1f, true)]
    [InlineData(121f, -2.1f, true)]
    [InlineData(119.4f, 3.5f, false)]
    [InlineData(109.3f, 0f, false)]
    [InlineData(110.95f, -3.4f, false)]
    public void TheSideDoor_TakesWhoeverIsLoose(float x, float z, bool goes)
    {
        GameSim sim = NewSim();
        HackTheDoor(sim);
        Put(sim, x, z);
        Wait(sim, 12f);
        Assert.Equal(goes, sim.PlayerDead);
        Assert.Equal(goes, sim.Messages.Contains("YOU WENT OUT OF THE SIDE DOOR WITH THEM"));
    }

    /// <summary>There is time from the first warning to get out of the aisle.</summary>
    [Fact]
    public void ThereIsTimeToGetOutOfTheAisle()
    {
        GameSim sim = NewSim();
        HackTheDoor(sim);
        Put(sim, 109.3f, 2.1f, 0f);
        Wait(sim, 1.2f);
        for (int i = 0; i < 60 * 12; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = i < 60 ? new Vector2(0f, 1f) : Vector2.Zero }, Step);
        }

        Assert.False(sim.PlayerDead, string.Join(" / ", sim.Messages));
    }

    /// <summary>Gavin: "make it that you can throw grenades but they blow up the plane", and "if theres a guard around they say something like" it.</summary>
    [Theory]
    [InlineData(64f, true)]
    [InlineData(1.4f, false)]
    public void AGrenade_IsTheEndOfThePlane_AndTheNearestManSaysSo(float x, bool company)
    {
        GameSim sim = NewSim(grenade: true);
        Put(sim, x, company ? -2.1f : 0f, y: company ? Plane.UpperY : 0f);
        int slot = sim.Weapons.SlotOf("grenade");
        Assert.True(slot >= 0);
        List<string> said = [];
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        Wait(sim, 1.5f, heals: true);
        for (int i = 0; i < 60 * 9 && !sim.PlayerDead; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i < 30 ? CommandButtons.Fire : CommandButtons.None }, Step);
            if (!sim.PlayerDead)
            {
                sim.Vitals.Heal(100f);
            }

            said.AddRange(sim.Guards.Spoken.Select(line => line.Text));
            sim.Guards.Spoken.Clear();
        }

        output.WriteLine($"{string.Join(" / ", sim.Messages)}: {string.Join(" / ", said)}");
        Assert.Equal(company, said.Any(line => GuardLines.PinPulled.Contains(line)));
        Assert.True(sim.PlayerDead);
        Assert.Contains("YOU BLEW UP THE PLANE YOU WERE IN", sim.Messages);
    }

    /// <summary>Gavin: "when the grenade goes off, it needs to cause a chain reaction blast first then we die. Death cause is Plane explosion".</summary>
    [Theory]
    [InlineData(64f, 72f)]
    [InlineData(64f, 65f)]
    [InlineData(132.4f, 100f)]
    public void ABlast_SetsOffAChain_AndOnlyTheLastOfItKills(float standing, float blast)
    {
        GameSim sim = NewSim(grenade: true);
        Put(sim, standing, 0f);
        sim.Step(PlayerCommand.Idle, Step);
        int before = sim.Explosions;
        sim.Explode(new Vector3(blast, Plane.UpperY + 1f, 0f), 6f, 200f);
        Assert.True(sim.LosingThePlane);
        float health = sim.Vitals.Health, lasted = 0f;
        int seen = 0;
        while (!sim.PlayerDead && lasted < 10f)
        {
            seen = sim.Explosions - before;
            Assert.Equal(health, sim.Vitals.Health);
            sim.Step(PlayerCommand.Idle, Step);
            lasted += Step;
        }

        output.WriteLine($"{seen} blasts, dead after {lasted:0.00} s of {sim.CauseOfDeath}");
        Assert.True(seen >= 8, $"only {seen} before the end");
        Assert.Equal(GameSim.PlaneLostSeconds, lasted, 0.1f);
        Assert.Equal("PLANE EXPLOSION", sim.CauseOfDeath);
        Assert.Single(sim.Messages, line => line == "YOU BLEW UP THE PLANE YOU WERE IN");
    }

    /// <summary>Gavin: "force perspective to the front when you come in cockpit, person needs to be behind us". Whatever is pressed, from the doorway on.</summary>
    [Theory]
    [InlineData(130.7f, 0f, -90f)]
    [InlineData(130.7f, 0.3f, 90f)]
    [InlineData(131.4f, -1.4f, 180f)]
    public void ComingIn_YouFaceTheFront_AndTheVoiceIsBehindYou(float x, float z, float yaw)
    {
        GameSim sim = NewSim();
        HackTheDoor(sim);
        Wait(sim, 11f);
        Put(sim, x, z, yaw);
        Vector3? from = null;
        for (int i = 0; i < 60 * 14; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, -1f), LookYaw = 0.1f, LookPitch = 0.05f, Buttons = CommandButtons.Fire }, Step);
            if (sim.TakenSeconds > 1.5f)
            {
                Assert.True(sim.Player.Forward.X > 0.95f, $"facing {sim.Player.Forward} at {sim.TakenSeconds:0.0} s");
            }

            foreach (SpokenLine line in sim.Guards.Spoken.Where(line => line.Story))
            {
                from ??= line.Position;
                Assert.True(line.Position.X < sim.Player.Position.X - 1f);
            }

            sim.Guards.Spoken.Clear();
        }

        Assert.NotNull(from);
        Assert.InRange(Vector2.Distance(new Vector2(sim.Player.Position.X, sim.Player.Position.Z), new Vector2(132.4f, 0f)), 0f, 0.25f);
    }

    /// <summary>Gavin: "leaving the room resets that countdown and Quill saying he needs us to stay close to the computer".</summary>
    [Fact]
    public void TheCopyStartsAgain_IfYouLeaveTheRoom()
    {
        GameSim sim = NewSim("covert");
        sim.Guards.Frozen = true;
        Put(sim, 37.9f, 0f);
        int device = sim.Level.Def.Devices.ToList().FindIndex(one => one.Id == Plane.Computer);
        DeviceStatus copy = sim.Devices.Status[device];
        Work(sim, Plane.Computer);
        Wait(sim, 20f);
        float ran = copy.Timer;
        Assert.InRange(ran, Plane.CopySeconds - 21f, Plane.CopySeconds - 19f);

        // Knocked through the door and straight back: nothing lost.
        Put(sim, 42.4f, -3.7f);
        Wait(sim, 0.5f);
        Put(sim, 40.2f, 0f, 90f);
        Wait(sim, 0.1f);
        Assert.True(copy.Timer < ran);
        Assert.Equal(0, sim.CopyRestarts);

        List<string> heard = [];
        Put(sim, 42.4f, -3.7f);
        Wait(sim, 5f, () => { heard.AddRange(sim.Messages); sim.Messages.Clear(); });
        Assert.Equal(1, sim.CopyRestarts);
        Assert.Equal(Plane.CopySeconds, copy.Timer, 0.1f);
        Assert.Contains(heard, line => line.Contains("STAY BY THE COMPUTER", StringComparison.Ordinal));
        Put(sim, 40.2f, 0f, 90f);
        Wait(sim, Plane.CopySeconds + 1f);
        Assert.True(copy.Ready);
    }

    /// <summary>Gavin: "a minute of assault as guards come in both a left and right entry door".</summary>
    [Fact]
    public void WhileItCopies_TheyComeByBothDoors_UntilNearTheEnd()
    {
        GameSim sim = NewSim("covert");
        Put(sim, 37.9f, 0f);
        Work(sim, Plane.Computer);
        Dictionary<string, float> came = [];
        float at = 0f;
        Wait(sim, Plane.CopySeconds, () =>
        {
            at += Step;
            for (int i = 0; i < sim.Guards.All.Count; i++)
            {
                GuardState guard = sim.Guards.All[i];
                FigureState body = sim.Figures.States[guard.Figure];
                if (guard.Id.StartsWith("cabin.", StringComparison.Ordinal) && body.Room >= 0 && sim.Level.Rooms[body.Room].Def.Id == Plane.Cabin)
                {
                    came.TryAdd(guard.Id, at);
                }
            }
        }, heals: true);
        output.WriteLine(string.Join(", ", came.OrderBy(one => one.Value).Select(one => $"{one.Key} {one.Value:0}")));
        Assert.Contains(came, one => one.Key.Contains("port", StringComparison.Ordinal));
        Assert.Contains(came, one => one.Key.Contains("starboard", StringComparison.Ordinal));
        Assert.True(came.Count >= 7, $"{came.Count} of 8 got in");
        Assert.InRange(came.Values.Min(), 3f, 16f);
        Assert.InRange(came.Values.Max(), 45f, 60f);
    }

    /// <summary>Nobody at the controls; a voice; and it is over, and counts, with nothing the player does making any difference.</summary>
    [Fact]
    public void AtTheEnd_ThereIsNobodyThere_AndYouAreTaken()
    {
        GameSim sim = NewSim();
        HackTheDoor(sim);
        Wait(sim, 11f);
        Put(sim, 128f, 0f);
        Wait(sim, 0.2f);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, Plane.DeckDoor, Plane.UpperY);
        Assert.False(sim.State.DoorLocked[door]);
        Put(sim, 132.4f, 0f);
        List<(float At, string Text)> said = [];
        float at = 0f;
        for (int i = 0; i < 60 * 40 && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            // Trying to run and to shoot, the whole time.
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, -1f), Buttons = CommandButtons.Fire }, Step);
            at += Step;
            said.AddRange(sim.Guards.Spoken.Where(line => line.Story).Select(line => (at, line.Text)));
            sim.Guards.Spoken.Clear();
        }

        Assert.Equal([.. Plane.LastWords.Select(line => line.Text)], said.Select(line => line.Text));
        Assert.All(said.Zip(Plane.LastWords), pair => Assert.Equal(pair.Second.At, pair.First.At, 0.1f));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(Plane.FlightDeck, sim.Level.Rooms[sim.Player.Room].Def.Id);
        Assert.True(sim.State.DoorLocked[door]);
        Assert.Equal("MISSING IN ACTION", sim.Level.Def.Mission!.EndStamp);
    }

    /// <summary>With the cold cases still not photographed, the flight deck is only a flight deck.</summary>
    [Fact]
    public void NobodySpeaks_WhileThereIsStillSomethingToDo()
    {
        GameSim sim = NewSim();
        sim.Guards.Frozen = true;
        Put(sim, 132.4f, 0f);
        Wait(sim, 8f);
        Assert.False(sim.TakenBegun);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }
}
