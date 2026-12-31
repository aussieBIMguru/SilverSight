using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Small talk (EMBASSY play-test: "guests randomly say lines to you if youre near them, like the cloakroom
// guy"). Someone the mission has given lines to says one when the player stops near them with nothing
// wrong: no gun out, no cover broken, nobody looking for anyone. It is only life. Nothing depends on it,
// and after the first shot nobody has anything more to say.
public sealed partial class People
{
    /// <summary>How near the player must stand to be spoken to, in metres. A first guess.</summary>
    public const float SmallTalkMetres = 2.4f;

    /// <summary>The player must be moving no faster than this, in metres a second: a walk, not a run. A first guess.</summary>
    public const float SmallTalkMostSpeed = 3f;

    /// <summary>Seconds the player must have been near before anything is said: nobody speaks to someone brushing past. A first guess.</summary>
    public const float SmallTalkLingerSeconds = 0.7f;

    /// <summary>Seconds before the same person speaks again. A first guess.</summary>
    public const float SmallTalkAgainSeconds = 40f;

    /// <summary>Seconds after anyone has spoken before anyone else does: a room does not chatter all at once. A first guess.</summary>
    public const float SmallTalkGapSeconds = 9f;

    private string[]?[] _talkLines = [];
    private SimRandom _talkRandom = new(1u);
    private float _talkGapLeft;
    private bool _talkOver;
    private string _lastTalk = string.Empty;

    /// <summary>How many lines of small talk have been said so far.</summary>
    public int SmallTalkSaid { get; private set; }

    /// <summary>Finds who has lines, and seeds the choosing of them.</summary>
    private void SetUpSmallTalk(uint seed)
    {
        _talkRandom = new SimRandom(seed * 2654435761u + 97u);
        _talkLines = new string[]?[_people.Length];
        foreach (SmallTalkDef talk in _level.Def.Mission?.SmallTalk ?? [])
        {
            for (int i = 0; i < _people.Length && talk.Lines.Length > 0; i++)
            {
                if (Array.IndexOf(talk.Who, _people[i].Def.Id) >= 0)
                {
                    _talkLines[i] = talk.Lines;
                }
            }
        }
    }

    /// <summary>The number a civilian's line is spoken under: below zero, so it is nobody's among the guards. Its size picks the voice.</summary>
    public static int SpeakerOf(int figure) => -1 - figure;

    /// <summary>One step of small talk: at most one line, from whoever calm is nearest the player.</summary>
    private void StepSmallTalk(in PlayerSeen player, float stepSeconds)
    {
        _talkGapLeft = MathF.Max(0f, _talkGapLeft - stepSeconds);
        bool fitToTalk = !_talkOver && player.Alive && !player.GunUp && !player.Crouched && player.Speed <= SmallTalkMostSpeed && CoverHolds() && NobodyIsLooking();
        int nearest = -1;
        float best = SmallTalkMetres * SmallTalkMetres;
        for (int i = 0; i < _people.Length; i++)
        {
            Person person = _people[i];
            person.TalkWait = MathF.Max(0f, person.TalkWait - stepSeconds);
            if (_talkLines[i] is null)
            {
                continue;
            }

            FigureState body = _figures.States[person.Figure];
            float distanceSquared = Vector3.DistanceSquared(body.Position, player.Feet);
            bool near = fitToTalk && person.State == PersonState.Calm && !body.IsDown && !body.Absent && body.Room == player.Room && distanceSquared < SmallTalkMetres * SmallTalkMetres;
            person.NearSeconds = near ? person.NearSeconds + stepSeconds : 0f;
            if (near && person.TalkWait <= 0f && person.NearSeconds >= SmallTalkLingerSeconds && distanceSquared < best)
            {
                best = distanceSquared;
                nearest = i;
            }
        }

        if (nearest < 0 || _talkGapLeft > 0f)
        {
            return;
        }

        // Never the line they said last: with more than one to choose from, the choice moves on from it.
        Person speaker = _people[nearest];
        string[] lines = _talkLines[nearest]!;
        int line = (int)(_talkRandom.NextFloat() * lines.Length) % lines.Length;
        // Nor the line anyone said last, where there is a third to fall back on: two of a group share their lines.
        for (int tries = 0; tries < 2 && lines.Length > tries + 1 && (line == speaker.LastLine || lines[line] == _lastTalk); tries++)
        {
            line = (line + 1) % lines.Length;
        }

        _lastTalk = lines[line];
        speaker.LastLine = line;
        speaker.TalkWait = SmallTalkAgainSeconds;
        _talkGapLeft = SmallTalkGapSeconds;
        SmallTalkSaid++;
        Vector3 mouth = _figures.States[speaker.Figure].Position + Vector3.UnitY * (speaker.Def.Clip == "sit" ? 1.1f : 1.6f);
        _guards.Spoken.Add(new SpokenLine(SpeakerOf(speaker.Figure), lines[line], mouth, Shout: false));
    }

    /// <summary>Whether the player still passes for what they came as: any cover unbroken and nothing odd about them. With no cover in the level, always.</summary>
    private bool CoverHolds() => !_guards.WearsUniform || (_guards.Disguised && _guards.Fault == DisguiseFault.None);

    /// <summary>Whether the place is at peace: no alarm, and no guard who has seen someone, is going to look, or is looking.</summary>
    private bool NobodyIsLooking()
    {
        if (_guards.AlarmOn)
        {
            return false;
        }

        for (int i = 0; i < _guards.All.Count; i++)
        {
            GuardState guard = _guards.All[i];
            if (guard.Mind is GuardMind.Reserve or GuardMind.Down)
            {
                continue;
            }

            if (guard.HasSpotted || guard.Mind is GuardMind.Investigate or GuardMind.Search or GuardMind.Spotted or GuardMind.RunForAlarm or GuardMind.CheckBody or GuardMind.Cover)
            {
                return false;
            }
        }

        return true;
    }
}
