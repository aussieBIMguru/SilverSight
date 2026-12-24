using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Gear;

/// <summary>Doors, keys, glass and the device system (R7 P0 to P2).</summary>
public sealed class DeviceTests
{
    private static readonly PlayerCommand HoldUse = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly Vector3 ReaderAt = new(11.97f, 1.3f, 3.9f);

    /// <summary>
    /// Two rooms joined by a locked sliding door at x = 12, with a card reader on the west side of it, and the
    /// player standing at the reader, facing it.
    /// </summary>
    private static GameSim AtTheReader(CardLevel asks = CardLevel.Blue, Action<LevelBuilder>? extras = null, DoorDef? door = null)
    {
        Level level = TwoHalls(door ?? new DoorDef(DoorKind.Slide, "door_metal", Locked: true), b =>
        {
            b.Device(new DeviceDef { Id = "reader", Room = "west", Position = ReaderAt, Kind = DeviceKind.CardReader, Card = asks, Door = new Vector2(12.15f, 5f) });
            extras?.Invoke(b);
        });
        return Start(level, new Vector3(10.7f, 0f, 4.1f), yawDegrees: -90f);
    }

    private static int TheDoor(GameSim sim) => Devices.DoorNear(sim.Level, new Vector2(12.15f, 5f));

    [Fact]
    public void ALockedDoor_SaysSo_AndStaysShut()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", Locked: true), _ => { });
        GameSim sim = Start(level, new Vector3(11f, 0f, 5f), yawDegrees: -90f);

        sim.Step(HoldUse, Step);

        Assert.Contains("LOCKED", sim.Messages);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.Refused);
        Run(sim, 1f);
        Assert.Equal(0f, sim.State.DoorOpen[0]);
    }

    [Fact]
    public void AReader_NamesTheCardItWants_AndOpensItsDoorForIt()
    {
        GameSim sim = AtTheReader(extras: b => b.Item("card", "west", new Vector3(8f, 0f, 8f), ItemKind.Card, CardLevel.Blue));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(new UsePrompt("NEEDS BLUE CARD", 0f, false), sim.Devices.Prompt);

        // Without the card, holding Use does nothing but say no.
        Run(sim, 1f, HoldUse);
        Assert.True(sim.State.DoorLocked[TheDoor(sim)]);

        sim.Devices.Give(ItemKind.Card, CardLevel.Blue);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("USE CARD", sim.Devices.Prompt.Text);
        Assert.True(sim.Devices.Prompt.Possible);

        Clear(sim);
        Run(sim, Devices.CardSeconds + 0.05f, HoldUse);
        Assert.False(sim.State.DoorLocked[TheDoor(sim)]);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DeviceUsed);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DoorOpening);
        Assert.True(sim.Devices.Status[0].Opened);

        // It stays unlocked: once it has shut again, Use on the door itself opens it.
        Run(sim, 8f);
        Assert.Equal(0f, sim.State.DoorOpen[TheDoor(sim)]);
        Assert.True(sim.Devices.MayOpen(TheDoor(sim), sim.Player.Room, new Vector2(11f, 5f), out _));
    }

    [Theory]
    [InlineData(CardLevel.Red, CardLevel.Blue, true)]
    [InlineData(CardLevel.Amber, CardLevel.Amber, true)]
    [InlineData(CardLevel.Blue, CardLevel.Amber, false)]
    [InlineData(CardLevel.Amber, CardLevel.Red, false)]
    public void AHigherCard_OpensLowerReaders_ButNotTheOtherWayRound(CardLevel carried, CardLevel asked, bool opens)
    {
        GameSim sim = AtTheReader(asked);
        sim.Devices.Give(ItemKind.Card, carried);

        Run(sim, 1f, HoldUse);

        Assert.Equal(!opens, sim.State.DoorLocked[TheDoor(sim)]);
    }

    [Fact]
    public void WalkingOverACard_TakesIt_AndTheBestOneCounts()
    {
        Level level = Hall(b =>
        {
            b.Item("amber", "hall", new Vector3(22f, 0f, 5f), ItemKind.Card, CardLevel.Amber);
            b.Item("blue", "hall", new Vector3(24f, 0f, 5f), ItemKind.Card, CardLevel.Blue);
            b.Item("jammer", "hall", new Vector3(26f, 0f, 5f), ItemKind.Jammer);
            b.Item("cellar", "hall", new Vector3(28f, 0f, 5f), ItemKind.Key);
        });
        GameSim sim = Start(level, new Vector3(20f, 0f, 5f), yawDegrees: -90f);

        Run(sim, 5f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));

        Assert.Equal(CardLevel.Amber, sim.Devices.Card);
        Assert.True(sim.Devices.HasJammer);
        Assert.False(sim.Devices.HasDecoder);
        Assert.Contains("cellar", sim.Devices.Keys);
        Assert.All(sim.Devices.ItemTaken, taken => Assert.True(taken));
        Assert.Contains("AMBER KEYCARD", sim.Messages);
        Assert.Equal(4, sim.Events.Count(e => e.Kind == SimEventKind.ItemPickedUp));
    }

    [Fact]
    public void TheDecoder_OpensAnyReader_Slowly_Beeping_AndKeepsItsPlaceIfYouLetGo()
    {
        GameSim sim = AtTheReader(CardLevel.Red);
        sim.Devices.Give(ItemKind.Decoder);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("DECODE LOCK", sim.Devices.Prompt.Text);

        Run(sim, 3f, HoldUse);
        Assert.InRange(sim.Devices.Prompt.Progress, 0.48f, 0.52f);
        Assert.True(sim.State.DoorLocked[TheDoor(sim)]);

        // Let go for a second: the progress is still there.
        Run(sim, 1f);
        Assert.InRange(sim.Devices.Status[0].Progress, 0.48f, 0.52f);

        Run(sim, 3.1f, HoldUse);
        Assert.False(sim.State.DoorLocked[TheDoor(sim)]);
        Assert.InRange(sim.Events.Count(e => e.Kind == SimEventKind.DecoderBeep), 6, 9);
    }

    [Fact]
    public void AGuardNearEnough_HearsTheDecoder_AndACardMakesNoSound()
    {
        static GameSim WithGuard() => AtTheReader(CardLevel.Blue, b => b.Guard("g", "west", new Vector3(7.5f, 0f, 2f), 90f, Soldier()));

        GameSim decoding = WithGuard();
        decoding.Devices.Give(ItemKind.Decoder);
        Run(decoding, 2.5f, HoldUse);
        Assert.NotEqual(GuardMind.Post, decoding.Guards.All[0].Mind);

        GameSim carded = WithGuard();
        carded.Devices.Give(ItemKind.Card, CardLevel.Blue);
        Run(carded, 0.5f, HoldUse);
        Assert.Equal(GuardMind.Post, carded.Guards.All[0].Mind);
        Assert.Equal(0f, carded.Guards.All[0].Notice);
    }

    [Fact]
    public void AReaderThatHasBeenShot_JamsItsDoorShut_AndLeavesSomethingToFind()
    {
        GameSim sim = AtTheReader();
        sim.Devices.Give(ItemKind.Card, CardLevel.Red);

        Assert.True(sim.Devices.OnBulletHit(ReaderAt + new Vector3(0f, 0.1f, 0.1f), sim.Events, sim.Messages));

        Assert.Equal(DeviceState.Broken, sim.Devices.Status[0].State);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DeviceBroken);
        Assert.Equal(1, sim.Guards.TraceCount);
        Run(sim, 2f, HoldUse);
        Assert.True(sim.State.DoorLocked[TheDoor(sim)]);
        Assert.Equal(UsePrompt.None, sim.Devices.Prompt);

        // Shot after it had been opened, it locks the door again.
        GameSim opened = AtTheReader();
        opened.Devices.Give(ItemKind.Card, CardLevel.Blue);
        Run(opened, 0.5f, HoldUse);
        Assert.False(opened.State.DoorLocked[TheDoor(opened)]);
        opened.Devices.OnBulletHit(ReaderAt, opened.Events, opened.Messages);
        Assert.True(opened.State.DoorLocked[TheDoor(opened)]);
    }

    [Fact]
    public void AnOldLock_WantsItsOwnKey()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Swing, "door_wood", Locked: true), b => b.Device(new DeviceDef
        {
            Id = "lock",
            Room = "west",
            Position = ReaderAt,
            Kind = DeviceKind.KeyLock,
            Key = "cellar",
            Door = new Vector2(12.15f, 5f),
        }));
        GameSim sim = Start(level, new Vector3(10.7f, 0f, 4.1f), yawDegrees: -90f);
        sim.Devices.Give(ItemKind.Key, key: "attic");
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("NEEDS KEY", sim.Devices.Prompt.Text);

        sim.Devices.Give(ItemKind.Key, key: "cellar");
        Run(sim, Devices.KeySeconds + 0.1f, HoldUse);

        Assert.False(sim.State.DoorLocked[0]);
    }

    [Fact]
    public void AOneWayDoor_OpensFromOneSideOnly()
    {
        // Room A of this doorway's door is on the west side.
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", OneWay: true), _ => { });
        Portal portal = level.Portals[level.Doors[0]];
        Vector2 intoA = level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal;
        float handleSide = intoA.X > 0f ? 13.4f : 10.9f, blindSide = intoA.X > 0f ? 10.9f : 13.4f;

        GameSim blind = Start(level, new Vector3(blindSide, 0f, 5f), yawDegrees: blindSide < 12f ? -90f : 90f);
        blind.Step(HoldUse, Step);
        Assert.Contains("NO HANDLE THIS SIDE", blind.Messages);
        Run(blind, 1f);
        Assert.Equal(0f, blind.State.DoorOpen[0]);

        GameSim handle = Start(level, new Vector3(handleSide, 0f, 5f), yawDegrees: handleSide < 12f ? -90f : 90f);
        handle.Step(HoldUse, Step);
        Run(handle, 1f);
        Assert.True(handle.State.DoorOpen[0] > 0.5f);
    }

    [Fact]
    public void ThroughADoorsVisionPanel_YouCanSeeAndShoot_ButNotThroughTheRestOfIt()
    {
        Level windowed = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", Window: true), _ => { });
        Level plain = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), _ => { });
        LevelState state = new(windowed);
        Vector3 from = new(8f, 1.55f, 5f), to = new(16f, 1.55f, 5f), low = new(8f, 0.8f, 5f), lowTo = new(16f, 0.8f, 5f);

        Assert.True(windowed.HasLineOfSight(state, from, to));
        Assert.False(windowed.HasLineOfSight(state, low, lowTo));
        Assert.False(windowed.HasLineOfSight(state, from + Vector3.UnitZ * 0.5f, to + Vector3.UnitZ * 0.5f));
        Assert.False(plain.HasLineOfSight(new LevelState(plain), from, to));

        // A bullet at head height goes through the panel and on to the far wall; one at the waist stops at the door.
        Assert.True(windowed.RayCast(state, from, Vector3.UnitX, 40f, -1, out RayHit through));
        Assert.Equal(RayHitKind.Wall, through.Kind);
        Assert.True(windowed.RayCast(state, low, Vector3.UnitX, 40f, -1, out RayHit stopped));
        Assert.Equal(RayHitKind.Door, stopped.Kind);
    }

    [Fact]
    public void AGuard_SeesYouThroughAVisionPanel()
    {
        static float NoticeAfter(DoorDef door)
        {
            Level level = TwoHalls(door, b => b.Guard("g", "west", new Vector3(6f, 0f, 5f), -90f, Soldier()));
            GameSim sim = Start(level, new Vector3(16f, 0f, 5f));
            Run(sim, 0.6f);
            return sim.Guards.All[0].Notice;
        }

        Assert.Equal(0f, NoticeAfter(new DoorDef(DoorKind.Slide, "door_metal")));

        // His looks at the player's head and chest pass through the panel; the one at the legs meets the door.
        // So he notices, at two thirds of the rate he would in the open (0.67 in this time).
        Assert.InRange(NoticeAfter(new DoorDef(DoorKind.Slide, "door_metal", Window: true)), 0.3f, 0.55f);
    }

    [Fact]
    public void Glass_LetsSightThrough_StopsYou_AndBreaksAtTheFirstBullet_WhichGoesOnWeaker()
    {
        Level level = Hall(b =>
        {
            b.Glass("pane", "hall", new Vector3(14.98f, 0f, 0f), new Vector3(15.02f, 2.6f, 10f));
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(18f, 0f, 5f), gunAway: false);

        // He is on the far side of the pane and sees the player through it.
        Run(sim, 0.4f);
        Assert.True(sim.Guards.All[0].Notice > 0.1f);

        // Walking at it gets nowhere.
        Run(sim, 2f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));
        Assert.True(sim.Player.Position.X > 15.2f, $"the player got to x = {sim.Player.Position.X:0.00}");

        // The first shot breaks it and carries on with three quarters of its force (R9); the pane is then
        // gone for everyone.
        Clear(sim);
        float before = sim.Figures.States[0].Health;
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        SimEvent broke = Assert.Single(sim.Events, e => e.Kind == SimEventKind.GlassBroken);
        Assert.True(sim.State.PropGone[broke.Subject]);
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.BulletHit && e.Subject >= 0);

        // It struck his head, and a bullet in the head kills, weakened by the glass or not. (How much a round
        // keeps through glass is measured on a chest, in ArsenalTests.)
        Assert.Equal(Figures.FullHealth, before);
        Assert.True(sim.Figures.States[0].IsDown);
        Assert.Equal(1, sim.Guards.TraceCount);

        Run(sim, 2.5f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));
        Assert.True(sim.Player.Position.X < 14.5f, "with the pane gone there is nothing in the way");
    }

    [Fact]
    public void AGuardWhoGoesDown_LeavesHisCardForYou()
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(12f, 0f, 5f), -90f, new GuardDef(Carries: CardLevel.Amber)));
        GameSim sim = Start(level, new Vector3(10.6f, 0f, 5f), yawDegrees: -90f);
        Assert.Empty(sim.Devices.LooseCards);

        sim.Guards.OnStruck(0, sim.Player.Position, sim.Seconds, sim.Events);
        Run(sim, 0.2f);
        Assert.Equal(CardLevel.Amber, Assert.Single(sim.Devices.LooseCards).Card);

        Run(sim, 3f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));
        Assert.Equal(CardLevel.Amber, sim.Devices.Card);
        Assert.Empty(sim.Devices.LooseCards);
    }
}
