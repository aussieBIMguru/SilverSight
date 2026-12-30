using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Screens that go from one picture to the next (MissionDef.Slides; FORTRESS's main laboratory).
public sealed partial class GameSim
{
    private int[]? _slideUp;

    private void StepSlides()
    {
        SlidesDef[] slides = Level.Def.Mission?.Slides ?? [];
        if (slides.Length == 0)
        {
            return;
        }

        if (_slideUp is null)
        {
            _slideUp = new int[slides.Length];
            Array.Fill(_slideUp, -1);
        }

        for (int i = 0; i < slides.Length; i++)
        {
            SlidesDef def = slides[i];
            if (def.Props.Length == 0)
            {
                continue;
            }

            int up = (int)(Seconds / Math.Max(def.Seconds, 0.1f)) % def.Props.Length;
            if (up == _slideUp[i])
            {
                continue;
            }

            _slideUp[i] = up;
            for (int p = 0; p < Level.Props.Count; p++)
            {
                int which = Array.IndexOf(def.Props, Level.Props[p].Def.Id);
                if (which >= 0)
                {
                    State.PropGone[p] = which != up;
                }
            }
        }
    }
}
