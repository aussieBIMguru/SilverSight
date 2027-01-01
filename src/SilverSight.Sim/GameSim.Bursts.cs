using System.Numerics;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// What Act Two's thrown things do when they go off (R40): a flash that blinds, a stun that puts people down
// unhurt, and smoke that fills one room. How they fly is the grenade's (GameSim.Thrown.cs). Every number is
// a first guess until played.
public sealed partial class GameSim
{
    /// <summary>How far a flashbang blinds, in metres, given a clear line to it.</summary>
    public const float FlashMetres = 10f;

    /// <summary>Seconds a guard, or anyone else caught by it, can see nothing.</summary>
    public const float FlashBlindSeconds = 8f;

    /// <summary>The most seconds your own screen is white, close to and looking straight at it.</summary>
    public const float FlashWhiteSeconds = 3f;

    /// <summary>Within this many metres a flash does all it can to you; at <see cref="FlashMetres"/> it does <see cref="FlashFarShare"/> of it.</summary>
    public const float FlashNearMetres = 3f;

    /// <inheritdoc cref="FlashNearMetres"/>
    public const float FlashFarShare = 0.3f;

    /// <summary>Degrees off the middle of your view within which a flash does all it can, and past which it does nothing.</summary>
    public const float FlashFullDegrees = 40f;

    /// <inheritdoc cref="FlashFullDegrees"/>
    public const float FlashNoneDegrees = 110f;

    /// <summary>The last part of a white-out, in seconds, over which the world comes back.</summary>
    public const float WhiteFadeSeconds = 1.2f;

    /// <summary>How far a stun grenade reaches, in metres.</summary>
    public const float StunGrenadeMetres = 4.5f;

    /// <summary>The most seconds of white your own stun grenade costs you. It never puts you down.</summary>
    public const float StunWhiteSeconds = 1.5f;

    /// <summary>How far guards hear a flashbang or a stun grenade go off, in metres.</summary>
    public const float BangNoiseMetres = 40f;

    /// <summary>
    /// Seconds until a smoke bomb's smoke is quite gone, and how many of them, at the end, it spends
    /// thinning. Nobody sees through it until <see cref="LevelState.SmokeThinSeconds"/> are left. Gavin, R40:
    /// "a way to get through or out of a pickle"; it was 30 and thinned over the last 4.
    /// </summary>
    public const float SmokeSeconds = 10f;

    /// <inheritdoc cref="SmokeSeconds"/>
    public const float SmokeFadeSeconds = 5f;

    /// <summary>How far guards hear a smoke bomb break, in metres.</summary>
    public const float SmokeNoiseMetres = 10f;

    /// <summary>How far above a thing lying on the floor its light or its shock is measured from, in metres.</summary>
    private const float BurstLift = 0.3f;

    private float _whiteLeft;

    /// <summary>How white the player's view is: 1 sees nothing, 0 is clear.</summary>
    public float WhiteOut => MathF.Min(1f, _whiteLeft / WhiteFadeSeconds);

    /// <summary>Something thrown goes off, by its kind.</summary>
    private void GoOff(BurstKind kind, Vector3 at, int room, bool byGuard = false, string with = "")
    {
        if (kind == BurstKind.Blast)
        {
            Explode(new Blast(at + Vector3.UnitY * 0.1f, room, GrenadeRadius, Arsenal.Grenade.Damage) { ByGuard = byGuard, By = Arsenal.Grenade.Id });
            return;
        }

        float metres = kind switch { BurstKind.Flash => FlashMetres, BurstKind.Stun => StunGrenadeMetres, BurstKind.Pulse => PulseMetres, _ => 0f };
        Events.Add(new SimEvent(SimEventKind.BurstWentOff, -1, at, metres, Detail: (int)kind));
        if (kind == BurstKind.Pulse)
        {
            Pulse(at, room);
            return;
        }

        if (kind == BurstKind.Smoke)
        {
            if (room >= 0)
            {
                State.Smoke[room] = SmokeSeconds;
            }

            Guards.OnNoise(at, room, SmokeNoiseMetres, gunshot: false, LandNoiseSeconds);
            return;
        }

        // Heard first, then felt: whoever it catches is past answering a noise.
        Guards.OnNoise(at, room, BangNoiseMetres, gunshot: true);
        Devices.OnNoise(at, room, BangNoiseMetres);
        People.OnGunshot(at);
        Flash(at + Vector3.UnitY, metres * 2f);
        if (kind == BurstKind.Flash)
        {
            BlindAll(at, room);
        }
        else
        {
            Harm before = Blame(byGuard ? default : new Harm(HarmKind.Stun, with));
            StunAll(at, room);
            Figures.Doing = before;
        }
    }

    private void BlindAll(Vector3 at, int room)
    {
        Vector3 from = at + Vector3.UnitY * BurstLift;
        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            Vector3 eyes = body.Position + Vector3.UnitY * Guards.Tuning.EyeHeight;
            if (body.IsDown || body.Absent || Vector3.Distance(eyes, at) > FlashMetres || !Level.HasClearSight(State, from, eyes, room))
            {
                continue;
            }

            int guard = Guards.GuardOf(i);
            if (guard >= 0)
            {
                Guards.Blind(guard, FlashBlindSeconds, at, room);
            }
            else
            {
                People.Daze(i, FlashBlindSeconds);
            }
        }

        if (Level.HasClearSight(State, from, ViewEye, room))
        {
            WhitenView(FlashWhiteSeconds * FlashShare(at, FlashMetres));
        }
    }

    private void StunAll(Vector3 at, int room)
    {
        StunGuards(at, room, StunGrenadeMetres);
        Vector3 from = at + Vector3.UnitY * BurstLift;
        for (int i = 0; i < Figures.States.Count; i++)
        {
            FigureState body = Figures.States[i];
            Vector3 chest = body.Position + Vector3.UnitY * 1.2f;
            if (People.PersonOf(i) is not Person person || body.IsDown || body.Absent
                || Vector3.Distance(chest, at) > StunGrenadeMetres || !Level.HasLineOfSight(State, from, chest, room))
            {
                continue;
            }

            // A bystander sleeps it off and is nobody's casualty. Someone you came for only goes to the
            // floor: a hostage out cold could never be brought away.
            if (person.Def.Role == FigureRole.Civilian)
            {
                Mission.NoteStunned(i, Tick);
                Figures.KnockOut(i, Seconds, Events);
            }
            else
            {
                People.Daze(i, FlashBlindSeconds);
            }
        }

        Vector3 to = ViewEye - at;
        if (to.Length() < StunGrenadeMetres && Level.HasLineOfSight(State, from, ViewEye, room))
        {
            WhitenView(StunWhiteSeconds * (1f - to.Length() / StunGrenadeMetres));
        }
    }

    /// <summary>Puts down every guard on his feet within reach and with a clear line: a stun grenade, or WORKSHOP's trap.</summary>
    private void StunGuards(Vector3 at, int room, float metres)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            int figure = Guards.All[g].Figure;
            Vector3 chest = Figures.States[figure].Position + Vector3.UnitY * 1.2f;
            if (IsUp(g) && Vector3.Distance(chest, at) <= metres && Level.HasLineOfSight(State, at + Vector3.UnitY * BurstLift, chest, room))
            {
                Guards.OnStruck(figure, at, Seconds, Events, certain: true);
            }
        }
    }

    /// <summary>How much of a flash the player takes, 0 to 1: less with distance, and less the further round they had turned.</summary>
    private float FlashShare(Vector3 at, float metres)
    {
        Vector3 to = at - ViewEye;
        float distance = to.Length();
        if (distance >= metres)
        {
            return 0f;
        }

        float far = Math.Clamp((distance - FlashNearMetres) / (metres - FlashNearMetres), 0f, 1f);
        float cosine = distance < 0.1f ? 1f : Vector3.Dot(to / distance, Aim.Direction(Player.Yaw, Player.Pitch));
        float off = MathF.Acos(Math.Clamp(cosine, -1f, 1f)) * 180f / MathF.PI;
        float turned = Math.Clamp((off - FlashFullDegrees) / (FlashNoneDegrees - FlashFullDegrees), 0f, 1f);
        return (1f + (FlashFarShare - 1f) * far) * (1f - turned);
    }

    private void WhitenView(float seconds)
    {
        if (!PlayerDead)
        {
            _whiteLeft = MathF.Max(_whiteLeft, seconds * (GogglesDown > 0.5f ? GogglesFlashScale : 1f));
        }
    }

    private void StepWhiteOut(float stepSeconds) => _whiteLeft = MathF.Max(0f, _whiteLeft - stepSeconds);
}
