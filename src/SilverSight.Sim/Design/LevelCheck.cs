using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

/// <summary>How much a problem matters.</summary>
public enum CheckSeverity
{
    /// <summary>The level won't play properly until it is put right.</summary>
    Error,
    /// <summary>Probably a mistake, but the level plays.</summary>
    Warning,
}

/// <summary>One thing wrong with a level, in plain words, pointing at what is at fault.</summary>
/// <param name="Severity">How much it matters.</param>
/// <param name="Text">What is wrong, and what to do about it.</param>
/// <param name="Where">The thing at fault, for the list to jump to; null if it is the level as a whole.</param>
/// <param name="At">Where to look, in the world; null if nowhere in particular.</param>
public readonly record struct CheckProblem(CheckSeverity Severity, string Text, ThingRef? Where = null, Vector3? At = null);

/// <summary>
/// The level designer's validator (BRIEF §7): overlapping rooms, things outside their rooms, pads and doors
/// that things name and that aren't there, guards whose patrols can't be walked, keys behind their own doors.
/// It never throws and never changes the level: a level with problems still loads and plays, with the broken
/// part left out.
/// </summary>
public static class LevelCheck
{
    /// <summary>The pad a level starts at.</summary>
    public const string StartPad = "start";

    /// <summary>How far two rooms on one storey may overlap before it is called a mistake, in metres: rounding, not design.</summary>
    public const float OverlapSlack = 0.02f;

    /// <summary>How far outside its room a thing fixed to a wall may sit, in metres.</summary>
    private const float OnWallSlack = 0.08f;

    /// <summary>Everything wrong with a level, errors first.</summary>
    public static List<CheckProblem> Problems(LevelDef level)
    {
        List<CheckProblem> problems = [];
        if (level.Rooms.Count == 0)
        {
            problems.Add(new CheckProblem(CheckSeverity.Error, "The level has no rooms. Draw one with the room tool."));
            return problems;
        }

        DoubledNames(level, problems);
        Level built = Level.Build(level);
        foreach (string problem in built.Problems)
        {
            problems.Add(new CheckProblem(CheckSeverity.Error, problem, Named(level, problem)));
        }

        OverlappingRooms(level, problems);
        ThingsOutsideRooms(level, problems);
        Devices(level, built, problems);
        Guards(level, built, problems);
        Reachable(level, built, problems);
        PeopleAndMission(level, built, problems);
        BlockedDoorways(built, problems);
        MachineCheck.Problems(level, built, problems);
        problems.Sort((a, b) => a.Severity.CompareTo(b.Severity));
        return problems;
    }

    /// <summary>How wide a way through the middle of an opening must be clear, and how far each side of it, in metres.</summary>
    public const float DoorwayClearWidth = 0.7f;

    /// <inheritdoc cref="DoorwayClearWidth"/>
    public const float DoorwayClearDepth = 0.7f;

    /// <summary>A prop no taller than this above the sill is stepped over, and blocks nothing. Metres.</summary>
    public const float DoorwayStepOver = 0.4f;

    /// <summary>
    /// A solid prop standing in the middle of an opening: a bunk across a door, a post in front of one.
    /// The way-through check walks a point, not a body, and misses these.
    /// </summary>
    private static void BlockedDoorways(Level built, List<CheckProblem> problems)
    {
        foreach (Portal portal in built.Portals)
        {
            Vector2 along = portal.B - portal.A;
            float width = along.Length();
            if (width < 1e-3f)
            {
                continue;
            }

            along /= width;
            Vector2 through = new(-along.Y, along.X);
            Vector2 middle = (portal.A + portal.B) * 0.5f;
            Vector2 reach = Vector2.Abs(along) * MathF.Min(width, DoorwayClearWidth) * 0.5f + Vector2.Abs(through) * DoorwayClearDepth;
            Vector2 low = middle - reach, high = middle + reach;
            foreach (Prop prop in built.Props)
            {
                PropDef def = prop.Def;
                bool here = prop.Room == portal.RoomA || prop.Room == portal.RoomB;
                bool inTheWay = def.Min.X < high.X && def.Max.X > low.X && def.Min.Z < high.Y && def.Max.Z > low.Y
                    && def.Max.Y > portal.Sill + DoorwayStepOver && def.Min.Y < MathF.Min(portal.Head, portal.Sill + 1.7f);
                // Scenery is still let off here: BARRACKS' gate posts and PLATFORM's rails are filed beside
                // openings on purpose. What is held to a body's width, scenery and all, is the walk-flood
                // test over every built level (SolidThingsTests).
                // A barrier is in the way on purpose: it is what a charge is for (LevelBuilder.Barrier).
                if (here && inTheWay && !def.Scenery && !def.Glass && def.Breaks < LevelBuilder.BarrierShots)
                {
                    problems.Add(new CheckProblem(
                        CheckSeverity.Warning, $"The prop '{def.Id}' stands in the way through an opening of '{built.Rooms[prop.Room].Def.Id}'. Move it clear.",
                        new ThingRef(ThingKind.Prop, def.Id), def.Min));
                }
            }
        }
    }

    /// <summary>True if a level has nothing that stops it playing: no errors. Warnings are allowed.</summary>
    public static bool Playable(LevelDef level) => !Problems(level).Any(problem => problem.Severity == CheckSeverity.Error);

    /// <summary>
    /// People and the mission (R12): a look or a pose nobody has drawn; a hostage whose captor isn't a
    /// guard; an objective about something the level hasn't got; hostages with nowhere to be safe.
    /// </summary>
    private static void PeopleAndMission(LevelDef level, Level built, List<CheckProblem> problems)
    {
        foreach (FigureDef figure in level.Figures)
        {
            ThingRef who = new(ThingKind.Figure, figure.Id);
            if (!Bodies.Outfit.All.Any(outfit => string.Equals(outfit.Name, figure.Outfit, StringComparison.OrdinalIgnoreCase)))
            {
                problems.Add(new CheckProblem(CheckSeverity.Warning, $"'{figure.Id}' wears '{figure.Outfit}', which isn't an outfit. They will be drawn as a guard.", who, figure.Position));
            }

            if (figure.Role == FigureRole.Hostage && figure.Captor is string captor && !level.Figures.Any(other => other.Id == captor && other.Guard is not null))
            {
                problems.Add(new CheckProblem(CheckSeverity.Error, $"The hostage '{figure.Id}' is held by '{captor}', who isn't a guard in this level.", who, figure.Position));
            }

            if (figure.Role != FigureRole.None && figure.Guard is not null)
            {
                problems.Add(new CheckProblem(CheckSeverity.Warning, $"'{figure.Id}' is set as a {figure.Role.ToString().ToLowerInvariant()} and as a guard. They will be a guard.", who, figure.Position));
            }
        }

        // Hostages need somewhere to be safe, whether or not anything else is asked of the player.
        bool wayOut = level.Mission?.Objectives.Any(objective => objective.Kind == ObjectiveKind.Escape && objective.Targets.Length > 0) ?? false;
        bool hostages = level.Figures.Any(figure => figure.Role == FigureRole.Hostage && figure.Guard is null);
        bool safeRooms = level.Mission is { SafeRooms.Length: > 0 };
        if (hostages && !wayOut && !safeRooms)
        {
            problems.Add(new CheckProblem(CheckSeverity.Warning, "There are hostages but no way out: add an Escape objective naming the room they are safe in."));
        }

        if (level.Mission is not MissionDef mission)
        {
            return;
        }

        // Looked at on the hardest difficulty, where every objective is in play.
        Missions.Mission watched = new(built, Core.Difficulty.CovertAgent);
        foreach (string problem in watched.Problems)
        {
            problems.Add(new CheckProblem(CheckSeverity.Error, problem));
        }

        if (mission.Objectives.Any(objective => objective.Kind == ObjectiveKind.Rescue) && !hostages)
        {
            problems.Add(new CheckProblem(CheckSeverity.Error, "The mission asks for hostages to be rescued, and there are none. Set someone's role to hostage."));
        }

        // A mission that ends on a staged moment has no way out by design (FinaleDef).
        if (mission.Objectives.Length > 0 && !wayOut && mission.Finale is null)
        {
            problems.Add(new CheckProblem(CheckSeverity.Warning, "The mission has no way out. It will end the moment the last thing is done."));
        }

        foreach (ObjectiveDef objective in mission.Objectives)
        {
            bool needsTargets = objective.Kind is not (ObjectiveKind.Avoid or ObjectiveKind.Rescue or ObjectiveKind.Hold or ObjectiveKind.Finale or ObjectiveKind.Taken);
            if (needsTargets && objective.Targets.Length == 0)
            {
                problems.Add(new CheckProblem(CheckSeverity.Error, $"Objective '{objective.Id}' isn't about anything yet: give it a target."));
            }

            if (objective.Until is string until && !mission.Objectives.Any(other => other.Id == until))
            {
                problems.Add(new CheckProblem(CheckSeverity.Error, $"Objective '{objective.Id}' lasts until '{until}', which isn't an objective."));
            }
        }
    }

    private static void DoubledNames(LevelDef level, List<CheckProblem> problems)
    {
        foreach (ThingKind kind in Enum.GetValues<ThingKind>())
        {
            foreach (IGrouping<string, string> doubled in LevelEdit.Ids(level, kind).GroupBy(id => id, StringComparer.Ordinal).Where(group => group.Count() > 1))
            {
                ThingRef thing = new(kind, doubled.Key);
                problems.Add(new CheckProblem(CheckSeverity.Error, $"Two {Word(kind)}s are called '{doubled.Key}'. Names must be different.", thing, LevelEdit.PositionOf(level, thing)));
            }
        }
    }

    /// <summary>Two rooms on the same storey whose floors overlap: something will be inside both.</summary>
    private static void OverlappingRooms(LevelDef level, List<CheckProblem> problems)
    {
        Room[] rooms = [.. level.Rooms.Select(def => new Room(-1, def))];
        for (int i = 0; i < rooms.Length; i++)
        {
            for (int j = i + 1; j < rooms.Length; j++)
            {
                Room a = rooms[i], b = rooms[j];
                float aTop = a.Def.OpenSky ? Level.OpenSkyHead : a.Def.CeilingY, bTop = b.Def.OpenSky ? Level.OpenSkyHead : b.Def.CeilingY;
                bool sameStorey = a.FloorMin < bTop - OverlapSlack && b.FloorMin < aTop - OverlapSlack;

                // An open-sky room's "top" is the sky: only its walls' height counts against a room above it.
                if (a.Def.OpenSky && b.FloorMin >= a.Def.CeilingY - OverlapSlack || b.Def.OpenSky && a.FloorMin >= b.Def.CeilingY - OverlapSlack)
                {
                    sameStorey = false;
                }

                if (sameStorey && Overlap(a, b) > OverlapSlack)
                {
                    ThingRef thing = new(ThingKind.Room, b.Def.Id);
                    problems.Add(new CheckProblem(
                        CheckSeverity.Error, $"Rooms '{a.Def.Id}' and '{b.Def.Id}' overlap on the same storey. Pull one back, or put one above the other.",
                        thing, LevelEdit.PositionOf(level, thing)));
                }
            }
        }
    }

    /// <summary>How deep two convex outlines overlap, in metres: 0 or less if they only touch or are apart.</summary>
    private static float Overlap(Room a, Room b)
    {
        float least = float.MaxValue;
        foreach (Room room in (ReadOnlySpan<Room>)[a, b])
        {
            foreach (RoomEdge edge in room.Edges)
            {
                // Along each wall's own direction outwards: how far the other room reaches in past it.
                Room other = ReferenceEquals(room, a) ? b : a;
                float deepest = float.MinValue;
                foreach (Vector2 point in other.Outline)
                {
                    deepest = MathF.Max(deepest, Vector2.Dot(point - edge.A, edge.InwardNormal));
                }

                least = MathF.Min(least, deepest);
            }
        }

        return least;
    }

    private static void ThingsOutsideRooms(LevelDef level, List<CheckProblem> problems)
    {
        void Check(ThingKind kind, string id, string roomId, Vector3 at, float slack)
        {
            ThingRef thing = new(kind, id);
            int index = LevelEdit.RoomIndex(level, roomId);
            if (index < 0)
            {
                problems.Add(new CheckProblem(CheckSeverity.Error, $"The {Word(kind)} '{id}' names a room that isn't there ('{roomId}'). Move it into a room.", thing, at));
                return;
            }

            Room room = new(-1, level.Rooms[index]);
            Vector2 plan = new(at.X, at.Z);
            bool below = at.Y < room.FloorAt(plan) - slack - Level.BelowFloorTolerance, above = at.Y > room.Top + slack;
            if (!room.ContainsPlan(plan, slack) || below || above)
            {
                problems.Add(new CheckProblem(CheckSeverity.Error, $"The {Word(kind)} '{id}' is outside its room '{roomId}'. Move it back in.", thing, at));
            }
        }

        // Props, pads and figures outside their rooms are reported by the level itself as it is built.
        foreach (LampDef lamp in level.Lamps)
        {
            Check(ThingKind.Lamp, lamp.Id, lamp.Room, lamp.Position, OnWallSlack);
        }

        foreach (DeviceDef device in level.Devices)
        {
            Check(ThingKind.Device, device.Id, device.Room, device.Position, OnWallSlack);
        }

        foreach (ItemDef item in level.Items)
        {
            Check(ThingKind.Item, item.Id, item.Room, item.Position, 0f);
        }

        foreach (ButtonDef button in level.Buttons)
        {
            Check(ThingKind.Button, button.Id, button.Room, button.Position, OnWallSlack);
        }

        foreach (LaserDef laser in level.Lasers)
        {
            Check(ThingKind.Laser, laser.Id, laser.Room, laser.From, OnWallSlack);
            Check(ThingKind.Laser, laser.Id, laser.Room, laser.To, OnWallSlack);
        }

        foreach (MovingLightDef light in level.MovingLights)
        {
            Check(ThingKind.MovingLight, light.Id, light.Room, light.Position, OnWallSlack);
        }
    }

    private static void Devices(LevelDef level, Level built, List<CheckProblem> problems)
    {
        HashSet<string> linkable = new(level.Devices.Select(device => device.Id).Concat(level.Lasers.Select(laser => laser.Id))
            .Concat(level.MovingLights.Select(light => light.Id)), StringComparer.Ordinal);
        foreach (DeviceDef device in level.Devices)
        {
            ThingRef thing = new(ThingKind.Device, device.Id);
            void Say(CheckSeverity severity, string text) => problems.Add(new CheckProblem(severity, text, thing, device.Position));

            bool opensADoor = device.Kind is DeviceKind.CardReader or DeviceKind.KeyLock;
            if (opensADoor && (device.Door is not Vector2 at || Gear.Devices.DoorNear(built, at) < 0))
            {
                Say(CheckSeverity.Error, $"The {Word(device.Kind)} '{device.Id}' has no door to open. Point it at a doorway that has a door.");
            }

            if (device.Kind == DeviceKind.CardReader && device.Card == CardLevel.None)
            {
                Say(CheckSeverity.Warning, $"The card reader '{device.Id}' asks for no card, so anyone can use it.");
            }

            if (device.Kind == DeviceKind.KeyLock && !level.Items.Any(item => item.Kind == ItemKind.Key && item.Id == device.Key))
            {
                Say(CheckSeverity.Error, $"The lock '{device.Id}' asks for a key ('{device.Key}') that is nowhere in the level.");
            }

            if (device.Kind == DeviceKind.Safe && device.Combination.Length == 0)
            {
                Say(CheckSeverity.Error, $"The safe '{device.Id}' has no combination.");
            }

            if (device.Kind == DeviceKind.PlantSpot && !level.Items.Any(item => item.Kind == device.Plant) && !(level.Mission?.Kit ?? []).Contains(device.Plant))
            {
                Say(CheckSeverity.Warning, $"The spot '{device.Id}' takes a {device.Plant.ToString().ToLowerInvariant()}, and there is none in the level to pick up.");
            }

            // A coupling is linked to rooms: the ones it leaves behind. Everything else, to things it powers.
            bool toRooms = device.Kind == DeviceKind.Coupling;
            foreach (string link in device.Links.Where(link => toRooms ? level.Rooms.All(room => room.Id != link) : !linkable.Contains(link)))
            {
                Say(CheckSeverity.Error, $"The {Word(device.Kind)} '{device.Id}' is linked to '{link}', which isn't there.");
            }

            foreach (TerminalEntry entry in device.Menu)
            {
                if (entry.Action == TerminalAction.UnlockDoor && (entry.Door is not Vector2 door || Gear.Devices.DoorNear(built, door) < 0))
                {
                    Say(CheckSeverity.Error, $"The terminal '{device.Id}' has a line '{entry.Label}' that unlocks a door that isn't there.");
                }

                if (entry.Action == TerminalAction.WatchCamera && !level.Devices.Any(camera => camera.Kind == DeviceKind.Camera && camera.Id == entry.Target))
                {
                    Say(CheckSeverity.Error, $"The terminal '{device.Id}' has a line '{entry.Label}' that watches a camera that isn't there.");
                }
            }
        }
    }

    private static void Guards(LevelDef level, Level built, List<CheckProblem> problems)
    {
        RoutePlanner planner = new(built, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        foreach (FigureDef figure in level.Figures)
        {
            if (figure.Guard is not GuardDef guard)
            {
                continue;
            }

            ThingRef thing = new(ThingKind.Figure, figure.Id);
            string[] route = guard.Route ?? [];
            if (route.FirstOrDefault(pad => level.Pads.All(known => known.Id != pad)) is string missing)
            {
                problems.Add(new CheckProblem(CheckSeverity.Error, $"The guard '{figure.Id}' is sent to a pad ('{missing}') that isn't there.", thing, figure.Position));
                continue;
            }

            if (guard.ChatsWith is string friend && !level.Figures.Any(other => other.Id == friend && other.Guard is not null))
            {
                problems.Add(new CheckProblem(CheckSeverity.Warning, $"The guard '{figure.Id}' is set to talk to '{friend}', who isn't there.", thing, figure.Position));
            }

            // From where he stands to his first pad, and from each pad to the next and back to the first.
            Vector3 from = figure.Position;
            for (int stop = 0; stop <= route.Length && route.Length > 0; stop++)
            {
                PadDef to = level.Pads.First(pad => pad.Id == route[stop % route.Length]);
                int fromRoom = built.FindRoom(from + Vector3.UnitY * 0.5f), toRoom = built.FindRoom(to.Position + Vector3.UnitY * 0.5f);
                if (fromRoom < 0 || toRoom < 0 || !planner.Plan(from, fromRoom, to.Position, toRoom, path))
                {
                    problems.Add(new CheckProblem(
                        CheckSeverity.Error, $"The guard '{figure.Id}' can't walk to the pad '{to.Id}': there is no way a man fits through.", thing, to.Position));
                    break;
                }

                from = to.Position;
            }
        }
    }

    private static void Reachable(LevelDef level, Level built, List<CheckProblem> problems)
    {
        if (level.Pads.All(pad => pad.Id != StartPad))
        {
            problems.Add(new CheckProblem(CheckSeverity.Error, $"There is no pad called '{StartPad}': the level has nowhere to begin. Place one with the pad tool."));
            return;
        }

        foreach (string problem in LockCheck.Problems(built, StartPad))
        {
            // An item nobody can get to is a key behind its own door. A room nobody can get to may be meant.
            bool item = problem.StartsWith("item", StringComparison.Ordinal);
            ThingRef? where = Named(level, problem);
            problems.Add(new CheckProblem(
                item ? CheckSeverity.Error : CheckSeverity.Warning, char.ToUpperInvariant(problem[0]) + problem[1..] + ".", where,
                where is ThingRef thing ? LevelEdit.PositionOf(level, thing) : null));
        }
    }

    /// <summary>The first thing a message names in quotes, if the level has something of that name.</summary>
    private static ThingRef? Named(LevelDef level, string message)
    {
        int open = message.IndexOf('\'');
        int close = open < 0 ? -1 : message.IndexOf('\'', open + 1);
        if (close < 0)
        {
            return null;
        }

        string id = message[(open + 1)..close];
        foreach (ThingKind kind in Enum.GetValues<ThingKind>())
        {
            if (LevelEdit.Ids(level, kind).Contains(id))
            {
                return new ThingRef(kind, id);
            }
        }

        return null;
    }

    private static string Word(ThingKind kind) => kind == ThingKind.MovingLight ? "moving light" : kind.ToString().ToLowerInvariant();

    private static string Word(DeviceKind kind) => kind switch
    {
        DeviceKind.CardReader => "card reader",
        DeviceKind.KeyLock => "lock",
        DeviceKind.BreakerBox => "breaker box",
        DeviceKind.PlantSpot => "spot",
        _ => kind.ToString().ToLowerInvariant(),
    };
}
