using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

public sealed partial class Guards
{
    /// <summary>How often the light on the player is sampled, in steps: six times a second is plenty.</summary>
    private const int LightEverySteps = 10;

    /// <summary>How often each guard looks for bodies on the floor, in steps.</summary>
    private const int BodiesEverySteps = 20;

    /// <summary>Heights on the player, as shares of how tall they stand now, that his three sight rays go to.</summary>
    private static readonly float[] SightHeights = [0.92f, 0.62f, 0.22f];

    private float _playerDark;
    private long _steps;

    /// <summary>
    /// The notice a guard is given when something makes him suspicious outright (a shot, a friend falling,
    /// footsteps): a little over the line, so the slow drain doesn't take him back under it before he acts.
    /// </summary>
    private float Suspicious => MathF.Min(0.95f, Tuning.SuspiciousAt + 0.08f);

    /// <summary>How dark it is where the player stands: 0 fully lit, 1 as dark as it counts. Moving lights included.</summary>
    public float PlayerDarkness => _playerDark;

    /// <summary>
    /// Above zero while the player's own torch is on (<see cref="World.TorchDef"/>): they count as lit, and are
    /// seen this many times further off than usual. Zero with no torch, or with it off. Set by the sim.
    /// </summary>
    public float PlayerTorchSeenScale { get; set; }

    /// <summary>
    /// The seconds a guard's notice takes to fill when he sees the whole of someone lit and standing at a
    /// distance: the round's table read as one curve.
    /// </summary>
    public float NoticeSecondsAt(float metres)
    {
        float[] at = Tuning.NoticeAtMetres, seconds = Tuning.NoticeSeconds;
        if (metres <= at[0])
        {
            return seconds[0];
        }

        for (int i = 1; i < at.Length; i++)
        {
            if (metres <= at[i])
            {
                float share = (metres - at[i - 1]) / (at[i] - at[i - 1]);
                return seconds[i - 1] + (seconds[i] - seconds[i - 1]) * share;
            }
        }

        return seconds[^1];
    }

    /// <summary>
    /// Samples the light on the player's chest, every few steps: baked lamps, and whatever searchlight or
    /// beacon is on them at this moment. Guards see less far, and more slowly, the darker it is.
    /// </summary>
    private void SampleLightOnPlayer(in PlayerSeen player, double seconds)
    {
        if (_steps % LightEverySteps != 0 || player.Room < 0)
        {
            return;
        }

        Vector3 chest = player.Feet + Vector3.UnitY * (player.Height * SightHeights[1]);
        Vector3 light = LightSampler.ForCharacter(_level, _state, chest, player.Room, out _)
            + MovingLights.LightAt(_level, seconds, chest, player.Room, _state)
            + TorchLightOn(chest, player.Room);
        float brightness = (light.X + light.Y + light.Z) / 3f;
        float lit = Math.Clamp((brightness - Tuning.DarkBelow) / (Tuning.LitAbove - Tuning.DarkBelow), 0f, 1f);
        _playerDark = 1f - lit;

        // Someone carrying a lit torch is as plain as someone stood under a lamp.
        if (PlayerTorchSeenScale > 0f)
        {
            _playerDark = 0f;
        }
    }

    /// <summary>
    /// One guard's eyes for this step. His notice fills while any of your head, chest or legs is in his cone
    /// and in plain sight, and drains slowly when none is.
    /// </summary>
    /// <summary>
    /// The furthest any guard sees just now, in metres, whatever his own eyes are good for: a blizzard's
    /// whiteout brings it down to a few (<see cref="World.BlizzardDef"/>). Set by the sim; no cap as a rule.
    /// </summary>
    public float SightCapMetres { get; set; } = float.MaxValue;

    private void Sense(int index, in PlayerSeen player, float stepSeconds, double seconds)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        Vector3 eye = body.Position + Vector3.UnitY * Tuning.EyeHeight;
        Vector3 chest = player.Feet + Vector3.UnitY * (player.Height * SightHeights[1]);
        Vector3 to = chest - eye;
        float distance = to.Length();

        // In the dark he sees less far; under the open sky at night, not as much less.
        bool outdoors = player.Room >= 0 && _level.Rooms[player.Room].Def.OpenSky;
        float rangeScale = 1f + ((outdoors ? Tuning.OutdoorDarkScale : Tuning.DarkScale) - 1f) * _playerDark;
        float timeScale = 0f;
        float torchScale = PlayerTorchSeenScale > 0f ? PlayerTorchSeenScale : 1f;
        if (player.Alive && distance < MathF.Min(SightCapMetres, Tuning.SightMetres * Tuning.SenseRangeScale * rangeScale * torchScale) && distance > 0.01f)
        {
            // Where you are in his view: clear, at the edge, or out of it.
            Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
            Vector2 flat = new(to.X, to.Z);
            float cosine = flat.LengthSquared() > 1e-6f ? Vector2.Dot(Vector2.Normalize(flat), forward) : 1f;
            float clear = guard.Alert ? Tuning.AlertDegrees : Tuning.ClearDegrees;
            float edge = MathF.Max(clear, Tuning.EdgeDegrees);
            float off = MathF.Acos(Math.Clamp(cosine, -1f, 1f)) * 180f / MathF.PI;
            timeScale = off <= clear ? 1f : off <= edge ? Tuning.EdgeTimeScale : 0f;
        }

        if (timeScale > 0f)
        {
            // One ray a step, going round head, chest and legs: each is fresh three times in every tenth of
            // a second, at a third of the cost.
            // The head ray goes to where the head really is, which matters when it is leaning out of cover.
            int ray = guard.SightRay++ % SightHeights.Length;
            Vector3 target = ray == 0 ? player.Eye : player.Feet + Vector3.UnitY * (player.Height * SightHeights[ray]);
            // Steam hides whoever is in it, and blinds whoever stands in it.
            bool steamed = (player.Room >= 0 && _state.Steam[player.Room] > 0f) || (body.Room >= 0 && _state.Steam[body.Room] > 0f);
            bool seen = !steamed && _level.HasLineOfSight(_state, eye, target, body.Room);
            guard.ClearRays = seen ? guard.ClearRays | (1 << ray) : guard.ClearRays & ~(1 << ray);
        }
        else
        {
            guard.ClearRays = 0;
        }

        int clearRays = (guard.ClearRays & 1) + ((guard.ClearRays >> 1) & 1) + ((guard.ClearRays >> 2) & 1);
        guard.Exposure = clearRays / (float)SightHeights.Length;
        guard.SeesPlayer = clearRays > 0;
        if (!guard.SeesPlayer)
        {
            guard.UnseenSeconds += stepSeconds;

            // Once he has spotted you he stays sure until he has searched and given up.
            if (!guard.HasSpotted)
            {
                float floor = guard.Wary ? Tuning.WaryNotice : 0f;
                guard.Notice = MathF.Max(floor, guard.Notice - Tuning.NoticeDrainPerSecond * stepSeconds);
            }
        }
        else
        {
            guard.UnseenSeconds = 0f;
            guard.Interest = player.Feet;
            guard.InterestRoom = player.Room;

            float time = NoticeSecondsAt(distance) / rangeScale * timeScale;
            time *= player.Crouched ? Tuning.CrouchTimeScale : 1f;
            time *= player.Speed > Tuning.RunningAbove ? Tuning.RunTimeScale : 1f;
            time *= guard.Alert ? Tuning.AlertTimeScale : 1f;
            time *= guard.InHabit ? Tuning.HabitTimeScale : 1f;
            time *= Tuning.DifficultyTimeScale;
            if (Disguised && !guard.HasSpotted && !DoubtsUniform(guard, player, distance, ref time))
            {
                // A man in uniform walking by: whatever made him look twice fades.
                float floor = guard.Wary ? Tuning.WaryNotice : 0f;
                guard.Notice = MathF.Max(floor, guard.Notice - Tuning.NoticeDrainPerSecond * Tuning.DisguiseCalmScale * stepSeconds);
            }
            else
            {
                guard.Notice = MathF.Min(1f, guard.Notice + stepSeconds / MathF.Max(time, 0.01f) * guard.Exposure);
            }
        }

        StepWarning(guard, player, stepSeconds);
        if ((_steps + index * 7) % BodiesEverySteps == 0)
        {
            LookForBodies(index, eye);
            LookForTraces(index, eye);
        }
    }

    /// <summary>
    /// Looks for anyone lying on the floor he hasn't already found: in front of him, near enough to make out,
    /// in plain sight. A sleeper counts as a body.
    /// </summary>
    private void LookForBodies(int index, Vector3 eye)
    {
        GuardState guard = _guards[index];
        if (guard.FoundBody >= 0 || guard.Mind is GuardMind.CheckBody or GuardMind.RunForAlarm or GuardMind.HandsUp)
        {
            return;
        }

        // A siege's attackers are storming a house: they step over the fallen and keep coming. (With
        // men down on the stairs, half of two waves stood over them until the siege was called off.)
        if (guard.Wave >= SiegeDef.FirstWave)
        {
            return;
        }

        FigureState body = _figures.States[guard.Figure];
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        float cone = MathF.Cos((guard.Alert ? Tuning.AlertDegrees : Tuning.EdgeDegrees) * MathF.PI / 180f);
        IReadOnlyList<FigureState> all = _figures.States;
        for (int i = 0; i < all.Count; i++)
        {
            FigureState other = all[i];
            if (!other.IsDown || GuardOf(i) < 0 || guard.BodiesSeen[i])
            {
                continue;
            }

            Vector3 lying = other.Position + Vector3.UnitY * 0.3f;
            Vector3 to = lying - eye;
            Vector2 flat = new(to.X, to.Z);
            float distance = to.Length();
            bool ahead = flat.LengthSquared() < 0.25f || Vector2.Dot(Vector2.Normalize(flat), forward) >= cone;
            if (distance < Tuning.BodySightMetres && ahead && _level.HasLineOfSight(_state, eye, lying, body.Room))
            {
                guard.BodiesSeen[i] = true;
                guard.FoundBody = i;
                return;
            }
        }
    }

    /// <summary>
    /// A noise has been made. Footsteps add to the notice of whoever hears them. A gunshot sends the nearest
    /// few to where it came from, weapons up; the others who hear it turn towards it and stay alert at their
    /// posts.
    /// </summary>
    /// <param name="position">Where the noise was made.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="loudnessMetres">How far it carries in the open.</param>
    /// <param name="gunshot">True for a shot; false for a footstep.</param>
    /// <param name="seconds">How long the noise went on for: a footstep's share of a second.</param>
    public void OnNoise(Vector3 position, int room, float loudnessMetres, bool gunshot, float seconds = 0f)
    {
        if (room < 0 || loudnessMetres <= 0f || Frozen || (Unsuspecting && !gunshot))
        {
            return;
        }

        if (!gunshot)
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                if (Hears(i, position, room, loudnessMetres, out _))
                {
                    // Heard is heard: a step at the edge of earshot counts as much as one close by. Feet
                    // alone make him come and look, but never spot you: that takes his eyes.
                    GuardState guard = _guards[i];
                    guard.Notice = MathF.Min(MathF.Max(guard.Notice, Suspicious), guard.Notice + Tuning.StepNoticePerSecond * seconds);
                    if (!guard.SeesPlayer)
                    {
                        guard.Interest = position;
                        guard.InterestRoom = room;
                    }
                }
            }

            return;
        }

        WakeSleepersNear(position, room, loudnessMetres);

        // Everyone who hears it is alert from now on. The nearest few who aren't already busy go and look.
        SendToLook(position, room, loudnessMetres, position, room, except: -1);
    }

    /// <summary>Whether a guard on his feet, who can sense, hears a noise; and how well.</summary>
    private bool Hears(int index, Vector3 position, int room, float loudnessMetres, out float strength)
    {
        strength = 0f;
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.Def.Dummy || body.IsDown || guard.Posed || guard.Mind == GuardMind.Reserve)
        {
            return false;
        }

        // A sound never carries further than it would in the open, so most guards are ruled out at once.
        loudnessMetres *= Tuning.SenseRangeScale;
        Vector3 ear = body.Position + Vector3.UnitY * Tuning.EyeHeight;
        if (Vector3.DistanceSquared(ear, position) > loudnessMetres * loudnessMetres)
        {
            return false;
        }

        strength = SoundPaths.Heard(_level, _state, position, room, loudnessMetres, ear, body.Room).Strength;
        return strength > 0f;
    }

    /// <summary>
    /// A man goes down in front of other guards. Any who saw it and can see who did it have spotted them;
    /// any who saw only the fall go to look.
    /// </summary>
    private void WitnessFall(int victim, Vector3 shotFrom, int shotFromRoom)
    {
        FigureState fallen = _figures.States[_guards[victim].Figure];
        Vector3 chest = fallen.Position + Vector3.UnitY;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            if (i == victim || guard.Def.Dummy || body.IsDown || guard.Posed || guard.Mind is GuardMind.HandsUp or GuardMind.Reserve)
            {
                continue;
            }

            Vector3 eye = body.Position + Vector3.UnitY * Tuning.EyeHeight;
            Vector3 to = chest - eye;
            Vector2 flat = new(to.X, to.Z);
            Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
            bool inView = flat.LengthSquared() < 0.25f
                || Vector2.Dot(Vector2.Normalize(flat), forward) >= MathF.Cos(Tuning.EdgeDegrees * MathF.PI / 180f);
            if (to.Length() > Tuning.SightMetres || !inView || !_level.HasLineOfSight(_state, eye, chest, body.Room))
            {
                continue;
            }

            guard.Alert = true;
            guard.BodiesSeen[_guards[victim].Figure] = true;
            if (guard.SeesPlayer)
            {
                guard.Notice = 1f;
            }
            else if (!guard.HasSpotted)
            {
                guard.Notice = MathF.Max(guard.Notice, Suspicious);
                guard.Interest = shotFromRoom >= 0 ? shotFrom : fallen.Position;
                guard.InterestRoom = shotFromRoom >= 0 ? shotFromRoom : fallen.Room;
                guard.Searches = true;
            }
        }
    }
}
