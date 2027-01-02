using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

/// <summary>
/// The textures that are a picture of one thing (a sign, a painting in its frame, a rug, a cupboard's door) and so must be seen whole. A
/// box repeats its texture every so many metres, which is right for a wall and wrong for these: on a panel that was not exactly one repeat
/// in size, a painting lost the foot of its frame and an exit sign half its arrow (Gavin, 31 Dec 2026). These are laid a whole number of
/// times over a face instead: as near to the metres asked for as that allows, and never less than once.
/// </summary>
public static class WholePictures
{
    /// <summary>A box thinner than this share of its middle side is a panel: its picture is on its two broad faces, and its edges keep the texture's own metres.</summary>
    public const float PanelShare = 0.3f;

    /// <summary>The share of its texture that a strip sign fills: they are painted four to a texture, one above another.</summary>
    private static readonly Vector2 Strip = new(1f, 0.25f);

    /// <summary>The share a lit sign fills, at the top (TRIAL's, and the silos').</summary>
    private static readonly Vector2 LitSign = new(1f, 25f / 64f);

    private static readonly Dictionary<string, Vector2> Shares = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sign_airport_glow"] = Strip, ["sign_baggage"] = Strip, ["sign_baggage_ahead"] = Strip, ["sign_bar_glow"] = Strip,
        ["sign_books_glow"] = Strip, ["sign_cable"] = Strip, ["sign_cafe_glow"] = Strip, ["sign_canteen"] = Strip,
        ["sign_checkin_glow"] = Strip, ["sign_customs_glow"] = Strip, ["sign_departures_glow"] = Strip, ["sign_first"] = Strip,
        ["sign_gate_one_glow"] = Strip, ["sign_gate_two_glow"] = Strip, ["sign_harbour"] = Strip, ["sign_harrow"] = Strip,
        ["sign_hats_glow"] = Strip, ["sign_information_glow"] = Strip, ["sign_junction"] = Strip, ["sign_lost"] = Strip,
        ["sign_lost_property"] = Strip, ["sign_lounges_glow"] = Strip, ["sign_staff_only"] = Strip, ["sign_taxi_glow"] = Strip,
        ["sign_tickets"] = Strip,
        ["sign_beams_glow"] = LitSign, ["sign_guns_glow"] = LitSign, ["sign_smile_glow"] = LitSign, ["sign_relay_glow"] = LitSign,
        ["sign_silo_1_glow"] = LitSign, ["sign_silo_2_glow"] = LitSign, ["sign_silo_3_glow"] = LitSign,

        // The hall's board has its writing in the top half; a plywood man is 28 pixels wide, two to a texture.
        ["trial_board"] = new Vector2(1f, 35f / 64f), ["board_body_1"] = new Vector2(28f / 64f, 1f), ["board_body_2"] = new Vector2(28f / 64f, 1f),
    };

    /// <summary>Every such texture: each one the generator says does not repeat, but for <see cref="Surfaces"/>. A test holds the two together.</summary>
    private static readonly HashSet<string> Names = new(
        """
        ship_sign_ears ship_sign_head ship_sign_quiet ship_sign_water ship_sign_pockets ship_sign_hands ship_sign_drinks ship_sign_crew ship_sign_deck ship_sign_mess
        mirror_face sign_works_name sign_works_goods sign_works_dispatch sign_works_machining sign_works_assembly sign_works_shoes sign_works_menu sign_works_measure sign_works_quiet sign_works_gloves
        rehearsal_plan target_worker sign_command_rules sign_command_helmets switchboard switchboard_blown
        aircraft_chart poster_ship plain_plate deck_plan hull_number radar_glow coat_ice face_blitz face_haoran face_ice face_twin helmet_plate armour_blitz mask_karasu suit_plum tunic_yang tunic_yin wrap_karasu
        armoured_glass bench_clutter birthday_card biscuit blast_shield blouse_teal blueprint board_body_1 board_body_2 board_face_1 board_face_2
        board_face_3 board_face_4 board_flights_glow board_no_departures boiler_grey brass_bell button_ammo button_armour button_green
        button_heal button_hurt button_red cabin_window_glow canister cap_alpine cap_arctic cap_black cap_blue cap_fur cap_grey cap_knit
        cap_olive cape_oilskin car_wheel card_eaglet card_stroke cargo_case cell_bars church_window cinema_screen clear coat_agent coat_alpine
        coat_arctic coat_berry coat_mac coat_rail coat_rust coat_singed coat_sky coat_sparrow coat_white cockpit_engines_glow jet_board_glow jet_engines_glow
        cockpit_flight_glow cockpit_levers_glow cockpit_switches_glow cold_case container_blue_doors container_green_doors container_red_doors
        container_rust_doors crate_metal crate_stencil crate_wood cufflink dawn_glow decal_concrete decal_glass decal_metal decal_wood
        deck_down deck_one deck_p1 deck_p2 deck_three deck_two dinner_plate door_baize door_barred door_blast door_controls_glow door_french
        door_metal door_oak door_ornate door_panel door_side door_wood dress_green dress_red duty_board emblem_council engine face_agent
        face_arctic face_balaclava face_goggles face_grey face_guard_a face_guard_b face_hazmat face_marsh face_shade face_stroud face_woman_a
        face_woman_b fern file_haven file_helios file_inside file_page file_plain file_sparrow file_varrick filing_cabinet fire_point
        flag_garrison flag_house flame_glow floor_1 floor_2 floor_3 floor_g floor_plan gate_iron gate_timber globe greatcoat guest_list
        gun_mount hair_shade handprint hat_bush hat_hard hat_on_hook hatch_outpost hatch_steel hazard_door helipad_mark helmet_lair
        helmet_steel helmet_visor hit_mark jacket_white junction_box key_board lamp_blue_glow lamp_glow lamp_green_glow lamp_red_glow
        lamp_white_glow lantern_red launch_clock launch_desk lifebelt lift_door load_mark luggage luggage_blue luggage_green luggage_grey luggage_tag
        luggage_tag_marked mailboxes manifest map_routes mask_plain mask_sparrow matchbook meridian_phone metal_arm muzzle_flash news_backdrop
        news_ice news_wanted notice_beams notice_bell notice_board notice_clear notice_customs notice_eyes notice_heads notice_kettle
        notice_last notice_lost notice_mirror notice_no_entry notice_pemberton notice_private notice_rucksack notice_shelf notice_shut
        notice_side_door notice_staff notice_tray notice_welcome notice_wires overalls_orange painting_landscape painting_portrait
        painting_still palm_frond paper paper_burnt phone_box photo_rescue picture pine_snow place_setting plans_airport plans_map
        postcard_vienna poster_band poster_haven poster_seaside poster_tea poster_umbrella poster_zoo puddle pump_gauges quay_number
        question_glow range_front reactor_pump relay_front rockfall rug sack_hood sash_window sash_window_glow scorch seat_pocket seedlings
        shadow_plates shadow_smock shaft_sky_glow shelf_bar shelf_hats shelf_lost shelter_wall ship_chart ship_port ship_wheel shipping_board
        shop_books shop_bread shop_flowers shop_hats shop_records shop_shoes shop_shut shop_tailor shop_travel shop_tv sign_14
        sign_airport_glow sign_baggage sign_baggage_ahead sign_bar_glow sign_beams_glow sign_books_glow sign_cable sign_cafe_glow sign_canteen
        sign_checkin_glow sign_customs_glow sign_danger sign_departures_glow sign_exit sign_exit_left sign_first sign_gate_one_glow sign_gate_two_glow
        sign_guns_glow sign_halcyon sign_harbour sign_harrow sign_hats_glow sign_information_glow sign_junction sign_lost sign_lost_property
        sign_lounges_glow sign_outpost_1 sign_outpost_2 sign_outpost_3 sign_registry sign_relay_glow sign_silo_1_glow sign_silo_2_glow
        sign_silo_3_glow sign_smile_glow sign_staff_only sign_stair_down sign_stair_up sign_taxi_glow sign_tickets sign_wash smock_plain souwester
        stamp_closed stamp_decommissioned stamp_written_off subway_front subway_map suit_charcoal suit_evening suit_hazmat sun_glow
        symbol_meridian symbol_scratched tail_glow tank_cyan_glow tape_drive target_board terminal_glow ticket_gate ticket_machine toolboard
        trial_board trial_door trial_wedding trial_xray uniform_black uniform_blue uniform_grey uniform_olive uniform_teal vent_grille
        vent_open vest_orange vest_yellow wall_clock wave_crest wheel_hub window_dark window_day_glow window_lit window_pane window_sea_glow
        window_shutters wireless works_car
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

    /// <summary>Those that do not repeat without a seam, and are surfaces all the same: a floor of grating laid in pieces, and a mast's lattice cut into thin poles.</summary>
    public static IReadOnlyList<string> Surfaces { get; } = ["gantry_grate", "mast_lattice"];

    /// <summary>Every texture that is a picture of one thing.</summary>
    public static IReadOnlyCollection<string> All => Names;

    /// <summary>Whether a texture is a picture of one thing.</summary>
    public static bool Is(string texture) => Names.Contains(texture);

    /// <summary>How much of its texture one picture takes, across and down from its top-left corner: all of it, for most.</summary>
    public static Vector2 ShareOf(string texture) => Shares.TryGetValue(texture, out Vector2 share) ? share : Vector2.One;

    /// <summary>How much of a picture's texture a face shows, as texture coordinates: a whole number of pictures each way.</summary>
    /// <param name="texture">The picture.</param>
    /// <param name="wide">The face's width, in metres.</param>
    /// <param name="high">Its height.</param>
    /// <param name="metres">The metres one repeat of the texture was asked to cover.</param>
    public static Vector2 Repeats(string texture, float wide, float high, float metres)
    {
        Vector2 share = ShareOf(texture);

        // A share that comes round again (a strip of four) may be laid side by side or stacked; one that does not is shown once.
        return new Vector2(Count(wide / (metres * share.X), share.X) * share.X, Count(high / (metres * share.Y), share.Y) * share.Y);

        static float Count(float pictures, float share) =>
            MathF.Abs(1f / share - MathF.Round(1f / share)) > 0.01f ? 1f : MathF.Max(1f, MathF.Round(pictures, MidpointRounding.AwayFromZero));
    }

    /// <summary>Adds a prop's box, its picture whole on each face that shows it and any other texture at its own metres.</summary>
    /// <param name="builder">What to add it to.</param>
    /// <param name="prop">The prop.</param>
    /// <param name="min">Lowest corner of the box to add: the prop's own, or about its middle.</param>
    /// <param name="max">Highest corner.</param>
    public static MeshBuilder AddBox(MeshBuilder builder, PropDef prop, Vector3 min, Vector3 max) => Is(prop.Texture)
        ? builder.AddBox(min, max, Color.White, (outward, wide, high) => RepeatMetres(prop, outward, wide, high))
        : builder.AddBox(min, max, Color.White, prop.TextureMetres);

    /// <summary>The metres one repeat covers across and down one side of a box.</summary>
    /// <param name="prop">The box.</param>
    /// <param name="outward">Which way the side faces.</param>
    /// <param name="wide">The side's width.</param>
    /// <param name="high">The side's height.</param>
    public static Vector2 RepeatMetres(PropDef prop, Vector3 outward, float wide, float high)
    {
        if (!Is(prop.Texture) || !Shows(prop, outward) || prop.TextureMetres <= 0f || wide <= 0f || high <= 0f)
        {
            return new Vector2(prop.TextureMetres);
        }

        Vector2 repeats = Repeats(prop.Texture, wide, high, prop.TextureMetres);
        return new Vector2(wide / repeats.X, high / repeats.Y);
    }

    /// <summary>Whether a picture is seen on a side of a box: any side of a block, but only the two broad ones of a panel.</summary>
    public static bool Shows(PropDef prop, Vector3 outward)
    {
        System.Numerics.Vector3 size = prop.Max - prop.Min;
        float thin = MathF.Min(size.X, MathF.Min(size.Y, size.Z)), most = MathF.Max(size.X, MathF.Max(size.Y, size.Z)), middle = size.X + size.Y + size.Z - thin - most;
        float through = MathF.Abs(outward.X) > 0.5f ? size.X : MathF.Abs(outward.Y) > 0.5f ? size.Y : size.Z;
        return thin >= middle * PanelShare || through <= thin;
    }
}
