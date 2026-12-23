using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// Disguise, and men asleep (BRIEF §9; the Barracks round). In a uniform a guard sees a colleague: his
// notice only builds when you are too close for too long, or doing what no soldier does. Behave, and
// his doubt drains. If one man sees through it, he is one man: drop him quietly and it holds. Once the
// alarm has rung, it is gone for good.
public sealed partial class Guards
{
    private bool[] _restricted = [];
    private bool _alarmHasRung;

    /// <summary>Set by the sim each step: whether the player has a uniform on.</summary>
    public bool WearsUniform { get; set; }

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
        bool odd = player.Crouched || player.Speed > Tuning.RunningAbove || player.GunUp || IsRestricted(player.Room);
        if (!odd && distance > Tuning.DisguiseCloseMetres)
        {
            return false;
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

    /// <summary>Wakes a sleeper: he gets up alert, and looks for what woke him.</summary>
    private void Wake(int index)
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
    }

    /// <summary>A shot or a blast wakes anyone asleep within half the distance it carries.</summary>
    private void WakeSleepersNear(Vector3 position, float loudnessMetres)
    {
        float within = loudnessMetres * 0.5f;
        for (int i = 0; i < _guards.Length; i++)
        {
            if (_guards[i].Asleep && Vector3.DistanceSquared(_figures.States[_guards[i].Figure].Position, position) < within * within)
            {
                Wake(i);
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
