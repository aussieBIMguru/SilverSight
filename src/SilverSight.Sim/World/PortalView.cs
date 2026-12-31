using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>A window on the screen in normalised device coordinates: −1..1 across and up.</summary>
/// <param name="MinX">Left.</param>
/// <param name="MinY">Bottom.</param>
/// <param name="MaxX">Right.</param>
/// <param name="MaxY">Top.</param>
public readonly record struct ScreenRect(float MinX, float MinY, float MaxX, float MaxY)
{
    /// <summary>The whole screen.</summary>
    public static ScreenRect Full => new(-1f, -1f, 1f, 1f);

    /// <summary>True if it has no area.</summary>
    public bool IsEmpty => MaxX <= MinX || MaxY <= MinY;

    /// <summary>The part shared with another window.</summary>
    public ScreenRect Intersect(ScreenRect other) => new(
        MathF.Max(MinX, other.MinX), MathF.Max(MinY, other.MinY), MathF.Min(MaxX, other.MaxX), MathF.Min(MaxY, other.MaxY));

    /// <summary>The smallest window holding both.</summary>
    public ScreenRect Union(ScreenRect other) => new(
        MathF.Min(MinX, other.MinX), MathF.Min(MinY, other.MinY), MathF.Max(MaxX, other.MaxX), MathF.Max(MaxY, other.MaxY));

    /// <summary>True if <paramref name="other"/> lies wholly inside this window.</summary>
    /// <param name="slack">How far outside still counts, so a flood can't creep outwards by rounding for ever.</param>
    public bool Contains(ScreenRect other, float slack = 0.002f) =>
        other.MinX >= MinX - slack && other.MinY >= MinY - slack && other.MaxX <= MaxX + slack && other.MaxY <= MaxY + slack;
}

/// <summary>
/// Works out which rooms can be seen: start in the eye's room and flood outwards through each portal that
/// shows inside the window it was reached through (BRIEF §7). Each room is drawn once however many ways lead
/// to it. One instance per camera; it keeps its lists so a frame allocates nothing.
/// </summary>
public sealed class PortalView
{
    /// <summary>An eye this close to a portal sees through all of it: its window isn't narrowed. Metres.</summary>
    public const float NearPortal = 0.6f;

    private const float NearW = 0.01f;

    private readonly List<int> _visible = [];
    private readonly Queue<int> _queue = new();
    private readonly Vector4[] _corners = new Vector4[4];
    private readonly Vector4[] _clipped = new Vector4[8];
    private ScreenRect[] _windows = [];
    private bool[] _seen = [];
    private bool[] _queued = [];
    private float[] _veils = [];
    private bool[] _outside = [];

    /// <summary>Rooms in view, nearest first, after <see cref="Flood"/>.</summary>
    public IReadOnlyList<int> Visible => _visible;

    /// <summary>True if any room in view is under open sky, so the sky and sea must be drawn.</summary>
    public bool SeesSky { get; private set; }

    /// <summary>True if the room was in view at the last <see cref="Flood"/>.</summary>
    public bool IsVisible(int room) => room >= 0 && room < _seen.Length && _seen[room];

    /// <summary>The screen window a room was seen through at the last <see cref="Flood"/>.</summary>
    public ScreenRect WindowOf(int room) => _windows[room];

    /// <summary>
    /// The smoke a room is looked at through, as the seconds it has left (<see cref="LevelState.Smoke"/>):
    /// that of the thickest room on the clearest way to it, the eye's own among them. 0 with a clear way.
    /// </summary>
    public float VeilOver(int room) => room >= 0 && room < _veils.Length ? _veils[room] : 0f;

    /// <summary>True if a room is in view only across a room under open sky, the eye's own among them: whatever the weather is doing out there lies between.</summary>
    public bool SeenAcrossOpenSky(int room) => room >= 0 && room < _outside.Length && _outside[room];

    /// <summary>Finds the rooms in view.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Door positions: a shut door hides what is behind it. Null treats doors as open.</param>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="eyeRoom">The room it is in; −1 (outside every room) shows everything.</param>
    /// <param name="viewProjection">The camera's view matrix times its projection.</param>
    public void Flood(Level level, LevelState? state, Vector3 eye, int eyeRoom, in Matrix4x4 viewProjection)
    {
        int count = level.Rooms.Count;
        if (_seen.Length != count)
        {
            _seen = new bool[count];
            _queued = new bool[count];
            _windows = new ScreenRect[count];
            _veils = new float[count];
            _outside = new bool[count];
        }

        Array.Clear(_outside);
        Array.Clear(_veils);
        Array.Clear(_seen);
        Array.Clear(_queued);
        _visible.Clear();
        _queue.Clear();
        SeesSky = false;

        if (eyeRoom < 0)
        {
            // A free camera outside the level: show the lot.
            for (int i = 0; i < count; i++)
            {
                Add(level, i, ScreenRect.Full);
            }

            return;
        }

        Add(level, eyeRoom, ScreenRect.Full);
        _queue.Enqueue(eyeRoom);
        _queued[eyeRoom] = true;
        Drain(level, state, eye, viewProjection);

        // Out of doors a rail hides nothing: a walkway across the water is seen over the rail, not through
        // a portal, so once the outdoors is in view every railed room under the sky is. (Without this the
        // rig's gantries came and went as their joins crossed the screen's edge: Gavin, 23 Dec 2026.)
        if (SeesSky)
        {
            for (int i = 0; i < count; i++)
            {
                RoomDef def = level.Rooms[i].Def;
                bool gone = state is not null && state.RoomGone[i];
                if (def.OpenSky && (def.RailEdges.Length > 0 || def.SeenFromAbove) && !gone && !(_seen[i] && _windows[i].Contains(ScreenRect.Full)))
                {
                    Add(level, i, ScreenRect.Full, state?.Smoke[eyeRoom] ?? 0f);
                    _queue.Enqueue(i);
                    _queued[i] = true;
                }
            }

            Drain(level, state, eye, viewProjection);
        }
    }

    /// <summary>Floods outwards from every room waiting in the queue.</summary>
    private void Drain(Level level, LevelState? state, Vector3 eye, in Matrix4x4 viewProjection)
    {
        while (_queue.Count > 0)
        {
            int roomIndex = _queue.Dequeue();
            _queued[roomIndex] = false;
            ScreenRect window = _windows[roomIndex];
            float veil = MathF.Max(_veils[roomIndex], state?.Smoke[roomIndex] ?? 0f);
            bool outside = _outside[roomIndex] || level.Rooms[roomIndex].Def.OpenSky;

            foreach (int portalIndex in level.Rooms[roomIndex].Portals)
            {
                Portal portal = level.Portals[portalIndex];
                // A shut door hides what is behind it, unless it has a vision panel: then the room beyond
                // shows through the panel and nowhere else. (Without this the panel was a hole onto nothing
                // until the door began to open: Gavin, 23 Dec 2026.)
                bool shut = portal.Door >= 0 && state is not null && state.DoorOpen[portal.Door] <= 0f;
                bool panelOnly = shut && portal.Def.Door is { Window: true };
                if (shut && !panelOnly)
                {
                    continue;
                }

                ScreenRect through = PortalWindow(portal, eye, viewProjection, panelOnly).Intersect(window);
                if (through.IsEmpty)
                {
                    continue;
                }

                int next = portal.Other(roomIndex);
                if (state is not null && state.RoomGone[next])
                {
                    // Through there is open night now, and whatever was left behind falling away into it.
                    SeesSky = true;
                    continue;
                }

                if (_seen[next] && _windows[next].Contains(through) && _veils[next] <= veil && (outside || !_outside[next]))
                {
                    continue;
                }

                // New, or seen through a wider window or thinner smoke than before, or all under a roof: look again from there.
                Add(level, next, through, veil, outside);
                if (!_queued[next])
                {
                    _queue.Enqueue(next);
                    _queued[next] = true;
                }
            }
        }
    }

    private void Add(Level level, int room, ScreenRect window, float veil = 0f, bool outside = false)
    {
        _outside[room] = _seen[room] ? _outside[room] && outside : outside;
        _veils[room] = _seen[room] ? MathF.Min(_veils[room], veil) : veil;
        if (_seen[room])
        {
            _windows[room] = _windows[room].Union(window);
            return;
        }

        _seen[room] = true;
        _windows[room] = window;
        _visible.Add(room);
        SeesSky |= level.Rooms[room].Def.OpenSky;
    }

    /// <summary>
    /// The screen window a portal's opening covers, or an empty one if it is behind the eye. With
    /// <paramref name="panelOnly"/>, only the door's vision panel counts as the opening.
    /// </summary>
    private ScreenRect PortalWindow(Portal portal, Vector3 eye, in Matrix4x4 viewProjection, bool panelOnly = false)
    {
        Vector2 a = portal.A, b = portal.B;
        float sill = portal.Sill, head = portal.Head;
        if (panelOnly)
        {
            Vector2 middle = (a + b) / 2f, along = Vector2.Normalize(b - a);
            bool slot = portal.Def.Door is { Slot: true };
            float half = slot ? MathF.Max(DoorRules.WindowHalfWidth, DoorRules.SlotHalfWidth) : DoorRules.WindowHalfWidth;
            a = middle - along * half;
            b = middle + along * half;
            head = sill + DoorRules.WindowTop;

            // With a slot as well, one window round the two of them: the leaf itself hides what is between.
            sill += slot ? 0f : DoorRules.WindowBottom;
        }

        // Close to the opening its projection is huge and unstable, and the eye may be in it: show it all.
        Vector2 nearest = BodyCollider.ClosestOnSegment(new Vector2(eye.X, eye.Z), a, b);
        float height = Math.Clamp(eye.Y, sill, head);
        if (Vector3.DistanceSquared(eye, new Vector3(nearest.X, height, nearest.Y)) < NearPortal * NearPortal)
        {
            return ScreenRect.Full;
        }

        _corners[0] = Vector4.Transform(new Vector4(a.X, sill, a.Y, 1f), viewProjection);
        _corners[1] = Vector4.Transform(new Vector4(b.X, sill, b.Y, 1f), viewProjection);
        _corners[2] = Vector4.Transform(new Vector4(b.X, head, b.Y, 1f), viewProjection);
        _corners[3] = Vector4.Transform(new Vector4(a.X, head, a.Y, 1f), viewProjection);

        // Clip the quad to in front of the eye, then take the box round what is left.
        int kept = 0;
        for (int i = 0; i < 4; i++)
        {
            Vector4 from = _corners[i], to = _corners[(i + 1) % 4];
            bool fromIn = from.W >= NearW, toIn = to.W >= NearW;
            if (fromIn)
            {
                _clipped[kept++] = from;
            }

            if (fromIn != toIn)
            {
                float t = (NearW - from.W) / (to.W - from.W);
                _clipped[kept++] = Vector4.Lerp(from, to, t);
            }
        }

        if (kept == 0)
        {
            return default;
        }

        ScreenRect box = new(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
        for (int i = 0; i < kept; i++)
        {
            float x = _clipped[i].X / _clipped[i].W, y = _clipped[i].Y / _clipped[i].W;
            box = new ScreenRect(MathF.Min(box.MinX, x), MathF.Min(box.MinY, y), MathF.Max(box.MaxX, x), MathF.Max(box.MaxY, y));
        }

        return box;
    }
}
