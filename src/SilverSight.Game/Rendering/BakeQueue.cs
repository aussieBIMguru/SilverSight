namespace SilverSight.Game.Rendering;

/// <summary>
/// Rooms whose baked light is out of date, and the baking of them where it does not hold the picture up: a room's light is worked out
/// on another thread, a batch at a time, and only the putting of it on the graphics card is done between frames. What is in view goes
/// first and changes all together. (HAVEN's launch stuttered twice, once as the lamps went and once as the red ones came on: every room
/// in view was baked in the one frame.) It knows nothing about drawing, so it can be tested without a picture.
/// </summary>
/// <typeparam name="T">What baking a room gives.</typeparam>
/// <param name="rooms">How many rooms there are.</param>
/// <param name="bake">Works out a room's light. Called on other threads, and must only read.</param>
/// <param name="take">Puts it on the card. Called on the thread that calls <see cref="Step"/>.</param>
public sealed class BakeQueue<T>(int rooms, Func<int, T> bake, Action<int, T> take)
{
    /// <summary>Rooms out of view baked in one batch: few enough that putting them on the card is not felt.</summary>
    public const int RoomsABatch = 8;

    private readonly bool[] _due = new bool[rooms];
    private readonly int[] _version = new int[rooms];
    private Task? _batch;
    private (int Room, int Version, T Baked)[] _baked = [];

    /// <summary>True while anything is waiting or on its way.</summary>
    public bool Busy => _batch is not null || Array.IndexOf(_due, true) >= 0;

    /// <summary>What it is waiting for, for a test that fails.</summary>
    public override string ToString() => $"{_due.Count(due => due)} due, batch of {_baked.Length} {_batch?.Status.ToString() ?? "none"}";

    /// <summary>A room's light is out of date.</summary>
    public void Note(int room)
    {
        // Whatever is being baked for it now was begun before this, and is not wanted.
        _version[room]++;
        _due[room] = true;
    }

    /// <summary>A room has just been baked by somebody else, with everything up to date.</summary>
    public void Forget(int room)
    {
        _version[room]++;
        _due[room] = false;
    }

    /// <summary>Takes a batch that is ready, and sends off the next. Returns how many rooms were changed.</summary>
    /// <param name="inView">Whether a room is in view.</param>
    public int Step(Func<int, bool> inView)
    {
        int changed = 0;
        if (_batch is { IsCompleted: true } done)
        {
            _batch = null;
            done.GetAwaiter().GetResult();
            foreach ((int room, int version, T baked) in _baked)
            {
                if (version == _version[room])
                {
                    take(room, baked);
                    changed++;
                }
            }
        }

        if (_batch is null && Array.IndexOf(_due, true) >= 0)
        {
            Send(inView);
        }

        return changed;
    }

    private void Send(Func<int, bool> inView)
    {
        List<int> next = [];
        for (int i = 0; i < _due.Length; i++)
        {
            if (_due[i] && inView(i))
            {
                next.Add(i);
            }
        }

        for (int i = 0; i < _due.Length && (next.Count == 0 || !inView(next[0])) && next.Count < RoomsABatch; i++)
        {
            if (_due[i])
            {
                next.Add(i);
            }
        }

        (int Room, int Version)[] batch = [.. next.Select(room => (room, _version[room]))];
        foreach (int room in next)
        {
            _due[room] = false;
        }

        // Threads of its own, which take the next room as each is done with its last: Parallel.For waits on the shared pool, and that may be
        // full. Two cores are left alone, for the game itself and for the sound.
        var baked = new (int Room, int Version, T Baked)[batch.Length];
        int taken = -1;
        void Work()
        {
            // It is a thread made for this and gone after it: the game's own goes first.
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
            for (int i = Interlocked.Increment(ref taken); i < batch.Length; i = Interlocked.Increment(ref taken))
            {
                baked[i] = (batch[i].Room, batch[i].Version, bake(batch[i].Room));
            }
        }

        Task[] hands = new Task[Math.Clamp(Environment.ProcessorCount - 2, 1, batch.Length)];
        for (int i = 0; i < hands.Length; i++)
        {
            hands[i] = Task.Factory.StartNew(Work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        _batch = Task.WhenAll(hands);
        _baked = baked;
    }
}
