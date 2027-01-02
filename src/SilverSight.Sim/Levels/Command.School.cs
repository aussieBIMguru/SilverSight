using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The school, a corridor of cover with rooms either side of it, and the offices it comes out in.
public static partial class Command
{
    private static void BuildSchool(LevelBuilder b, List<string> trouble)
    {
        b.Box(School, 26.3f, -62f, 30.3f, -22f, 0f, 3.4f, Graphite, Inside(0.25f));
        b.Box(Briefing, 10f, -58f, 26f, -44.3f, 0f, 3.6f, Graphite, Inside(0.2f));
        b.Box(Classroom, 30.6f, -36f, 43f, -24f, 0f, 3.4f, Plain, Inside(0.28f));
        b.Box(Lockers, 30.6f, -50f, 43f, -36.3f, 0f, 3.4f, Plain, Inside(0.24f));
        Cut(b, trouble, Training, School, 26.15f, -26f, 1.6f, 2.3f, Slides);
        Cut(b, trouble, Training, Briefing, 16f, -44.15f, door: Slides);
        Cut(b, trouble, Briefing, School, 26.15f, -54f, door: Slides);
        Cut(b, trouble, School, Classroom, 30.45f, -27f, door: Slides);
        Cut(b, trouble, Classroom, Lockers, 38f, -36.15f, door: Swings);
        Cut(b, trouble, School, Lockers, 30.45f, -47f, door: Slides);

        // The corridor: something to get behind every few metres, on one side and then the other, and never across a door.
        RoomFitter school = new(b, School);
        foreach (float z in (float[])[-58f, -50f, -42f, -34f, -26f])
        {
            school.Lamp(WhiteLamp, 7f, (28.3f, z));
        }

        school.Solid(29.1f, -32.6f, 30.2f, -30.4f, 1.15f, "command_desk", 1.1f).Solid(26.4f, -38.4f, 27.5f, -36.4f, 1.15f, "crate_stencil", 1.1f).Solid(29.1f, -44f, 30.2f, -42f, 1.15f, "command_desk", 1.1f).Solid(26.4f, -50f, 27.5f, -48f, 1.15f, "crate_stencil", 1.1f).Solid(29.1f, -56.6f, 30.2f, -54.6f, 1.15f, "command_desk", 1.1f)
            .Hang(West, -33f, 1.2f, 1.2f, 2.4f, "sign_command_rules").Hang(East, -39.4f, 3f, 1f, 2.5f, "rehearsal_plan", 2.2f).Hang(West, -44f, 2f, 1f, 2f, "notice_board", 2f);
        b.Device(Panel(AskSchool, School, new Vector3(26.33f, 1.3f, -59f), "PUT OUT THE LIGHTS", "THE LIGHTS ARE OUT"));

        // Where it is planned: rows of chairs, a model of the works on a table, and the sheets on the lectern.
        RoomFitter briefing = new(b, Briefing);
        briefing.Lamp(ScreenLamp, 8f, (14f, -54f), (21f, -54f), (14f, -47.6f), (21f, -47.6f)).Hang(West, -51f, 6f, 0.8f, 3f, "rehearsal_plan", 2.2f)
            .Table(13.4f, -53f, 17.6f, -49.4f, "blueprint", "command_desk", 0.9f).Show(13.9f, -52.4f, 15.6f, -51.2f, 0.91f, 1.14f, "works_wall", 1f).Show(15.9f, -52.4f, 17.1f, -50f, 0.91f, 1.2f, "works_wall", 1f).Show(14.2f, -50.8f, 15.2f, -50f, 0.91f, 1.05f, "works_wall", 1f)
            .Solid(10.9f, -46.4f, 11.9f, -45.4f, 1.1f, "command_desk", 1f);
        foreach (float x in (float[])[20f, 21.6f, 23.2f])
        {
            briefing.Chair(x, -51.6f, East, "cloth_slate").Chair(x, -49.9f, East, "cloth_slate").Chair(x, -48.2f, East, "cloth_slate");
        }

        Locker(b, Briefing, 24.6f, -57.9f, 25.9f, -56.6f);

        RoomFitter classroom = new(b, Classroom);
        classroom.Lamp(WhiteLamp, 8f, (34f, -33f), (40f, -33f), (34f, -27f), (40f, -27f)).Hang(East, -30f, 5f, 0.9f, 2.8f, "sign_command_helmets", 1.9f).Solid(41f, -31f, 42f, -29f, 0.95f, "command_desk", 1f);
        foreach (float x in (float[])[34.2f, 37.4f])
        {
            Desk(classroom, x, -34.4f, x + 1f, -32f);
            Desk(classroom, x, -29f, x + 1f, -26.6f);
        }

        new RoomFitter(b, Lockers).Lamp(WhiteLamp, 8f, (34f, -47f), (40f, -47f), (34f, -40f), (40f, -40f)).Solid(35f, -46f, 36.2f, -40f, 2f, "locker_row", 2f).Solid(38.6f, -45f, 39.1f, -40.4f, 0.45f, "floor_planks", 1f).Hang(East, -43f, 5f, 1f, 2.1f, "coat_rail", 2f, 0.3f);
        Locker(b, Lockers, 41.6f, -49.9f, 42.9f, -48.6f);
    }

    /// <summary>The offices: one wide floor of desks and glass, and a room off it to sit about in, which is the other way round.</summary>
    private static void BuildOffices(LevelBuilder b, List<string> trouble)
    {
        b.Box(Offices, 22f, -84f, 56f, -62.3f, 0f, 3.8f, Graphite, Inside(0.22f));
        b.Box(Breakout, 32f, -94.3f, 44f, -84.3f, 0f, 3.4f, Graphite, Inside(0.26f));
        b.Box(Records, 22f, -94.3f, 31.7f, -84.3f, 0f, 3.2f, Plain, Inside(0.2f));
        Cut(b, trouble, School, Offices, 28.3f, -62.15f, 1.8f, 2.3f, Slides);
        Cut(b, trouble, Offices, Breakout, 34f, -84.15f, 1.6f);
        Cut(b, trouble, Offices, Breakout, 42f, -84.15f, 1.6f);
        Cut(b, trouble, Offices, Records, 27f, -84.15f, door: Slides);
        Cut(b, trouble, Records, Breakout, 31.85f, -90f, door: Slides);

        RoomFitter offices = new(b, Offices);
        offices.Lamp(ScreenLamp, 9f, (26f, -79f), (35f, -79f), (44f, -79f), (52f, -79f), (26f, -67.5f), (35f, -67.5f), (44f, -67.5f), (52f, -67.5f));
        foreach (float x in (float[])[32f, 38f, 46f, 51.4f])
        {
            Desk(offices, x, -81.4f, x + 2.4f, -80.2f);
            Desk(offices, x, -67f, x + 2.4f, -65.8f);
        }

        // Two rooms of glass in the middle of the floor, without a ceiling of their own. What is behind glass is not safe, only tidy.
        foreach ((float x0, float x1, int number) in ((float, float, int)[])[(33f, 39f, 1), (44f, 50f, 2)])
        {
            const float North = -77f, South = -70f, Up = 2.5f, Thin = 0.05f;
            b.Glass($"offices.glass.{number}.n", Offices, new Vector3(x0, 0f, North), new Vector3(x1, Up, North + Thin));
            b.Glass($"offices.glass.{number}.s", Offices, new Vector3(x0, 0f, South - Thin), new Vector3(x1, Up, South));
            b.Glass($"offices.glass.{number}.w", Offices, new Vector3(x0, 0f, North + 0.1f), new Vector3(x0 + Thin, Up, -74.6f));
            offices.Solid(x0 + 1.4f, -74.6f, x1 - 1.4f, -72.4f, 1.05f, "command_desk", 1.1f).Show(x0 + 1.6f, -74.4f, x1 - 1.6f, -72.6f, 1.05f, 1.07f, "blueprint", 1.6f);
        }

        offices.Column(28.6f, -73.5f, 3.8f, "command_wall", 0.45f).Column(41.5f, -73.5f, 3.8f, "command_wall", 0.45f).Column(53f, -73.5f, 3.8f, "command_wall", 0.45f).Solid(22.1f, -76.6f, 23.1f, -70.4f, 2f, "server_rack", 2f).Hang(South, 42f, 2f, 0.9f, 2.9f, "symbol_meridian", 2f).Hang(North, 48.6f, 0.9f, 1.9f, 2.6f, "lamp_blue_glow", 0.9f);
        b.Device(Panel(AskDesks, Offices, new Vector3(24.4f, 1.3f, -62.33f), "STOP THE BELT", "THE BELT HAS STOPPED"));
        b.Device(Panel(AskOffices, Offices, new Vector3(48.6f, 1.3f, -83.97f), "KILL THEIR ALARMS", "THEIR ALARMS ARE DEAD"));

        // Somewhere to sit about in.
        new RoomFitter(b, Breakout).Lamp(WarmLamp, 7f, (35f, -91.5f), (41f, -91.5f), (38f, -87f)).Sofa(34.6f, -90.2f, 37.4f, -89.2f, backNorth: true, "cloth_slate").Sofa(39f, -90.2f, 41.8f, -89.2f, backNorth: true, "cloth_slate").Table(36.9f, -88f, 39.3f, -87f, "papers_loose", "maple_pale", 0.5f)
            .Solid(32.2f, -94.2f, 38f, -93.4f, 1.05f, "command_desk", 1f).Show(33f, -94.1f, 33.6f, -93.7f, 1.05f, 1.5f, "cold_case", 0.5f).Solid(42.9f, -93f, 43.9f, -91f, 1.9f, "plant_yellow", 1.9f).Plant(43.3f, -86f);

        new RoomFitter(b, Records).Lamp(WhiteLamp, 7f, (24.6f, -89f), (29f, -89f)).Solid(24.4f, -92.2f, 25.6f, -87f, 2.1f, "filing_cabinet", 2.1f).Solid(22.1f, -90f, 23f, -86f, 2.1f, "box_files", 2.1f).Solid(28.4f, -93.8f, 30.8f, -92.8f, 0.85f, "command_desk", 1f);
        Locker(b, Records, 22.2f, -94.2f, 23.4f, -92.9f);
    }
}
