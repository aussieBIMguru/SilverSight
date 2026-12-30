using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What goes on in front of a camera that cuts from one scene to the next (LiveFeedDef.Cuts; FORTRESS's main laboratory, R55; the news, R59).
public sealed partial class GameSim
{
    /// <summary>How far in front of whoever fires in a film the flash is, and how high; how far its light goes; and how far the round is seen to go. First guesses.</summary>
    private const float FilmMuzzleOut = 0.95f, FilmMuzzleUp = 1.4f, FilmFlashMetres = 7f, FilmRoundMetres = 9f;

    private int[][]? _filmProps, _filmFigures, _filmFallers, _filmArmed;
    private int[]? _filmRooms;
    private int _filmCut = -1;
    private double _filmFrom;
    private float _filmWas;

    /// <summary>Which of the feed's scenes is up; −1 with none.</summary>
    public int FilmCut => _filmCut;

    private static float SecondsOf(LiveFeedDef feed, int cut) => MathF.Max(0.1f, feed.Cuts[cut].Seconds > 0f ? feed.Cuts[cut].Seconds : feed.CutSeconds);

    /// <summary>The scene due at a time into a film: round and round, or once through and on to stay at the last.</summary>
    private static int CutDue(LiveFeedDef feed, double seconds)
    {
        double whole = 0.0;
        for (int i = 0; i < feed.Cuts.Length; i++)
        {
            whole += SecondsOf(feed, i);
        }

        double left = feed.Once ? seconds : seconds % whole;
        for (int i = 0; i < feed.Cuts.Length; i++)
        {
            left -= SecondsOf(feed, i);
            if (left < 0.0)
            {
                return i;
            }
        }

        return feed.Cuts.Length - 1;
    }

    private void StepFilm()
    {
        if (Level.Def.Feed is not { Cuts.Length: > 0 } feed || Seconds < feed.CutsFrom)
        {
            return;
        }

        if (_filmProps is null)
        {
            FindFilmed(feed);
        }

        int cut = CutDue(feed, Seconds - feed.CutsFrom);
        if (cut != _filmCut)
        {
            _filmCut = cut;
            _filmFrom = Seconds;
            _filmWas = -1f;
            StartScene(feed.Cuts[cut], cut);
        }

        FeedCutDef scene = feed.Cuts[cut];
        float up = (float)(Seconds - _filmFrom);
        Vector3 gone = scene.Travel * Math.Clamp(up / SecondsOf(feed, cut), 0f, 1f);
        foreach (int prop in _filmProps![cut])
        {
            State.PropShift[prop] = gone;
        }

        foreach (int figure in _filmFigures![cut])
        {
            Figures.RememberPlace(figure);
            Figures.Place(figure, Level.Figures[figure].Def.Position + gone, Figures.States[figure].Yaw, Level.Figures[figure].Room);
        }

        for (int i = 0; i < scene.Falls.Length; i++)
        {
            int figure = _filmFallers![cut][i];
            if (figure >= 0 && up >= scene.Falls[i].AtSeconds)
            {
                Figures.Play(figure, Poses.Find(scene.Falls[i].Clip), restart: false);
            }
        }

        FireIn(scene, cut, up);
        _filmWas = up;
        if (scene.Gas > 0f && _filmRooms![cut] >= 0)
        {
            State.Gas[_filmRooms[cut]] = scene.Gas * Math.Clamp(up / scene.GasSeconds, 0f, 1f);
        }
    }

    /// <summary>The shots of a scene whose moments have come: seen and not heard, since it is a picture on a screen.</summary>
    private void FireIn(FeedCutDef scene, int cut, float up)
    {
        for (int i = 0; i < scene.Guns.Length; i++)
        {
            int figure = _filmArmed![cut][i];
            foreach (float shot in scene.Guns[i].Shots)
            {
                if (figure < 0 || shot <= _filmWas || shot > up)
                {
                    continue;
                }

                float yaw = Figures.States[figure].Yaw;
                Vector3 ahead = new(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw)), muzzle = Figures.States[figure].Position + ahead * FilmMuzzleOut + Vector3.UnitY * FilmMuzzleUp;
                Flash(muzzle, FilmFlashMetres);
                Events.Add(new SimEvent(SimEventKind.Tracer, figure, muzzle, FilmRoundMetres, ahead, Detail: 1));
            }
        }
    }

    /// <summary>Everybody back on their marks. A step is not remembered, so that nobody is drawn sliding back to theirs.</summary>
    private void StartScene(FeedCutDef scene, int cut)
    {
        foreach (int figure in _filmFigures![cut])
        {
            Figures.Place(figure, Level.Figures[figure].Def.Position, Figures.States[figure].Yaw, Level.Figures[figure].Room);
        }

        for (int i = 0; i < scene.Falls.Length; i++)
        {
            int figure = _filmFallers![cut][i];
            if (figure >= 0)
            {
                Figures.Play(figure, Poses.Find(Level.Figures[figure].Def.Clip), blendSeconds: 0f);
            }
        }

        for (int i = 0; i < scene.Guns.Length; i++)
        {
            int figure = _filmArmed![cut][i];
            if (figure >= 0)
            {
                Figures.SetGun(figure, scene.Guns[i].Gun);
                Figures.Play(figure, Poses.Find(Level.Figures[figure].Def.Clip), blendSeconds: 0f);
                Figures.SetArms(figure, scene.Guns[i].Shots.Length > 0 ? GuardClips.AimArms : GuardClips.ReadyArms);
            }
        }
    }

    /// <summary>Finds once, by name, all that the scenes move, so that nothing is looked up while they run.</summary>
    private void FindFilmed(LiveFeedDef feed)
    {
        _filmProps = [.. feed.Cuts.Select(cut => Named(cut.Moves, Level.Props.Count, i => Level.Props[i].Def.Id))];
        _filmFigures = [.. feed.Cuts.Select(cut => Named(cut.Moves, Level.Figures.Count, i => Level.Figures[i].Def.Id))];
        _filmFallers = [.. feed.Cuts.Select(cut => cut.Falls.Select(fall => FigureNamed(fall.Figure)).ToArray())];
        _filmArmed = [.. feed.Cuts.Select(cut => cut.Guns.Select(gun => FigureNamed(gun.Figure)).ToArray())];
        _filmRooms = [.. feed.Cuts.Select(cut => Level.FindRoom(cut.Lens))];
    }

    private static int[] Named(string? start, int count, Func<int, string> idOf) =>
        start is null ? [] : [.. Enumerable.Range(0, count).Where(i => idOf(i).StartsWith(start, StringComparison.Ordinal))];
}
