using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.World;

namespace SilverSight.Game.Hud;

// The favours a partner has left (R63): a count at the top right, and the list while the key is held.
public sealed partial class HudRenderer
{
    private void DrawFavours(HudCanvas canvas, in HudState state, int count)
    {
        _text.Clear().Append("FAVOURS ").Append(count);
        int right = canvas.Width - Margin, x = right - _text.Length * PixelFont.Advance;
        canvas.Text(_text, x + 1, Margin + 1, Shadow);
        canvas.Text(_text, x, Margin, Ink * (state.FavourReady && count > 0 ? 0.85f : 0.4f));
        if (state.FavourList is not { } list)
        {
            return;
        }

        int widest = 0;
        foreach (Favour favour in list)
        {
            widest = Math.Max(widest, GameSim.NameOf(favour).Length);
        }

        // Two characters in front of each for its number.
        int width = (widest + 2) * PixelFont.Advance + 14, height = list.Count * LinePitch + 12;
        int left = right - width, top = Margin + LinePitch + 4;
        canvas.Rect(left, top, width, height, new Color(0, 0, 0, 170));
        Frame(canvas, left, top, width, height, Ink * 0.4f);
        for (int i = 0; i < list.Count; i++)
        {
            bool picked = i == state.FavourPicked;
            _text.Clear().Append(i + 1).Append(' ').Append(GameSim.NameOf(list[i]));
            canvas.Text(_text, left + 7, top + 7 + i * LinePitch, picked ? GoColour : Ink * 0.7f);
        }
    }
}
