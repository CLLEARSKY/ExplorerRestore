using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ExplorerRestore.Services;

internal readonly record struct ExplorerShellWindow(IntPtr Hwnd, string Path, string Title);

internal readonly record struct ExplorerWindowPlacement(
    int Left,
    int Top,
    int Width,
    int Height,
    bool IsMaximized);

internal static class ExplorerWindowAutomation
{
    private const int RestoreWindow = 9;
    private const int MaximizeWindow = 3;
    private const int ShowMaximized = 3;
    private const uint RestoreToMaximized = 0x0002;
    private const int MinimizedSentinel = -30000;
    private const uint InputKeyboard = 1;
    private const uint KeyboardEventKeyUp = 0x0002;
    private const uint KeyboardEventUnicode = 0x0004;
    private const uint SetWindowNoZOrder = 0x0004;
    private const uint SetWindowNoActivate = 0x0010;
    private const uint MonitorDefaultToNearest = 2;

    public static List<ExplorerShellWindow> GetOpenWindows()
    {
        var shellWindowsType = Type.GetTypeFromProgID("Shell.Application")
            ?? throw new InvalidOperationException("Windows Shell automation is unavailable.");
        dynamic shell = Activator.CreateInstance(shellWindowsType)
            ?? throw new InvalidOperationException("Could not create the Windows Shell automation object.");
        dynamic windows = shell.Windows();
        var result = new List<ExplorerShellWindow>();

        foreach (dynamic window in windows)
        {
            try
            {
                string fullName = window.FullName ?? "";
                if (!fullName.Contains("explorer.exe", StringComparison.OrdinalIgnoreCase))
                    continue;

                dynamic document = window.Document;
                if (document == null) continue;

                string path = document.Folder?.Self?.Path ?? "";
                long rawHwnd = window.HWND;
                if (string.IsNullOrWhiteSpace(path) || rawHwnd == 0) continue;

                string title = window.LocationName ?? Path.GetFileName(path);
                result.Add(new ExplorerShellWindow(new IntPtr(rawHwnd), path, title));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ExplorerMonitor] Could not inspect an Explorer tab: {ex.Message}");
            }
        }

        return result;
    }

    public static bool TryGetPlacement(IntPtr hwnd, out ExplorerWindowPlacement placement)
    {
        // Minimized/maximized GetWindowRect is not the restore rectangle.
        if ((IsIconic(hwnd) || IsZoomed(hwnd)) && TryGetRestoredPlacement(hwnd, out placement))
            return true;

        if (!GetWindowRect(hwnd, out var rect))
        {
            placement = default;
            return false;
        }

        return TryCreatePlacement(
            rect.Left, rect.Top, rect.Right, rect.Bottom, IsZoomed(hwnd), out placement);
    }

    public static void StartWindow(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/n, \"{path}\"",
            UseShellExecute = true
        });
    }

    public static async Task<IntPtr> WaitForNewWindowAsync(string path, HashSet<IntPtr> existingHandles)
    {
        var expectedFolder = GetFolderPath(path);
        for (var attempt = 0; attempt < 60; attempt++)
        {
            var match = GetOpenWindows().FirstOrDefault(window =>
                !existingHandles.Contains(window.Hwnd) && PathsEqual(window.Path, expectedFolder));
            if (match.Hwnd != IntPtr.Zero) return match.Hwnd;
            await Task.Delay(250);
        }

        return IntPtr.Zero;
    }

    public static async Task<bool> OpenTabAsync(IntPtr hwnd, string path)
    {
        if (IsIconic(hwnd))
            ShowWindow(hwnd, RestoreWindow);
        SetForegroundWindow(hwnd);
        await Task.Delay(150);
        if (GetForegroundWindow() != hwnd)
        {
            Debug.WriteLine($"[ExplorerMonitor] Could not activate Explorer window {hwnd} to open '{path}'.");
            return false;
        }

        SendKeyboardShortcut(0x11, 0x54);
        await Task.Delay(200);
        if (GetForegroundWindow() != hwnd) return false;

        SendKeyboardShortcut(0x11, 0x4C);
        await Task.Delay(100);
        if (GetForegroundWindow() != hwnd) return false;

        SendUnicodeText(path);
        SendKeyboardKey(0x0D);

        var expectedFolder = GetFolderPath(path);
        for (var attempt = 0; attempt < 60; attempt++)
        {
            if (GetOpenWindows().Any(window =>
                window.Hwnd == hwnd && PathsEqual(window.Path, expectedFolder)))
                return true;
            await Task.Delay(250);
        }

        Debug.WriteLine($"[ExplorerMonitor] Timed out waiting for Explorer tab '{path}'.");
        return false;
    }

    public static void ApplyPlacement(IntPtr hwnd, ExplorerWindowPlacement placement)
    {
        var canMove = CanApplyWindowRect(placement);
        if (!canMove && !placement.IsMaximized) return;

        ShowWindow(hwnd, RestoreWindow);
        if (canMove)
        {
            // Saved coords can land off-screen after a monitor or resolution change.
            var target = ClampPlacementToVisibleMonitor(placement);
            if (!SetWindowPos(hwnd, IntPtr.Zero, target.Left, target.Top,
                    target.Width, target.Height, SetWindowNoZOrder | SetWindowNoActivate))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not restore Explorer window position.");
        }

        if (placement.IsMaximized)
            ShowWindow(hwnd, MaximizeWindow);
    }

    internal static bool IsMinimizedSentinelPosition(int left, int top) =>
        left <= MinimizedSentinel || top <= MinimizedSentinel;

    internal static bool CanApplyWindowRect(ExplorerWindowPlacement placement) =>
        placement.Width > 0 &&
        placement.Height > 0 &&
        !IsMinimizedSentinelPosition(placement.Left, placement.Top);

    internal static bool IsSavedMaximized(uint showCmd, uint flags, bool isZoomed) =>
        isZoomed || showCmd == ShowMaximized || (flags & RestoreToMaximized) != 0;

    internal static bool TryCreatePlacement(
        int left, int top, int right, int bottom, bool isMaximized, out ExplorerWindowPlacement placement)
    {
        var width = right - left;
        var height = bottom - top;
        if (width <= 0 || height <= 0 || IsMinimizedSentinelPosition(left, top))
        {
            placement = default;
            return false;
        }

        placement = new ExplorerWindowPlacement(left, top, width, height, isMaximized);
        return true;
    }

    internal static ExplorerWindowPlacement ClampPlacementToWorkArea(
        ExplorerWindowPlacement placement,
        int workLeft,
        int workTop,
        int workRight,
        int workBottom)
    {
        var workWidth = workRight - workLeft;
        var workHeight = workBottom - workTop;
        if (workWidth <= 0 || workHeight <= 0)
            return placement;

        var width = Math.Min(placement.Width, workWidth);
        var height = Math.Min(placement.Height, workHeight);
        var left = Math.Clamp(placement.Left, workLeft, workRight - width);
        var top = Math.Clamp(placement.Top, workTop, workBottom - height);
        return new ExplorerWindowPlacement(left, top, width, height, placement.IsMaximized);
    }

    private static ExplorerWindowPlacement ClampPlacementToVisibleMonitor(ExplorerWindowPlacement placement)
    {
        var rect = new NativeRect
        {
            Left = placement.Left,
            Top = placement.Top,
            Right = placement.Left + placement.Width,
            Bottom = placement.Top + placement.Height
        };
        var monitor = MonitorFromRect(ref rect, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
            return placement;

        var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(monitor, ref info))
            return placement;

        return ClampPlacementToWorkArea(
            placement,
            info.WorkArea.Left,
            info.WorkArea.Top,
            info.WorkArea.Right,
            info.WorkArea.Bottom);
    }

    private static bool TryGetRestoredPlacement(IntPtr hwnd, out ExplorerWindowPlacement placement)
    {
        var native = new WindowPlacement { Length = (uint)Marshal.SizeOf<WindowPlacement>() };
        if (!GetWindowPlacement(hwnd, ref native))
        {
            placement = default;
            return false;
        }

        return TryCreatePlacement(
            native.NormalPosition.Left,
            native.NormalPosition.Top,
            native.NormalPosition.Right,
            native.NormalPosition.Bottom,
            IsSavedMaximized(native.ShowCmd, native.Flags, IsZoomed(hwnd)),
            out placement);
    }

    private static string GetFolderPath(string path) =>
        File.Exists(path) && !Directory.Exists(path)
            ? Path.GetDirectoryName(Path.GetFullPath(path)) ?? path
            : path;

    private static bool PathsEqual(string first, string second)
    {
        try
        {
            return string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static void SendKeyboardShortcut(ushort modifier, ushort key) => SendKeyboardInputs(
        CreateKeyboardInput(modifier),
        CreateKeyboardInput(key),
        CreateKeyboardInput(key, keyUp: true),
        CreateKeyboardInput(modifier, keyUp: true));

    private static void SendKeyboardKey(ushort key) => SendKeyboardInputs(
        CreateKeyboardInput(key),
        CreateKeyboardInput(key, keyUp: true));

    private static void SendUnicodeText(string text)
    {
        var inputs = new INPUT[text.Length * 2];
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            inputs[index * 2] = CreateUnicodeInput(character);
            inputs[index * 2 + 1] = CreateUnicodeInput(character, keyUp: true);
        }

        SendKeyboardInputs(inputs);
    }

    private static INPUT CreateKeyboardInput(ushort key, bool keyUp = false) => new()
    {
        Type = InputKeyboard,
        Union = new InputUnion
        {
            Keyboard = new KeyboardInput
            {
                VirtualKey = key,
                Flags = keyUp ? KeyboardEventKeyUp : 0
            }
        }
    };

    private static INPUT CreateUnicodeInput(char character, bool keyUp = false) => new()
    {
        Type = InputKeyboard,
        Union = new InputUnion
        {
            Keyboard = new KeyboardInput
            {
                ScanCode = character,
                Flags = KeyboardEventUnicode | (keyUp ? KeyboardEventKeyUp : 0)
            }
        }
    };

    private static void SendKeyboardInputs(params INPUT[] inputs)
    {
        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent != (uint)inputs.Length)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not send keyboard input to Explorer.");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint Type;
        public InputUnion Union;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KeyboardInput Keyboard;

        [FieldOffset(0)]
        public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X;
        public int Y;
        public uint Data;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPlacement
    {
        public uint Length;
        public uint Flags;
        public uint ShowCmd;
        public NativePoint MinPosition;
        public NativePoint MaxPosition;
        public NativeRect NormalPosition;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo
    {
        public uint Size;
        public NativeRect Monitor;
        public NativeRect WorkArea;
        public uint Flags;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowPlacement(IntPtr hwnd, ref WindowPlacement placement);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint inputCount, INPUT[] inputs, int inputSize);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
}
