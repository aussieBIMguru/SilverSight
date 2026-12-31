using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;
using N = System.Numerics;

namespace SilverSight.Tests.Audio;

/// <summary>Gavin's small ones for 2.0.0, 1 Jan 2027: more for guards to say, last words now and then, a zip, a heartbeat, the last rounds and empty cases.</summary>
public sealed class SmallTouchesTests
{
    private const int Men = 24;

    private static GameSim Crowd() =>
        new(GuardWorld.Hall(b =>
        {
            for (int i = 0; i < Men; i++)
            {
                b.Guard($"man.{i}", "hall", new N.Vector3(4f + i % 12 * 2.8f, 0f, 3f + i / 12 * 4f), 0f, new GuardDef(GuardKind.Soldier));
            }
        }), new N.Vector3(1f, 0f, 9f), 0f);

    /// <summary>Shoots a man dead, in a part of the body, and says what he said.</summary>
    private static string? Shoot(GameSim sim, int man, BodyPart part = BodyPart.Torso)
    {
        int figure = sim.Guards.All[man].Figure, before = sim.Guards.Spoken.Count;
        BodyHit hit = new(part, 5f, new N.Vector3(0f, 0.3f, 0f), N.Vector3.UnitZ);
        FigureHit result = sim.Figures.ApplyHit(figure, hit, 1000f, N.Vector3.UnitX, sim.Figures.States[figure].Position, sim.Seconds, sim.Events);
        Assert.True(result.WentDown);
        sim.Guards.OnShot(figure, result, part, hit.LocalPoint, N.Vector3.UnitX, sim.Player.Eye, 40f, sim.Events, byGuard: true);
        return sim.Guards.Spoken.Skip(before).Where(line => line.Guard == man && GuardLines.LastWords.Contains(line.Text)).Select(line => line.Text).SingleOrDefault();
    }

    [Fact]
    public void LastWords_AreOneInFour_WhenTheyFallFarApart()
    {
        GameSim sim = Crowd();
        sim.Guards.Frozen = true;
        List<string> said = [];
        for (int man = 0; man < 16; man++)
        {
            GuardWorld.Run(sim, (float)Guards.LastWordsGapSeconds / 3f);
            if (Shoot(sim, man) is string words)
            {
                said.Add(words);
            }
        }

        Assert.Equal(16 / Guards.LastWordsEvery, said.Count);
        Assert.Equal(said.Count, said.Distinct().Count());
    }

    /// <summary>"in case were mowing some down so we dont get a big discussion rain"</summary>
    [Fact]
    public void ACrowdMownDown_HasOneLineBetweenThem()
    {
        GameSim sim = Crowd();
        sim.Guards.Frozen = true;
        GuardWorld.Run(sim, 0.5f);
        Assert.Equal(1, Enumerable.Range(0, Men).Count(man => Shoot(sim, man) is not null));
    }

    [Fact]
    public void ARoundInTheHead_AndAKnockOut_LeaveNoWords()
    {
        GameSim sim = Crowd();
        sim.Guards.Frozen = true;
        GuardWorld.Run(sim, 0.5f);
        Assert.All(Enumerable.Range(0, 12), man => Assert.Null(Shoot(sim, man, BodyPart.Head)));
        for (int man = 12; man < Men; man++)
        {
            Assert.True(sim.Guards.OnStruck(sim.Guards.All[man].Figure, sim.Player.Position, sim.Seconds, sim.Events, certain: true));
        }

        Assert.DoesNotContain(sim.Guards.Spoken, line => GuardLines.LastWords.Contains(line.Text));
    }

    [Fact]
    public void BeingSeen_HasTheMostWaysToBeSaid_AndEveryLineIsItsOwn()
    {
        Assert.True(GuardLines.Spotted.Length >= 8);
        string[][] groups = [GuardLines.Curious, GuardLines.Suspicious, GuardLines.Spotted, GuardLines.Lost, GuardLines.NothingHere, GuardLines.Nothing, GuardLines.Body, GuardLines.Gunfire, GuardLines.LastWords];
        Assert.All(groups, group => Assert.True(group.Length >= 4));
        Assert.Equal(groups.Sum(group => group.Length), groups.SelectMany(group => group).Select(Voices.KeyOf).Distinct().Count());
    }

    [Fact]
    public void AVestZips_AndTheOtherThingsDont()
    {
        Assert.Equal(Sounds.PickArmour, SoundDirector.PickUpSound(ItemKind.Armour));
        Assert.NotEqual(Sounds.PickArmour, SoundDirector.PickUpSound(ItemKind.Card));
        Assert.All((string[])[Sounds.PickArmour, Sounds.Heartbeat, Sounds.LastRounds], name => Assert.Contains(Sounds.All, preset => preset.Name == name));
    }

    [Fact]
    public void TheHeart_IsHeardOnlyWhenBadlyHurt_AndSettles()
    {
        Assert.Equal(0f, SoundDirector.HeartVolume(100f, 0f));
        Assert.Equal(0f, SoundDirector.HeartVolume(25f, 0f));
        Assert.Equal(0f, SoundDirector.HeartVolume(0f, 0f));
        Assert.Equal(SoundDirector.HeartFresh, SoundDirector.HeartVolume(20f, 0f), 3);
        Assert.Equal(SoundDirector.HeartSettled, SoundDirector.HeartVolume(20f, 60f), 3);
        Assert.True(SoundDirector.HeartSeconds(2f) < SoundDirector.HeartSeconds(24f));
    }

    [Fact]
    public void TheLastThreeRounds_AreHeard_InAMagazineWorthCounting()
    {
        Assert.Equal(0f, SoundDirector.RunningLow(29, 30));
        Assert.Equal(0f, SoundDirector.RunningLow(3, 30));
        Assert.True(SoundDirector.RunningLow(2, 30) > 0f);
        Assert.True(SoundDirector.RunningLow(1, 30) > SoundDirector.RunningLow(2, 30));
        Assert.Equal(1f, SoundDirector.RunningLow(0, 30));
        Assert.Equal(0f, SoundDirector.RunningLow(0, 1));
    }

    [Fact]
    public void Cases_ComeOutOfGunsThatThrowThem()
    {
        Assert.All((WeaponDefinition[])[Arsenal.Wren9, Arsenal.KoltVarga74, Arsenal.Harrow12, Arsenal.Longacre, Arsenal.Krieg], gun => Assert.True(EffectsView.ThrowsCases(gun)));
        Assert.All((WeaponDefinition[])[Arsenal.OpusMagnum, Arsenal.Launcher, Arsenal.Knife, Arsenal.Grenade, Arsenal.Camera, Arsenal.Suitcase], gun => Assert.False(EffectsView.ThrowsCases(gun)));
    }
}
