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
public readonly record struct Blast(Vector3 Position, int Room, float Radius, float Damage)
{
    /// <summary>True when a guard threw what went off: whoever it hurts is his doing, and nothing a mission wants blown up goes by it.</summary>
    public bool ByGuard { get; init; }

    /// <summary>True for a place going up by itself (<see cref="DestructDef.Bursts"/>): nobody set it off, so nobody answers for what it reaches.</summary>
    public bool ByPlace { get; init; }

    /// <summary>True for a charge the player planted: some things nothing else will break (<see cref="DeviceDef.ChargeOnly"/>).</summary>
    public bool Planted { get; init; }

    /// <summary>What went off, where it matters to somebody afterwards (<see cref="Achievements.Harm"/>): a weapon's id, or null.</summary>
    public string? By { get; init; }
}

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

    /// <summary>
    /// What the screen says when a charge that waits for the detonator is set. It says how, because
    /// nothing else did (Gavin, 24 Dec 2026, of JUNGLE: "no way to detonate").
    /// </summary>
    public const string DetonatorReady = "CHARGE SET: TAKE OUT THE DETONATOR AND FIRE";

    /// <summary>How many charges are set and waiting for the detonator.</summary>
    public int ChargesWaiting
    {
        get
        {
            int waiting = 0;
            for (int i = 0; i < _status.Length; i++)
            {
                DeviceDef def = _level.Def.Devices[i];
                waiting += def.Kind == DeviceKind.PlantSpot && def.Plant == ItemKind.Charge && def.FuseSeconds <= 0f && !def.Trip
                    && _status[i].Planted && _status[i].State != DeviceState.Broken ? 1 : 0;
            }

            return waiting;
        }
    }

    /// <summary>A device is of no more use, by id: what it was fixed to has gone.</summary>
    internal void Ruin(string id)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            if (_level.Def.Devices[i].Id == id)
            {
                _status[i].State = DeviceState.Broken;
            }
        }
    }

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
                // A trip charge takes a moment to arm, so that setting one with a man already at the
                // door does not put it off in your hands.
                status.Timer -= def.Trip ? stepSeconds : 0f;
                // Tripped by someone who has come to it, not by a man the other side of the wall it is on.
                bool tripped = def.Trip && status.Timer <= 0f && _guards.AnyoneNear(def.Position, TripMetres, inSight: true);
                if ((onFuse && status.Timer <= 0f) || (!onFuse && (detonate || tripped)))
                {
                    status.State = DeviceState.Broken;
                    PendingBlasts.Add(new Blast(def.Position, status.Room, ChargeRadius, ChargeDamage) { Planted = true, By = Achievements.Harm.Charge });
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

        // Kept behind something still shut, or for a harder clearance: there is nothing here to work on.
        if (status.LeftOut)
        {
            return (string.Empty, 0f, UseAnswer.Nothing);
        }

        if (def.Behind is not null && !IsOpened(def.Behind))
        {
            return (string.Empty, 0f, UseAnswer.Nothing);
        }

        if (def.Plant == ItemKind.Camera)
        {
            return HasCamera ? ("PHOTOGRAPH", def.UseSeconds > 0f ? def.UseSeconds : PhotographSeconds, UseAnswer.Possible) : ("NEEDS CAMERA", 0f, UseAnswer.Lacking);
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
                status.Timer = def.Trip ? TripArmSeconds : def.FuseSeconds;
                messages.Add(def.Trip ? "TRIP CHARGE SET" : def.FuseSeconds > 0f ? "CHARGE SET" : DetonatorReady);
                break;
            case ItemKind.Copier:
                HasCopier = false;
                status.Timer = def.CopySeconds > 0f ? def.CopySeconds : CopierSeconds;
                messages.Add("COPYING");
                break;
            case ItemKind.Camera:
                // The camera stays in the pocket; what was photographed is carried as its pictures.
                messages.Add("PHOTOGRAPHED");
                if (def.Holds is not null)
                {
                    TakeQuest(def.Holds, def.Position, events, messages);
                }

                break;
        }
    }

    /// <summary>Seconds Use must be held to photograph something, page by page. A first guess.</summary>
    public const float PhotographSeconds = 2.5f;

    /// <summary>How far off something can be photographed with the camera in hand, in metres.</summary>
    public const float PhotographReach = 2.2f;

    /// <summary>
    /// The camera's shutter, pressed with the camera in the hand: photographs the nearest thing ahead that
    /// is there to be photographed. Returns false if there was nothing. Being seen at it gives you away.
    /// </summary>
    public bool Photograph(in PlayerSeen player, List<SimEvent> events, List<string> messages)
    {
        Vector3 forward = new(-MathF.Sin(player.Yaw), 0f, -MathF.Cos(player.Yaw));
        int best = -1;
        float nearest = PhotographReach;
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            Vector3 to = def.Position - player.Eye;
            float distance = to.Length();
            Vector3 flat = new(to.X, 0f, to.Z);
            if (def.Kind != DeviceKind.PlantSpot || def.Plant != ItemKind.Camera || _status[i].Planted || _status[i].LeftOut || distance >= nearest
                || (def.Behind is not null && !IsOpened(def.Behind))
                || (flat.LengthSquared() > 0.01f && Vector3.Dot(Vector3.Normalize(flat), forward) < UseConeCosine)
                || !_level.HasLineOfSight(_state, player.Eye, def.Position - Vector3.Normalize(to) * SightStopsShort, player.Room))
            {
                continue;
            }

            nearest = distance;
            best = i;
        }

        if (best < 0)
        {
            return false;
        }

        if (_level.Def.Devices[best].UseSeconds > 0f)
        {
            // More than one page: this is a job for a steady hand held on it, not one press of the shutter.
            messages.Add("MANY PAGES: HOLD USE TO PHOTOGRAPH THEM");
            return true;
        }

        _guards.CaughtInSpotlight();
        Plant(best, events, messages);
        return true;
    }

    /// <summary>Whether something is on the plant spot with an id just now.</summary>
    internal bool IsPlanted(string id)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            if (_level.Def.Devices[i].Id == id)
            {
                return _status[i].Planted;
            }
        }

        return false;
    }

    /// <summary>Whether the device with an id has been opened: a safe, a reader, a lock.</summary>
    private bool IsOpened(string id)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            if (_level.Def.Devices[i].Id == id)
            {
                return _status[i].Opened;
            }
        }

        return false;
    }
}
