using System;
using System.Threading;

namespace ExplorerRestore.Services;

public sealed class SingleInstanceGuard : IDisposable
{
    public const string DefaultMutexName = @"Local\ExplorerRestore.SingleInstance";
    public const string DefaultActivateEventName = @"Local\ExplorerRestore.Activate";

    private readonly Mutex _mutex;
    private readonly string _activateEventName;
    private readonly bool _ownsMutex;
    private EventWaitHandle? _activateEvent;
    private Thread? _listenThread;
    private int _disposed;

    public bool IsFirstInstance { get; }

    private SingleInstanceGuard(Mutex mutex, bool ownsMutex, string activateEventName)
    {
        _mutex = mutex;
        _ownsMutex = ownsMutex;
        _activateEventName = activateEventName;
        IsFirstInstance = ownsMutex;
    }

    public static SingleInstanceGuard Acquire(
        string mutexName = DefaultMutexName,
        string activateEventName = DefaultActivateEventName)
    {
        var mutex = new Mutex(false, mutexName);
        bool owns;
        try
        {
            owns = mutex.WaitOne(TimeSpan.Zero);
        }
        catch (AbandonedMutexException)
        {
            owns = true;
        }

        var guard = new SingleInstanceGuard(mutex, owns, activateEventName);
        if (owns)
            guard.CreateActivateEvent();
        return guard;
    }

    public void SignalActivate()
    {
        if (IsFirstInstance || Volatile.Read(ref _disposed) != 0)
            return;
        if (!OperatingSystem.IsWindows())
            return;

        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                using var activateEvent = EventWaitHandle.OpenExisting(_activateEventName);
                activateEvent.Set();
                return;
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                Thread.Sleep(50);
            }
            catch (PlatformNotSupportedException)
            {
                return;
            }
        }
    }

    public void StartListening(Action onActivate)
    {
        if (!IsFirstInstance || onActivate == null || Volatile.Read(ref _disposed) != 0)
            return;
        if (_activateEvent == null || _listenThread != null)
            return;

        _listenThread = new Thread(() => Listen(onActivate))
        {
            IsBackground = true,
            Name = "ExplorerRestore.Activate"
        };
        _listenThread.Start();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        try { _activateEvent?.Set(); }
        catch (ObjectDisposedException) { }

        if (_listenThread != null && _listenThread != Thread.CurrentThread)
            _listenThread.Join(TimeSpan.FromSeconds(1));

        _activateEvent?.Dispose();
        _activateEvent = null;

        if (_ownsMutex)
        {
            try { _mutex.ReleaseMutex(); }
            catch (ApplicationException) { }
        }

        _mutex.Dispose();
    }

    private void CreateActivateEvent()
    {
        // Named events are Windows-only; the mutex still enforces a single instance elsewhere.
        if (!OperatingSystem.IsWindows())
            return;

        try
        {
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, _activateEventName);
        }
        catch (PlatformNotSupportedException)
        {
        }
    }

    private void Listen(Action onActivate)
    {
        while (Volatile.Read(ref _disposed) == 0)
        {
            try
            {
                if (_activateEvent == null || !_activateEvent.WaitOne(TimeSpan.FromMilliseconds(250)))
                    continue;
                if (Volatile.Read(ref _disposed) != 0)
                    break;

                onActivate();
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception)
            {
            }
        }
    }
}
