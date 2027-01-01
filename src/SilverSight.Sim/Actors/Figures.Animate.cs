using SilverSight.Sim.Bodies;

namespace SilverSight.Sim.Actors;

// How a figure's pose is driven once code takes it over from the level's clip: one clip at a time, each
// blended in from however the figure was held when it began, with an optional pose for the arms on top.
public sealed partial class Figures
{
    /// <summary>
    /// Starts a clip on a figure, blending from however it is held now. From this call on the figure's pose
    /// is driven step by step, not by the clip named in the level.
    /// </summary>
    /// <param name="figure">Which figure.</param>
    /// <param name="clip">The clip.</param>
    /// <param name="blendSeconds">How long the change takes.</param>
    /// <param name="restart">False leaves a clip that is already playing alone.</param>
    public void Play(int figure, PoseClip clip, float blendSeconds = DefaultBlendSeconds, bool restart = true)
    {
        FigureState state = _states[figure];

        // Down in a seat or a bed, whatever fall was asked for: there is no floor there to fall on.
        if (state.IsDown && state.DownClip is not null)
        {
            clip = state.DownClip;
        }

        if (!restart && ReferenceEquals(state.Clip, clip))
        {
            return;
        }

        if (!state.Animated)
        {
            PoseAt(figure, _seconds, state.Pose);
            state.Animated = true;
        }

        state.From.CopyFrom(state.Pose);
        state.Clip = clip;
        state.ClipTime = 0.0;
        state.ClipRate = 1f;
        state.BlendSeconds = blendSeconds;
        state.BlendTime = 0f;
        state.Settled = false;
    }

    /// <summary>
    /// Sets how fast a figure's clip runs: 1 is real time. A walk is driven by the ground covered, so the
    /// feet don't slide.
    /// </summary>
    public void SetClipRate(int figure, float rate) => _states[figure].ClipRate = rate;

    /// <summary>
    /// Lays a pose for the arms over whatever clip is playing, such as a raised gun while walking; null lets
    /// them drop back to the clip.
    /// </summary>
    public void SetArms(int figure, Pose? arms)
    {
        FigureState state = _states[figure];
        state.ArmsTarget = arms is null ? 0f : 1f;
        if (arms is not null)
        {
            state.Arms = arms;
        }
    }

    /// <summary>
    /// An animated figure that has just gone down starts the plain fall. Whoever runs it (the guards) may
    /// at once play a better one, chosen by where it was hit.
    /// </summary>
    private readonly Pose _downPose = new();

    private void FallDown(int figure)
    {
        _downBy[figure] = Doing;
        if (_states[figure].Animated)
        {
            Play(figure, Poses.Find("down"), FallSeconds);
        }
    }

    /// <summary>One step of a figure's clip, blended in from how it was held when the clip began.</summary>
    private void Animate(FigureState state, float stepSeconds)
    {
        PoseClip clip = state.Clip!;
        state.ClipTime += stepSeconds * state.ClipRate;
        state.BlendTime += stepSeconds;
        clip.Sample(state.ClipTime, _clipPose);

        float amount = state.BlendSeconds <= 0f ? 1f : Math.Clamp(state.BlendTime / state.BlendSeconds, 0f, 1f);
        Pose.Blend(state.From, _clipPose, amount * amount * (3f - 2f * amount), state.Pose);

        float change = ArmsPerSecond * stepSeconds;
        state.ArmsWeight = state.ArmsTarget > state.ArmsWeight
            ? MathF.Min(state.ArmsTarget, state.ArmsWeight + change)
            : MathF.Max(state.ArmsTarget, state.ArmsWeight - change);
        if (state.ArmsWeight > 0f && state.Arms is not null && !state.IsDown)
        {
            state.Pose.Overlay(state.Arms, state.ArmsWeight, ArmParts);
        }

        // On the floor with the fall played out: never posed again. (Not so for a man still in the air.)
        state.Settled = state.IsDown && amount >= 1f && state.ClipTime >= clip.Length && !ReferenceEquals(clip, BreachClips.LongFall);
    }
}
