using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A fight with one man that ends in a choice (DuelDef; LAIR's Corvane). What he does in it is in
// Actors/Guards.Duel.cs; this says when he is there, when it begins, when he is beaten, and what the
// player then did about him. Whether he was spared is kept here for whoever saves the mission's outcome.
public sealed partial class GameSim
{
    /// <summary>How far off a beaten man may be, in plain sight, for a lowered weapon to count as letting him go, in metres.</summary>
    public const float DuelSpareMetres = 40f;

    private int _duelGuard = -2;
    private bool[]? _duelRooms;
    private Vector3[] _duelCovers = [], _duelBacks = [], _duelWays = [];
    private bool[]? _duelOpen;
    private Vector3? _duelExit;
    private bool _duelPlaced;
    private float _duelLowered;
    private double _duelSceneEnds;

    /// <summary>True once the mission's duel has begun.</summary>
    public bool DuelBegun { get; private set; }

    /// <summary>True once its man is beaten: the objective of kind <see cref="ObjectiveKind.Duel"/> is then done, whatever follows.</summary>
    public bool DuelBeaten { get; private set; }

    /// <summary>True once the player has put their weapon away in front of the beaten man and he has started to go.</summary>
    public bool DuelLetGo { get; private set; }

    /// <summary>
    /// True if the beaten man is alive: let go, left standing, or knocked down but breathing. False until
    /// he is beaten, and false for good once he is dead. Read it when the mission ends: it is the
    /// choice the story remembers.
    /// </summary>
    public bool DuelSpared => DuelBeaten && _duelGuard >= 0 && Guards.BodyOf(_duelGuard).IsAlive;

    private void StepDuel(float stepSeconds)
    {
        if (Level.Def.Mission?.Duel is not DuelDef duel)
        {
            return;
        }

        if (_duelGuard == -2)
        {
            _duelGuard = -1;
            for (int g = 0; g < Guards.All.Count; g++)
            {
                _duelGuard = Guards.All[g].Id == duel.Who ? g : _duelGuard;
            }

            _duelRooms = new bool[Level.Rooms.Count];
            foreach (string id in duel.Rooms)
            {
                if (Level.RoomIndex(id) is >= 0 and int room)
                {
                    _duelRooms[room] = true;
                }
            }

            _duelCovers = [.. duel.Covers.Select(Level.FindPad).OfType<PadDef>().Select(pad => pad.Position)];
            _duelBacks = [.. duel.Backs.Select(Level.FindPad).OfType<PadDef>().Select(pad => pad.Position)];
            _duelWays = [.. duel.Ways.Select(Level.FindPad).OfType<PadDef>().Select(pad => pad.Position)];
            _duelOpen = new bool[Level.Rooms.Count];
            foreach (string id in duel.Open)
            {
                if (Level.RoomIndex(id) is >= 0 and int room)
                {
                    _duelOpen[room] = true;
                }
            }

            _duelExit = duel.LeavesBy is string by ? Level.FindPad(by)?.Position : null;
        }

        if (_duelGuard < 0)
        {
            return;
        }

        // He is there once any ride is over, and not before; or, where he walks in ahead of the player
        // (EntersBy), from a few seconds before it ends: he is seen to get there first.
        if (!_duelPlaced)
        {
            bool ahead = duel.EntersBy is not null && Level.Def.Mission.Ride is RideDef ride && Ride == RideStage.Riding && RideSeconds >= ride.Seconds - duel.EnterLeadSeconds;
            if (Level.Def.Mission.Ride is not null && Ride != RideStage.Arrived && !ahead)
            {
                return;
            }

            if (duel.SceneSeconds > 0f && !InDuelRooms())
            {
                // Not there until the player is: they step out of the shadows.
                return;
            }

            _duelPlaced = true;
            _duelSceneEnds = Seconds + duel.SceneSeconds;
            Guards.SetDuelManner(duel.PullsShots, duel.BehindSeconds, duel.Withdraws);
            Guards.PlaceDuellist(_duelGuard, duel.HealthScale);
            if (duel.EntersBy is string by && Level.FindPad(by) is PadDef to)
            {
                Guards.EnterDuellist(_duelGuard, to.Position, duel.EnterSpeed);
            }
        }

        FigureState body = Guards.BodyOf(_duelGuard);
        if (!DuelBegun)
        {
            // Whoever is speaking as the player walks in is heard out, and the scene is as long after it as ever.
            _duelSceneEnds = SceneWaitsForTheAir() ? Seconds + duel.SceneSeconds : _duelSceneEnds;
            bool begins = duel.SceneSeconds > 0f ? Seconds >= _duelSceneEnds : InDuelRooms() || Guards.DuellistHurt;
            if (PlayerDead || !begins)
            {
                return;
            }

            DuelBegun = true;
            Guards.SetDuelGround(_duelBacks.Length == _duelCovers.Length ? _duelBacks : [], _duelOpen ?? [], _duelWays, duel.FlinchEverySeconds);
            float longer = Guards.Tuning.ReactionSeconds * duel.StandPerReaction;
            Guards.BeginDuel(_duelGuard, _duelCovers, duel.StandMinSeconds + longer, duel.StandMaxSeconds + longer, duel.RunSpeed,
                duel.ShotGapSeconds + Guards.Tuning.ReactionSeconds * duel.GapPerReaction, duel.HitScale, duel.DamageScale);
            SayInDuel(duel.BeginLine);
            if (duel.Rounds.Length > 0)
            {
                // In rounds (GameSim.DuelRounds.cs): his helpers first, and he keeps out of reach.
                BeginDuelRound(duel, 0);
            }
        }

        if (!DuelBeaten)
        {
            if (Guards.DuellistBeaten)
            {
                DuelBeaten = true;
                DuelStage = DuelStage.None;
                if (duel.Withdraws)
                {
                    // Gone, and not finished with: nothing to decide, and nobody lays down his gun (Guards.DuelPull.cs).
                    Guards.RetireDuellist();
                    SayInDuel(duel.BeatenLine);
                    return;
                }

                Guards.YieldDuel(Events);
                foreach (int wave in _duelWaves)
                {
                    Guards.WaveGivesUp(wave, Events);
                }

                SayInDuel(duel.BeatenLine);
            }
            else
            {
                StepDuelRounds(duel, stepSeconds);
            }

            return;
        }

        if (duel.Withdraws || DuelLetGo || body.IsDown || PlayerDead)
        {
            return;
        }

        // The weapon put away, where he can see it: that is the answer he was waiting for.
        // (Eye to eye: behind a balustrade his chest may be hidden from the floor, and he can see well enough.)
        Vector3 eyes = Guards.EyeOf(_duelGuard);
        bool lowered = Weapons.Phase == WeaponPhase.Holstered && Vector3.Distance(eyes, Player.Eye) < DuelSpareMetres
            && Level.HasLineOfSight(State, Player.Eye, eyes, Player.Room);
        _duelLowered = lowered ? _duelLowered + stepSeconds : 0f;
        if (_duelLowered >= duel.LowerSeconds)
        {
            DuelLetGo = true;
            SayInDuel(duel.SparedLine);
            if (_duelExit is Vector3 exit)
            {
                Guards.LeaveDuel(exit);
            }
        }
    }

    /// <summary>True from the moment a duel's man is there to be seen until the fight begins, where there is a scene first (<see cref="DuelDef.SceneSeconds"/>).</summary>
    public bool DuelScene => _duelPlaced && !DuelBegun && Level.Def.Mission?.Duel is { SceneSeconds: > 0f };

    private bool InDuelRooms() => Player.Room >= 0 && _duelRooms![Player.Room];

    private void SayInDuel(string line)
    {
        if (line.Length > 0)
        {
            Guards.Spoken.Add(new SpokenLine(_duelGuard, line, Guards.EyeOf(_duelGuard), Shout: false, Story: true));
        }
    }
}
