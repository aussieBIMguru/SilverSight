using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;

namespace SilverSight.Game.Scenes;

/// <summary>
/// R1's hard-coded room: a storeroom with crates and a doorway into a short, warmly lit corridor.
/// Each area is lit by its own lamps, baked into vertex colours. R2 replaces this with the room and portal format.
/// </summary>
/// <remarks>Axes: +Y up, metres. The room spans x −5..5, z −6..2; the corridor runs from the doorway to z −12.</remarks>
public sealed class RoomScene : IDisposable
{
    /// <summary>Where the camera starts: near the front wall, eye height, facing the doorway.</summary>
    public static readonly (System.Numerics.Vector3 Position, float Yaw, float Pitch) Spawn =
        (new System.Numerics.Vector3(1.2f, 1.6f, 1.2f), 0.12f, -0.08f);

    private const float FieldOfViewDegrees = 60f;
    private const float RoomHeight = 3.2f;
    private const float CorridorHeight = 2.6f;
    private const float DoorHalfWidth = 0.7f;
    private const float DoorHeight = 2.2f;
    private const float CorridorHalfWidth = 1f;
    private const float BackWallZ = -6f;
    private const float CorridorEndZ = -12f;

    // Lighting and fog are first guesses until seen in M2's bay.
    private static readonly Fog RoomFog = new(new Color(24, 28, 34), Start: 6f, End: 24f);
    private static readonly Color RoomAmbient = new(46, 50, 58);
    private static readonly Color CorridorAmbient = new(40, 34, 30);
    private static readonly Lamp[] RoomLamps =
    [
        new(new Vector3(-2.5f, 3.0f, -2f), new Color(220, 228, 236), Radius: 7.5f),
        new(new Vector3(2.5f, 3.0f, -2f), new Color(220, 228, 236), Radius: 7.5f),
    ];
    private static readonly Lamp[] CorridorLamps =
    [
        new(new Vector3(0f, 2.45f, -9f), new Color(255, 186, 112), Radius: 5.5f),
    ];

    private readonly GraphicsDevice _device;
    private readonly WorldEffect _world;
    private readonly List<(Texture2D Texture, Mesh Mesh)> _draws = [];
    private readonly List<Texture2D> _textures = [];

    /// <summary>Builds the room's meshes and textures.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="worldEffect">The world shader, loaded from content.</param>
    public RoomScene(GraphicsDevice device, Effect worldEffect)
    {
        _device = device;
        _world = new WorldEffect(worldEffect);

        Texture2D wall = MakeTexture(Textures.ConcreteWall);
        Texture2D floor = MakeTexture(Textures.FloorTiles);
        Texture2D ceiling = MakeTexture(Textures.CeilingPanels);
        Texture2D crate = MakeTexture(Textures.Crate);
        Texture2D glow = MakeTexture(Textures.LampGlow);

        BuildRoom(wall, floor, ceiling, crate);
        BuildCorridor(wall, floor, ceiling);
        BuildLampFittings(glow);
    }

    /// <summary>Triangles drawn per redraw, for the debug overlay.</summary>
    public int TriangleCount => _draws.Sum(draw => draw.Mesh.TriangleCount);

    /// <summary>Draws the scene into the low-res target.</summary>
    /// <param name="target">The low-res target.</param>
    /// <param name="view">The camera's view matrix.</param>
    /// <param name="look">Picture switches.</param>
    public void Draw(RetroTarget target, Matrix view, WorldLook look)
    {
        target.Begin(RoomFog.Colour);

        Matrix projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(FieldOfViewDegrees), target.Aspect, 0.05f, 100f);
        _world.SetCamera(view, projection);
        _world.SetFog(RoomFog);
        _world.SetLook(look);
        _world.SetWorld(Matrix.Identity);

        foreach ((Texture2D texture, Mesh mesh) in _draws)
        {
            _world.SetTexture(texture);
            _world.Draw(_device, mesh);
        }

        target.End();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach ((_, Mesh mesh) in _draws)
        {
            mesh.Dispose();
        }

        foreach (Texture2D texture in _textures)
        {
            texture.Dispose();
        }
    }

    private void BuildRoom(Texture2D wall, Texture2D floor, Texture2D ceiling, Texture2D crate)
    {
        const float left = -5f, right = 5f, front = 2f;

        MeshBuilder walls = Surface();
        WallZ(walls, front, left, right, 0f, RoomHeight, facingPlusZ: false);
        WallX(walls, left, BackWallZ, front, 0f, RoomHeight, facingPlusX: true);
        WallX(walls, right, BackWallZ, front, 0f, RoomHeight, facingPlusX: false);

        // The back wall, with the doorway cut out: left, right and the lintel above.
        WallZ(walls, BackWallZ, left, -DoorHalfWidth, 0f, RoomHeight, facingPlusZ: true);
        WallZ(walls, BackWallZ, DoorHalfWidth, right, 0f, RoomHeight, facingPlusZ: true);
        WallZ(walls, BackWallZ, -DoorHalfWidth, DoorHalfWidth, DoorHeight, RoomHeight, facingPlusZ: true);

        MeshBuilder floors = Surface();
        Floor(floors, left, right, BackWallZ, front, 0f);

        MeshBuilder ceilings = Surface();
        Ceiling(ceilings, left, right, BackWallZ, front, RoomHeight);

        // Crates: a stack in the back-left corner, two loose on the right.
        MeshBuilder crates = Surface();
        crates.AddBox(new Vector3(-4.6f, 0f, -5.6f), new Vector3(-3.6f, 1f, -4.6f), Color.White, metresPerRepeat: 1f);
        crates.AddBox(new Vector3(-4.45f, 1f, -5.45f), new Vector3(-3.65f, 1.8f, -4.65f), Color.White, metresPerRepeat: 0.8f);
        crates.AddBox(new Vector3(-3.4f, 0f, -5.5f), new Vector3(-2.4f, 1f, -4.5f), Color.White, metresPerRepeat: 1f);
        crates.AddBox(new Vector3(2.6f, 0f, -2.4f), new Vector3(3.6f, 1f, -1.4f), Color.White, metresPerRepeat: 1f);
        crates.AddBox(new Vector3(3.0f, 0f, -3.8f), new Vector3(3.7f, 0.7f, -3.1f), Color.White, metresPerRepeat: 0.7f);

        Bake(walls, wall, RoomAmbient, RoomLamps);
        Bake(floors, floor, RoomAmbient, RoomLamps);
        Bake(ceilings, ceiling, RoomAmbient, RoomLamps);
        Bake(crates, crate, RoomAmbient, RoomLamps);
    }

    private void BuildCorridor(Texture2D wall, Texture2D floor, Texture2D ceiling)
    {
        const float left = -CorridorHalfWidth, right = CorridorHalfWidth;

        MeshBuilder walls = Surface();
        WallX(walls, left, CorridorEndZ, BackWallZ, 0f, CorridorHeight, facingPlusX: true);
        WallX(walls, right, CorridorEndZ, BackWallZ, 0f, CorridorHeight, facingPlusX: false);
        WallZ(walls, CorridorEndZ, left, right, 0f, CorridorHeight, facingPlusZ: true);

        // The corridor side of the back wall, round the doorway.
        WallZ(walls, BackWallZ, left, -DoorHalfWidth, 0f, CorridorHeight, facingPlusZ: false);
        WallZ(walls, BackWallZ, DoorHalfWidth, right, 0f, CorridorHeight, facingPlusZ: false);
        WallZ(walls, BackWallZ, -DoorHalfWidth, DoorHalfWidth, DoorHeight, CorridorHeight, facingPlusZ: false);

        MeshBuilder floors = Surface();
        Floor(floors, left, right, CorridorEndZ, BackWallZ, 0f);

        MeshBuilder ceilings = Surface();
        Ceiling(ceilings, left, right, CorridorEndZ, BackWallZ, CorridorHeight);

        Bake(walls, wall, CorridorAmbient, CorridorLamps);
        Bake(floors, floor, CorridorAmbient, CorridorLamps);
        Bake(ceilings, ceiling, CorridorAmbient, CorridorLamps);
    }

    /// <summary>A glowing panel under each lamp, unlit so it reads as the light source.</summary>
    private void BuildLampFittings(Texture2D glow)
    {
        MeshBuilder fittings = new();
        foreach (Lamp lamp in RoomLamps.Concat(CorridorLamps))
        {
            Vector3 p = lamp.Position;
            float ceilingY = p.Z < BackWallZ ? CorridorHeight : RoomHeight;
            fittings.AddBox(
                new Vector3(p.X - 0.35f, ceilingY - 0.08f, p.Z - 0.35f),
                new Vector3(p.X + 0.35f, ceilingY, p.Z + 0.35f),
                lamp.Colour, metresPerRepeat: 0.7f);
        }

        _draws.Add((glow, fittings.Upload(_device)));
    }

    private static MeshBuilder Surface() => new() { MaxCellMetres = 1f };

    private void Bake(MeshBuilder builder, Texture2D texture, Color ambient, IReadOnlyList<Lamp> lamps)
    {
        builder.ApplyLighting((position, normal) => LampLight.At(position, normal, ambient, lamps));
        _draws.Add((texture, builder.Upload(_device)));
    }

    private Texture2D MakeTexture(Func<int, int, Color> paint)
    {
        Texture2D texture = CodeTexture.Create(_device, Textures.Size, Textures.Size, paint);
        _textures.Add(texture);
        return texture;
    }

    // Walls are listed top-left, bottom-left, bottom-right, top-right as seen from the side they face.
    // Textures repeat every 2 m on walls, so a 64-texel tile is about 3 cm a texel.

    private static void WallZ(MeshBuilder b, float z, float x0, float x1, float y0, float y1, bool facingPlusZ)
    {
        if (facingPlusZ)
        {
            b.AddQuadFacing(new(x0, y1, z), new(x0, y0, z), new(x1, y0, z), new(x1, y1, z), Color.White, Vector3.UnitZ, 2f);
        }
        else
        {
            b.AddQuadFacing(new(x1, y1, z), new(x1, y0, z), new(x0, y0, z), new(x0, y1, z), Color.White, -Vector3.UnitZ, 2f);
        }
    }

    private static void WallX(MeshBuilder b, float x, float z0, float z1, float y0, float y1, bool facingPlusX)
    {
        if (facingPlusX)
        {
            b.AddQuadFacing(new(x, y1, z1), new(x, y0, z1), new(x, y0, z0), new(x, y1, z0), Color.White, Vector3.UnitX, 2f);
        }
        else
        {
            b.AddQuadFacing(new(x, y1, z0), new(x, y0, z0), new(x, y0, z1), new(x, y1, z1), Color.White, -Vector3.UnitX, 2f);
        }
    }

    private static void Floor(MeshBuilder b, float x0, float x1, float z0, float z1, float y) =>
        b.AddQuadFacing(new(x0, y, z0), new(x0, y, z1), new(x1, y, z1), new(x1, y, z0), Color.White, Vector3.UnitY, 2f);

    private static void Ceiling(MeshBuilder b, float x0, float x1, float z0, float z1, float y) =>
        b.AddQuadFacing(new(x0, y, z1), new(x0, y, z0), new(x1, y, z0), new(x1, y, z1), Color.White, -Vector3.UnitY, 2f);
}
