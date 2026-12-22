using System.Numerics;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.Actors;

// Placeholders while R5 is built phase by phase. Each goes when its real file arrives.
public sealed partial class Guards
{
    private void Sense(int guard, in PlayerSeen player, float stepSeconds, double seconds)
    {
    }

    private void StepShared(in PlayerSeen player, float stepSeconds, double seconds, List<SimEvent> events)
    {
    }

    private void EndChat(int guard)
    {
    }

    private void NoteHurt(int guard, Vector3 from)
    {
    }
}
