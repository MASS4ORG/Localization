using System.Text;

namespace MASS4.Localization.Tests;

public class ObjectPoolTests
{
    [Fact]
    public void AllocateWhenPoolEmptyReturnsNewObject()
    {
        var pool = new ObjectPool<StringBuilder>(() => new StringBuilder());
        var sb = pool.Allocate();
        Assert.NotNull(sb);
    }

    [Fact]
    public void FreeThenAllocateReturnsSameInstance()
    {
        var pool = new ObjectPool<StringBuilder>(() => new StringBuilder());
        var sb = pool.Allocate();
        pool.Free(sb);
        var sb2 = pool.Allocate();
        Assert.Same(sb, sb2);
    }

    [Fact]
    public void AllocateBeyondPoolSizeCreatesNewObjects()
    {
        var pool = new ObjectPool<StringBuilder>(() => new StringBuilder(), size: 2);
        var a = pool.Allocate();
        var b = pool.Allocate();
        var c = pool.Allocate();
        Assert.NotSame(a, b);
        Assert.NotSame(b, c);
        Assert.NotSame(a, c);
    }

    [Fact]
    public void FreeBeyondPoolSizeDoesNotThrow()
    {
        var pool = new ObjectPool<StringBuilder>(() => new StringBuilder(), size: 2);
        var a = pool.Allocate();
        var b = pool.Allocate();
        var c = pool.Allocate();
        pool.Free(a);
        pool.Free(b);
        pool.Free(c); // exceeds pool size, should silently discard
    }

    [Fact]
    public async Task ConcurrentAllocateAndFreeDoesNotThrow()
    {
        var pool = new ObjectPool<StringBuilder>(() => new StringBuilder());
        const int threadCount = 8;
        const int iterations = 1000;

        var tasks = new Task[threadCount];
        for (var t = 0; t < threadCount; t++)
        {
            tasks[t] = Task.Run(() =>
            {
                for (var i = 0; i < iterations; i++)
                {
                    var sb = pool.Allocate();
                    sb.Append("test");
                    var output = sb.ToString();
                    // Assert we didn't get a dirty builder with data still left in it.
                    Assert.Equal("test", output);
                    sb.Clear();
                    pool.Free(sb);
                }
            }, TestContext.Current.CancellationToken);
        }

        await Task.WhenAll(tasks);
    }
}
