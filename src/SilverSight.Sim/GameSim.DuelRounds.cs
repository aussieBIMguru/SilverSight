using SilverSight.Sim.Actors;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where a round of a duel fought in rounds has got to (<see cref="DuelDef.Rounds"/>).</summary>
public enum DuelStage
{
    /// <summary>No round: the fight has not begun, has no rounds, or is over.</summary>
    None,
    /// <summary>His helpers are in and he is keeping out of reach.</summary>
    Helpers,
    /// <summary>He is out at his places: now he can be hurt.</summary>
    Out,
    /// <summary>He has gone back with the round still his, and will be out again.</summary>
    Away,
    /// <summary>He has lost the round and gone back; the next is about to begin.</summary>
    Between,
}

// A duel fought in rounds (R36; DuelDef.Rounds). Each round a few helpers come in by the doors while the
// man keeps out of reach; when they are dealt with, or he has waited long enough, he comes out to his
// places, fires for a spell and withdraws. He can be hurt only while out, and no round costs him more
// than its share; the last one lost, he is beaten, and what follows is as it always was (GameSim.Duel.cs).
// What the man does is in Actors/Guards.DuelRounds.cs.
public sealed partial class GameSim
{
    private float _duelClock, _duelDownFor, _duelPressIn;
    private int[] _duelWaves = [];

    /// <summary>Which round of the duel is being fought, from 1; 0 before it begins or where it has none.</summary>
    public int DuelRound { get; private set; }

    /// <summary>Where that round has got to.</summary>
    public DuelStage DuelStage { get; private set; }

    /// <summary>How many times he has come out to fight.</summary>
    public int DuelSpells { get; private set; }

    /// <summary>How many of the duel's helpers, of this round and any before it, are on their feet.</summary>
    public int DuelHelpersUp
    {
        get
        {
            int up = 0;
            for (int g = 0; g < Guards.All.Count; g++)
            {
                GuardState guard = Guards.All[g];
                up += Array.IndexOf(_duelWaves, guard.Wave) >= 0 && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp or GuardMind.Reserve) && !Figures.States[guard.Figure].IsDown ? 1 : 0;
            }

            return up;
        }
    }

    /// <summary>A round begins: its helpers come in, and what it can cost him is set.</summary>
    private void BeginDuelRound(DuelDef duel, int round)
    {
        DuelRound = round + 1;
        DuelStage = DuelStage.Helpers;
        _duelClock = _duelDownFor = 0f;
        Guards.SetDuelRound(Guards.DuellistFull * (duel.Rounds.Length - DuelRound) / duel.Rounds.Length);
        DuelRoundDef def = duel.Rounds[round];
        if (def.Waves.Length == 0)
        {
            // A round with nobody else in it at any clearance: he is out at once.
            BringDuellistOut(duel);
        }
        else if (!Guards.DuellistAway)
        {
            Guards.WithdrawDuellist();
        }

        int rank = Mission.RankOf(Difficulty.Name);
        foreach (DuelWaveDef wave in def.Waves)
        {
            if (Mission.RankOf(wave.From) <= rank)
            {
                _duelWaves = [.. _duelWaves, wave.Wave];
                SendDuelWave(wave.Wave);
            }
        }

        if (def.Message.Length > 0)
        {
            Messages.Add(def.Message);
        }
    }

    /// <summary>A wave of helpers comes in: down ropes, if the mission has a drop for that wave (R50), or else by the doors.</summary>
    private void SendDuelWave(int wave)
    {
        foreach (DropDef drop in Level.Def.Mission?.Drops ?? [])
        {
            if (drop.Wave == wave)
            {
                Drop(drop);
                return;
            }
        }

        Guards.SendWave(wave, Player.Position, Player.Room, Events);
    }

    /// <summary>One step of a duel in rounds, while its man is unbeaten.</summary>
    private void StepDuelRounds(DuelDef duel, float stepSeconds)
    {
        if (duel.Rounds.Length == 0 || DuelStage == DuelStage.None || PlayerDead)
        {
            return;
        }

        // Helpers who have lost the player are sent on to where they are now, as a party's are.
        _duelPressIn -= stepSeconds;
        if (_duelPressIn <= 0f && _duelWaves.Length > 0)
        {
            _duelPressIn = PartyPressSeconds;
            foreach (int wave in _duelWaves)
            {
                Guards.PressOnWave(wave, Player.Position, Player.Room);
            }
        }

        _duelClock += stepSeconds;
        switch (DuelStage)
        {
            case DuelStage.Helpers:
                _duelDownFor = DuelHelpersUp == 0 ? _duelDownFor + stepSeconds : 0f;
                if (_duelDownFor >= duel.OutBeatSeconds || _duelClock >= duel.OutAfterSeconds)
                {
                    BringDuellistOut(duel);
                }

                break;

            case DuelStage.Out:
                if (Guards.DuellistRoundLost)
                {
                    // All this round can cost him: back he goes, and the next begins.
                    SendDuellistAway(DuelStage.Between, duel.RoundLostMessage);
                }
                else if (_duelClock >= duel.OutSeconds + Guards.Tuning.ReactionSeconds * duel.OutPerReaction)
                {
                    SendDuellistAway(DuelStage.Away, duel.AwayMessage);
                }

                break;

            case DuelStage.Away:
                if (_duelClock >= duel.AwaySeconds)
                {
                    BringDuellistOut(duel);
                }

                break;

            case DuelStage.Between:
                if (_duelClock >= duel.BetweenRoundsSeconds && DuelRound < duel.Rounds.Length)
                {
                    BeginDuelRound(duel, DuelRound);
                }

                break;
        }
    }

    private void BringDuellistOut(DuelDef duel)
    {
        PlayerSeen seen = SeenPlayer();
        Guards.ComeOutDuellist(seen);
        DuelStage = DuelStage.Out;
        DuelSpells++;
        _duelClock = 0f;
        if (duel.OutMessage.Length > 0)
        {
            Messages.Add(duel.OutMessage);
        }
    }

    private void SendDuellistAway(DuelStage then, string message)
    {
        Guards.WithdrawDuellist();
        DuelStage = then;
        _duelClock = 0f;
        if (message.Length > 0)
        {
            Messages.Add(message);
        }
    }
}
