using Microsoft.Xna.Framework;
using SilverSight.Sim.Weapons;

namespace SilverSight.Game.Rendering;

// How the player's sword moves (R62, and again after the first play of it), and a throwing star's toss. Each stroke is a handful
// of places the hands pass through, eased from one to the next. Tipping a blade forward swings the forearms behind it up into the
// view, so every stroke that does it carries the hands down as well. Every number is a first guess, judged from stills.
public sealed partial class WeaponView
{
    /// <summary>Where a stroke has the hands at one moment, from where they rest: metres right, up and back, and radians of turn, tip and lean.</summary>
    /// <param name="At">When, as a share of the stroke.</param>
    private readonly record struct Hands(float At, float Right, float Up, float Back, float Yaw = 0f, float Pitch = 0f, float Roll = 0f);

    private const float BlockRoll = 1.05f, BlockAcross = 0.06f, BlockLift = 0.05f, BlockEase = 16f;

    /// <summary>Seconds the trigger is held before the blade is seen to go back: a tap never shows it.</summary>
    private const float DrawBackAfter = 0.12f;

    /// <summary>The blade drawn back low by the right side, for a heavy cut.</summary>
    private static readonly Hands DrawnBack = new(0f, 0.07f, -0.05f, 0.03f, -0.25f, 0.2f, -0.45f);

    /// <summary>A tap's three strokes, in the order they come (<see cref="PlayerWeapons.Swing"/>): across from the right, back from the left, and down.</summary>
    private static readonly Hands[][] Slashes =
    [
        [new(0f, 0f, 0f, 0f), new(0.12f, 0.06f, -0.01f, 0f, -0.3f, 0.05f, -0.3f), new(0.32f, -0.08f, -0.13f, -0.05f, 0.55f, -0.5f, 0.75f), new(0.5f, -0.2f, -0.2f, 0f, 1f, -0.5f, 1f), new(1f, 0f, 0f, 0f)],
        [new(0f, 0f, 0f, 0f), new(0.14f, -0.24f, -0.04f, 0f, 0.5f, -0.1f, 0.9f), new(0.32f, -0.04f, -0.14f, -0.05f, 0f, -0.5f, -0.3f), new(0.5f, 0.08f, -0.2f, 0f, -0.6f, -0.45f, -0.9f), new(1f, 0f, 0f, 0f)],
        [new(0f, 0f, 0f, 0f), new(0.14f, 0f, -0.02f, 0.03f, 0.05f, 0.2f, 0f), new(0.32f, -0.1f, -0.2f, -0.1f, 0.12f, -0.65f, 0.1f), new(0.5f, -0.13f, -0.32f, -0.05f, 0.15f, -0.8f, 0.15f), new(1f, 0f, 0f, 0f)],
    ];

    /// <summary>The heavy cut: from drawn back, right across and down, and a slow way home.</summary>
    private static readonly Hands[] Heavy =
    [
        DrawnBack, new(0.235f, -0.08f, -0.2f, -0.12f, 0.45f, -0.65f, 0.6f), new(0.42f, -0.24f, -0.32f, -0.05f, 0.95f, -0.75f, 1f), new(0.6f, -0.24f, -0.34f, 0f, 0.95f, -0.7f, 1f), new(1f, 0f, 0f, 0f),
    ];

    /// <summary>A star's toss: a flick out from where it is held, then down for the next and up with it.</summary>
    private static readonly Hands[] Toss =
    [
        new(0f, 0f, 0f, 0f), new(0.14f, -0.05f, 0.01f, -0.16f, 0.1f, -0.04f), new(0.3f, -0.05f, -0.05f, -0.14f, 0.1f, -0.1f), new(0.55f, 0.02f, -0.3f, 0f, 0f, -0.1f), new(1f, 0f, 0f, 0f),
    ];

    private float _block;

    /// <summary>Moves a sword from where it rests to where its stroke, or its block, has it.</summary>
    private void PlaceSword(PlayerWeapons weapons, ref Vector3 place, ref float yaw, ref float pitch, ref float roll)
    {
        place += new Vector3(-BlockAcross, BlockLift, 0f) * _block;
        roll += BlockRoll * _block;
        if (weapons.Phase == WeaponPhase.WindingUp)
        {
            float raised = MathHelper.Clamp((weapons.PhaseSeconds - DrawBackAfter) / (PlayerWeapons.HeavyHoldSeconds - DrawBackAfter), 0f, 1f);
            Apply(Between(default, DrawnBack, raised), ref place, ref yaw, ref pitch, ref roll);
        }
        else if (weapons.Phase == WeaponPhase.Striking)
        {
            Apply(Through(weapons.StrikeIsHeavy ? Heavy : Slashes[weapons.Swing % Slashes.Length], weapons.PhaseProgress), ref place, ref yaw, ref pitch, ref roll);
        }
    }

    private static void Apply(in Hands hands, ref Vector3 place, ref float yaw, ref float pitch, ref float roll)
    {
        place += new Vector3(hands.Right, hands.Up, hands.Back);
        yaw += hands.Yaw;
        pitch += hands.Pitch;
        roll += hands.Roll;
    }

    /// <summary>Where a stroke has the hands when it is this far through.</summary>
    private static Hands Through(Hands[] stroke, float progress)
    {
        for (int i = 1; i < stroke.Length; i++)
        {
            if (progress <= stroke[i].At)
            {
                return Between(stroke[i - 1], stroke[i], (progress - stroke[i - 1].At) / (stroke[i].At - stroke[i - 1].At));
            }
        }

        return stroke[^1];
    }

    private static Hands Between(in Hands a, in Hands b, float share)
    {
        float t = MathHelper.Clamp(share, 0f, 1f);
        t = t * t * (3f - 2f * t);
        return new Hands(
            0f, MathHelper.Lerp(a.Right, b.Right, t), MathHelper.Lerp(a.Up, b.Up, t), MathHelper.Lerp(a.Back, b.Back, t),
            MathHelper.Lerp(a.Yaw, b.Yaw, t), MathHelper.Lerp(a.Pitch, b.Pitch, t), MathHelper.Lerp(a.Roll, b.Roll, t));
    }
}
