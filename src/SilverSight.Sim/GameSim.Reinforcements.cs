using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Men who keep coming from one moment to another (ReinforcementsDef; FORTRESS, R55).
public sealed partial class GameSim
{
    private float[]? _reinforceIn;
    private bool[]? _reinforceBegun, _reinforceOver;
    private bool _reinforced;
    private float _reinforcePressIn;

    /// <summary>How many men have been sent so.</summary>
    public int ReinforcementsSent { get; private set; }

    private bool PlayerInOneOf(string[] rooms) => Player.Room >= 0 && Array.IndexOf(rooms, Level.Rooms[Player.Room].Def.Id) >= 0;

    private void StepReinforcements(float stepSeconds)
    {
        ReinforcementsDef[] all = Level.Def.Mission?.Reinforcements ?? [];
        if (all.Length == 0 || PlayerDead || Guards.Frozen)
        {
            return;
        }

        _reinforceIn ??= new float[all.Length];
        _reinforceBegun ??= new bool[all.Length];
        _reinforceOver ??= new bool[all.Length];
        int lowest = int.MaxValue;
        for (int i = 0; i < all.Length; i++)
        {
            ReinforcementsDef def = all[i];
            foreach (int wave in def.Waves)
            {
                lowest = Math.Min(lowest, wave);
            }

            if (_reinforceOver[i] || Mission.StateOf(def.After) != ObjectiveState.Done)
            {
                continue;
            }

            if (!_reinforceBegun[i])
            {
                _reinforceBegun[i] = def.FromRooms.Length == 0 || PlayerInOneOf(def.FromRooms);
                _reinforceIn[i] = def.FirstSeconds;
                continue;
            }

            if (def.UntilRooms.Length > 0 && PlayerInOneOf(def.UntilRooms))
            {
                _reinforceOver[i] = true;
                continue;
            }

            _reinforceIn[i] -= stepSeconds;
            if (_reinforceIn[i] <= 0f && (def.WhileIn.Length == 0 || PlayerInOneOf(def.WhileIn)) && ReinforcementsUp(def) < def.MostUp && NearestReserve(def) is >= 0 and int wavePicked)
            {
                int sent = Guards.SendWave(wavePicked, Player.Position, Player.Room, Events, def.Together);
                ReinforcementsSent += sent;
                _reinforced |= sent > 0;
                _reinforceIn[i] = def.EverySeconds;
            }
        }

        // Whoever has lost the player is sent on: they were called here for one thing.
        _reinforcePressIn -= stepSeconds;
        if (_reinforced && _reinforcePressIn <= 0f)
        {
            _reinforcePressIn = PartyPressSeconds;
            Guards.PressOn(lowest, Player.Position, Player.Room);
        }
    }

    /// <summary>Of the places men wait at, the one nearest the player that is neither too near nor too far nor in their sight: its wave, or −1.</summary>
    private int NearestReserve(ReinforcementsDef def)
    {
        int best = -1;
        float nearest = def.FurthestMetres;
        foreach (int wave in def.Waves)
        {
            if (NextOf(wave) is not (>= 0 and int guard))
            {
                continue;
            }

            Vector3 to = Guards.BodyOf(guard).Position - Player.Position;
            float metres = to.Length();
            if (metres < nearest && metres > def.NearestMetres && MathF.Abs(to.Y) < LeftBehindHeight && !AnyCanBeSeen(wave))
            {
                (best, nearest) = (wave, metres);
            }
        }

        return best;
    }

    /// <summary>Whether any man waiting in a wave would appear before the player's eyes.</summary>
    private bool AnyCanBeSeen(int wave)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (Guards.All[g].Wave == wave && Guards.All[g].Mind == GuardMind.Reserve && !Figures.States[Guards.All[g].Figure].IsDown && CanBeSeen(g))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How many of those already sent are still up and anywhere near.</summary>
    private int ReinforcementsUp(ReinforcementsDef def)
    {
        int up = 0;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState guard = Guards.All[g];
            FigureState body = Figures.States[guard.Figure];
            up += Array.IndexOf(def.Waves, guard.Wave) >= 0 && guard.Mind is not (GuardMind.Reserve or GuardMind.Down or GuardMind.HandsUp) && !body.IsDown && !body.Absent && !LeftBehind(body.Position) ? 1 : 0;
        }

        return up;
    }
}
