using System.Reflection;
using SilverSight.Game.Rendering;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>Every door of every level, shot at from both sides: the hole is the door's, or belongs to something that stands in front of it and stays there.</summary>
public sealed class DoorMarkSweepTests
{
    [Fact]
    public void ARoundAtAShutDoor_IsStoppedByTheDoor()
    {
        int struck = 0;
        List<string> astray = [];
        foreach (Type type in typeof(HalcyonRig).Assembly.GetTypes().Where(type => type.Namespace == typeof(HalcyonRig).Namespace).OrderBy(type => type.Name, StringComparer.Ordinal))
        {
            if (type.GetMethod("Build", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes) is not MethodInfo build || build.ReturnType != typeof(LevelDef))
            {
                continue;
            }

            Level level = Level.Build((LevelDef)build.Invoke(null, null)!);
            LevelState state = new(level);
            Array.Clear(state.DoorOpen);
            for (int door = 0; door < level.Doors.Count; door++)
            {
                Portal portal = level.Portals[level.Doors[door]];
                float height = DoorView.LeafHeight(portal);
                foreach ((int room, int edge) in new[] { (portal.RoomA, portal.EdgeA), (portal.RoomB, portal.EdgeB) })
                {
                    N.Vector2 inward = level.Rooms[room].Edges[edge].InwardNormal;
                    foreach (float across in (float[])[0.05f, 0.25f, 0.5f, 0.75f, 0.95f])
                    {
                        foreach (float up in (float[])[0.1f, 0.5f, 0.9f])
                        {
                            N.Vector2 plan = N.Vector2.Lerp(portal.A, portal.B, across);
                            float y = portal.Sill + height * up;
                            if (DoorRules.ThroughWindow(portal, (across - 0.5f) * N.Vector2.Distance(portal.A, portal.B), y))
                            {
                                continue;
                            }

                            // From just inside this side of it, straight at it.
                            const float back = 0.1f;
                            N.Vector3 from = new(plan.X + inward.X * back, y, plan.Y + inward.Y * back);
                            bool hit = level.RayCast(state, from, new N.Vector3(-inward.X, 0f, -inward.Y), 1f, room, out RayHit at);
                            struck++;
                            if (!hit || at.Kind != RayHitKind.Door || at.Index != door)
                            {
                                string what = !hit ? "nothing" : at.Kind == RayHitKind.Prop ? $"prop {level.Props[at.Index].Def.Id}" : at.Kind.ToString();
                                astray.Add($"{type.Name} {level.Rooms[portal.RoomA].Def.Id}>{level.Rooms[portal.RoomB].Def.Id} {portal.Def.Door!.Kind} {portal.Def.Door!.Texture} ({across},{up}): {what}");
                            }
                        }
                    }
                }
            }
        }

        Assert.True(struck > 1000, $"{struck}");
        Assert.True(astray.Count == 0, $"{astray.Count} of {struck}\n" + string.Join('\n', astray.Take(60)));
    }
}
