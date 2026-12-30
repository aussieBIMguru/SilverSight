using SilverSight.Sim;
using SilverSight.Sim.Core;
using N = System.Numerics;

namespace SilverSight.Game.Input;

/// <summary>
/// Works out how hard the gamepad should shake from what the sim reports (BRIEF §5): a tick for each shot,
/// a thump for being hit, a long shudder for an explosion near by. It only decides the strengths; the host
/// sends them to the pad. Two motors: the heavy one (low) and the light one (high).
/// </summary>
public sealed class Rumble
{
    /// <summary>How fast a shake dies away: the share left after one second is e to the minus this.</summary>
    public const float Decay = 7f;

    /// <summary>The strongest a shot shakes the light motor: a pistol gives a quarter of it, the shotgun all.</summary>
    public const float ShotStrength = 0.7f;

    /// <summary>How hard a hit shakes the heavy motor.</summary>
    public const float HurtStrength = 0.85f;

    /// <summary>An explosion closer than this many times its radius is felt.</summary>
    public const float BlastReach = 4f;

    /// <summary>How many times further ice breaking is felt than a blast the size of the hole. A first guess.</summary>
    public const float IceCarries = 3f;

    /// <summary>The heavy motor's strength now, 0 to 1.</summary>
    public float Low { get; private set; }

    /// <summary>The light motor's strength now, 0 to 1.</summary>
    public float High { get; private set; }

    /// <summary>Takes in what the sim reported since last time.</summary>
    public void ApplyEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.ShotFired:
                    if (simEvent.Detail >= 0 && simEvent.Detail < sim.Weapons.Slots.Count)
                    {
                        High = MathF.Max(High, ShotStrength * ShotShare(sim.Weapons.Slots[simEvent.Detail].Definition.KickDegrees));
                    }

                    break;

                case SimEventKind.PlayerHurt:
                    Low = MathF.Max(Low, HurtStrength);
                    High = MathF.Max(High, HurtStrength * 0.5f);
                    break;

                case SimEventKind.Explosion:
                    Low = MathF.Max(Low, BlastShare(N.Vector3.Distance(simEvent.Position, sim.Player.Eye), simEvent.Amount));
                    break;

                case SimEventKind.IceBroken or SimEventKind.Geyser:
                    // As far as the ice itself carries it, which is further than air would.
                    Low = MathF.Max(Low, BlastShare(N.Vector3.Distance(simEvent.Position, sim.Player.Eye), simEvent.Amount * IceCarries));
                    break;

                case SimEventKind.MeleeHit:
                    High = MathF.Max(High, 0.4f);
                    break;

                case SimEventKind.Landed:
                    Low = MathF.Max(Low, Math.Clamp(simEvent.Amount / 12f, 0f, 0.6f));
                    break;
            }
        }
    }

    /// <summary>Lets the shake die away by one frame.</summary>
    public void Update(float frameSeconds)
    {
        float keep = MathF.Exp(-Decay * frameSeconds);
        Low = Low * keep < 0.01f ? 0f : Low * keep;
        High = High * keep < 0.01f ? 0f : High * keep;
    }

    /// <summary>How much of the full shot shake a gun gives, by how hard it kicks: 0.25 for the gentlest, 1 at four degrees.</summary>
    public static float ShotShare(float kickDegrees) => Math.Clamp(0.25f + 0.75f * kickDegrees / 4f, 0.25f, 1f);

    /// <summary>How hard an explosion is felt at a distance: fully inside its radius, not at all at four times it.</summary>
    public static float BlastShare(float distance, float radius) =>
        radius <= 0f ? 0f : Math.Clamp((radius * BlastReach - distance) / (radius * (BlastReach - 1f)), 0f, 1f);
}
