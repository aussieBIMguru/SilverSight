using System.Collections.Concurrent;
using System.Diagnostics;
using SilverSight.Game.Rendering;

namespace SilverSight.Tests;

/// <summary>Rooms baked behind the picture: what is in view first and together, nothing on the thread that draws, and nothing out of date put up.</summary>
public sealed class BakeQueueTests
{
    private static void Finish<T>(BakeQueue<T> queue, Func<int, bool> inView, Action<int>? each = null)
    {
        Stopwatch patience = Stopwatch.StartNew();
        while (queue.Busy)
        {
            Assert.True(patience.Elapsed < TimeSpan.FromSeconds(20), $"It never finished: {queue}.");
            int changed = queue.Step(inView);
            each?.Invoke(changed);
            Thread.Yield();
        }
    }

    [Fact]
    public void WhatIsInView_IsPutUpTogether_BeforeAnythingElse_AndNoneOfItIsWorkedOutByWhoeverDraws()
    {
        ConcurrentBag<int> threads = [];
        List<int> put = [], batches = [];
        BakeQueue<int> queue = new(30, room => { threads.Add(Environment.CurrentManagedThreadId); return room; }, (room, _) => put.Add(room));
        Assert.False(queue.Busy);
        for (int i = 0; i < 30; i++)
        {
            queue.Note(i);
        }

        static bool InView(int room) => room % 3 == 1;
        int drawing = Environment.CurrentManagedThreadId;
        Assert.Equal(0, queue.Step(InView));
        Finish(queue, InView, changed => { if (changed > 0) { batches.Add(changed); } });

        Assert.Equal(Enumerable.Range(0, 30), put.Order());
        Assert.Equal(10, batches[0]);
        Assert.All(put.Take(10), room => Assert.True(InView(room)));
        Assert.All(batches.Skip(1), size => Assert.InRange(size, 1, BakeQueue<int>.RoomsABatch));
        Assert.DoesNotContain(drawing, threads);
    }

    [Fact]
    public void ARoomThatChangesWhileItIsBaked_IsBakedAgain_AndTheOldOneIsNeverPutUp()
    {
        using ManualResetEventSlim go = new();
        int light = 1;
        List<int> put = [];
        BakeQueue<int> queue = new(2, _ => { int seen = Volatile.Read(ref light); go.Wait(); return seen; }, (_, baked) => put.Add(baked));
        queue.Note(0);
        queue.Step(_ => true);
        Thread.Sleep(50);
        Volatile.Write(ref light, 2);
        queue.Note(0);
        go.Set();
        Finish(queue, _ => true);
        Assert.Equal([2], put);

        // And one that somebody else has baked meanwhile is left alone.
        put.Clear();
        queue.Note(1);
        queue.Forget(1);
        Finish(queue, _ => true);
        Assert.Empty(put);
    }
}
