using SilverSight.Sim.Weapons;

namespace SilverSight.Sim;

// What EMBASSY brought (R19): a camera held and worked like the kettle, and a second disguise found in
// the level (a waiter's jacket) that changes where you may go.
public sealed partial class GameSim
{
    private bool _uniformNoted;

    /// <summary>The trigger with a tool in the hand: the kettle lets off steam, the camera takes its picture.</summary>
    private void UseTool()
    {
        if (Weapons.Current?.Definition.Id == Arsenal.Camera.Id)
        {
            UseCamera();
        }
        else if (Weapons.Current?.Definition.Id == Arsenal.Cricket.Id)
        {
            ThrowLure();
        }
        else if (Weapons.Current?.Definition.Id == Arsenal.Biscuit.Id)
        {
            ThrowBiscuit();
        }
        else if (Weapons.Current?.Definition.Id == Arsenal.Nightcap.Id)
        {
            UseStun();
        }
        else if (Weapons.Current?.Definition.Id == Arsenal.Blinker.Id)
        {
            UseJammer();
        }
        else if (Weapons.Current?.Definition.Id == Arsenal.Detonator.Id)
        {
            UseDetonator();
        }
        else if (Weapons.Current?.Definition.Id == Arsenal.TripBomb.Id)
        {
            LayTripBomb();
        }
        else if (Weapons.Current?.Definition.Id == Arsenal.Spoofer.Id)
        {
            UseSpoofer();
        }
        else
        {
            UseKettle();
        }
    }

    /// <summary>The camera's shutter: photographs what is in front of it, if anything there is worth it.</summary>
    private void UseCamera()
    {
        if (PlayerDead || !Devices.HasCamera)
        {
            return;
        }

        if (!Devices.Photograph(SeenPlayer(), Events, Messages))
        {
            Messages.Add("NOTHING HERE TO PHOTOGRAPH");
        }
    }

    /// <summary>
    /// The moment a uniform goes on: if the mission keeps a different list of places out of bounds for
    /// whoever wears it, that list takes over. A waiter may go below stairs; a guest may not.
    /// </summary>
    private void NoteUniformPutOn()
    {
        if (_uniformNoted || !Devices.HasUniform)
        {
            return;
        }

        _uniformNoted = true;
        if (Level.Def.Mission?.UniformRestricted is string[] rooms)
        {
            Guards.Restrict(rooms);
        }
    }
}