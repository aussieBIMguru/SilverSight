using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for Act Two's armoury (R40): a lobby, a corridor to lay trip bombs across, a room to fill
/// with smoke, and a room with three windows that a button springs an ambush through, as often as there are
/// men left. Nobody wanders: everyone is where the thing to be tried on them is.
/// </summary>
/// <remarks>
/// X runs east, Z south. From the lobby in the south the corridor runs north to the smoke room; the window
/// room is east of the lobby.
/// </remarks>
public static class ArmouryBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "armoury", StartPad = "bay.armoury";

    /// <summary>Men who come through the windows each time the button is pressed, and how many times there are men for.</summary>
    public const int MenATime = 3, Times = 3;

    private const float Top = 3.2f;
    private static readonly RoomLook Plain = new("wall_office", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Lounge = new("wall_panelled", "carpet_grey", "ceiling_plaster");
    private static readonly RoomLook Outside = new("concrete_wall", "concrete_floor", "sky");
    private static readonly Vector3 Lamp = new(0.95f, 0.9f, 0.8f), Grey = new(0.5f, 0.5f, 0.52f), NightAir = new(0.16f, 0.18f, 0.26f);
    private static readonly DoorDef Swing = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f);

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("armoury-bay");
        string lobby = b.Box("lobby", 0f, 0f, 10f, 8f, 0f, Top, Plain, Lit);
        string corridor = b.Box("corridor", 2f, -14.2f, 5f, -0.2f, 0f, Top, Plain, Lit);
        string smoke = b.Box("smoke", -3f, -26.4f, 11f, -14.4f, 0f, Top, Plain, Lit);
        string windows = b.Box("windows", 10.2f, -4f, 24.2f, 8f, 0f, 3.4f, Lounge, Lit);
        b.Doorway(lobby, corridor, new Vector2(3.5f, -0.1f), 1.4f, 2.2f, Plain, Swing);
        b.Doorway(corridor, smoke, new Vector2(3.5f, -14.3f), 1.4f, 2.2f, Plain, Swing);
        b.Doorway(lobby, windows, new Vector2(10.1f, 5f), 1.6f, 2.2f, Plain, null);
        b.Pad(StartPad, lobby, new Vector3(5f, 0f, 6.4f), 0f);

        b.Lamp("lamp.lobby", lobby, new Vector3(5f, Top - 0.05f, 4f), Lamp, 9f);
        b.Lamp("lamp.corridor.1", corridor, new Vector3(3.5f, Top - 0.05f, -4f), Lamp, 7f);
        b.Lamp("lamp.corridor.2", corridor, new Vector3(3.5f, Top - 0.05f, -10.5f), Lamp, 7f);
        b.Lamp("lamp.smoke.1", smoke, new Vector3(0.5f, Top - 0.05f, -20f), Lamp, 9f);
        b.Lamp("lamp.smoke.2", smoke, new Vector3(7.5f, Top - 0.05f, -20f), Lamp, 9f);
        b.Lamp("lamp.windows.1", windows, new Vector3(14f, 3.35f, 3f), Lamp, 9f);
        b.Lamp("lamp.windows.2", windows, new Vector3(20.5f, 3.35f, 3f), Lamp, 9f);

        // The lobby: two bystanders, for blinding and for stunning, and one man who minds about luggage.
        b.Person("bystander.1", lobby, new Vector3(1.4f, 0f, 1.6f), 160f, "traveller", FigureRole.Civilian);
        b.Person("bystander.2", lobby, new Vector3(2.8f, 0f, 1.2f), 200f, "traveller_woman", FigureRole.Civilian);

        // Six guards: one at the far end of the corridor, a pair in the smoke room, one alone behind cover
        // there, one who has a beat across it, and the one who watches what a man is carrying.
        b.Prop("smoke.crate.1", smoke, new Vector3(1.2f, 0f, -21f), new Vector3(2.4f, 1.1f, -20f), "crate_wood");
        b.Prop("smoke.crate.2", smoke, new Vector3(6.4f, 0f, -19.4f), new Vector3(7.6f, 1.1f, -18.4f), "crate_wood");
        b.Pad("beat.1", smoke, new Vector3(-1.6f, 0f, -24.8f), 0f);
        b.Pad("beat.2", smoke, new Vector3(9.4f, 0f, -24.8f), 0f);
        b.Guard("guard.corridor", corridor, new Vector3(3.5f, 0f, -12.4f), 0f, new GuardDef(GuardKind.Soldier));
        b.Guard("guard.pair.1", smoke, new Vector3(3f, 0f, -23f), 180f, new GuardDef(GuardKind.Soldier));
        b.Guard("guard.pair.2", smoke, new Vector3(4.6f, 0f, -23f), 180f, new GuardDef(GuardKind.Soldier));
        b.Guard("guard.alone", smoke, new Vector3(9f, 0f, -17f), 90f, new GuardDef(GuardKind.Soldier));
        b.Guard("guard.beat", smoke, new Vector3(-1.6f, 0f, -24.8f), 0f, new GuardDef(GuardKind.Soldier, Route: ["beat.1", "beat.2"]));
        b.Guard("guard.luggage", smoke, new Vector3(-1.4f, 0f, -16f), -90f, new GuardDef(GuardKind.Officer));

        BuildWindows(b, windows);
        b.Button("spring", windows, new Vector3(17.2f, 1.3f, 7.97f), ButtonAction.Breach, "button_hurt");
        b.Mission = new MissionDef("ARMOURY")
        {
            // A man with luggage passes: walk through with the case shut, then open it in front of somebody.
            PassengerCover = true,
            CrowdCover = true,
            Loadout =
            [
                new LoadoutItem("crimson8"), new LoadoutItem("suitcase"), new LoadoutItem("trip_bomb", 6), new LoadoutItem("flashbang", 4),
                new LoadoutItem("stun_grenade", 6), new LoadoutItem("smoke_bomb", 2), new LoadoutItem("coconut", 4),
            ],
            Breaches = [.. Enumerable.Range(0, Times).Select(time => new BreachDef(SiegeDef.FirstWave + time, Ways) { Spare = ["land.spare.1", "land.spare.2"] })],
        };

        problems = b.Problems;
        return b.Build();
    }

    private static readonly BreachWay[] Ways = [new("pane.1", "land.1"), new("pane.2", "land.2"), new("pane.3", "land.3")];

    private static void BuildWindows(LevelBuilder b, string room)
    {
        for (int i = 0; i < MenATime; i++)
        {
            float x = 13.2f + i * 4f;
            b.BreachWindow($"pane.{i + 1}", room, LevelBuilder.North, x - 0.9f, x + 0.9f, 0.6f, 2.9f, Outside, Night);
            b.Pad($"land.{i + 1}", room, new Vector3(x, 0f, -0.8f), 180f);
        }

        b.Pad("land.spare.1", room, new Vector3(15.2f, 0f, 0.6f), 180f);
        b.Pad("land.spare.2", room, new Vector3(19.2f, 0f, 0.6f), 180f);
        b.Prop("windows.table", room, new Vector3(15.4f, 0f, 3.4f), new Vector3(18.6f, 0.75f, 4.4f), "wood_polished");
        for (int man = 0; man < MenATime * Times; man++)
        {
            b.Guard($"rope.{man + 1}", room, new Vector3(11.5f + man * 1.3f, 0f, 1.6f), 180f,
                new GuardDef(GuardKind.Soldier, Wave: SiegeDef.FirstWave + man / MenATime, Hidden: true));
        }
    }

    private static RoomDef Lit(RoomDef room) => room with { Ambient = Grey };

    private static RoomDef Night(RoomDef room) => room with { Ambient = NightAir, Fog = new FogDef(new Vector3(0.05f, 0.06f, 0.1f), 40f, 200f) };
}
