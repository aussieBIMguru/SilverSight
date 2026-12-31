using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>
/// What is said in UNDERWORKS, when and where, by the real length of each clip, to somebody who runs all the way (R50, second
/// hostile review): lines used to be lost, cut short, or said a room too late.
/// </summary>
public sealed class UnderworksRadioTests
{
    private const float Step = 1f / 60f, Lower = Underworks.LowerY, FacingEast = -MathF.PI / 2f;

    /// <summary>How much of a clip's end may be spoken over, in seconds: its last breath.</summary>
    private const double Tail = 0.3;

    private static readonly Level Built = Bays.BuildRig(Underworks.Bay, RigTime.Day, -1, []);

    /// <summary>A line as it went out: when, how long its clip is, the room the player was in, and whether the fight had begun.</summary>
    private sealed record Said(double At, float Seconds, string Room, bool Fighting, string Line)
    {
        public double Until => At + Seconds;

        public override string ToString() => $"{At:0.0}-{Until:0.0} {Room}: {Line}";
    }

    private static float Seconds(string clip)
    {
        string path = Path.Combine(Voices.FindFolder()!, clip + ".wav");
        return File.Exists(path) && WavFile.TryRead(path, out short[] samples, out int rate, out _) ? samples.Length / (float)rate : 0f;
    }

    private readonly List<Said> _said = [];
    private readonly GameSim _sim = Bays.NewSim(Built, Underworks.Bay, Difficulty.Find("agent"), seed: 7u);

    private void Listen()
    {
        string room = _sim.Player.Room >= 0 ? Built.Rooms[_sim.Player.Room].Def.Id : "nowhere";
        foreach (string message in _sim.Messages.Where(message => message.StartsWith(Voices.RadioPrefix, StringComparison.Ordinal)))
        {
            string words = message[Voices.RadioPrefix.Length..];
            _said.Add(new Said(_sim.Seconds, Seconds(Voices.RadioClip(Built.Def.Mission, words, clip => Seconds(clip) > 0f)), room, _sim.DuelBegun, words));
        }

        foreach (SpokenLine line in _sim.Guards.Spoken.Where(line => line.Story))
        {
            _said.Add(new Said(_sim.Seconds, Seconds(Voices.Name(Voices.OfSpeaker(Built, _sim.Guards.All, line.Guard), line.Text)), room, _sim.DuelBegun, line.Text));
        }

        _sim.Messages.Clear();
        _sim.Guards.Spoken.Clear();
        _sim.Events.Clear();
    }

    private void Wait(float seconds, CommandButtons hold = CommandButtons.None, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            _sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
            _sim.Vitals.Heal(100f);
            Listen();
        }
    }

    private void Walk(params (float X, float Z)[] way)
    {
        WalkerBot walker = new(_sim);
        foreach ((float x, float z) in way)
        {
            bool there = false;
            for (int i = 0; i < 300 && !there && _sim.Mission.Outcome == MissionOutcome.Playing; i++)
            {
                there = walker.WalkTo(x, z, seconds: Step * 6.01f);
                _sim.Vitals.Heal(100f);
                Listen();
            }

            Assert.True(there || _sim.Mission.Outcome == MissionOutcome.Complete, $"stuck at {_sim.Player.Position} on the way to {x}, {z}");
        }
    }

    private bool Through(Vector2 door) => _sim.State.DoorOpen[Devices.DoorNear(Built, door)] >= DoorRules.BlocksBodiesBelow;

    private string All => string.Join("\n", _said);

    private Said The(string part)
    {
        Said? found = _said.Find(said => said.Line.Contains(part, StringComparison.OrdinalIgnoreCase));
        Assert.True(found is not null, $"'{part}' was never said:\n{All}");
        Assert.True(found!.Seconds > 0f, $"'{part}' has no clip");
        return found;
    }

    /// <summary>That a line is heard to its end before anything else is said.</summary>
    private void IsHeardOut(string part)
    {
        Said line = The(part);
        Said? next = _said.Skip(_said.IndexOf(line) + 1).FirstOrDefault();
        Assert.True(next is null || next.At >= line.Until - Tail, $"'{part}' is cut {line.Until - next?.At:0.0} s short:\n{All}");
    }

    /// <summary>However dark the caves are drawn, nobody down there loses the player for standing between two lamps.</summary>
    [Fact]
    public void TheGloomHidesNobody()
    {
        _sim.Guards.Frozen = true;
        foreach (RoomDef room in Built.Def.Rooms.Where(room => room.FloorY > Underworks.AbyssY + 1f && !room.OpenSky))
        {
            _sim.Player.Place(Built, new Vector3(room.Outline.Average(corner => corner.X), room.FloorY, room.Outline.Average(corner => corner.Y)), 0f);
            Wait(0.4f);
            Assert.True(_sim.Guards.PlayerDarkness < 0.05f, $"{room.Id}: {_sim.Guards.PlayerDarkness:0.00}");
        }
    }

    /// <summary>The fight's theme keeps quiet while people talk, whoever is still after the player from the rooms before.</summary>
    [Fact]
    public void NobodyLeftAliveBringsTheMusicInOverTheScene()
    {
        _sim.Player.Place(Built, new Vector3(288.6f, Lower, 66f), FacingEast);
        Wait(3f);
        Assert.True(_sim.DuelScene);
        Assert.False(SoundDirector.Hunted(_sim, alarm: true));
        Wait(Underworks.SceneSeconds + 5f, until: () => _sim.DuelBegun);
        Assert.True(SoundDirector.WideOpen(_sim));
    }

    [Fact]
    public void AtARun_NeitherTheWelcomeNorWhoPaysForItIsLost()
    {
        _sim.Guards.Frozen = true;
        Walk((5f, 2.5f), (14f, 3f), (28f, 3f), (44f, 8f), (58.3f, 8f));
        Wait(6f);
        The("reception they deserve");
        _sim.Player.Place(Built, new Vector3(158f, Lower, 66f), FacingEast);
        Walk((172f, 65f), (180f, 64.5f), (188f, 62f), (196f, 61.8f));
        Wait(14f);
        The("the Meridian's money");
    }

    /// <summary>From the server straight on, never standing still but at a shut door: every line of it whole, in its own room, and the scene over before the shooting.</summary>
    [Fact]
    public void FromTheServerToSparrow_EveryLineIsHeardOut()
    {
        _sim.Guards.Frozen = true;
        Vector3 before = Underworks.ServerAt with { X = Underworks.ServerAt.X - 1.1f, Y = Lower };
        Wait(0.2f);
        _sim.Player.Place(Built, before, FacingEast);
        Wait(20f);
        Wait(2.5f, CommandButtons.Use);
        Wait(Underworks.CopySeconds + 1f);
        _said.Clear();
        Wait(2f, CommandButtons.Use, () => _sim.Mission.StateOf("plans") == ObjectiveState.Done);
        Walk((260.6f, 68.6f), (264.6f, 68.6f), (266f, 66f));
        Wait(20f, until: () => Through(Underworks.ReadyDoor));
        Walk((272f, 66f), (276.4f, 66f));
        Wait(20f, until: () => Through(Underworks.ArenaDoor));
        Walk((281f, 66f));
        Wait(40f, until: () => _sim.DuelBegun);
        Wait(3f);

        foreach (string line in (string[])["next target is an airport", "stolen in the air", "that is far enough", "really should pay your agents", "even a challenge", "dispatch this nuisance"])
        {
            IsHeardOut(line);
            Assert.False(The(line).Fighting, $"'{line}' is said in the fight:\n{All}");
        }

        Assert.Equal(Underworks.Ready, The("that is far enough").Room);
        Assert.True(The("working for Meridian").At > The("why would Sparrow").At + 2.5, All);
        Assert.True(The("just business").Fighting, All);
    }

    /// <summary>Won, and out as fast as the rock will let them: Sparrow, Quill, Hask, and Sparrow again in the corridor, each to the end.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(8f)]
    public void OnTheWayOut_TheLastLinesAreInOrder_AndTheShoulderIsInTheCorridor(float dawdles)
    {
        foreach (GuardState guard in _sim.Guards.All.Where(guard => guard.Def.Wave == 0))
        {
            _sim.Guards.OnSlashed(guard.Figure, _sim.Player.Position, 500f, _sim.Seconds, _sim.Events, 0f);
        }

        _sim.Player.Place(Built, new Vector3(288.6f, Lower, 66f), FacingEast);
        LairDuelBot bot = new(_sim, BotSkill.NearPerfect, 5u, LairRun.Guard(_sim, Underworks.Sparrow));
        for (int i = 0; i < 60 * 200 && _sim.Mission.StateOf("sparrow") != ObjectiveState.Done; i++)
        {
            _sim.Step(bot.Next(), Step);
            _sim.Vitals.Heal(100f);
            Listen();
        }

        Assert.Equal(ObjectiveState.Done, _sim.Mission.StateOf("sparrow"));
        Walk((288f, 83.5f));
        Wait(20f, until: () => Through(Underworks.SecretDoor));
        Wait(dawdles);
        Walk((288f, 90f), (288f, 100f), (288f, 110f), (288f, 119.6f));
        Wait(4f);

        Said away = The("getting away"), quill = The("didn't do that"), hask = The("get out of there"), shoulder = The("left shoulder");
        Assert.True(away.At < quill.At && quill.At < hask.At && hask.At < shoulder.At, All);
        foreach (string line in (string[])["getting away", "didn't do that", "get out of there"])
        {
            IsHeardOut(line);
        }

        Assert.StartsWith(Underworks.Hidden, shoulder.Room, StringComparison.Ordinal);
    }
}
