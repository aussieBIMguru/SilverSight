using System.Numerics;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// FORTRESS (R55): the faults of the picture that can be found without one. Gavin, 30 Dec 2026: "when i went into the power room on terraces
/// it glitched out, lookd like wall clips", and "occasionally walls clip when em lighting is on, backfaces flicker".
/// </summary>
public sealed class FortressPictureTests
{
    private static readonly LevelDef Def = Fortress.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    /// <summary>What is built round a room to be seen from outside must not stand in it: it is drawn whenever the sky is in view, which is whenever the door is open.</summary>
    [Fact]
    public void NothingOutside_StandsInsideARoom()
    {
        List<string> found = [];
        foreach (PropDef prop in Def.Props.Where(prop => prop.Scenery && World.Rooms[World.RoomIndex(prop.Room)].Def.OpenSky))
        {
            foreach (Room room in World.Rooms.Where(room => !room.Def.OpenSky && Overlap(prop, room) > 0.02f))
            {
                found.Add($"{prop.Id} ({prop.Texture}) stands in {room.Def.Id}");
            }
        }

        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    /// <summary>How far a box reaches into a room, in metres: the least of the three ways.</summary>
    private static float Overlap(PropDef prop, Room room)
    {
        static float Along(float a0, float a1, float b0, float b1) => MathF.Min(a1, b1) - MathF.Max(a0, b0);
        return MathF.Min(Along(prop.Min.X, prop.Max.X, room.BoundsMin.X, room.BoundsMax.X), MathF.Min(Along(prop.Min.Z, prop.Max.Z, room.BoundsMin.Y, room.BoundsMax.Y), Along(prop.Min.Y, prop.Max.Y, room.FloorMin, room.Def.CeilingY)));
    }

    /// <summary>
    /// Whether nobody can see a face, at the middle of the part of it in question: another box stands right in front of it, or it is
    /// indoors and turned to the wall. Things stand against walls and on each other everywhere, and that is no fault.
    /// </summary>
    private static bool IsHidden(string id, int axis, bool up, float at, Vector2 middle)
    {
        const float near = 0.06f;
        Vector3 point = default;
        point[axis] = at + (up ? near : -near);
        point[(axis + 1) % 3] = middle.X;
        point[(axis + 2) % 3] = middle.Y;
        if (axis == 1 && !up)
        {
            return true;
        }

        PropDef own = Def.Props.First(prop => prop.Id == id);
        Room room = World.Rooms[World.RoomIndex(own.Room)];
        Vector3 behind = point;
        behind[axis] += (up ? -1f : 1f) * 0.1f;
        bool Within(Vector3 p) => p.X > room.BoundsMin.X && p.X < room.BoundsMax.X && p.Z > room.BoundsMin.Y && p.Z < room.BoundsMax.Y;
        return (!Within(point) && (!room.Def.OpenSky || Within(behind)))
            || Def.Props.Any(prop => prop.Id != id && prop.YawDegrees == 0f
                && point.X > prop.Min.X && point.X < prop.Max.X && point.Y > prop.Min.Y && point.Y < prop.Max.Y && point.Z > prop.Min.Z && point.Z < prop.Max.Z);
    }

    /// <summary>Two faces in one place, facing one way, flicker as the eye moves: neither is in front.</summary>
    [Fact]
    public void NoTwoFaces_AreInTheSamePlace()
    {
        List<(string Id, int Axis, bool Up, float At, Vector2 Min, Vector2 Max, string Texture, Vector3 Low, Vector3 High)> faces = [];
        void Box(string id, Vector3 min, Vector3 max, string texture, bool inwards)
        {
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                faces.Add((id, axis, inwards, min[axis], new Vector2(min[u], min[v]), new Vector2(max[u], max[v]), texture, min, max));
                faces.Add((id, axis, !inwards, max[axis], new Vector2(min[u], min[v]), new Vector2(max[u], max[v]), texture, min, max));
            }
        }

        foreach (Room room in World.Rooms)
        {
            Box(room.Def.Id, new Vector3(room.BoundsMin.X, room.FloorMin, room.BoundsMin.Y), new Vector3(room.BoundsMax.X, room.Def.CeilingY, room.BoundsMax.Y), string.Empty, inwards: true);
        }

        int rooms = faces.Count;
        foreach (PropDef prop in Def.Props.Where(prop => prop.YawDegrees == 0f && !prop.Id.StartsWith("far.", StringComparison.Ordinal)))
        {
            Box(prop.Id, prop.Min, prop.Max, prop.Texture, inwards: false);
        }

        List<string> found = [];
        for (int i = rooms; i < faces.Count; i++)
        {
            for (int j = 0; j < i; j++)
            {
                (string id, int axis, bool up, float at, Vector2 min, Vector2 max, string texture, _, _) = faces[i];
                (string other, int axis2, bool up2, float at2, Vector2 min2, Vector2 max2, string texture2, _, _) = faces[j];
                if (axis != axis2 || up != up2 || id == other || MathF.Abs(at - at2) > 0.002f || texture == texture2)
                {
                    continue;
                }

                Vector2 shared = Vector2.Min(max, max2) - Vector2.Max(min, min2);
                if (shared.X > 0.03f && shared.Y > 0.03f && !IsHidden(id, axis, up, at, Vector2.Max(min, min2) + shared / 2f))
                {
                    found.Add($"{id} ({texture}) and {other} ({texture2}): {"XYZ"[axis]} = {at:0.00}, {shared.X:0.0} by {shared.Y:0.0} m");
                }
            }
        }

        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    /// <summary>Whatever can be seen is in a room that is drawn: from anywhere, whichever way, with the doors open.</summary>
    [Fact]
    public void WhateverIsSeen_IsDrawn()
    {
        LevelState state = new(World);
        Array.Fill(state.DoorOpen, 1f);
        PortalView view = new();
        Random random = new(5);
        List<string> found = [];
        foreach (Room room in World.Rooms)
        {
            for (int i = 0; i < 24; i++)
            {
                Vector2 at = Vector2.Lerp(room.BoundsMin + new Vector2(0.02f), room.BoundsMax - new Vector2(0.02f), 0f) + (room.BoundsMax - room.BoundsMin - new Vector2(0.04f)) * new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                Vector3 eye = new(at.X, room.FloorMin + 1.7f, at.Y);
                float yaw = (float)random.NextDouble() * MathF.Tau, pitch = ((float)random.NextDouble() - 0.5f) * 1.2f;
                Vector3 ahead = Vector3.Normalize(new Vector3(-MathF.Sin(yaw), MathF.Tan(pitch), -MathF.Cos(yaw)));
                Matrix4x4 camera = Matrix4x4.CreateLookAt(eye, eye + ahead, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, 16f / 9f, 0.05f, 400f);
                view.Flood(World, state, eye, room.Index, camera);
                Vector3 right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)), up = Vector3.Cross(right, ahead);
                for (int ray = 0; ray < 60; ray++)
                {
                    Vector3 way = Vector3.Normalize(ahead + right * (((float)random.NextDouble() - 0.5f) * 2f) + up * (((float)random.NextDouble() - 0.5f) * 1.1f));
                    if (World.RayCast(state, eye, way, 90f, room.Index, out RayHit hit, sight: true) && !view.IsVisible(hit.Room))
                    {
                        found.Add($"from {room.Def.Id} at {eye}, {World.Rooms[hit.Room].Def.Id} is seen at {hit.Distance:0.0} m and not drawn");
                        break;
                    }
                }
            }
        }

        Assert.True(found.Count == 0, string.Join("\n", found));
    }
}
