using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Bodies;
using N = System.Numerics;

namespace SilverSight.Game.Screens;

// The spy (R14, screen 2): we are the ones watching. A long lens across a street at night, cold film, snow,
// one lamp, a long wall; a figure in a long coat walks in, stops, turns to us and fires at the lens. The
// figure is the game's own skeleton playing the game's own walk, drawn flat black a part at a time; the
// camera pans late, zooms, and freezes for a moment at each shutter click.
//
// Hard rule (Gavin's spec): no view down a gun barrel, no white dot crossing the screen, no blood running
// down, no dinner-jacket outline, no spy-theme music.
public static partial class PaperScreens
{
    /// <summary>When the shutter clicks, and how long each click freezes the picture.</summary>
    public static IReadOnlyList<float> SpyClicks { get; } = [1.5f, 3f, 4.2f];

    /// <inheritdoc cref="SpyClicks"/>
    public const float SpyFreezeSeconds = 0.15f;

    /// <summary>The spy's beats, in seconds: stopping, the zoom, the turn, the gun coming up, the shot, and black.</summary>
    public const float SpyStops = 4.2f;

    /// <inheritdoc cref="SpyStops"/>
    public const float SpyZooms = 4.5f;

    /// <inheritdoc cref="SpyStops"/>
    public const float SpyTurns = 5.2f;

    /// <inheritdoc cref="SpyStops"/>
    public const float SpyAims = 5.6f;

    /// <inheritdoc cref="SpyStops"/>
    public const float SpyFires = 6.2f;

    /// <inheritdoc cref="SpyStops"/>
    public const float SpyBlack = 6.35f;

    /// <summary>How far the figure walks, in metres, and how many pixels a metre is before the zoom, and how far the zoom goes.</summary>
    private const float SpyWalkMetres = 6.5f;

    private const float SpyPixelsPerMetre = 26f;
    private const float SpyZoom = 1.7f;

    /// <summary>Where on the body the lens ends up looking: chest height, in metres.</summary>
    private const float SpyLookHeight = 1.32f;

    private static readonly Skeleton SpyBody = Skeleton.For(BodyBuild.Man, SkirtLength.Knee);
    private static readonly PoseClip SpyWalk = Poses.Find("walk");
    private static readonly Pose SpyPose = new(), SpyFrom = new();
    private static readonly N.Matrix4x4[] SpyParts = new N.Matrix4x4[Skeleton.PartCount];
    private static readonly Vector2[] SpyCorners = new Vector2[8];
    private static readonly Color SpyBlackInk = new(5, 6, 8);

    /// <summary>
    /// The picture's own time at a moment of the sequence: the same, except that it stands still for a
    /// moment after each click. Also gives how many frames have been taken. Pure, so it is tested.
    /// </summary>
    public static float SpyFilmTime(float clock, out int frames, out bool frozen)
    {
        float time = clock;
        frames = 0;
        frozen = false;
        foreach (float click in SpyClicks)
        {
            if (clock >= click)
            {
                frames++;
                if (clock < click + SpyFreezeSeconds)
                {
                    time = click;
                    frozen = true;
                }
            }
        }

        return time;
    }

    private static float Smooth(float from, float to, float value)
    {
        float share = Math.Clamp((value - from) / (to - from), 0f, 1f);
        return share * share * (3f - 2f * share);
    }

    private static void DrawSpy(HudCanvas canvas, float clock)
    {
        int width = canvas.Width, height = canvas.Height;
        Vector2 ring = TitleRing(canvas);
        if (clock >= SpyBlack)
        {
            // After the shot: black, the cracks and the ring, exactly where the title will find them.
            canvas.Rect(0, 0, width, height, new Color(4, 4, 5));
            DrawLens(canvas, ring, LensRadius, cracked: true, 1f);
            return;
        }

        float time = SpyFilmTime(clock, out int frames, out bool frozen);

        // Where he is, and where the lens is looking: it starts ahead of him and comes back to meet him,
        // a little late, then pushes in.
        float figureX = -SpyWalkMetres * (1f - MathF.Min(time, SpyStops) / SpyStops);
        float lookX = 2.5f * (1f - Smooth(0.3f, SpyStops + 0.4f, time));
        float scale = SpyPixelsPerMetre * (1f + (SpyZoom - 1f) * Smooth(SpyZooms, SpyZooms + 0.6f, time));
        Vector2 At(float x, float y) => new(ring.X + (x - lookX) * scale, ring.Y + (SpyLookHeight - y) * scale);

        // The street. Sky, the wall with its pours and stains, the kerb, the snow.
        canvas.Rect(0, 0, width, height, new Color(16, 20, 28));
        int wallTop = (int)At(0f, 4.6f).Y, ground = (int)At(0f, 0f).Y;
        canvas.Rect(0, wallTop, width, ground - wallTop, new Color(50, 58, 72));
        canvas.Rect(0, wallTop, width, 2, new Color(70, 80, 96));
        for (int joint = -12; joint <= 12; joint++)
        {
            int x = (int)At(joint * 2.4f, 0f).X;
            canvas.Rect(x, wallTop, 1, ground - wallTop, new Color(40, 46, 58));
            canvas.Rect(x + 1, wallTop + (joint * 37 % 23 + 23) % 23 + 8, (int)(scale * 0.5f), (int)(scale * 0.9f), new Color(44, 51, 64));
        }

        canvas.Rect(0, (int)At(0f, 2.3f).Y, width, 1, new Color(42, 48, 60));

        // The lamp: its pool on the wall first, so he is black against something lit.
        Vector2 lamp = At(1.6f, 3.7f);
        for (int glow = 6; glow >= 1; glow--)
        {
            canvas.Disc(lamp + new Vector2(0f, scale * 1.1f), scale * 0.75f * glow, new Color(150, 168, 196) * 0.07f);
        }

        canvas.Rect(0, ground, width, height - ground, new Color(104, 116, 134));
        canvas.Rect(0, ground, width, 2, new Color(132, 144, 162));
        canvas.Rect(0, ground + (int)(scale * 0.45f), width, 1, new Color(84, 96, 114));

        // His footprints behind him.
        for (float step = -SpyWalkMetres; step < figureX - 0.3f; step += 0.72f)
        {
            Vector2 print = At(step, 0f);
            canvas.Rect((int)print.X, (int)print.Y + 3 + ((int)(step * 10f) & 1) * 2, Math.Max(2, (int)(scale * 0.2f)), 1, new Color(78, 90, 108));
        }

        DrawSpyFigure(canvas, time, figureX, scale, At, out Vector2 hand);

        // The lamp's post and head, in front of the wall and behind nothing.
        Vector2 foot = At(1.6f, 0f);
        canvas.Rect((int)lamp.X - 1, (int)lamp.Y, Math.Max(2, (int)(scale * 0.08f)), (int)(foot.Y - lamp.Y), new Color(10, 12, 16));
        canvas.Rect((int)lamp.X - (int)(scale * 0.25f), (int)lamp.Y - 2, (int)(scale * 0.5f), 3, new Color(10, 12, 16));
        canvas.Rect((int)lamp.X - (int)(scale * 0.18f), (int)lamp.Y + 1, (int)(scale * 0.36f), 2, new Color(214, 226, 240));

        // Snow falling across it all, and the film's grain. The grain holds still while the picture does.
        for (int flake = 0; flake < 60; flake++)
        {
            float seedX = flake * 0.618f % 1f, seedY = flake * 0.371f % 1f;
            int x = (int)((seedX * width + time * (6f + flake % 4 * 3f) + MathF.Sin(time * 1.3f + flake) * 4f) % width);
            int y = (int)((seedY * height + time * (24f + flake % 5 * 7f)) % height);
            canvas.Rect(x, y, flake % 7 == 0 ? 2 : 1, 1, new Color(206, 216, 230) * (0.45f + flake % 3 * 0.2f));
        }

        uint grain = (uint)(time * 24f) * 2654435761u + 12345u;
        for (int speck = 0; speck < 90; speck++)
        {
            grain = grain * 1664525u + 1013904223u;
            canvas.Rect((int)((grain >> 8) % (uint)width), (int)((grain >> 18) % (uint)height), 1, 1, (speck & 1) == 0 ? Color.White * 0.1f : Color.Black * 0.18f);
        }

        // A long lens darkens towards its corners.
        for (int edge = 0; edge < 4; edge++)
        {
            int inset = edge * 9;
            canvas.Rect(0, inset, width, 9, Color.Black * (0.2f - edge * 0.05f));
            canvas.Rect(0, height - inset - 9, width, 9, Color.Black * (0.2f - edge * 0.05f));
            canvas.Rect(inset, 0, 9, height, Color.Black * (0.16f - edge * 0.04f));
            canvas.Rect(width - inset - 9, 0, 9, height, Color.Black * (0.16f - edge * 0.04f));
        }

        // The shot: a flash at his hands, and the whole picture goes white.
        if (clock >= SpyFires)
        {
            canvas.Disc(hand, 9f, Color.White);
            canvas.TurnedRect(hand, new Vector2(34f, 3f), 0.5f, Color.White);
            canvas.TurnedRect(hand, new Vector2(34f, 3f), -0.9f, Color.White);
            canvas.Rect(0, 0, width, height, Color.White * (Math.Clamp((clock - SpyFires) / (SpyBlack - SpyFires), 0f, 1f) * (Calm ? 0.25f : 1f)));
        }

        // The viewfinder: the ring with its one line, the frame counter, and the shutter's blink.
        DrawLens(canvas, ring, LensRadius, cracked: false, 0.75f);
        int left = Left(canvas);
        canvas.Typed($"FR {frames + 1:0000}", left + ReadWidth - 64, height - 16, frozen ? Color.White : new Color(170, 182, 196));
        canvas.Typed("LENS 400", left + 10, height - 16, new Color(130, 142, 158));
        if (frozen && !Calm)
        {
            canvas.Rect(0, 0, width, 4, Color.White * 0.75f);
            canvas.Rect(0, height - 4, width, 4, Color.White * 0.75f);
            canvas.Rect(0, 0, width, height, Color.White * 0.06f);
        }
    }

    /// <summary>
    /// The figure, flat black: the skeleton posed by the walk, then standing, then turned to us with the
    /// pistol up in both hands, each of its blocks filled as a shape. A hat's brim and the coat's skirts
    /// give the outline.
    /// </summary>
    private static void DrawSpyFigure(HudCanvas canvas, float time, float figureX, float scale, Func<float, float, Vector2> at, out Vector2 hand)
    {
        // What he is doing: walking; then still; then, turned, bringing the gun up.
        SpyWalk.Sample(time, SpyPose);
        if (time >= SpyStops)
        {
            SpyFrom.CopyFrom(SpyPose);
            Pose.Blend(SpyFrom, Poses.Stand, Smooth(SpyStops, SpyStops + 0.3f, time), SpyPose);
        }

        if (time >= SpyAims)
        {
            SpyFrom.CopyFrom(SpyPose);
            Pose.Blend(SpyFrom, Poses.Aim, Smooth(SpyAims, SpyAims + 0.25f, time), SpyPose);
        }

        // Side on while he walks (to our right); then round to face us.
        float yaw = -MathF.PI / 2f - MathF.PI / 2f * Smooth(SpyTurns, SpyTurns + 0.3f, time);
        N.Matrix4x4 root = N.Matrix4x4.CreateRotationY(yaw) * N.Matrix4x4.CreateTranslation(figureX, 0f, 0f);
        SpyPose.PlaceParts(SpyBody, root, SpyParts);

        for (int part = 0; part < Skeleton.PartCount; part++)
        {
            Bone bone = SpyBody.Bones[part];
            if (bone.BoxMin == bone.BoxMax)
            {
                continue;
            }

            // The coat is cut fuller than the body under it, and the hat has a brim.
            N.Vector3 low = bone.BoxMin, high = bone.BoxMax;
            float grow = (BodyPart)part switch { BodyPart.Torso => 0.035f, BodyPart.Skirt => 0.05f, BodyPart.UpperArmLeft or BodyPart.UpperArmRight => 0.015f, _ => 0f };
            low -= new N.Vector3(grow, 0f, grow);
            high += new N.Vector3(grow, 0f, grow);
            FillBlock(canvas, low, high, SpyParts[part], at);
            if ((BodyPart)part == BodyPart.Hat)
            {
                FillBlock(canvas, new N.Vector3(low.X - 0.07f, low.Y, low.Z - 0.07f), new N.Vector3(high.X + 0.07f, low.Y + 0.025f, high.Z + 0.07f), SpyParts[part], at);
            }
        }

        // A collar turned up behind the head.
        Bone torso = SpyBody[BodyPart.Torso];
        FillBlock(canvas, new N.Vector3(torso.BoxMin.X * 0.6f, torso.BoxMax.Y - 0.02f, 0.02f), new N.Vector3(torso.BoxMax.X * 0.6f, torso.BoxMax.Y + 0.09f, torso.BoxMax.Z + 0.03f), SpyParts[(int)BodyPart.Torso], at);

        N.Vector3 grip = N.Vector3.Transform(new N.Vector3(0f, SpyBody[BodyPart.HandRight].BoxMin.Y, 0f), SpyParts[(int)BodyPart.HandRight]);
        hand = at(grip.X, grip.Y);
        if (time >= SpyAims + 0.1f)
        {
            // The pistol, end on: a small dark block in his hands. Nothing of its barrel is seen.
            canvas.Rect((int)hand.X - 2, (int)hand.Y - 3, 5, 6, SpyBlackInk);
        }
    }

    private static void FillBlock(HudCanvas canvas, N.Vector3 low, N.Vector3 high, in N.Matrix4x4 place, Func<float, float, Vector2> at)
    {
        for (int corner = 0; corner < 8; corner++)
        {
            N.Vector3 local = new((corner & 1) == 0 ? low.X : high.X, (corner & 2) == 0 ? low.Y : high.Y, (corner & 4) == 0 ? low.Z : high.Z);
            N.Vector3 world = N.Vector3.Transform(local, place);
            SpyCorners[corner] = at(world.X, world.Y);
        }

        canvas.FillHull(SpyCorners, SpyBlackInk);
    }
}