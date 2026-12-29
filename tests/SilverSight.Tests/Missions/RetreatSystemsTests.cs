using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Levels;

namespace SilverSight.Tests.Missions;

/// <summary>What is new in RETREAT (R53), a rule at a time: an offer made at gunpoint and a hand to shake, men on ropes behind and before you, the staff, and a coconut.</summary>
public sealed class RetreatSystemsTests
{
    private const float Step = 1f / 60f;

    private static readonly PlayerCommand Shake = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    private static FigureState Who(GameSim sim, string id) => sim.Figures.States[Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id)];

    private static void Run(GameSim sim, float seconds, PlayerCommand? command = null, Func<bool>? until = null, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
            each?.Invoke();
        }
    }

    /// <summary>Into the long room, and on until the hand is held out.</summary>
    private static GameSim InTheLongRoom(bool untilTheHand = true)
    {
        GameSim sim = RetreatWholeRun.AtTheLastDoor().Sim;
        sim.Player.Place(sim.Level, new Vector3(Retreat.HallDoor.X + 1.6f, Retreat.ValleyY, Retreat.HallDoor.Y), -MathF.PI / 2f);
        Run(sim, 0.1f);
        Assert.True(sim.TakenBegun);
        if (untilTheHand)
        {
            Run(sim, 80f, until: () => sim.HandOffered);
            Assert.True(sim.HandOffered);
        }

        return sim;
    }

    /// <summary>Nobody is to be seen before it; then six guns, a man who talks, and a man behind him, and nobody else in the world.</summary>
    [Fact]
    public void TheyStepOut_WithEveryGunOnYou()
    {
        GameSim sim = RetreatWholeRun.AtTheLastDoor().Sim;
        TakenCast[] cast = sim.Level.Def.Mission!.Taken!.Cast;
        Assert.Equal(8, cast.Length);
        Assert.All(cast, one => Assert.True(Who(sim, one.Who).Absent, one.Who));

        sim = InTheLongRoom();
        foreach (TakenCast one in cast)
        {
            FigureState body = Who(sim, one.Who);
            Assert.False(body.Absent, one.Who);
            Assert.True(Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), one.Mark) < 0.1f, $"{one.Who} is at {body.Position}, not {one.Mark}");
            Vector3 to = Vector3.Normalize((sim.Player.Position - body.Position) with { Y = 0f });
            Assert.True(Vector3.Dot(new Vector3(-MathF.Sin(body.Yaw), 0f, -MathF.Cos(body.Yaw)), to) > 0.98f, one.Who + " is not facing the player");
            Assert.Equal(one.Who is Retreat.Talker or Retreat.Behind, one.Gun is null);
            Assert.True(sim.Level.HasLineOfSight(sim.State, body.Position + Vector3.UnitY * 1.5f, sim.Player.Eye, body.Room), one.Who + " cannot see the player");
        }

        Assert.All(sim.Guards.All, guard => Assert.True(sim.Figures.States[guard.Figure].Absent || sim.Figures.States[guard.Figure].IsDown));
    }

    /// <summary>Gavin: "at gunpoint, which forces our view and position in a cutscene".</summary>
    [Fact]
    public void WhereYouStand_AndWhereYouLook_AreNotYours()
    {
        GameSim sim = InTheLongRoom(untilTheHand: false);
        Run(sim, 4f);
        PlayerCommand fighting = PlayerCommand.Idle with { Move = new Vector2(1f, -1f), LookYaw = 0.1f, LookPitch = -0.1f, Buttons = CommandButtons.Fire | CommandButtons.Jump };
        Run(sim, 20f, fighting, each: () =>
        {
            Assert.InRange(Vector2.Distance(new Vector2(sim.Player.Position.X, sim.Player.Position.Z), Retreat.Stand), 0f, 0.3f);
            Assert.True(sim.Player.Forward.X > 0.95f, $"looking {sim.Player.Forward}");
        });
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.False(sim.PlayerDead);
    }

    /// <summary>It is held, not tapped; let go, it goes back; and a key that was down already is no answer.</summary>
    [Fact]
    public void AHandIsShaken_ByHoldingUse()
    {
        GameSim sim = InTheLongRoom(untilTheHand: false);
        float hold = sim.Level.Def.Mission!.Taken!.Offer!.HoldSeconds;
        Run(sim, 80f, Shake, () => sim.HandOffered);
        Run(sim, hold * 3f, Shake);
        Assert.False(sim.HandShaken, "a key held since before the hand came out has agreed to it");
        Assert.True(sim.OfferPrompt.Text.Length > 0);

        Run(sim, 0.1f);
        Run(sim, hold * 0.6f, Shake);
        Assert.InRange(sim.OfferPrompt.Progress, 0.5f, 0.7f);
        Run(sim, hold);
        Assert.False(sim.HandShaken);
        Assert.Equal(0f, sim.OfferPrompt.Progress, 3);

        sim.Events.Clear();
        Run(sim, hold + 0.1f, Shake);
        Assert.True(sim.HandShaken);
        Assert.False(sim.HandOffered);
        Assert.Single(sim.Events, one => one.Kind == SimEventKind.HandShaken);
        Run(sim, 20f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    /// <summary>He can wait: it is never refused and never times out, and he says so once.</summary>
    [Fact]
    public void NotShakingIt_GetsYouNowhere()
    {
        GameSim sim = InTheLongRoom();
        List<string> said = [];
        Run(sim, 60f, each: () =>
        {
            said.AddRange(sim.Guards.Spoken.Where(line => line.Story).Select(line => line.Text));
            sim.Guards.Spoken.Clear();
        });
        Assert.True(sim.HandOffered);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Single(said, sim.Level.Def.Mission!.Taken!.Offer!.Waiting);
    }

    /// <summary>The arm is the player's own: not there until it is wanted, there while it is, and gone again.</summary>
    [Fact]
    public void YourOwnArm_ComesUpToMeetHis()
    {
        GameSim sim = InTheLongRoom();
        int[] arm = [.. Enumerable.Range(0, sim.Level.Def.Props.Count).Where(i => sim.Level.Def.Props[i].Id.StartsWith(Retreat.OwnArm, StringComparison.Ordinal))];
        Assert.NotEmpty(arm);
        Assert.All(arm, prop => Assert.True(sim.State.PropGone[prop]));
        Run(sim, 0.1f);
        Run(sim, 2f, Shake, () => sim.HandShaken);
        Assert.All(arm, prop => Assert.False(sim.State.PropGone[prop]));
        Run(sim, 4f);
        Assert.All(arm, prop => Assert.True(sim.State.PropGone[prop]));
    }

    /// <summary>Hask is in the player's ear, not in the room: nothing he says is said by anybody in it.</summary>
    [Fact]
    public void WhatHaskSays_IsHeardByYouAlone()
    {
        GameSim sim = InTheLongRoom(untilTheHand: false);
        bool onTheAir = false;
        Run(sim, 60f, each: () =>
        {
            Assert.DoesNotContain(sim.Guards.Spoken, line => Retreat.InYourEar.Contains(line.Text));
            onTheAir |= sim.Messages.Any(line => line.Contains("SHADOW SPARROW", StringComparison.Ordinal));
            sim.Guards.Spoken.Clear();
        });
        Assert.True(onTheAir);
    }

    /// <summary>Gavin: "having some helicopters drop off people then fly off". The first behind you as the call ends, the second in front of you once you are armed.</summary>
    [Theory]
    [InlineData("agent", 2, 2)]
    [InlineData("secret", 2, 2)]
    [InlineData("covert", 2, 3)]
    public void TheHelicopters_PutMenDown_AndGo(string clearance, int onTheBeach, int onTheTrack)
    {
        GameSim sim = RetreatWholeRun.Armed(clearance, frozen: false).Sim;
        int Down(string helicopter) => sim.Guards.All.Count(guard => sim.Level.Figures[guard.Figure].Def.Id.StartsWith(helicopter + ".man", StringComparison.Ordinal) && !sim.Figures.States[guard.Figure].Absent);
        Run(sim, 30f, each: () => sim.Vitals.Heal(100f));
        Assert.Equal(onTheBeach, Down(Retreat.OverBeach));
        Assert.Equal(onTheTrack, Down(Retreat.OverTrack));
        Assert.Equal(0, Down(Retreat.OverStream));
        int body = sim.Level.Def.Props.ToList().FindIndex(prop => prop.Id == Retreat.OverTrack + ".body");
        Run(sim, 15f, each: () => sim.Vitals.Heal(100f));
        Assert.True(sim.State.PropGone[body] || sim.State.PropShift[body].Length() > 80f, "the helicopter is still there");
    }

    /// <summary>Nobody is on the island until the call: a holiday is a holiday.</summary>
    [Fact]
    public void NobodyComes_WhileYouAreOnHoliday()
    {
        GameSim sim = Bays.NewSim(RetreatWholeRun.Built, Retreat.Bay, Difficulty.Find("covert"));
        Run(sim, 60f, each: () => Assert.All(sim.Guards.All, guard => Assert.False(guard.HasSpotted)));
        Assert.Equal(0, sim.DropsBegun);
        Vector3 start = sim.Player.Position;
        Assert.DoesNotContain(sim.Guards.All, guard => !sim.Figures.States[guard.Figure].Absent && Vector3.Distance(sim.Figures.States[guard.Figure].Position, start) < 30f);

        // Nor is anybody to be seen by from anywhere a holiday goes: down through the palms, by the chair, or at the gate.
        foreach ((float x, float z) in ((float, float)[])[(59f, 48f), (52f, 54f), (44f, 57f), (36f, 52f), (30f, 47f), (22f, 45f), (14.4f, 45.9f), (Retreat.BackGate.X - 1.5f, Retreat.BackGate.Y)])
        {
            sim.Player.Place(sim.Level, new Vector3(x, x < 30f ? Retreat.SandY : Retreat.ShelfY, z), 0f);
            Run(sim, 4f, each: () => Assert.All(sim.Guards.All, guard => Assert.False(guard.HasSpotted, $"seen at {x}, {z}")));
        }
    }

    /// <summary>One of the staff dead, and the last door stays shut and says why.</summary>
    [Fact]
    public void LosingOneOfTheStaff_IsTold()
    {
        GameSim sim = RetreatWholeRun.AtTheLastDoor().Sim;
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("staff"));

        sim = RetreatWholeRun.Armed("agent").Sim;
        int cook = Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == Retreat.Staff[2]);
        sim.Figures.Hurt(cook, 1000f, sim.Seconds, sim.Events);
        sim.Messages.Clear();
        sim.Player.Place(sim.Level, new Vector3(371.6f, Retreat.ValleyY, 44f), 0f);
        Run(sim, 0.5f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("staff"));
        Assert.Contains(sim.Messages, line => line.Contains("FAILED", StringComparison.Ordinal));

        sim.Messages.Clear();
        sim.Player.Place(sim.Level, new Vector3(Retreat.HallDoor.X - 0.9f, Retreat.ValleyY, Retreat.HallDoor.Y), -MathF.PI / 2f);
        Run(sim, 0.2f);
        Run(sim, 0.2f, Shake);
        Assert.True(sim.State.DoorLocked[SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, Retreat.HallDoor, Retreat.ValleyY)]);
        Assert.Contains("THE MISSION HAS FAILED", sim.Messages);
    }

    /// <summary>Quill's parcel: two of them, thrown like a stun grenade and doing what one does.</summary>
    [Fact]
    public void ThereAreTwoCoconuts()
    {
        GameSim sim = RetreatWholeRun.Armed("agent").Sim;
        WeaponSlot slot = sim.Weapons.Slots[sim.Weapons.SlotOf(Arsenal.Coconut.Id)];
        Assert.Equal(2, slot.Magazine + slot.Reserve);
        Assert.Equal(Arsenal.StunGrenade.Kind, Arsenal.Coconut.Kind);
        Assert.Equal(Arsenal.StunGrenade.FuseSeconds, Arsenal.Coconut.FuseSeconds);
    }

    /// <summary>The boats come in as the call is made, and are on the sand by the time anybody could be.</summary>
    [Fact]
    public void TheBoats_ComeIn()
    {
        GameSim sim = RetreatWholeRun.Armed("secret").Sim;
        Run(sim, 32f);
        foreach (string boat in Retreat.Boats)
        {
            int prop = sim.Level.Def.Props.ToList().FindIndex(one => one.Id == boat);
            Assert.True(sim.State.PropShift[prop].Length() < 0.05f, $"{boat} is {sim.State.PropShift[prop]} away");
        }
    }
}
