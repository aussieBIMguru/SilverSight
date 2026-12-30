using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// The live picture on a mission's screens (LiveFeedDef, R44): the level drawn a second time, small, from
// where its television camera stands.
public sealed partial class GamePresenter
{
    /// <summary>The live picture is drawn afresh once in this many redraws: about fifteen a second at sixty.</summary>
    public const int FeedEvery = 4;

    private RetroTarget? _feed;
    private int _feedIn;
    private bool _feedDrawn;

    /// <summary>Draws the live picture when it is due and a screen of it was in view at the last redraw.</summary>
    private void DrawFeed(GameSim sim, WorldLook look)
    {
        if (sim.Level.Def.Mission?.Feed is not LiveFeedDef feed || (_feedDrawn && !_setPieces.ScreenInView(_level.Portals)))
        {
            return;
        }

        _setPieces.Feed = _feed?.Picture;
        if (--_feedIn > 0 || !FeedPose(sim, feed, out CameraPose pose))
        {
            return;
        }

        _feedIn = FeedEvery;
        _feed ??= new RetroTarget(_device, feed.PixelsWide, feed.PixelsWide * 9 / 16);

        // A picture can't be drawn with itself in it: the screens are dark on it.
        _setPieces.Feed = null;
        float goggles = _level.NightVision;
        _level.NightVision = 0f;
        _level.Draw(_feed, pose, look, _lights, sim.Seconds, sim.Figures, _effects, feed.ViewDegrees, sim.Guards, sim.Devices, sim.Thrown, sim.Weapons);
        _feed.End();
        _level.NightVision = goggles;
        _setPieces.Feed = _feed.Picture;
        _feedDrawn = true;
    }

    /// <summary>Where the television camera is and which way it is turned: on its subject. False with nobody of that name, or the lens in no room.</summary>
    public static bool FeedPose(GameSim sim, LiveFeedDef feed, out CameraPose pose)
    {
        pose = default;
        if (feed.Cuts.Length > 0)
        {
            // It cuts between scenes, each with a camera of its own that doesn't turn.
            FeedCutDef cut = feed.Cuts[Math.Max(0, sim.FilmCut)];
            int set = sim.Level.FindRoom(cut.Lens);
            pose = Turned(cut.Lens, cut.LooksAt, set);
            return set >= 0;
        }

        int room = sim.Level.FindRoom(feed.Lens);
        for (int i = 0; i < sim.Level.Figures.Count && room >= 0; i++)
        {
            if (sim.Level.Figures[i].Def.Id == feed.Subject)
            {
                pose = Turned(feed.Lens, sim.Figures.States[i].Position + N.Vector3.UnitY * feed.AimHeight, room);
                return true;
            }
        }

        return false;
    }

    /// <summary>A camera at a point, turned on another.</summary>
    private static CameraPose Turned(N.Vector3 lens, N.Vector3 on, int room)
    {
        N.Vector3 to = on - lens;
        return new CameraPose(lens, MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new N.Vector2(to.X, to.Z).Length()), room);
    }
}