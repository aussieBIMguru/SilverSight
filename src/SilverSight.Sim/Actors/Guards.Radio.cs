using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>What came of a false order over somebody's radio.</summary>
public enum RadioAnswer
{
    /// <summary>He is on his way.</summary>
    Goes,
    /// <summary>He has been had that way before.</summary>
    KnowsBetter,
    /// <summary>He has something else on his mind.</summary>
    Busy,
    /// <summary>There is nowhere to send him.</summary>
    Nowhere,
}

// The radio spoofer (R63): one man is told to go and look at some other part of the place. He goes, looks round once, and comes
// back; and he never believes it again.
public sealed partial class Guards
{
    /// <summary>The nearest and furthest he is sent, in metres as the crow flies. First guesses.</summary>
    public const float SentLeastMetres = 8f, SentMostMetres = 60f;

    private readonly HashSet<int> _fooled = [];

    /// <summary>
    /// A man with no round of his own goes back to where he stood once he has looked at something. In the first two acts he
    /// stays wherever his search ended, and their levels were passed that way, so this is asked for man by man.
    /// </summary>
    private void KeepsHisPost(int index)
    {
        GuardState guard = _guards[index];
        if (_routes[index].Length == 0 && guard.Def is { Hidden: false, Wave: 0 })
        {
            Figure his = _level.Figures[guard.Figure];
            _routes[index] = [new PadDef(his.Def.Id, _level.Rooms[his.Room].Def.Id, his.Def.Position, his.Def.YawDegrees)];
        }
    }

    /// <summary>
    /// Sends a guard to look at one of the level's pads: of those in some other room that he can walk to, the one furthest from
    /// whoever is sending him.
    /// </summary>
    public RadioAnswer SendByRadio(int index, Vector3 awayFrom)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (_fooled.Contains(index))
        {
            return RadioAnswer.KnowsBetter;
        }

        if (guard.Mind is not (GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious) || guard.Senseless || guard.Posed || body.IsDown || Frozen)
        {
            return RadioAnswer.Busy;
        }

        Vector3 place = default;
        int placeRoom = -1;
        float best = 0f;
        foreach (PadDef pad in _level.Def.Pads)
        {
            int room = _level.RoomIndex(pad.Room);
            float walk = Vector3.Distance(pad.Position, body.Position), away = Vector3.Distance(pad.Position, awayFrom);
            if (room >= 0 && room != body.Room && walk is >= SentLeastMetres and <= SentMostMetres && away > best
                && _planner.Plan(body.Position, body.Room, pad.Position, room, _duelScratch))
            {
                (place, placeRoom, best) = (pad.Position, room, away);
            }
        }

        if (placeRoom < 0)
        {
            return RadioAnswer.Nowhere;
        }

        _fooled.Add(index);
        KeepsHisPost(index);
        guard.Interest = place;
        guard.InterestRoom = placeRoom;
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        return RadioAnswer.Goes;
    }
}
