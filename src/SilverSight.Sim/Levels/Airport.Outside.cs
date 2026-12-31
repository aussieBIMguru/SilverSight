using System.Numerics;

namespace SilverSight.Sim.Levels;

// The airport from outside. Its rooms have insides only, and the last thing seen in the mission is the place they are in,
// falling away behind the plane: without this there was the odd shelf hanging in the dark where the terminal should be.
public static partial class Airport
{
    /// <summary>Puts the outside of the buildings up, as the field's own scenery, so that it is drawn when the field is.</summary>
    /// <remarks>
    /// Heights here are from the field. From inside the terminal its faces are turned away and are not drawn. The part over
    /// baggage is a roof and two walls rather than a box, as an east face would stand across the door to the loading bay.
    /// </remarks>
    private static void BuildShell(Fitter field)
    {
        const string wall = "concrete_wall", lit = "terminal_night_glow", trim = "metal_panel";
        const float roof = 13.4f, lowRoof = 6.6f;

        // The terminal: walls, a lit band down two sides, and a lip along the top.
        field.Show(-0.5f, 7.5f, 129.9f, 61.5f, 0f, roof, wall, 6f)
            .Show(-0.5f, 61.5f, 129.9f, 61.6f, 6.4f, 12.4f, lit, 6f).Show(129.9f, 7.5f, 130f, 45f, 6.4f, 12.4f, lit, 6f).Show(129.9f, 51f, 130f, 61.5f, 6.4f, 12.4f, lit, 6f)
            .Show(-0.8f, 61.5f, 130.3f, 61.9f, roof, roof + 0.5f, trim).Show(129.9f, 7.2f, 130.3f, 61.9f, roof, roof + 0.5f, trim)
            .Show(130f, 45.4f, 137f, 50.6f, lowRoof, 8.8f, wall, 4f);

        // Baggage and the bay under it, lower and further out.
        field.Show(130f, 24f, 204.3f, 77.5f, lowRoof - 0.4f, lowRoof, wall, 6f).Show(130f, 77.2f, 204.3f, 77.5f, 0f, lowRoof - 0.4f, wall, 6f).Show(130f, 24f, 204.3f, 24.3f, 0f, lowRoof - 0.4f, wall, 6f)
            .Show(140f, 77.5f, 200f, 77.6f, 3f, 5.4f, lit, 2.4f).Show(203.9f, 70f, 204.3f, 77.5f, 0f, lowRoof - 0.4f, wall, 6f);

        // Lamps along the roof, large enough to be seen from three hundred metres up the runway.
        for (float x = 10f; x < 130f; x += 24f)
        {
            field.Show(x - 0.4f, 60.8f, x + 0.4f, 61.6f, roof + 0.5f, roof + 1.3f, "lamp_red_glow", 0.8f);
        }

        for (float x = 142f; x < 204f; x += 15f)
        {
            field.Show(x - 0.35f, 76.7f, x + 0.35f, 77.4f, lowRoof, lowRoof + 0.7f, "lamp_white_glow", 0.8f);
        }
    }
}
