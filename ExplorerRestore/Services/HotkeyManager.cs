using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ExplorerRestore.Services;

public class HotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_ID_SAVE = 1;
    private const int HOTKEY_ID_RESTORE = 2;

    private readonly IntPtr _hwnd;
    private readonly SubclassProc _subclassProc;
    private bool _registered;

    public event Action? SaveRequested;
    public event Action? RestoreRequested;

    public HotkeyManager(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _subclassProc = SubclassProcHandler;
    }

    public void Register()
    {
        if (_registered) return;
        try
        {
            SetWindowSubclass(_hwnd, _subclassProc, (UIntPtr)HOTKEY_ID_SAVE, IntPtr.Zero);
            RegisterHotKey(_hwnd, HOTKEY_ID_SAVE, 0x0006, 0x53);
            RegisterHotKey(_hwnd, HOTKEY_ID_RESTORE, 0x0006, 0x52);
            _registered = true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Hotkey] Register failed: {ex.Message}");
        }
    }

    public void Unregister()
    {
        if (!_registered) return;
        UnregisterHotKey(_hwnd, HOTKEY_ID_SAVE);
        UnregisterHotKey(_hwnd, HOTKEY_ID_RESTORE);
        RemoveWindowSubclass(_hwnd, _subclassProc, (UIntPtr)HOTKEY_ID_SAVE);
        _registered = false;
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

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}