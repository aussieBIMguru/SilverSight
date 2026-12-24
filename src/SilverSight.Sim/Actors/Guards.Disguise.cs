using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Disguise, and men asleep (BRIEF §9; the Barracks round). In a uniform a guard sees a colleague: his
// notice only builds when you are too close for too long, or doing what no soldier does: a weapon in
// your hand, crouching, or being somewhere soldiers may not go. Moving at your usual pace is not one of
// them: the player's ordinary pace is a run, and the first build counted it, so every guard who came
// near saw through the coat at once (Gavin, 23 Dec 2026: "let me run/normal pace"). Behave, and
// his doubt drains. If one man sees through it, he is one man: drop him quietly and it holds. Once the
// alarm has rung, it is gone for good.
public sealed partial class Guards
{
    private bool[] _restricted = [];
    private bool _alarmHasRung;

    /// <summary>Set by the sim each step: whether the player has a uniform on.</summary>
    public bool WearsUniform { get; set; }

    /// <summary>Set by the sim each step: whether the player is sat down in a seat.</summary>
    public bool PlayerSeated { get; set; }

    /// <summary>True while the uniform still fools anyone: it is worn, and the alarm has never rung.</summary>
    public bool Disguised => WearsUniform && !_alarmHasRung;

    /// <summary>
    /// How near the most doubtful guard who can see the player is to seeing through the uniform, 0 to 1.
    /// Zero when not disguised. For the HUD.
    /// </summary>
    public float Doubt
    {
        get
        {
            float most = 0f;
            for (int i = 0; i < _guards.Length && Disguised; i++)
            {
                GuardState guard = _guards[i];
                if (guard.SeesPlayer && !guard.HasSpotted && guard.Mind is not (GuardMind.Down or GuardMind.Reserve))
                {
                    most = MathF.Max(most, guard.Notice);
                }
            }

            return most;
        }
    }

    /// <summary>
    /// What the player is doing, in uniform, that a guard who saw it would wonder at: the first that
    /// applies. None when not disguised. For the HUD, so the bar that fills comes with a reason.
    /// </summary>
    public DisguiseFault Fault { get; private set; }

    /// <summary>Works out <see cref="Fault"/> for this step, before anyone looks.</summary>
    private void NoteFault(in PlayerSeen player) => Fault = !Disguised || !player.Alive ? DisguiseFault.None
        : player.GunUp ? DisguiseFault.WeaponOut
        : IsRestricted(player.Room) ? DisguiseFault.OffLimits
        : player.Crouched ? DisguiseFault.Crouching
        : DisguiseFault.None;

    /// <summary>
    /// True while some guard who can see the player is suspicious enough to come over, or has spotted them
    /// outright: the moment a guest would be asked what they are doing there.
    /// </summary>
    public bool Challenged
    {
        get
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                GuardState guard = _guards[i];
                if (!guard.Def.Dummy && guard.Mind is not (GuardMind.Down or GuardMind.Reserve) && (guard.HasSpotted || (guard.SeesPlayer && guard.Notice >= Suspicious)))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Names the rooms no ordinary soldier may be in: being seen there in a uniform is odd.</summary>
    public void Restrict(IReadOnlyList<string> rooms)
    {
        _restricted = new bool[_level.Rooms.Count];
        foreach (string id in rooms)
        {
            int room = _level.RoomIndex(id);
            if (room >= 0)
            {
                _restricted[room] = true;
            }
        }
    }

    /// <summary>Whether a room is one a soldier may not be in.</summary>
    public bool IsRestricted(int room) => room >= 0 && room < _restricted.Length && _restricted[room];

    /// <summary>
    /// What a uniform does to the seconds a guard's notice takes to fill. Returns false when he has no
    /// reason to look twice: his doubt should drain instead.
    /// </summary>
    private bool DoubtsUniform(GuardState guard, in PlayerSeen player, float distance, ref float time)
    {
        // Someone sat in a seat where people may sit is part of the furniture, however near he walks by.
        if (PlayerSeated && !player.GunUp && !IsRestricted(player.Room))
        {
            return false;
        }

        bool odd = player.Crouched || player.GunUp || IsRestricted(player.Room);
        if (!odd && distance > Tuning.DisguiseCloseMetres)
        {
            return false;
        }

        if (!odd)
        {
            Fault = DisguiseFault.TooClose;
        }

        time = odd ? time * Tuning.DisguiseOddTimeScale : Tuning.DisguiseCloseSeconds * Tuning.DifficultyTimeScale;
        time *= guard.Def.Kind == GuardKind.Officer ? Tuning.DisguiseOfficerScale : 1f;
        return true;
    }

    /// <summary>Puts a guard to sleep where he lies, at the start of the level.</summary>
    private void Sleep(GuardState guard)
    {
        guard.Asleep = guard.Posed = true;
        PoseClip lying = Poses.Find("down");
        _figures.Play(guard.Figure, lying, 0f);
        _figures.States[guard.Figure].ClipTime = lying.Length;
    }

    /// <summary>Wakes a sleeper: he gets up alert, and goes to look for what woke him.</summary>
    /// <param name="index">Which guard.</param>
    /// <param name="cause">Where the noise that woke him was, if it was a noise; the alarm's place is used when it is ringing.</param>
    /// <param name="causeRoom">The room that was in.</param>
    private void Wake(int index, Vector3? cause = null, int causeRoom = -1)
    {
        GuardState guard = _guards[index];
        if (!guard.Asleep || _figures.States[guard.Figure].IsDown)
        {
            return;
        }

        guard.Asleep = guard.Posed = false;
        guard.Alert = true;
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        _figures.Play(guard.Figure, Poses.Find("idle"), 0.5f);
        GetOutOfBed(guard);

        // He does not stand by his bed wondering. With the alarm ringing he goes to where it was raised;
        // woken by a shot, to where that was. (He used to stay where he woke: the commandant "asleep next
        // door" to his own safe never came through the door when it rang.)
        Vector3? towards = AlarmOn && _alarmRaisedRoom >= 0 ? _alarmRaisedAt : cause;
        int towardsRoom = AlarmOn && _alarmRaisedRoom >= 0 ? _alarmRaisedRoom : causeRoom;
        if (towards is Vector3 there && towardsRoom >= 0 && !guard.Def.Dummy)
        {
            guard.Searches = true;
            guard.Interest = there;
            guard.InterestRoom = towardsRoom;
            guard.Mind = GuardMind.Post;
            SetMind(index, GuardMind.Investigate);
            if (!GoTo(index, there, Tuning.RunSpeed))
            {
                StartSearch(index, Tuning.SearchPlaces);
            }
        }
    }

    /// <summary>How far apart the places tried for a man getting out of bed are, in metres, and how many rings of them.</summary>
    private const float OutOfBedStep = 0.35f;

    /// <inheritdoc cref="OutOfBedStep"/>
    private const int OutOfBedRings = 8;

    /// <summary>
    /// Stands a woken man on the nearest clear floor, a body's width from any wall and anything on the
    /// floor. Lying where the level put him he is inside his bed's box, and left to the collider he was
    /// pushed out the nearest way, which for a bed against a wall was into the wall: he stood there for
    /// good (second review of BARRACKS, 24 Dec 2026: the commandant never came through his door).
    /// </summary>
    private void GetOutOfBed(GuardState guard)
    {
        FigureState body = _figures.States[guard.Figure];
        if (body.Room < 0)
        {
            return;
        }

        Room room = _level.Rooms[body.Room];
        for (int ring = 1; ring <= OutOfBedRings; ring++)
        {
            for (int step = 0; step < 8; step++)
            {
                (float sin, float cos) = MathF.SinCos(step * MathF.PI / 4f);
                float x = body.Position.X + cos * ring * OutOfBedStep, z = body.Position.Z + sin * ring * OutOfBedStep;
                Vector3 there = new(x, room.FloorAt(new Vector2(x, z)), z);
                if (FloorIsClear(there, body.Room))
                {
                    body.Position = there;
                    return;
                }
            }
        }
    }

    /// <summary>A shot or a blast wakes anyone asleep within half the distance it carries.</summary>
    private void WakeSleepersNear(Vector3 position, int room, float loudnessMetres)
    {
        float within = loudnessMetres * 0.5f;
        for (int i = 0; i < _guards.Length; i++)
        {
            if (_guards[i].Asleep && Vector3.DistanceSquared(_figures.States[_guards[i].Figure].Position, position) < within * within)
            {
                Wake(i, position, room);
            }
        }
    }

    /// <summary>The alarm wakes everybody, and no uniform fools anyone after it.</summary>
    private void AlarmEndsDisguiseAndSleep()
    {
        _alarmHasRung = true;
        for (int i = 0; i < _guards.Length; i++)
        {
            Wake(i);
        }
    }
}

/// <summary>What a man in a borrowed uniform is doing that no soldier would.</summary>
public enum DisguiseFault
{
    /// <summary>Nothing: he is walking about like anyone else.</summary>
    None,
    /// <summary>A weapon in his hand.</summary>
    WeaponOut,
    /// <summary>Somewhere soldiers may not go.</summary>
    OffLimits,

    /// <summary>Crouching.</summary>
    Crouching,
    /// <summary>Standing too close to a guard for too long.</summary>
    TooClose,
}
