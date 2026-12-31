using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is on the walls and floors, and is only looked at: an insurance office on the outside, somebody's war
// room within. Nothing here can be walked into or got behind.
public static partial class Raid
{
    /// <summary>The Meridian's mark etched in the glass beside the way to the vault: this mission's symbol (ACT2_STORY).</summary>
    public const string EtchedMark = "f12.lobby.mark";

    /// <summary>The list of guests on the vault's table, one name ticked: this mission's fair clue.</summary>
    public const string GuestList = "f12.vault.guests";

    private const float Thin = 0.04f;

    private static void Dress(LevelBuilder b)
    {
        DressBelow(b);
        DressOffices(b);
        DressOperations(b);
        DressVaultFloor(b);
        DressTop(b);
        for (int floor = Offices; floor <= Directors; floor++)
        {
            // Over each way to a stair: green, as anywhere people work.
            float y = FloorY(floor) + 2.32f;
            string east = floor switch { Offices => TenEast, Operations => Room(Operations, "ante"), VaultFloor => TwelveEast, _ => Ante };
            b.Scenery($"exit.{floor}.e", east, new Vector3(FX1 - Thin, y, 2.65f), new Vector3(FX1, y + 0.35f, 3.35f), "sign_exit", 0.7f);
            if (floor > Offices)
            {
                string west = floor switch { Operations => Room(Operations, "back"), VaultFloor => Room(VaultFloor, "entry"), _ => ThirteenWest };
                b.Scenery($"exit.{floor}.w", west, new Vector3(AX0, y, 2.65f), new Vector3(AX0 + Thin, y + 0.35f, 3.35f), "sign_exit", 0.7f);
            }
        }
    }

    private static void DressBelow(LevelBuilder b)
    {
        // The firm's name over its back door, and the shutter's drum under it.
        const float front = PodiumZ1 + Wall;
        new Fitter(b, Yard, 0f).Show("sign", 4f, front, 8f, front + 0.06f, 2.75f, 3.75f, "sign_harrow", 4f).Show("drum", 3.8f, front, 8.2f, front + 0.35f, 2.2f, 2.6f, "shed_iron", 1f)
            .Show("jamb.w", 3.7f, front, 4f, front + Thin, 0f, 2.2f, "hazard_stripes", 0.6f).Show("jamb.e", 8f, front, 8.3f, front + Thin, 0f, 2.2f, "hazard_stripes", 0.6f);
        new Fitter(b, Dock, 0f).Show("board", 14f, PodiumZ0, 17f, PodiumZ0 + Thin, 1f, 2.5f, "shipping_board", 3f).Show("danger", 37.4f, PodiumZ0, 38.2f, PodiumZ0 + Thin, 1.5f, 2.3f, "sign_danger", 0.8f);

        for (int deck = 1; deck <= 2; deck++)
        {
            float y = deck == 1 ? DeckOneY : DeckTwoY;
            string name = $"deck_p{deck}";
            Fitter west = new(b, Deck(deck, "w"), y), east = new(b, Deck(deck, "e"), y);

            // The deck's name on the solid middle, big, and on every pillar; the pillars' feet striped.
            west.Show("name", CoreX0 - 0.02f, 18.8f, CoreX0, 20.6f, 0.95f, 2.75f, name, 1.8f);
            east.Show("name", CoreX1, 18.8f, CoreX1 + 0.02f, 20.6f, 0.95f, 2.75f, name, 1.8f);
            foreach (float z in (float[])[12.6f, 26f])
            {
                west.Show($"pillar.{z:0}.name", 5.6f, z, 5.62f, z + 0.6f, 1.4f, 2f, name, 0.6f).Show($"pillar.{z:0}.foot", 4.98f, z - 0.02f, 5.62f, z + 0.62f, 0f, 0.8f, "hazard_stripes", 0.8f);
                east.Show($"pillar.{z:0}.name", 34.38f, z, 34.4f, z + 0.6f, 1.4f, 2f, name, 0.6f).Show($"pillar.{z:0}.foot", 34.38f, z - 0.02f, 35.02f, z + 0.62f, 0f, 0.8f, "hazard_stripes", 0.8f);
            }

            // The bays, with a car in some of them.
            for (int bay = 0; bay < 5; bay++)
            {
                float z = 12.45f + bay * 3.2f;
                west.Show($"bay.{bay}", 0f, z, 4.8f, z + 0.1f, 0f, 0.012f, "bay_line", 0.8f);
                east.Show($"bay.{bay}", Width - 4.8f, z, Width, z + 0.1f, 0f, 0.012f, "bay_line", 0.8f);
            }
        }

        new Fitter(b, Control, DeckTwoY).Show("danger", 14f, 4.75f, 14f + Thin, 5.45f, 1.3f, 2f, "sign_danger", 0.7f).Show("plan", 23.4f, 8f - Thin, 25.4f, 8f, 1f, 2.2f, "blueprint", 2f);
    }

    private static void DressOffices(LevelBuilder b)
    {
        float y = FloorY(Offices);

        // What a visitor would be shown: the firm's name, a landscape, somewhere to sit.
        new Fitter(b, LiftHall, y).Show("sign", 21.4f, BackZ1 - 0.06f, 25.2f, BackZ1, 1.4f, 2.35f, "sign_harrow", 3.8f).Show("picture", 14f, 3.3f, 14f + Thin, 4.9f, 1.3f, 2.3f, "painting_landscape", 1.6f)
            .Show("desk.papers", 24f, 4.2f, 24.5f, 4.7f, 1.05f, 1.06f, "file_page", 0.5f);
        Fitter open = new(b, OpenPlan, y);
        open.Show("notices.1", 14f, FrontZ0, 16.4f, FrontZ0 + Thin, 1f, 2.2f, "notice_board", 2.4f).Show("notices.2", 23f, FrontZ0, 25.4f, FrontZ0 + Thin, 1f, 2.2f, "notice_board", 2.4f)
            .Show("clock", 12.4f, FrontZ0, 13.4f, FrontZ0 + Thin, 1.6f, 2.4f, "ticker_board", 1f);
        foreach (float x in (float[])[3f, 9f, 15f, 23f, 29f])
        {
            open.Show($"papers.n{x:0}", x + 0.15f, 13.7f, x + 0.55f, 14.1f, 0.78f, 0.79f, "papers_loose", 0.8f).Show($"papers.s{x:0}", x + 1.95f, 18.7f, x + 2.35f, 19.1f, 0.78f, 0.79f, "papers_loose", 0.8f);
        }

        new Fitter(b, TenEast, y).Show("notices", 28f, BackZ1 - Thin, 30.4f, BackZ1, 1f, 2.2f, "notice_board", 2.4f);
    }

    private static void DressOperations(LevelBuilder b)
    {
        float y = FloorY(Operations);

        // A lamp on the wall map for each place they have an interest in.
        Fitter ops = new(b, Ops, y);
        int lamp = 0;
        foreach ((float x, float up) in (ReadOnlySpan<(float, float)>)[(17.2f, 1.9f), (19.6f, 2.3f), (22.1f, 1.5f), (23.4f, 2.1f), (26.8f, 1.8f), (28.3f, 2.4f), (31.2f, 1.4f)])
        {
            ops.Show($"map.lamp.{++lamp}", x, Depth - 0.09f, x + 0.12f, Depth - 0.04f, up, up + 0.12f, lamp == 4 ? "lamp_green_glow" : "lamp_red_glow", 1f);
        }

        ops.Show("plans", 13f, FrontZ0, 16.6f, FrontZ0 + Thin, 0.9f, 2.4f, "plans_map", 3.6f).Show("orders", 23f, FrontZ0, 25.4f, FrontZ0 + Thin, 1f, 2.2f, "notice_board", 2.4f);
        b.Lamp("f11.ops.table.lamp", Ops, new Vector3(22.5f, y + Ceiling - 0.1f, 15.7f), Warm * 1.6f, 5f);
        new Fitter(b, Servers, y).Show("cables.1", 14f, 8.5f, 26f, 8.8f, 2.7f, Ceiling, "pipes", 1f);
        new Fitter(b, Booth, y).Show("screen", 36.4f, Depth - Thin, 39.6f, Depth, 0.8f, 2.6f, "cinema_screen", 3.2f);
    }

    private static void DressVaultFloor(LevelBuilder b)
    {
        float y = FloorY(VaultFloor);
        const float glassX = 22f;
        Fitter lobby = new(b, VaultLobby, y);
        lobby.Show("glass", glassX - 0.05f, 17.5f, glassX, 18.7f, 0.9f, 2.1f, "armoured_glass", 1.2f).Show("mark", glassX - 0.06f, 17.75f, glassX - 0.05f, 18.45f, 1.15f, 1.85f, "symbol_scratched", 0.7f)
            .Show("danger", glassX - Thin, 14.3f, glassX, 15.1f, 1.3f, 2.1f, "sign_danger", 0.8f)
            .Show("stripe", 20.9f, 15.35f, glassX, 17.15f, 0f, 0.012f, "hazard_stripes", 0.9f);
        new Fitter(b, Vault, y).Show("guests", 32.8f, 18.9f, 33.25f, 19.35f, 0.78f, 0.79f, "guest_list", 0.45f).Show("papers", 33.4f, 18.8f, 34f, 19.4f, 0.78f, 0.79f, "papers_loose", 0.8f);
        new Fitter(b, Armoury, y).Show("rifles", 4.6f, Depth - 0.12f, 8.6f, Depth, 0.7f, 2.5f, "toolboard", 1.8f).Show("range.sign", AX0, 23.2f, AX0 + Thin, 23.9f, 1.4f, 2.1f, "sign_danger", 0.7f);
    }

    private static void DressTop(LevelBuilder b)
    {
        float y = FloorY(Directors);
        new Fitter(b, Ante, y).Show("portrait.1", 25f, 0f, 26.4f, Thin, 1.1f, 2.5f, "painting_portrait", 1.4f).Show("portrait.2", 29f, 0f, 30.4f, Thin, 1.1f, 2.5f, "painting_portrait", 1.4f);
        new Fitter(b, ThirteenWest, y).Show("picture", 15.4f, 0f, 17.6f, Thin, 1f, 2.4f, "painting_still", 2.2f);
        new Fitter(b, Board, y).Show("chart", 30f - Thin, 15.6f, 30f, 19.4f, 0.8f, 2.6f, "ship_chart", 3.8f).Show("table.papers", 17f, 17f, 18.2f, 18f, 0.8f, 0.81f, "papers_loose", 0.8f);

        // The roof: an aerial on the tallest box, and red lamps to keep aeroplanes off.
        float roof = FloorY(Roof);
        Fitter top = new(b, RoofMain, roof);
        top.Show("aerial", 31.3f, 17.3f, 31.7f, 17.7f, 2.4f, 8.4f, "mast_lattice", 1.2f).Show("aerial.lamp", 31.38f, 17.38f, 31.62f, 17.62f, 8.4f, 8.64f, "lamp_red_glow", 1f)
            .Show("gate.stripe", 38.6f, 10.8f, Width, 13.2f, 0f, 0.012f, "hazard_stripes", 1.2f);
        b.Lamp("roof.lamp.red", RoofMain, new Vector3(30.6f, roof + 2.5f, 16.6f), new Vector3(1.1f, 0.12f, 0.08f), 7f, breakable: false);
    }
}
