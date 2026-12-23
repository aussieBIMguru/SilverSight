using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What TRAIN brought (R16): steam from the Travelling Kettle, and carriages uncoupled and left behind.
public sealed partial class GameSim
{
    /// <summary>Seconds a carriage stays full of steam, and how far from where it was let off it spreads, in metres. First guesses.</summary>
    public const float SteamSeconds = 25f;

    /// <inheritdoc cref="SteamSeconds"/>
    public const float SteamMetres = 11f;

    private CommandButtons _previousKettle;
    private int _uncouplings;

    /// <summary>
    /// The Gadget button empties the kettle: the room you are in and those open to it nearby fill with
    /// steam, and for a while nobody sees into, out of or through them. Then: anyone aboard a carriage
    /// that has been uncoupled goes with it.
    /// </summary>
    private void StepSteamAndCouplings(in PlayerCommand input, float stepSeconds)
    {
        for (int i = 0; i < State.Steam.Length; i++)
        {
            State.Steam[i] = MathF.Max(0f, State.Steam[i] - stepSeconds);
        }

        bool pressed = input.IsHeld(CommandButtons.Gadget) && (_previousKettle & CommandButtons.Gadget) == 0;
        _previousKettle = input.Buttons;
        if (pressed && !PlayerDead && Player.Room >= 0 && Devices.EmptyKettle())
        {
            LetOffSteam(Player.Room, Player.Position);
            Messages.Add("STEAM");
            Guards.OnNoise(Player.Position, Player.Room, KettleNoiseMetres, gunshot: false, seconds: 0.5f);
        }

        if (Devices.Uncouplings != _uncouplings)
        {
            _uncouplings = Devices.Uncouplings;
            for (int i = 0; i < Figures.States.Count; i++)
            {
                FigureState figure = Figures.States[i];
                if (figure.Room >= 0 && State.RoomGone[figure.Room])
                {
                    figure.Absent = true;
                }
            }
        }
    }

    /// <summary>How far the kettle's hiss carries to a guard's ears, in metres.</summary>
    public const float KettleNoiseMetres = 6f;

    /// <summary>Fills a room with steam, and every room joined to it by an open way within reach.</summary>
    private void LetOffSteam(int room, Vector3 from)
    {
        Span<int> queue = stackalloc int[32];
        int head = 0, tail = 0;
        queue[tail++] = room;
        State.Steam[room] = SteamSeconds;
        while (head < tail)
        {
            Room here = Level.Rooms[queue[head++]];
            foreach (int index in here.Portals)
            {
                Portal portal = Level.Portals[index];
                int next = portal.Other(here.Index);
                Vector2 middle = (portal.A + portal.B) / 2f;
                bool open = portal.Door < 0 || State.DoorOpen[portal.Door] > 0.5f;
                bool near = Vector2.Distance(middle, new Vector2(from.X, from.Z)) < SteamMetres;
                if (open && near && !portal.Def.Fence && !Level.Rooms[next].Def.OpenSky && State.Steam[next] < SteamSeconds && tail < queue.Length)
                {
                    State.Steam[next] = SteamSeconds;
                    queue[tail++] = next;
                }
            }
        }
    }
}