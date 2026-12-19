using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ExplorerRestore.Services;

public class HotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int WM_NCDESTROY = 0x0082;
    private const int HOTKEY_ID_SAVE = 1;
    private const int HOTKEY_ID_RESTORE = 2;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_NOREPEAT = 0x4000;
    private const uint HOTKEY_MODIFIERS = MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT;
    private const uint VK_R = 0x52;
    private const uint VK_S = 0x53;

    private readonly IntPtr _hwnd;
    private readonly SubclassProc _subclassProc;
    private bool _subclassed;
    private bool _saveRegistered;
    private bool _restoreRegistered;

    public event Action? SaveRequested;
    public event Action? RestoreRequested;

    public HotkeyManager(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _subclassProc = SubclassProcHandler;
    }

    public void Register()
    {
        if (_subclassed || _saveRegistered || _restoreRegistered) return;
        try
        {
            if (!SetWindowSubclass(_hwnd, _subclassProc, (UIntPtr)HOTKEY_ID_SAVE, IntPtr.Zero))
            {
                Debug.WriteLine("[Hotkey] SetWindowSubclass failed");
                return;
            }
            _subclassed = true;

            _saveRegistered = RegisterHotKey(_hwnd, HOTKEY_ID_SAVE, HOTKEY_MODIFIERS, VK_S);
            if (!_saveRegistered)
                Debug.WriteLine($"[Hotkey] RegisterHotKey Ctrl+Shift+S failed: {Marshal.GetLastWin32Error()}");

            _restoreRegistered = RegisterHotKey(_hwnd, HOTKEY_ID_RESTORE, HOTKEY_MODIFIERS, VK_R);
            if (!_restoreRegistered)
                Debug.WriteLine($"[Hotkey] RegisterHotKey Ctrl+Shift+R failed: {Marshal.GetLastWin32Error()}");

            // Nothing registered: drop the subclass so a failed setup does not leak it.
            if (!_saveRegistered && !_restoreRegistered)
            {
                RemoveWindowSubclass(_hwnd, _subclassProc, (UIntPtr)HOTKEY_ID_SAVE);
                _subclassed = false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Hotkey] Register failed: {ex.Message}");
            Unregister();
        }
    }

    public void Unregister()
    {
        if (_saveRegistered)
        {
            UnregisterHotKey(_hwnd, HOTKEY_ID_SAVE);
            _saveRegistered = false;
        }
        if (_restoreRegistered)
        {
            UnregisterHotKey(_hwnd, HOTKEY_ID_RESTORE);
            _restoreRegistered = false;
        }
        if (_subclassed)
        {
            RemoveWindowSubclass(_hwnd, _subclassProc, (UIntPtr)HOTKEY_ID_SAVE);
            _subclassed = false;
        }
    }

    public void ProcessMessage(int msg, IntPtr wParam)
    {
        if (msg != WM_HOTKEY) return;
        int id = wParam.ToInt32();
        if (id == HOTKEY_ID_SAVE) SaveRequested?.Invoke();
        if (id == HOTKEY_ID_RESTORE) RestoreRequested?.Invoke();
    }

    public void Dispose() => Unregister();

    private IntPtr SubclassProcHandler(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam, UIntPtr uIdSubclass, IntPtr dwRefData)
    {
        if (msg == WM_NCDESTROY)
        {
            // Release hotkeys/subclass while the HWND is still valid, then let the chain finish.
            Unregister();
            return DefSubclassProc(hWnd, msg, wParam, lParam);
        }

        ProcessMessage(msg, wParam);
        return DefSubclassProc(hWnd, msg, wParam, lParam);
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr SubclassProc(IntPtr hWnd, int uMsg, IntPtr wParam, IntPtr lParam, UIntPtr uIdSubclass, IntPtr dwRefData);

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hWnd, SubclassProc pfnSubclass, UIntPtr uIdSubclass, IntPtr dwRefData);

    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(IntPtr hWnd, SubclassProc pfnSubclass, UIntPtr uIdSubclass);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hWnd, int uMsg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
