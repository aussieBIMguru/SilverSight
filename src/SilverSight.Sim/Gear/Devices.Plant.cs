using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

/// <summary>A blast waiting to be dealt with by the sim, which knows about everything it can hurt.</summary>
/// <param name="Position">Where it goes off.</param>
/// <param name="Room">The room that is in.</param>
/// <param name="Radius">How far it reaches, in metres.</param>
/// <param name="Damage">What it does at its centre; it falls away to nothing at the radius.</param>
public readonly record struct Blast(Vector3 Position, int Room, float Radius, float Damage);

// Planting (R8): bugs, trackers, the data copier and charges go on marked spots. Being seen at it gives you
// away. Charges go off on a fuse or on the detonator; generators die to a blast and take their circuit with them.
public sealed partial class Devices
{
    /// <summary>Seconds Use must be held to plant something.</summary>
    public const float PlantSeconds = 1.5f;

    /// <summary>Seconds the data copier takes once planted. You can walk away, but must come back for it.</summary>
    public const float CopierSeconds = 20f;

    /// <summary>How far a charge's blast reaches, and what it does at its centre.</summary>
    public const float ChargeRadius = 6f;

    /// <inheritdoc cref="ChargeRadius"/>
    public const float ChargeDamage = 220f;

    /// <summary>Blasts set off this step, for the sim to deal with and then empty.</summary>
    public List<Blast> PendingBlasts { get; } = new(4);

    /// <summary>How many gadgets of each kind have been planted so far: bugs, trackers.</summary>
    public int BugsPlanted { get; private set; }

    /// <inheritdoc cref="BugsPlanted"/>
    public int TrackersPlanted { get; private set; }

    /// <summary>
    /// One step of everything planted: fuses burn down, the copier runs, and the detonator (the Gadget
    /// button) sets off every charge that is waiting for it.
    /// </summary>
    public void StepPlanted(float stepSeconds, bool detonate, List<SimEvent> events, List<string> messages)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            DeviceStatus status = _status[i];
            if (def.Kind != DeviceKind.PlantSpot || !status.Planted)
            {
                continue;
            }

            if (def.Plant == ItemKind.Copier && !status.Ready)
            {
                status.Timer -= stepSeconds;
                if (status.Timer <= 0f)
                {
                    status.Ready = true;
                    messages.Add("COPY FINISHED");
                }
            }
            else if (def.Plant == ItemKind.Charge && status.State != DeviceState.Broken)
            {
                bool onFuse = def.FuseSeconds > 0f;
                status.Timer -= onFuse ? stepSeconds : 0f;
                bool tripped = def.Trip && _guards.AnyoneNear(def.Position, TripMetres);
                if ((onFuse && status.Timer <= 0f) || (!onFuse && (detonate || tripped)))
                {
                    status.State = DeviceState.Broken;
                    PendingBlasts.Add(new Blast(def.Position, status.Room, ChargeRadius, ChargeDamage));
                }
            }
        }
    }

    /// <summary>What Use does at a plant spot: plant what it takes, collect a finished copier, or say what is missing.</summary>
    private (string Text, float Seconds, UseAnswer Answer) WhatPlantingDoes(DeviceDef def, DeviceStatus status)
    {
        if (status.Planted)
        {
            return def.Plant == ItemKind.Copier
                ? status.Ready ? ("COLLECT COPIER", KeySeconds, UseAnswer.Possible) : ("COPYING", 0f, UseAnswer.Nothing)
                : (string.Empty, 0f, UseAnswer.Nothing);
        }

        bool has = def.Plant switch
        {
            ItemKind.Bug => Bugs > 0,
            ItemKind.Tracker => Trackers > 0,
            ItemKind.Charge => Charges > 0,
            ItemKind.Copier => HasCopier,
            _ => false,
        };
        return has ? (PlantItem[(int)def.Plant], PlantSeconds, UseAnswer.Possible) : (NeedsItem[(int)def.Plant], 0f, UseAnswer.Lacking);
    }

    /// <summary>The gadget goes on its spot, or a finished copier comes off it.</summary>
    private void Plant(int index, List<SimEvent> events, List<string> messages)
    {
        DeviceDef def = _level.Def.Devices[index];
        DeviceStatus status = _status[index];
        if (status.Planted && def.Plant == ItemKind.Copier && status.Ready)
        {
            status.Planted = false;
            status.Ready = false;
            HasCopier = true;
            if (def.Holds is not null)
            {
                TakeQuest(def.Holds, def.Position, events, messages);
            }

            return;
        }

        status.Planted = true;
        events.Add(new SimEvent(SimEventKind.GadgetPlanted, index, def.Position, Detail: (int)def.Plant));
        switch (def.Plant)
        {
            case ItemKind.Bug:
                Bugs--;
                BugsPlanted++;
                messages.Add("BUG PLANTED");
                break;
            case ItemKind.Tracker:
                Trackers--;
                TrackersPlanted++;
                messages.Add("TRACKER PLANTED");
                break;
            case ItemKind.Charge:
                Charges--;
                status.Timer = def.FuseSeconds;
                messages.Add(def.Trip ? "TRIP CHARGE SET" : def.FuseSeconds > 0f ? "CHARGE SET" : "CHARGE SET: DETONATOR READY");
                break;
            case ItemKind.Copier:
                HasCopier = false;
                status.Timer = CopierSeconds;
                messages.Add("COPYING");
                break;
        }
    }
}
