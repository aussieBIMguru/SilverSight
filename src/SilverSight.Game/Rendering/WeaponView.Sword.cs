using Microsoft.Xna.Framework;
using SilverSight.Sim.Weapons;

namespace SilverSight.Game.Rendering;

// How the player's sword moves (R62): a slash goes across, a heavy cut goes up and comes down, and a block
// lays the blade over the view. Every number is a first guess.
public sealed partial class WeaponView
{
    private const float SlashYaw = 1f, SlashPitch = 0.75f, SlashRoll = 0.7f, SlashAcross = 0.16f;
    private const float HeavyRaise = 0.5f, HeavyFall = 1.05f, HeavyLift = 0.1f;
    private const float BlockRoll = 1.05f, BlockAcross = 0.06f, BlockLift = 0.05f, BlockEase = 16f;

    private float _block;

    /// <summary>Moves a sword from where it rests to where its stroke, or its block, has it.</summary>
    private void PlaceSword(PlayerWeapons weapons, ref Vector3 place, ref float yaw, ref float pitch, ref float roll)
    {
        place += new Vector3(-BlockAcross, BlockLift, 0f) * _block;
        roll += BlockRoll * _block;
        if (weapons.Phase == WeaponPhase.WindingUp)
        {
            float raised = MathHelper.Clamp(weapons.PhaseSeconds / PlayerWeapons.HeavyHoldSeconds, 0f, 1f);
            pitch += HeavyRaise * raised;
            place.Y += HeavyLift * raised;
        }
        else if (weapons.Phase == WeaponPhase.Striking)
        {
            float lands = weapons.StrikeLands / weapons.StrikeLength, swing = StrikeAmount(weapons.PhaseProgress, lands);
            if (weapons.StrikeIsHeavy)
            {
                // It starts from over the shoulder, and goes back to rest and not up there again.
                float from = weapons.PhaseProgress < lands ? 1f - swing : 0f;
                pitch += HeavyRaise * from - HeavyFall * swing;
                place += new Vector3(-0.1f * swing, HeavyLift * from, -0.06f * swing);
            }
            else
            {
                yaw += SlashYaw * swing;
                pitch -= SlashPitch * swing;
                roll += SlashRoll * swing;
                place.X -= SlashAcross * swing;
            }
        }
    }
}
