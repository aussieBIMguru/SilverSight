using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Bodies;
using N = System.Numerics;

namespace SilverSight.Game.Screens;

/// <summary>
/// Draws the closing credits' reel (R37): flat cut-out shapes in one or two inks, with each credit set in
/// or along the shapes of its scene. It is black and white until the missiles go, and red, orange and
/// yellow come in with them. It draws what <see cref="CreditsReel"/> says is on at a beat, so any moment
/// can be drawn on its own, and it decides nothing.
/// </summary>
/// <remarks>
/// The hard rules of the opening's spy hold here too: no view down a gun barrel, no white dot crossing the
/// screen, no blood running down, no dinner-jacket outline. This file is the kit; the scenes are in
/// <c>ReelPainter.Mono.cs</c> and <c>ReelPainter.Colour.cs</c>, and Act Two's in <c>ReelPainter.Ice.cs</c> and <c>ReelPainter.Fire.cs</c>.
/// </remarks>
internal static partial class ReelPainter
{
    private static readonly Color Black = new(8, 8, 10), White = new(240, 236, 226), Grey = new(168, 164, 156);
    private static readonly Color Red = new(206, 34, 28), Orange = new(240, 112, 24), Yellow = new(252, 204, 60);
    private static readonly Color Ember = new(104, 14, 16), Soot = new(44, 10, 12);

    private static readonly Skeleton Coat = Skeleton.For(BodyBuild.Man, SkirtLength.Knee);
    private static readonly Pose Posed = new();
    private static readonly N.Matrix4x4[] Parts = new N.Matrix4x4[Skeleton.PartCount];
    private static readonly Vector2[] Corners = new Vector2[8];

    // One string to a letter, so that letters can be placed one at a time without making any.
    private static readonly string[] Letters = [.. Enumerable.Range(0, 128).Select(code => ((char)code).ToString())];

    /// <summary>Draws a part of the reel at a beat of it.</summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="part">The part.</param>
    /// <param name="beats">Beats into it.</param>
    /// <param name="calm">True to leave out the whole-screen flashes and the shaking.</param>
    public static void Draw(HudCanvas canvas, ReelPart part, float beats, bool calm)
    {
        switch (part.Scene)
        {
            case ReelScene.Mark: DrawMark(canvas, part, beats); break;
            case ReelScene.Duel: DrawDuel(canvas, part, beats, calm); break;
            case ReelScene.Sparrows: DrawSparrows(canvas, part, beats); break;
            case ReelScene.Halves: DrawHalves(canvas, part, beats); break;
            case ReelScene.Devices: DrawDevices(canvas, part, beats); break;
            case ReelScene.Missiles: DrawMissiles(canvas, part, beats, calm); break;
            case ReelScene.Money: DrawMoney(canvas, part, beats, calm); break;
            case ReelScene.Volcano: DrawVolcano(canvas, part, beats, calm); break;
            case ReelScene.Everything: DrawEverything(canvas, part, beats); break;
            case ReelScene.Homage: DrawHomage(canvas, part, beats); break;
            case ReelScene.Frost: DrawFrost(canvas, part, beats); break;
            case ReelScene.TwoBirds: DrawTwoBirds(canvas, part, beats); break;
            case ReelScene.Cards: DrawCards(canvas, part, beats); break;
            case ReelScene.Chairs: DrawChairs(canvas, part, beats); break;
            case ReelScene.Holiday: DrawHoliday(canvas, part, beats); break;
            case ReelScene.Prison: DrawPrison(canvas, part, beats); break;
            case ReelScene.Clouds: DrawClouds(canvas, part, beats); break;
            case ReelScene.Blast: DrawBlast(canvas, part, beats, calm); break;
            case ReelScene.Together: DrawTogether(canvas, part, beats); break;
            case ReelScene.Dawn: DrawDawn(canvas, part, beats); break;
        }
    }

    /// <summary>0 to 1, fast at first and settling: how everything in the reel arrives.</summary>
    private static float Arrive(float share)
    {
        float left = 1f - Math.Clamp(share, 0f, 1f);
        return 1f - left * left * left;
    }

    /// <summary>Beats, moving in jerks: most of each beat's movement is in its first third.</summary>
    private static float Stepping(float beats) => MathF.Floor(beats) + Arrive((beats - MathF.Floor(beats)) * 3f);

    /// <summary>1 on each beat, falling to 0 by the next.</summary>
    private static float Pulse(float beats) => 1f - (beats - MathF.Floor(beats));

    /// <summary>A number from 0 to 1 that is always the same for the same place in a crowd.</summary>
    private static float Scatter(int index, int salt)
    {
        uint mixed = (uint)(index * 374761393 + salt * 668265263);
        mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
        return ((mixed ^ (mixed >> 16)) & 0xFFFF) / 65535f;
    }

    private static void Fill(HudCanvas canvas, Color colour) => canvas.Rect(0, 0, canvas.Width, canvas.Height, colour);

    /// <summary>Bars of the next scene's colour closing across the last beat of this one, each a little behind the one above.</summary>
    private static void Sweep(HudCanvas canvas, ReelPart part, float beats, Color colour)
    {
        const int bars = 6;
        float share = beats - (part.Beats - 1f);
        if (share <= 0f)
        {
            return;
        }

        float deep = canvas.Height / (float)bars, lean = deep * 0.7f;
        for (int bar = 0; bar < bars; bar++)
        {
            float edge = Arrive((share * 1.7f - bar * 0.12f)) * (canvas.Width + lean), top = bar * deep;
            if (edge > 0f)
            {
                canvas.FillHull([new(-lean, top), new(edge, top), new(edge - lean, top + deep), new(-lean, top + deep)], colour);
            }
        }
    }

    /// <summary>
    /// A line of capitals, each upright but set higher or lower than the last, so that a line can climb a
    /// wire or a hillside and still be read at this size.
    /// </summary>
    private static void Line(HudCanvas canvas, string text, float x, float y, Color ink, int scale = 1, float climb = 0f)
    {
        for (int i = 0; i < text.Length; i++)
        {
            float along = i * PixelFont.Advance * scale;
            canvas.Typed(Letters[text[i] < 128 ? text[i] : '?'], (int)MathF.Round(x + along), (int)MathF.Round(y - along * climb), ink, scale: scale);
        }
    }

    /// <summary>A credit: what was done, small, and under it who did it, large. It slides in from one side as it lands.</summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="credit">The credit.</param>
    /// <param name="since">Beats it has been up.</param>
    /// <param name="at">Its top, at the edge or the middle it is set against.</param>
    /// <param name="set">0 set left of <paramref name="at"/>, 0.5 centred on it, 1 set right.</param>
    /// <param name="role">The small line's ink.</param>
    /// <param name="name">The large line's ink.</param>
    /// <param name="from">Where it slides in from, in pixels from its place.</param>
    /// <param name="climb">How much each line rises for each pixel along.</param>
    private static void Credit(HudCanvas canvas, ReelCredit credit, float since, Vector2 at, float set, Color role, Color name, Vector2 from, float climb = 0f)
    {
        Vector2 place = at + from * (1f - Arrive(since * 2.5f));
        float small = HudCanvas.TextWidth(credit.Role.Length), large = HudCanvas.TextWidth(credit.Name.Length, 2);

        // Both lines climb the same slope, so the shorter one starts on it further along, not level with the other.
        float smallAt = -small * set, largeAt = -large * set;
        Line(canvas, credit.Role, place.X + smallAt, place.Y - smallAt * climb, role, 1, climb);
        Line(canvas, credit.Name, place.X + largeAt, place.Y + 11f - largeAt * climb, name, 2, climb);
    }

    /// <summary>
    /// A figure in a long coat and a hat, in one ink: the game's own skeleton, a part at a time, as the
    /// opening's spy is.
    /// </summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="pose">How it stands.</param>
    /// <param name="feet">Where its feet are.</param>
    /// <param name="scale">Pixels to a metre.</param>
    /// <param name="facing">1 to the right, −1 to the left, 0 towards us.</param>
    /// <param name="ink">Its colour.</param>
    /// <param name="roll">How far the whole of it is turned about its feet, in radians.</param>
    /// <param name="armed">Whether there is a pistol in its hand.</param>
    /// <returns>The muzzle, or the hand if there is no pistol.</returns>
    private static Vector2 Figure(HudCanvas canvas, Pose pose, Vector2 feet, float scale, int facing, Color ink, float roll = 0f, bool armed = false)
    {
        float cos = MathF.Cos(roll) * scale, sin = MathF.Sin(roll) * scale;
        float yaw = facing == 0 ? MathF.PI : -MathF.PI / 2f * facing;
        pose.PlaceParts(Coat, N.Matrix4x4.CreateRotationY(yaw), Parts);
        for (int part = 0; part < Skeleton.PartCount; part++)
        {
            Bone bone = Coat.Bones[part];
            if (bone.BoxMin == bone.BoxMax)
            {
                continue;
            }

            // The coat is cut fuller than the body, and the hat has a brim.
            float grow = (BodyPart)part switch { BodyPart.Torso => 0.035f, BodyPart.Skirt => 0.05f, BodyPart.UpperArmLeft or BodyPart.UpperArmRight => 0.015f, _ => 0f };
            N.Vector3 low = bone.BoxMin - new N.Vector3(grow, 0f, grow), high = bone.BoxMax + new N.Vector3(grow, 0f, grow);
            Block(canvas, low, high, bone.TopScale, bone.BottomScale, Parts[part], feet, cos, sin, ink);
            if ((BodyPart)part == BodyPart.Hat)
            {
                Block(canvas, new N.Vector3(low.X - 0.08f, low.Y, low.Z - 0.08f), new N.Vector3(high.X + 0.08f, low.Y + 0.03f, high.Z + 0.08f), 1f, 1f, Parts[part], feet, cos, sin, ink);
            }
            else if ((BodyPart)part == BodyPart.Pelvis)
            {
                // The coat's belt: it closes the gap between the coat's top and its skirts.
                Block(canvas, new N.Vector3(low.X, 0.02f, low.Z - 0.02f), new N.Vector3(high.X, 0.2f, high.Z + 0.02f), 1f, 1f, Parts[part], feet, cos, sin, ink);
            }
            else if ((BodyPart)part == BodyPart.Torso)
            {
                // A collar, turned up round the neck.
                Block(canvas, new N.Vector3(-0.13f, high.Y - 0.03f, -0.1f), new N.Vector3(0.13f, high.Y + 0.09f, 0.15f), 0.9f, 1f, Parts[part], feet, cos, sin, ink);
            }
        }

        N.Vector3 hand = N.Vector3.Transform(new N.Vector3(0f, Coat[BodyPart.HandRight].BoxMin.Y, 0f), Parts[(int)BodyPart.HandRight]);
        if (!armed)
        {
            return Placed(hand.X, hand.Y, feet, cos, sin);
        }

        // A long pistol: a slide and a silencer, and the grip under them.
        float at = hand.X, height = hand.Y + 0.05f, way = facing == 0 ? 1 : facing;
        canvas.FillHull(
            [
                Placed(at - 0.06f * way, height - 0.035f, feet, cos, sin), Placed(at - 0.06f * way, height + 0.04f, feet, cos, sin),
                Placed(at + 0.42f * way, height + 0.035f, feet, cos, sin), Placed(at + 0.42f * way, height - 0.02f, feet, cos, sin),
            ],
            ink);
        return Placed(at + 0.44f * way, height, feet, cos, sin);
    }

    private static Vector2 Placed(float x, float y, Vector2 feet, float cos, float sin) => new(feet.X + x * cos + y * sin, feet.Y + x * sin - y * cos);

    /// <summary>One block of a figure, narrowed at its top and bottom ends as the game's own figures are.</summary>
    private static void Block(HudCanvas canvas, N.Vector3 low, N.Vector3 high, float top, float bottom, in N.Matrix4x4 place, Vector2 feet, float cos, float sin, Color ink)
    {
        for (int corner = 0; corner < 8; corner++)
        {
            float narrow = (corner & 2) == 0 ? bottom : top;
            N.Vector3 local = new(((corner & 1) == 0 ? low.X : high.X) * narrow, (corner & 2) == 0 ? low.Y : high.Y, ((corner & 4) == 0 ? low.Z : high.Z) * narrow);
            N.Vector3 world = N.Vector3.Transform(local, place);
            Corners[corner] = Placed(world.X, world.Y, feet, cos, sin);
        }

        canvas.FillHull(Corners, ink);
    }

    /// <summary>Half a disc: the side that is clockwise of an angle.</summary>
    private static void HalfDisc(HudCanvas canvas, Vector2 middle, float radius, float angle, Color ink)
    {
        const int points = 21;
        Span<Vector2> edge = stackalloc Vector2[points];
        for (int i = 0; i < points; i++)
        {
            float at = angle + MathF.PI * i / (points - 1);
            edge[i] = middle + new Vector2(MathF.Cos(at), MathF.Sin(at)) * radius;
        }

        canvas.FillHull(edge, ink);
    }

    /// <summary>A star of light at a muzzle or a blast: uneven points, turned a little by its number.</summary>
    private static void Burst(HudCanvas canvas, Vector2 middle, float radius, int number, Color ink)
    {
        const int points = 9;
        for (int i = 0; i < points; i++)
        {
            float angle = (i + number * 0.37f) * MathHelper.TwoPi / points, reach = radius * (0.6f + 0.7f * Scatter(i, number));
            Vector2 way = new(MathF.Cos(angle), MathF.Sin(angle)), across = new Vector2(-way.Y, way.X) * radius * 0.22f;
            canvas.FillHull([middle - across, middle + across, middle + way * reach], ink);
        }

        canvas.Disc(middle, radius * 0.42f, ink);
    }

    /// <summary>The Meridian's mark: a circle cut by one upright line. Only as much of the circle as <paramref name="drawn"/> says.</summary>
    private static void Mark(HudCanvas canvas, Vector2 middle, float radius, float thickness, Color ink, float drawn = 1f, float cut = 1f)
    {
        const int pieces = 72;
        int upTo = (int)(pieces * Math.Clamp(drawn, 0f, 1f));
        Vector2 last = middle - new Vector2(0f, radius);
        for (int i = 1; i <= upTo; i++)
        {
            float angle = i * MathHelper.TwoPi / pieces - MathF.PI / 2f;
            Vector2 next = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            canvas.Line(last, next, thickness, ink);
            last = next;
        }

        float reach = radius * 1.18f;
        if (cut > 0f)
        {
            canvas.Rect((int)(middle.X - thickness / 2f), (int)(middle.Y - reach), Math.Max(1, (int)thickness), (int)(reach * 2f * Math.Min(1f, cut)), ink);
        }
    }

    /// <summary>A sparrow on the wing, from the side.</summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="at">Its middle.</param>
    /// <param name="size">Half its length, in pixels.</param>
    /// <param name="flap">Where its wings are: 1 right up, −1 right down.</param>
    /// <param name="way">1 flying right, −1 left.</param>
    /// <param name="ink">Its colour.</param>
    private static void Bird(HudCanvas canvas, Vector2 at, float size, float flap, int way, Color ink)
    {
        Vector2 P(float x, float y) => new(at.X + x * size * way, at.Y + y * size);
        canvas.FillHull([P(0.98f, -0.02f), P(0.76f, -0.2f), P(0.5f, -0.24f), P(-0.1f, -0.2f), P(-0.7f, -0.04f), P(-0.1f, 0.2f), P(0.4f, 0.2f), P(0.76f, 0.08f)], ink);
        canvas.FillHull([P(0.8f, -0.08f), P(0.8f, 0.03f), P(1.14f, 0.02f)], ink);
        canvas.FillHull([P(-0.5f, -0.1f), P(-0.5f, 0.06f), P(-1.3f, 0.16f), P(-1.24f, -0.1f)], ink);

        // Two wings, the far one a little ahead and shorter, each a broad root and a swept tip.
        canvas.FillHull([P(0.42f, -0.12f), P(-0.32f, -0.08f), P(-0.62f, -1.24f * flap), P(-0.1f, -0.98f * flap)], ink);
        canvas.FillHull([P(0.56f, -0.12f), P(0.02f, -0.1f), P(0.18f, -1.06f * flap), P(0.5f, -0.74f * flap)], ink);
    }
}
