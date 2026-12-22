using ExplorerRestore.Services;
using Xunit;

namespace ExplorerRestore.Tests;

public class SingleInstanceGuardTests
{
    [Fact]
    public void FirstInstance_AcquiresLock()
    {
        var names = UniqueNames();
        using var first = SingleInstanceGuard.Acquire(names.Mutex, names.Event);

        Assert.True(first.IsFirstInstance);
    }

    [Fact]
    public void SecondInstance_SameName_DoesNotAcquire()
    {
        var names = UniqueNames();
        using var first = SingleInstanceGuard.Acquire(names.Mutex, names.Event);
        Assert.True(first.IsFirstInstance);

        var secondIsFirst = true;
        var thread = new Thread(() =>
        {
            using var second = SingleInstanceGuard.Acquire(names.Mutex, names.Event);
            secondIsFirst = second.IsFirstInstance;
            second.SignalActivate();
        });
        thread.Start();
        thread.Join();

        Assert.False(secondIsFirst);
    }

    [Fact]
    public void Dispose_ReleasesLock_SoNextInstanceAcquires()
    {
        var names = UniqueNames();
        var first = SingleInstanceGuard.Acquire(names.Mutex, names.Event);
        Assert.True(first.IsFirstInstance);
        first.Dispose();

        var nextIsFirst = false;
        var thread = new Thread(() =>
        {
            using var next = SingleInstanceGuard.Acquire(names.Mutex, names.Event);
            nextIsFirst = next.IsFirstInstance;
        });
        thread.Start();
        thread.Join();

        Assert.True(nextIsFirst);
    }

    [Fact]
    public void ActivateAndCleanup_AreSafeOnThisPlatform()
    {
        var names = UniqueNames();
        var activated = 0;
        var first = SingleInstanceGuard.Acquire(names.Mutex, names.Event);
        first.StartListening(() => Interlocked.Increment(ref activated));

        var thread = new Thread(() =>
        {
            using var second = SingleInstanceGuard.Acquire(names.Mutex, names.Event);
            Assert.False(second.IsFirstInstance);
            second.SignalActivate();
            second.Dispose();
        });
        thread.Start();
        thread.Join();

        if (OperatingSystem.IsWindows())
        {
            Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref activated) > 0, TimeSpan.FromSeconds(2)));
        }
        else
        {
            Thread.Sleep(300);
            Assert.Equal(0, activated);
        }

        first.Dispose();
        first.Dispose();
    }

    private static (string Mutex, string Event) UniqueNames()
    {
        var id = Guid.NewGuid().ToString("N");
        return ($@"Local\ExplorerRestore.Test.{id}", $@"Local\ExplorerRestore.Activate.{id}");
    }
}
