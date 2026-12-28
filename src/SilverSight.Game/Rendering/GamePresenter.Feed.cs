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
    /// <summary>The live picture's size, in its own pixels: coarse, as such a screen was.</summary>
    public const int FeedWidth = 144, FeedHeight = 81;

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
        _feed ??= new RetroTarget(_device, FeedWidth, FeedHeight);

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
        int room = sim.Level.FindRoom(feed.Lens);
        for (int i = 0; i < sim.Level.Figures.Count && room >= 0; i++)
        {
            if (sim.Level.Figures[i].Def.Id == feed.Subject)
            {
                N.Vector3 to = sim.Figures.States[i].Position + N.Vector3.UnitY * feed.AimHeight - feed.Lens;
                pose = new CameraPose(feed.Lens, MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new N.Vector2(to.X, to.Z).Length()), room);
                return true;
            }
        }

        return false;
    }
}