using System.Runtime.InteropServices;
using ImGuiNET;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using N = System.Numerics;

namespace SilverSight.Engine.Ui;

/// <summary>
/// Dear ImGui on top of the window (R11): feeds it the mouse, the keyboard and typed text, and draws what it
/// produces with the graphics device. The Engine only carries it; what the panels hold is the caller's.
/// </summary>
/// <remarks>
/// Use: <see cref="BeginFrame"/>, then any ImGui calls, then <see cref="EndFrame"/>, once a frame, after the
/// scene has been presented. Dear ImGui and ImGui.NET are MIT licensed.
/// </remarks>
public sealed class ImGuiLayer : IDisposable
{
    /// <summary>One of Dear ImGui's vertices, laid out exactly as it lays them out: 20 bytes.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct UiVertex
    {
        public Vector2 Position;
        public Vector2 TextureCoordinate;
        public uint Colour;

        public static readonly VertexDeclaration Declaration = new(
            20,
            new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
            new VertexElement(8, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(16, VertexElementFormat.Color, VertexElementUsage.Color, 0));
    }

    /// <summary>The keys passed on to the panels: enough to type numbers and names, move about and use shortcuts.</summary>
    private static readonly (Keys Key, ImGuiKey Ui)[] KeyMap = BuildKeyMap();

    private readonly GraphicsDevice _device;
    private readonly GameWindow _window;
    private readonly BasicEffect _effect;
    private readonly RasterizerState _raster = new() { CullMode = CullMode.None, ScissorTestEnable = true, FillMode = FillMode.Solid };
    private readonly Dictionary<IntPtr, Texture2D> _textures = [];
    private readonly IntPtr _context;
    private Texture2D? _fontTexture;
    private DynamicVertexBuffer? _vertexBuffer;
    private DynamicIndexBuffer? _indexBuffer;
    private UiVertex[] _vertices = new UiVertex[4096];
    private ushort[] _indices = new ushort[8192];
    private KeyboardState _lastKeys;
    private int _lastWheel;
    private int _nextTextureId = 1;
    private bool _inFrame;

    /// <summary>Creates the layer and its font.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="window">The window, for typed text.</param>
    /// <param name="scale">How much bigger than Dear ImGui's own size to draw text and widgets.</param>
    public ImGuiLayer(GraphicsDevice device, GameWindow window, float scale = 1f)
    {
        _device = device;
        _window = window;
        _context = ImGui.CreateContext();
        ImGui.SetCurrentContext(_context);

        ImGuiIOPtr io = ImGui.GetIO();
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.ConfigWindowsMoveFromTitleBarOnly = true;

        // Dear ImGui would otherwise write imgui.ini into whatever folder the game was started from. The
        // panels are laid out afresh every frame, so there is nothing in it worth keeping.
        unsafe
        {
            io.NativePtr->IniFilename = null;
        }
        io.FontGlobalScale = MathF.Max(0.5f, scale);
        ImGui.GetStyle().ScaleAllSizes(MathF.Max(0.5f, scale));
        ImGui.StyleColorsDark();

        _effect = new BasicEffect(device) { TextureEnabled = true, VertexColorEnabled = true, LightingEnabled = false };
        BuildFont(io);
        _window.TextInput += OnTextInput;
    }

    /// <summary>True when the pointer is over a panel, or a panel has hold of it: the scene behind should ignore the mouse.</summary>
    public bool WantsMouse => ImGui.GetIO().WantCaptureMouse;

    /// <summary>True when a panel is taking typing: the scene behind should ignore the keyboard.</summary>
    public bool WantsKeyboard => ImGui.GetIO().WantCaptureKeyboard;

    /// <summary>Makes a texture usable in a panel (<c>ImGui.Image</c>). The caller still owns it.</summary>
    public IntPtr Bind(Texture2D texture)
    {
        IntPtr id = new(_nextTextureId++);
        _textures[id] = texture;
        return id;
    }

    /// <summary>Forgets a texture bound with <see cref="Bind"/>.</summary>
    public void Unbind(IntPtr id) => _textures.Remove(id);

    /// <summary>Starts a frame of panels: passes on the mouse and keys, and how long the last frame took.</summary>
    /// <param name="frameSeconds">Seconds since the last frame.</param>
    /// <param name="mouse">The mouse now.</param>
    /// <param name="keyboard">The keyboard now.</param>
    /// <param name="focused">Whether the window has the focus; without it the panels are given no input.</param>
    public void BeginFrame(float frameSeconds, MouseState mouse, KeyboardState keyboard, bool focused)
    {
        ImGui.SetCurrentContext(_context);
        ImGuiIOPtr io = ImGui.GetIO();
        PresentationParameters screen = _device.PresentationParameters;
        io.DisplaySize = new N.Vector2(Math.Max(1, screen.BackBufferWidth), Math.Max(1, screen.BackBufferHeight));
        io.DisplayFramebufferScale = N.Vector2.One;
        io.DeltaTime = frameSeconds > 0f ? frameSeconds : 1f / 60f;

        if (focused)
        {
            io.AddMousePosEvent(mouse.X, mouse.Y);
            io.AddMouseButtonEvent(0, mouse.LeftButton == ButtonState.Pressed);
            io.AddMouseButtonEvent(1, mouse.RightButton == ButtonState.Pressed);
            io.AddMouseButtonEvent(2, mouse.MiddleButton == ButtonState.Pressed);
            int wheel = mouse.ScrollWheelValue - _lastWheel;
            if (wheel != 0)
            {
                // One notch of a wheel is 120 in the mouse's units, and one line to a panel.
                io.AddMouseWheelEvent(0f, wheel / 120f);
            }

            foreach ((Keys key, ImGuiKey ui) in KeyMap)
            {
                bool down = keyboard.IsKeyDown(key);
                if (down != _lastKeys.IsKeyDown(key))
                {
                    io.AddKeyEvent(ui, down);
                }
            }

            io.AddKeyEvent(ImGuiKey.ModCtrl, keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl));
            io.AddKeyEvent(ImGuiKey.ModShift, keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift));
            io.AddKeyEvent(ImGuiKey.ModAlt, keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt));
            _lastKeys = keyboard;
        }

        _lastWheel = mouse.ScrollWheelValue;
        ImGui.NewFrame();
        _inFrame = true;
    }

    /// <summary>Ends the frame of panels and draws them over whatever is on the back buffer.</summary>
    public void EndFrame()
    {
        if (!_inFrame)
        {
            return;
        }

        _inFrame = false;
        ImGui.Render();
        Draw(ImGui.GetDrawData());
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _window.TextInput -= OnTextInput;
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
        _fontTexture?.Dispose();
        _effect.Dispose();
        _raster.Dispose();
        ImGui.DestroyContext(_context);
    }

    private void OnTextInput(object? sender, TextInputEventArgs typed)
    {
        // Control characters arrive as keys; only what can be printed is text.
        if (typed.Character >= ' ' && typed.Character != 127)
        {
            ImGui.GetIO().AddInputCharacter(typed.Character);
        }
    }

    /// <summary>Builds Dear ImGui's own font into a texture.</summary>
    private void BuildFont(ImGuiIOPtr io)
    {
        io.Fonts.AddFontDefault();
        io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int width, out int height, out int bytesPerPixel);
        byte[] data = new byte[width * height * bytesPerPixel];
        Marshal.Copy(pixels, data, 0, data.Length);
        _fontTexture = new Texture2D(_device, width, height, false, SurfaceFormat.Color);
        _fontTexture.SetData(data);
        io.Fonts.SetTexID(Bind(_fontTexture));
        io.Fonts.ClearTexData();
    }

    private unsafe void Draw(ImDrawDataPtr drawData)
    {
        if (drawData.CmdListsCount == 0 || drawData.TotalVtxCount == 0)
        {
            return;
        }

        // Everything goes into one pair of buffers, a list after a list.
        if (_vertices.Length < drawData.TotalVtxCount)
        {
            _vertices = new UiVertex[drawData.TotalVtxCount * 3 / 2];
        }

        if (_indices.Length < drawData.TotalIdxCount)
        {
            _indices = new ushort[drawData.TotalIdxCount * 3 / 2];
        }

        int vertexCount = 0, indexCount = 0;
        for (int n = 0; n < drawData.CmdListsCount; n++)
        {
            ImDrawListPtr list = drawData.CmdLists[n];
            new ReadOnlySpan<UiVertex>((void*)list.VtxBuffer.Data, list.VtxBuffer.Size).CopyTo(_vertices.AsSpan(vertexCount));
            new ReadOnlySpan<ushort>((void*)list.IdxBuffer.Data, list.IdxBuffer.Size).CopyTo(_indices.AsSpan(indexCount));
            vertexCount += list.VtxBuffer.Size;
            indexCount += list.IdxBuffer.Size;
        }

        if (_vertexBuffer is null || _vertexBuffer.VertexCount < vertexCount)
        {
            _vertexBuffer?.Dispose();
            _vertexBuffer = new DynamicVertexBuffer(_device, UiVertex.Declaration, _vertices.Length, BufferUsage.WriteOnly);
        }

        if (_indexBuffer is null || _indexBuffer.IndexCount < indexCount)
        {
            _indexBuffer?.Dispose();
            _indexBuffer = new DynamicIndexBuffer(_device, IndexElementSize.SixteenBits, _indices.Length, BufferUsage.WriteOnly);
        }

        _vertexBuffer.SetData(_vertices, 0, vertexCount, SetDataOptions.Discard);
        _indexBuffer.SetData(_indices, 0, indexCount, SetDataOptions.Discard);

        // Flat, blended, clipped to each panel's rectangle, with nothing of the scene's depth.
        BlendState blendBefore = _device.BlendState;
        DepthStencilState depthBefore = _device.DepthStencilState;
        RasterizerState rasterBefore = _device.RasterizerState;
        Rectangle scissorBefore = _device.ScissorRectangle;
        SamplerState samplerBefore = _device.SamplerStates[0];
        _device.BlendState = BlendState.NonPremultiplied;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = _raster;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        _device.SetVertexBuffer(_vertexBuffer);
        _device.Indices = _indexBuffer;

        N.Vector2 size = drawData.DisplaySize;
        _effect.World = Matrix.Identity;
        _effect.View = Matrix.Identity;
        _effect.Projection = Matrix.CreateOrthographicOffCenter(0f, size.X, size.Y, 0f, -1f, 1f);

        int vertexOffset = 0, indexOffset = 0;
        for (int n = 0; n < drawData.CmdListsCount; n++)
        {
            ImDrawListPtr list = drawData.CmdLists[n];
            for (int c = 0; c < list.CmdBuffer.Size; c++)
            {
                ImDrawCmdPtr command = list.CmdBuffer[c];
                if (command.ElemCount == 0 || !_textures.TryGetValue(command.TextureId, out Texture2D? texture))
                {
                    continue;
                }

                Rectangle clip = new(
                    (int)command.ClipRect.X, (int)command.ClipRect.Y,
                    (int)(command.ClipRect.Z - command.ClipRect.X), (int)(command.ClipRect.W - command.ClipRect.Y));
                clip = Rectangle.Intersect(clip, new Rectangle(0, 0, (int)size.X, (int)size.Y));
                if (clip.Width <= 0 || clip.Height <= 0)
                {
                    continue;
                }

                _device.ScissorRectangle = clip;
                _effect.Texture = texture;
                foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    _device.DrawIndexedPrimitives(
                        PrimitiveType.TriangleList, vertexOffset + (int)command.VtxOffset, indexOffset + (int)command.IdxOffset,
                        (int)command.ElemCount / 3);
                }
            }

            vertexOffset += list.VtxBuffer.Size;
            indexOffset += list.IdxBuffer.Size;
        }

        _device.ScissorRectangle = scissorBefore;
        _device.RasterizerState = rasterBefore;
        _device.DepthStencilState = depthBefore;
        _device.BlendState = blendBefore;
        _device.SamplerStates[0] = samplerBefore;
    }

    private static (Keys, ImGuiKey)[] BuildKeyMap()
    {
        List<(Keys, ImGuiKey)> map =
        [
            (Keys.Tab, ImGuiKey.Tab), (Keys.Left, ImGuiKey.LeftArrow), (Keys.Right, ImGuiKey.RightArrow),
            (Keys.Up, ImGuiKey.UpArrow), (Keys.Down, ImGuiKey.DownArrow), (Keys.PageUp, ImGuiKey.PageUp),
            (Keys.PageDown, ImGuiKey.PageDown), (Keys.Home, ImGuiKey.Home), (Keys.End, ImGuiKey.End),
            (Keys.Insert, ImGuiKey.Insert), (Keys.Delete, ImGuiKey.Delete), (Keys.Back, ImGuiKey.Backspace),
            (Keys.Space, ImGuiKey.Space), (Keys.Enter, ImGuiKey.Enter), (Keys.Escape, ImGuiKey.Escape),
            (Keys.OemMinus, ImGuiKey.Minus), (Keys.OemPeriod, ImGuiKey.Period), (Keys.OemComma, ImGuiKey.Comma),
            (Keys.OemPlus, ImGuiKey.Equal), (Keys.Decimal, ImGuiKey.KeypadDecimal), (Keys.Subtract, ImGuiKey.KeypadSubtract),
            (Keys.Add, ImGuiKey.KeypadAdd),
        ];

        for (int i = 0; i < 26; i++)
        {
            map.Add((Keys.A + i, ImGuiKey.A + i));
        }

        for (int i = 0; i < 12; i++)
        {
            map.Add((Keys.F1 + i, ImGuiKey.F1 + i));
        }

        for (int i = 0; i < 10; i++)
        {
            map.Add((Keys.D0 + i, ImGuiKey._0 + i));
            map.Add((Keys.NumPad0 + i, ImGuiKey.Keypad0 + i));
        }

        for (int i = 0; i < 12; i++)
        {
            map.Add((Keys.F1 + i, ImGuiKey.F1 + i));
        }

        return [.. map];
    }
}
