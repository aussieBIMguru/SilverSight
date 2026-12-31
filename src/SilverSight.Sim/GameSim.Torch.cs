using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The player's own torch (CAVES; TorchDef): on while they stand and out while they crouch (or, for a
// torch with a switch, the Gadget button), whatever is in the hand,
// a cone of light the way they look, and the price of it, which is being seen.
public sealed partial class GameSim
{
    /// <summary>The most rooms a torch's light is drawn in: the one it is held in and those open to it, near enough to reach.</summary>
    public const int MostTorchRooms = 20;

    /// <summary>How far in front of the eye the torch is held, and how far below it, in metres.</summary>
    public const float TorchAhead = 0.25f, TorchBelow = 0.18f;

    /// <summary>What the screen says, once, of a torch that goes out when its holder crouches.</summary>
    public const string TorchHint = "TORCH ON: THEY SEE IT TOO. CROUCH TO DOUSE IT";

    private CommandButtons _previousTorch;
    private bool _torchSet, _torchHintSaid;

    /// <summary>True where the mission gives the player a torch.</summary>
    public bool HasTorch => Level.Def.Mission?.Torch is not null;

    /// <summary>True while the player's torch is on.</summary>
    public bool TorchOn { get; private set; }

    /// <summary>
    /// The rooms the torch's light is drawn in at this step: the player's own, and those open to it
    /// within its reach. Empty with the torch off.
    /// </summary>
    public List<int> TorchRooms { get; } = new(MostTorchRooms);

    /// <summary>The torch's cone of light at this moment. False with no torch, with it off, or with the player down.</summary>
    public bool TorchBeam(out LightBeam beam)
    {
        beam = default;
        if (Riding || SceneSledHull >= 0)
        {
            // The machine's own lamp, by the same means: it is a light held in front of whoever is on it, that goes the way they do.
            beam = RideLamp(Riding ? Player.Eye : AlongWay(_rideAlong) + Vector3.UnitY * SatEyeMetres);
            return true;
        }

        if (!TorchOn || PlayerDead || Level.Def.Mission?.Torch is not TorchDef torch)
        {
            return false;
        }

        Vector3 aim = Aim.Direction(Player.Yaw, Player.Pitch);
        beam = new LightBeam(ViewEye + aim * TorchAhead - Vector3.UnitY * TorchBelow, aim, torch.Colour, torch.RangeMetres, MathF.Cos(torch.ConeDegrees * MathF.PI / 180f));
        return true;
    }

    /// <summary>Said once, the first time a torch with a switch is lit: what the light costs.</summary>
    public const string TorchSeenHint = "TORCH ON: THEY CAN SEE IT TOO";

    private void StepTorch(in PlayerCommand input)
    {
        if (Level.Def.Mission?.Torch is not TorchDef torch)
        {
            return;
        }

        if (!_torchSet)
        {
            _torchSet = true;
            TorchOn = torch.StartsOn;
            if (TorchOn && !torch.DousedCrouching)
            {
                // Lit before they touched it: they are told what it costs all the same.
                _torchHintSaid = true;
                Messages.Add(TorchSeenHint);
            }
        }

        bool pressed = input.IsHeld(CommandButtons.Gadget) && (_previousTorch & CommandButtons.Gadget) == 0;
        _previousTorch = input.Buttons;
        bool was = TorchOn;
        if (torch.DousedCrouching)
        {
            // No switch: it is out while they are down behind something, and on again when they stand.
            bool sky = torch.OutUnderSky && Player.Room >= 0 && Level.Rooms[Player.Room].Def.OpenSky;
            TorchOn = !Player.Crouched && !sky;
            if (TorchOn && !_torchHintSaid)
            {
                _torchHintSaid = true;
                Messages.Add(TorchHint);
            }
        }
        else if (pressed && !PlayerDead)
        {
            TorchOn = !TorchOn;
            if (TorchOn && !_torchHintSaid)
            {
                // Said once: what the light costs.
                _torchHintSaid = true;
                Messages.Add(TorchSeenHint);
            }
        }

        if (TorchOn != was && !PlayerDead)
        {
            Events.Add(new SimEvent(SimEventKind.TorchSwitched, -1, Player.Eye, TorchOn ? 1f : 0f));
        }
        bool lit = TorchOn && !PlayerDead;
        Guards.PlayerTorchSeenScale = lit ? torch.SeenScale : 0f;
        TorchRooms.Clear();
        if (!lit || Player.Room < 0)
        {
            return;
        }

        // Its own room, then outwards through whatever is open, as far as the light reaches: light does
        // not go through walls or shut doors (D-53).
        TorchRooms.Add(Player.Room);
        Vector2 plan = new(Player.Position.X, Player.Position.Z);
        for (int i = 0; i < TorchRooms.Count && TorchRooms.Count < MostTorchRooms; i++)
        {
            IReadOnlyList<int> portals = Level.Rooms[TorchRooms[i]].Portals;
            for (int p = 0; p < portals.Count && TorchRooms.Count < MostTorchRooms; p++)
            {
                Portal portal = Level.Portals[portals[p]];
                int next = portal.Other(TorchRooms[i]);
                bool shut = portal.Door >= 0 && State.DoorOpen[portal.Door] < DoorRules.BlocksRaysBelow;
                if (shut || next < 0 || TorchRooms.Contains(next))
                {
                    continue;
                }

                Room candidate = Level.Rooms[next];
                if (Vector2.Distance(plan, Vector2.Clamp(plan, candidate.BoundsMin, candidate.BoundsMax)) < torch.RangeMetres)
                {
                    TorchRooms.Add(next);
                }
            }
        }
    }
}
