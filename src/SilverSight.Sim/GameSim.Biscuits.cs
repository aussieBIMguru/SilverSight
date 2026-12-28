using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Biscuits thrown for dogs, and dogs that rounds are not for (GameSim.Dogs.cs; MANSION, R49).
public sealed partial class GameSim
{
    /// <summary>
    /// A biscuit lies on the ground. The nearest dog that has none and can smell it leaves whatever it was at and goes for it; it is that
    /// dog's from then on, so that it takes two biscuits for two dogs. Returns true when it has been got to, and is gone.
    /// </summary>
    private bool StepBiscuit(in ThrownThing thing)
    {
        if (!thing.Resting)
        {
            return false;
        }

        int nearest = -1;
        float best = BiscuitMetres;
        for (int i = 0; i < _dogs.Length; i++)
        {
            DogState dog = _dogs[i];
            if (dog.Mood is DogMood.Fetching or DogMood.Eating && dog.Biscuit == thing.Position)
            {
                return dog.Mood == DogMood.Eating;
            }

            float far = Vector3.Distance(dog.Position, thing.Position);
            if (dog.Mood is DogMood.Scouting or DogMood.Tracking or DogMood.Calling && dog.Handler >= 0 && !Guards.Frozen && far <= best
                && (far <= BiscuitUnseenMetres || Level.HasLineOfSight(State, thing.Position + Vector3.UnitY * 0.3f, dog.Position + Vector3.UnitY * DogMiddle, thing.Room)))
            {
                nearest = i;
                best = far;
            }
        }

        if (nearest >= 0)
        {
            DogState dog = _dogs[nearest];
            if (dog.Mood == DogMood.Tracking)
            {
                Guards.DogLostIt(dog.Handler);
            }

            dog.Biscuit = thing.Position;
            dog.HasFound = false;
            SetMood(dog, DogMood.Fetching);
        }

        return false;
    }
    private void ThrowBiscuit()
    {
        Vector3 aim = Vector3.Normalize(Aim.Direction(Player.Yaw, Player.Pitch) + Vector3.UnitY * LureLoft);
        Vector3 from = HandAhead(aim, GrenadeHandDrop);
        _thrown.Add(new ThrownThing(WeaponKind.Tool, from, aim * Arsenal.Biscuit.ThrowSpeed, Level.FindRoom(from, Player.Room), 0f, false, false, 0f, true) { Biscuit = true });
        Events.Add(new SimEvent(SimEventKind.Thrown, -1, from, Direction: aim, Detail: (int)WeaponKind.Tool));
    }

    /// <summary>
    /// The trigger does nothing while a dog is what it points at. A biscuit is the one thing that may be aimed at one,
    /// and a grenade already live in the hand may be let go anywhere: it does a dog no harm.
    /// </summary>
    private PlayerCommand SparesDogs(in PlayerCommand command)
    {
        if (_dogs.Length == 0 || !command.IsHeld(CommandButtons.Fire) || Weapons.Current is not { Definition.Kind: not WeaponKind.Tool } || Weapons.Cooked > 0f || !AimsAtDog())
        {
            return command;
        }

        if (_dogRefusedIn <= 0f)
        {
            _dogRefusedIn = 2f;
            Messages.Add("NOT THE DOG");
        }

        return command with { Buttons = command.Buttons & ~CommandButtons.Fire };
    }

    /// <summary>Whether a dog is what the crosshair is on, with nothing in the way.</summary>
    public bool AimsAtDog()
    {
        Vector3 eye = ViewEye, aim = Aim.Direction(Player.Yaw, Player.Pitch);

        // A man squarely in the sights is what is being aimed at, with his dog beside him or behind.
        float man = Figures.RayCast(eye, aim, ShotRange, Seconds, out int _, out Bodies.BodyHit hit) ? hit.Distance : float.MaxValue;
        foreach (DogState dog in _dogs)
        {
            Vector3 middle = dog.Position + Vector3.UnitY * DogMiddle, to = middle - eye;
            float along = Vector3.Dot(to, aim);
            if (dog.Handler >= 0 && along > 0f && along < man - DogNearerMetres && Vector3.DistanceSquared(eye + aim * along, middle) < DogClearMetres * DogClearMetres
                && Level.HasLineOfSight(State, eye, middle, Player.Room))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How much nearer than a man in the sights a dog must be to stop the shot, in metres.</summary>
    private const float DogNearerMetres = 0.3f;
}
