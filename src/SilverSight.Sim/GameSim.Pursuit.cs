using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A pursuit along a line (STREETS, R42; PursuitDef): when it breaks loose, which stage the player is at, and
// when and where its next man arrives. The men are Guards.Pursuit.cs.
public sealed partial class GameSim
{
    /// <summary>Seconds between sending men who have lost the player on again, and between looking for men left behind. First guesses.</summary>
    public const float PursuitPressSeconds = 5f;

    private readonly RoutePath _entryPath = new();
    private int[]? _pursuitSent;
    private int[] _tails = [];
    private bool _tailsOut, _pairSecond, _pursuitCameUp;
    private int _lastEntry = -1;
    private float _nextPairIn, _standingFor, _pursuitPressIn;
    private Vector3 _stoodAt;

    /// <summary>True once the men following have dropped the pretence.</summary>
    public bool PursuitLoose { get; private set; }

    /// <summary>The stage the player is at, or came from last, as an index into <see cref="PursuitDef.Stages"/>.</summary>
    public int PursuitStageAt { get; private set; }

    /// <summary>How many men have been sent so far, over all the stages.</summary>
    public int PursuersSent { get; private set; }

    /// <summary>How many have been sent at a stage.</summary>
    public int PursuersSentAt(int stage) => _pursuitSent is not null && stage < _pursuitSent.Length ? _pursuitSent[stage] : 0;

    /// <summary>True to send nobody: for tests and pictures of the place itself.</summary>
    public bool PursuitOff { get; set; }

    private void StepPursuit(float stepSeconds)
    {
        if (Level.Def.Mission?.Pursuit is not PursuitDef pursuit || PursuitOff || PlayerDead || Guards.Frozen)
        {
            return;
        }

        if (_pursuitSent is null)
        {
            _pursuitSent = new int[pursuit.Stages.Length];
            _tails = IndicesOf(pursuit.Tails);
            foreach (int tail in _tails)
            {
                // Two men with a newspaper each, for now.
                Guards.Tail(tail, 0f, 0f);
            }

            _nextPairIn = pursuit.Stages.Length > 0 ? pursuit.Stages[0].FirstSeconds : 0f;
        }

        PlayerSeen player = SeenPlayer();
        if (!PursuitLoose)
        {
            StepTails(pursuit, player);
            return;
        }

        int stageNow = StageOfPlayer(pursuit);
        if (stageNow != PursuitStageAt)
        {
            PursuitStageAt = stageNow;
            _nextPairIn = pursuit.Stages[stageNow].FirstSeconds;
            _pairSecond = false;
        }

        _pursuitPressIn -= stepSeconds;
        if (_pursuitPressIn <= 0f)
        {
            _pursuitPressIn = PursuitPressSeconds;
            Guards.DropLeftBehind(PursuitDef.Wave, player, pursuit.LeftBehindMetres);
            Guards.PressOn(PursuitDef.Wave, Player.Position, Player.Room);
        }

        SendPursuers(pursuit, pursuit.Stages[stageNow], player, stepSeconds);
    }

    /// <summary>The guards with some ids. Apart from the step itself, because what a query holds on to is made anew each time its method is entered.</summary>
    private int[] IndicesOf(string[] ids) => [.. Enumerable.Range(0, Guards.All.Count).Where(i => ids.Contains(Guards.All[i].Id))];

    /// <summary>Before it breaks loose: the pair set off once the player has gone by, and whatever ends the pretence ends it.</summary>
    private void StepTails(PursuitDef pursuit, in PlayerSeen player)
    {
        if (!_tailsOut && PlayerWithin(pursuit.TailsFrom, []))
        {
            _tailsOut = true;
            for (int i = 0; i < _tails.Length; i++)
            {
                // Not side by side: the second hangs back.
                Guards.Tail(_tails[i], pursuit.TailMetres + i * 2f, pursuit.TailSpeed);
            }
        }

        bool loose = People.ShotsHeard > 0 || (Player.Room >= 0 && Array.IndexOf(pursuit.LooseRooms, Level.Rooms[Player.Room].Def.Id) >= 0);
        foreach (int tail in _tails)
        {
            FigureState body = Guards.BodyOf(tail);
            loose |= body.IsDown || (_tailsOut && Vector3.DistanceSquared(body.Position, player.Feet) < pursuit.LooseMetres * pursuit.LooseMetres);
        }

        if (!loose)
        {
            return;
        }

        PursuitLoose = true;
        bool anyUp = false;
        PursuitStageAt = StageOfPlayer(pursuit);
        _nextPairIn = pursuit.Stages[PursuitStageAt].FirstSeconds;
        foreach (int tail in _tails)
        {
            anyUp |= !Guards.BodyOf(tail).IsDown;
            Guards.StopTailing(tail, Player.Position, Player.Room);
        }

        if (anyUp && pursuit.LooseCall.Length > 0)
        {
            Messages.Add(pursuit.LooseCall);
        }
    }

    /// <summary>The stage whose ground the player stands on; between two, the one they were last at.</summary>
    private int StageOfPlayer(PursuitDef pursuit)
    {
        for (int i = 0; i < pursuit.Stages.Length; i++)
        {
            if (PlayerWithin(pursuit.Stages[i].Box, []))
            {
                return i;
            }
        }

        return PursuitStageAt;
    }

    private void SendPursuers(PursuitDef pursuit, PursuitStage stage, in PlayerSeen player, float stepSeconds)
    {
        int rank = Mission.RankOf(Difficulty.Name), up = Guards.AttackersUp(PursuitDef.Wave, null, out _);
        bool endless = rank >= Mission.RankOf(pursuit.EndlessFrom) && stage.Men[Math.Min(rank, stage.Men.Length - 1)] > 0;
        bool more = endless || _pursuitSent![PursuitStageAt] < stage.Men[Math.Min(rank, stage.Men.Length - 1)];

        // Everyone who came is down: a breather before any more.
        if (_pursuitCameUp && up == 0)
        {
            _nextPairIn = MathF.Max(_nextPairIn, stage.BreatherSeconds[Math.Min(rank, stage.BreatherSeconds.Length - 1)]);
        }

        _pursuitCameUp = up > 0;
        _nextPairIn -= stepSeconds;

        // Standing about brings the next pair sooner.
        if (Vector3.DistanceSquared(_stoodAt, player.Feet) > pursuit.StandMetres * pursuit.StandMetres)
        {
            _stoodAt = player.Feet;
            _standingFor = 0f;
        }

        _standingFor += stepSeconds;
        if (_standingFor >= pursuit.StandSeconds)
        {
            _standingFor = 0f;
            _nextPairIn = MathF.Min(_nextPairIn, 0f);
        }

        int most = stage.MostUp[Math.Min(rank, stage.MostUp.Length - 1)];
        if (!more || _nextPairIn > 0f || IsGone(stage.EndedBy) || up + (_pairSecond ? 1 : 2) > most)
        {
            return;
        }

        if (!FindEntry(pursuit, stage, player, out Vector3 at, out int room) || Guards.CallFrom(PursuitDef.Wave, at, room, player) < 0)
        {
            // Nowhere out of sight to come from: they wait, and look again in a moment.
            _nextPairIn = 0.25f;
            return;
        }

        _pursuitSent![PursuitStageAt]++;
        PursuersSent++;
        _nextPairIn = _pairSecond ? stage.EverySeconds[Math.Min(rank, stage.EverySeconds.Length - 1)] : pursuit.PairGapSeconds;
        _pairSecond = !_pairSecond;
    }

    /// <summary>
    /// The nearest of a stage's ways in that the player cannot see, that nobody is standing in and that there
    /// is a way from: not the one last used, for a first man, if there is another; and, for every other pair
    /// beginning with the first, one between the player and the way out, so that running is no answer by itself.
    /// </summary>
    private bool FindEntry(PursuitDef pursuit, PursuitStage stage, in PlayerSeen player, out Vector3 at, out int room)
    {
        const float another = 30f, behind = 200f, together = -400f;
        int best = -1;
        float least = float.MaxValue;
        (at, room) = (default, -1);
        bool ahead = stage.Out.Length == 2 && _pursuitSent![PursuitStageAt] / 2 % 2 == 0;
        Vector2 end = ahead ? new Vector2(stage.Out[0], stage.Out[1]) : default;
        float toGo = ahead ? Vector2.Distance(new Vector2(player.Feet.X, player.Feet.Z), end) : 0f;
        for (int i = 0; i < stage.Entries.Length; i++)
        {
            if (Level.FindPad(stage.Entries[i]) is not PadDef pad)
            {
                continue;
            }

            int inRoom = Level.RoomIndex(pad.Room);
            float metres = Vector3.Distance(pad.Position, player.Feet) + (i != _lastEntry ? 0f : _pairSecond ? together : another)
                + (ahead && Vector2.Distance(new Vector2(pad.Position.X, pad.Position.Z), end) > toGo ? behind : 0f);
            if (metres < least && inRoom >= 0 && Guards.HiddenFrom(player, pad.Position, inRoom, pursuit.ClearMetres) && LandingFree(pad.Position, -1)
                && Guards.Planner.Plan(pad.Position, inRoom, player.Feet, player.Room, _entryPath))
            {
                (best, least, at, room) = (i, metres, pad.Position, inRoom);
            }
        }

        _lastEntry = best >= 0 ? best : _lastEntry;
        return best >= 0;
    }
}
