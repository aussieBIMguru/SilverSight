using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What goes on in front of a camera that cuts from one scene to the next (LiveFeedDef.Cuts; FORTRESS's main laboratory, R55).
public sealed partial class GameSim
{
    private int[][]? _filmProps, _filmFigures, _filmFallers;
    private int[]? _filmRooms;
    private int _filmCut = -1;
    private double _filmFrom;

    /// <summary>Which of the feed's scenes is up; −1 with none.</summary>
    public int FilmCut => _filmCut;

    private void StepFilm()
    {
        if (Level.Def.Mission?.Feed is not { Cuts.Length: > 0 } feed)
        {
            return;
        }

        if (_filmProps is null)
        {
            FindFilmed(feed);
        }

        int cut = (int)(Seconds / Math.Max(feed.CutSeconds, 0.1f)) % feed.Cuts.Length;
        if (cut != _filmCut)
        {
            _filmCut = cut;
            _filmFrom = Seconds;
            StartScene(feed.Cuts[cut], cut);
        }

        FeedCutDef scene = feed.Cuts[cut];
        float up = (float)(Seconds - _filmFrom);
        Vector3 gone = scene.Travel * Math.Clamp(up / feed.CutSeconds, 0f, 1f);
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

        if (scene.Gas > 0f && _filmRooms![cut] >= 0)
        {
            State.Gas[_filmRooms[cut]] = scene.Gas * Math.Clamp(up / scene.GasSeconds, 0f, 1f);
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
    }

    /// <summary>Finds once, by name, all that the scenes move, so that nothing is looked up while they run.</summary>
    private void FindFilmed(LiveFeedDef feed)
    {
        _filmProps = [.. feed.Cuts.Select(cut => Named(cut.Moves, Level.Props.Count, i => Level.Props[i].Def.Id))];
        _filmFigures = [.. feed.Cuts.Select(cut => Named(cut.Moves, Level.Figures.Count, i => Level.Figures[i].Def.Id))];
        _filmFallers = [.. feed.Cuts.Select(cut => cut.Falls.Select(fall => Enumerable.Range(0, Level.Figures.Count).Where(i => Level.Figures[i].Def.Id == fall.Figure).DefaultIfEmpty(-1).First()).ToArray())];
        _filmRooms = [.. feed.Cuts.Select(cut => Level.FindRoom(cut.Lens))];
    }

    private static int[] Named(string? start, int count, Func<int, string> idOf) =>
        start is null ? [] : [.. Enumerable.Range(0, count).Where(i => idOf(i).StartsWith(start, StringComparison.Ordinal))];
}
