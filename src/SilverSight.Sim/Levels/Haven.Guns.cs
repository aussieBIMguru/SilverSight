using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The guns on the front of the three blast doors: one each side, and on the hardest clearance one over the top. Each door's lie still
// until the door before it is open.
public static partial class Haven
{
    /// <summary>What a round from one does. First guess: at 1.6 they did the bots more harm than all the men together.</summary>
    public const float GunDamage = 0.8f;

    private const float NestHalf = 0.6f, NestUp = 1.5f, NestOver = 4.1f, NestOut = 0.42f, NestBack = 1f;

    /// <summary>The guns of a door, 1 to 3.</summary>
    public static string[] GunsOf(int door) => [$"gun.{door}.a", $"gun.{door}.b", $"gun.{door}.over"];

    private static DroneGunDef[] BuildGuns(LevelBuilder b)
    {
        List<DroneGunDef> guns = [];

        // Into the room from each door's wall, and where along the wall its guns are.
        (Vector2 Into, float Yaw, float A, float B, string? Wakes)[] doors = [(-Vector2.UnitX, FaceWest, 3.4f, 10.5f, Freed), (-Vector2.UnitY, FaceNorth, -3.4f, -10.5f, DoorOne), (Vector2.UnitX, FaceEast, -2.8f, -10.4f, DoorTwo)];
        for (int i = 0; i < doors.Length; i++)
        {
            (Vector2 into, float yaw, float a, float c, string? wakes) = doors[i];
            Vector2 along = new(MathF.Abs(into.Y), MathF.Abs(into.X));
            float middle = i == 0 ? BlastDoors[0].Y : i == 1 ? BlastDoors[1].X : BlastDoors[2].Y;
            (float At, float Up, string From)[] nests = [(a, NestUp, FromAgent), (c, NestUp, FromAgent), (middle, NestOver, FromCovert)];
            for (int j = 0; j < nests.Length; j++)
            {
                (float at, float up, string from) = nests[j];
                string id = GunsOf(i + 1)[j], panel = id + ".panel";
                Vector2 face = along * at - into * In;
                Vector3 pivot = new(face.X + into.X * NestOut, Bottom + up, face.Y + into.Y * NestOut);
                void Square(string name, float half, float near, float far, string texture, bool staged)
                {
                    Vector2 p = face - along * half + into * near, q = face + along * half + into * far;
                    Vector3 min = new(MathF.Min(p.X, q.X), Bottom + up - half, MathF.Min(p.Y, q.Y)), max = new(MathF.Max(p.X, q.X), Bottom + up + half, MathF.Max(p.Y, q.Y));
                    if (staged)
                    {
                        b.Staged(name, Well, min, max, texture, 1.3f);
                    }
                    else
                    {
                        b.Scenery(name, Well, min, max, texture, 1.3f);
                    }
                }

                Square(panel + ".hole", NestHalf, 0.004f, 0.012f, "gun_black", staged: false);
                Square(panel, NestHalf + 0.04f, 0.014f, 0.05f, "metal_panel", staged: true);
                guns.Add(new DroneGunDef(id, Well, pivot)
                {
                    Panel = panel, From = from, WakesAfter = wakes, Damage = up == NestOver ? GunDamage * 0.5f : GunDamage, RangeMetres = 24f, ArcDegrees = 88f, RestYawDegrees = yaw,
                    HiddenBy = new Vector3(-into.X * NestBack, 0f, -into.Y * NestBack), PanelTravel = up == NestOver ? new Vector3(0f, NestHalf * 2f + 0.1f, 0f) : new Vector3(0f, -(NestHalf * 2f + 0.1f), 0f),
                });
            }
        }

        return [.. guns];
    }
}
