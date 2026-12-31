using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.Actors;

// A guard without his gun: held up with his hands in the air, or disarmed by a shot and deciding whether to
// go for the gun on the floor or for the alarm.
public sealed partial class Guards
{
    /// <summary>How near his dropped gun he must be to pick it up, in metres.</summary>
    private const float PickUpMetres = 0.7f;

    /// <summary>Seconds after which he gives up on reaching his gun.</summary>
    private const float FetchGunMostSeconds = 15f;

    /// <summary>How much nearer the gun than he is you must be, in metres, for him to give it up as lost.</summary>
    private const float GunLostByMetres = 0.5f;

    /// <summary>Heights above his feet of the two points an aim is judged against: chest and head.</summary>
    private const float ChestHeight = 1.2f;

    /// <inheritdoc cref="ChestHeight"/>
    private const float HeadHeight = 1.6f;

    /// <summary>
    /// Holding a guard up: he hasn't spotted you, you are close, and your gun has been on him for half a
    /// second. He freezes, lets the gun go and puts his hands up.
    /// </summary>
    private bool TryHoldUp(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.Def.NeverYields || guard.HasSpotted || guard.Notice >= 1f || !player.GunUp || !player.Alive || guard.Mind == GuardMind.RunForAlarm)
        {
            guard.AimedAtFor = 0f;
            return false;
        }

        Vector3 chest = body.Position + Vector3.UnitY * ChestHeight, head = body.Position + Vector3.UnitY * HeadHeight;
        Vector3 toChest = chest - player.Eye, toHead = head - player.Eye;
        float distance = toChest.Length();
        float onHim = MathF.Max(Vector3.Dot(player.Aim, Vector3.Normalize(toChest)), Vector3.Dot(player.Aim, Vector3.Normalize(toHead)));
        bool aimedAt = distance <= Tuning.HoldUpMetres
            && onHim >= MathF.Cos(Tuning.HoldUpAimDegrees * MathF.PI / 180f)
            && _level.HasClearSight(_state, player.Eye, chest, player.Room);
        guard.AimedAtFor = aimedAt ? guard.AimedAtFor + stepSeconds : 0f;
        if (guard.AimedAtFor < Tuning.HoldUpSeconds)
        {
            return false;
        }

        EndChat(index);
        Halt(index);
        guard.FoundBody = -1;
        guard.UnwatchedFor = 0f;
        guard.AimedAtFor = 0f;
        Vector2 aside = new(-MathF.Cos(body.Yaw), MathF.Sin(body.Yaw));
        DropGun(index, aside, nearby: true, events);
        SetMind(index, GuardMind.HandsUp);
        CarryGunFor(index);
        Face(index, player.Feet);
        Say(index, Pick(GuardLines.HandsUp), shout: false);
        return true;
    }

    /// <summary>
    /// Hands up. He stays that way while you keep him in view and stay near. Look away too long, or walk
    /// off, and he runs for the alarm.
    /// </summary>
    private void ThinkHandsUp(int index, in PlayerSeen player, float stepSeconds)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        Face(index, player.Feet);
        if (guard.GaveUpForGood)
        {
            return;
        }

        Vector3 chest = body.Position + Vector3.UnitY * ChestHeight;
        Vector2 toHim = new(body.Position.X - player.Feet.X, body.Position.Z - player.Feet.Z);
        float distance = toHim.Length();
        Vector2 playerForward = new(-MathF.Sin(player.Yaw), -MathF.Cos(player.Yaw));
        bool inView = distance < 0.3f || Vector2.Dot(toHim / distance, playerForward) >= MathF.Cos(Tuning.WatchedDegrees * MathF.PI / 180f);
        bool watched = player.Alive && distance <= Tuning.UnwatchedMetres && inView && _level.HasClearSight(_state, player.Eye, chest, player.Room);
        guard.UnwatchedFor = watched ? 0f : guard.UnwatchedFor + stepSeconds;
        if (guard.UnwatchedFor < Tuning.UnwatchedSeconds)
        {
            return;
        }

        // He takes his chance. From here on he knows exactly who you are.
        guard.HasSpotted = true;
        _faceKnown = true;
        guard.Interest = player.Feet;
        guard.InterestRoom = player.Room;

        // Four in ten go for the gun at their feet instead of the alarm; never the same man twice.
        bool gunThere = guard.DroppedGun >= 0 && _looseGuns[guard.DroppedGun].There;
        if (Tuning.Shoots && gunThere && !guard.TriedGun && _random.NextFloat() < Tuning.GrabGunChance)
        {
            guard.TriedGun = true;
            guard.PickUpLeft = Tuning.PickUpSeconds;
            if (GoTo(index, _looseGuns[guard.DroppedGun].Position, Tuning.RunSpeed))
            {
                SetMind(index, GuardMind.FetchGun);
                return;
            }
        }

        // The alarm, then. If the gun is still lying there when that is done, he may yet come back for it.
        StartRunForAlarm(index);
    }

    /// <summary>
    /// His gun has been shot out of his hand. If it is still there and he is nearer to it than you are, he
    /// goes for it; otherwise he gives it up and runs for the alarm. He decides once: a guard who went on
    /// weighing it every step would never do anything else.
    /// </summary>
    private void DecideAboutGun(int index, in PlayerSeen player)
    {
        GuardState guard = _guards[index];
        LooseGun gun = _looseGuns[guard.DroppedGun];
        Vector3 mine = _figures.States[guard.Figure].Position;
        float his = Vector3.Distance(mine, gun.Position), yours = Vector3.Distance(player.Feet, gun.Position);
        EndChat(index);
        guard.Alert = true;
        guard.FoundBody = -1;
        if (gun.There && his <= yours)
        {
            guard.PickUpLeft = Tuning.PickUpSeconds;
            if (his < PickUpMetres || GoTo(index, gun.Position, guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed))
            {
                SetMind(index, GuardMind.FetchGun);
                return;
            }
        }

        guard.DroppedGun = -1;
        StartRunForAlarm(index);
    }

    private void ThinkFetchGun(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        LooseGun gun = guard.DroppedGun >= 0 ? _looseGuns[guard.DroppedGun] : default;
        Vector3 mine = _figures.States[guard.Figure].Position;
        float his = Vector3.Distance(mine, gun.Position), yours = Vector3.Distance(player.Feet, gun.Position);

        // Taken, or you have got between him and it, or he can't get to it: no gun, so the alarm.
        bool lost = !gun.There || yours + GunLostByMetres < his || guard.MindSeconds > FetchGunMostSeconds;
        if (!lost && his > PickUpMetres)
        {
            // Still on his way; or knocked off it, in which case he sets off again.
            if (!guard.Path.Done || GoTo(index, gun.Position, guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed))
            {
                return;
            }

            lost = true;
        }

        if (lost)
        {
            guard.DroppedGun = -1;
            StartRunForAlarm(index);
            return;
        }

        Halt(index);
        Face(index, gun.Position);
        guard.Stance = ReactionClips.KneeRight;
        guard.PickUpLeft -= stepSeconds;
        if (guard.PickUpLeft > 0f)
        {
            return;
        }

        RetrieveGun(index, events);
        guard.Stance = null;
        if (guard.SeesPlayer)
        {
            // Armed again and looking straight at you: spotted, at the next step.
            guard.Notice = 1f;
            SetMind(index, GuardMind.Post);
        }
        else
        {
            StartSearch(index, Tuning.SearchPlaces);
        }
    }
}
