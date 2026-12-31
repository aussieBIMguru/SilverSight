using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// The lights that are drawn live rather than baked: the sim's searchlights and beacons, and short flashes.
/// For each room about to be drawn it hands over the few lights that can reach that room, so nothing shines
/// through a wall into a room it has no way into (D-53). Fixed storage: a frame allocates nothing.
/// </summary>
public sealed class DynamicLights
{
    /// <summary>How long a flash lasts, in seconds. A first guess.</summary>
    public const float FlashSeconds = 0.09f;

    /// <summary>Colour of a flash at its brightest: a warm white.</summary>
    public static readonly N.Vector3 FlashColour = new(1.5f, 1.25f, 0.8f);

    private const int MaxFlashes = 8;
    private const int MaxFlashRooms = 12;

    private readonly Flash[] _flashes = new Flash[MaxFlashes];

    /// <summary>Creates the store.</summary>
    public DynamicLights()
    {
        for (int i = 0; i < MaxFlashes; i++)
        {
            _flashes[i] = new Flash();
        }
    }

    /// <summary>Flashes still burning.</summary>
    public int FlashCount
    {
        get
        {
            int count = 0;
            foreach (Flash flash in _flashes)
            {
                count += flash.Left > 0f ? 1 : 0;
            }

            return count;
        }
    }

    /// <summary>
    /// Starts a flash. It lights its own room and the rooms next to it that it can see into: open portals and
    /// doors that aren't shut. If every slot is in use the oldest flash is replaced.
    /// </summary>
    public void AddFlash(Level level, LevelState state, N.Vector3 position, float radius)
    {
        Flash slot = _flashes[0];
        foreach (Flash flash in _flashes)
        {
            if (flash.Left < slot.Left)
            {
                slot = flash;
            }
        }

        slot.Position = position;
        slot.Radius = radius;
        slot.Left = FlashSeconds;
        slot.RoomCount = 0;

        int room = level.FindRoom(position);
        if (room < 0)
        {
            slot.Left = 0f;
            return;
        }

        slot.Rooms[slot.RoomCount++] = room;
        N.Vector2 plan = new(position.X, position.Z);
        for (int i = 0; i < slot.RoomCount && slot.RoomCount < MaxFlashRooms; i++)
        {
            foreach (int portalIndex in level.Rooms[slot.Rooms[i]].Portals)
            {
                Portal portal = level.Portals[portalIndex];
                int next = portal.Other(slot.Rooms[i]);
                bool shut = portal.Door >= 0 && state.DoorOpen[portal.Door] < DoorRules.BlocksRaysBelow;
                if (shut || slot.RoomCount >= MaxFlashRooms || Array.IndexOf(slot.Rooms, next, 0, slot.RoomCount) >= 0)
                {
                    continue;
                }

                Room candidate = level.Rooms[next];
                if (N.Vector2.Distance(plan, N.Vector2.Clamp(plan, candidate.BoundsMin, candidate.BoundsMax)) < radius)
                {
                    slot.Rooms[slot.RoomCount++] = next;
                }
            }
        }
    }

    /// <summary>Burns the flashes down by one frame.</summary>
    public void Update(float frameSeconds)
    {
        foreach (Flash flash in _flashes)
        {
            flash.Left = MathF.Max(0f, flash.Left - frameSeconds);
        }
    }

    /// <summary>
    /// Fills <paramref name="into"/> with the lights that reach a room right now and returns how many.
    /// Flashes come first, since they are brief and must not be crowded out.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="simSeconds">Sim time, which sets where the moving lights point.</param>
    /// <param name="room">The room about to be drawn.</param>
    /// <param name="into">Where to put them; its length is the most wanted.</param>
    public int Gather(Level level, double simSeconds, int room, Span<ShaderLight> into)
    {
        int count = 0;
        foreach (Flash flash in _flashes)
        {
            if (count >= into.Length)
            {
                return count;
            }

            if (flash.Left > 0f && Array.IndexOf(flash.Rooms, room, 0, flash.RoomCount) >= 0)
            {
                N.Vector3 colour = FlashColour * (flash.Left / FlashSeconds);
                into[count++] = ShaderLight.Point(flash.Position.ToXna(), colour.ToXna(), flash.Radius);
            }
        }

        // A train's headlamps: there is no brighter light down there, so they come before any other.
        for (int i = 0; i < (Headlamps?.Count ?? 0) && count < into.Length; i++)
        {
            if (Headlamps![i].Rooms[room])
            {
                LightBeam lamp = Headlamps[i].Beam;
                into[count++] = new ShaderLight(lamp.Position.ToXna(), lamp.Direction.ToXna(), lamp.Colour.ToXna(), lamp.Range, lamp.ConeCosine);
            }
        }

        // The player's own torch: in the room it is held in and those its light reaches into.
        if (PlayerTorch is LightBeam own && PlayerTorchRooms is List<int> lit && count < into.Length)
        {
            for (int i = 0; i < lit.Count; i++)
            {
                if (lit[i] == room)
                {
                    into[count++] = new ShaderLight(own.Position.ToXna(), own.Direction.ToXna(), own.Colour.ToXna(), own.Range, own.ConeCosine);

                    // And a little of it all round the holder: what is beside them is dim, not black.
                    if (PlayerTorchSpill.Share > 0f && count < into.Length)
                    {
                        into[count++] = ShaderLight.Point(own.Position.ToXna(), (own.Colour * PlayerTorchSpill.Share).ToXna(), PlayerTorchSpill.Metres);
                    }

                    break;
                }
            }
        }

        IReadOnlyList<MovingLight> moving = level.MovingLights;
        for (int i = 0; i < moving.Count && count < into.Length; i++)
        {
            bool dark = Off is not null && i < Off.Length && Off[i];
            if (!dark && MovingLights.Reaches(moving[i], room) && MovingLights.IsLit(moving[i].Def, AlarmOn))
            {
                LightBeam beam = MovingLights.BeamAt(moving[i].Def, simSeconds);
                into[count++] = new ShaderLight(
                    beam.Position.ToXna(), beam.Direction.ToXna(), beam.Colour.ToXna(), beam.Range, beam.ConeCosine);
            }
        }

        // Torches the guards carry: each lights its own room and the rooms open to it.
        if (Torches is SilverSight.Sim.Actors.Guards guards)
        {
            for (int i = 0; i < guards.All.Count && count < into.Length; i++)
            {
                if (guards.All[i].Def.Torch && guards.TorchBeam(i, out LightBeam torch, out int torchRoom) && guards.TorchReaches(torchRoom, room))
                {
                    into[count++] = new ShaderLight(torch.Position.ToXna(), torch.Direction.ToXna(), torch.Colour.ToXna(), torch.Range, torch.ConeCosine);
                }
            }
        }

        return count;
    }

    /// <summary>The player's torch, while it is on; null with it off or with none. Set from the sim before each redraw.</summary>
    public LightBeam? PlayerTorch { get; set; }

    /// <summary>How much of the torch's colour is thrown all round its holder, and how far (<see cref="SilverSight.Sim.World.TorchDef.SpillShare"/>).</summary>
    public (float Share, float Metres) PlayerTorchSpill { get; set; }

    /// <summary>The rooms the player's torch lights; the sim's own list. Set with <see cref="PlayerTorch"/>.</summary>
    public List<int>? PlayerTorchRooms { get; set; }

    /// <summary>The guards, whose torches are drawn as lights; null for none. Set from the sim before each redraw.</summary>
    public SilverSight.Sim.Actors.Guards? Torches { get; set; }

    /// <summary>The headlamps of trains on their lines; the sim's own list. Set from the sim before each redraw.</summary>
    public List<SilverSight.Sim.TrainHeadlamp>? Headlamps { get; set; }

    /// <summary>Whether the alarm is on: alarm beacons are drawn only then. Set from the sim before each redraw.</summary>
    public bool AlarmOn { get; set; }

    /// <summary>Which moving lights are dark (lamp shot out, or power cut), by index; null for none. The sim's own array.</summary>
    public bool[]? Off { get; set; }

    private sealed class Flash
    {
        public N.Vector3 Position;
        public float Radius;
        public float Left;
        public int RoomCount;
        public int[] Rooms { get; } = new int[MaxFlashRooms];
    }
}
