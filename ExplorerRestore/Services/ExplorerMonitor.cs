using System.Diagnostics;

namespace ExplorerRestore.Services;

public class ExplorerMonitor
{
    public List<string> GetOpenFolders()
    {
        var folders = new List<string>();

        // simple for now, just get explorer processes
        var processes = Process.GetProcessesByName("explorer");
        foreach (var p in processes)
        {
            try
            {
                // later we'll get real paths
                folders.Add(p.MainWindowTitle);
            }
            catch { }
        }

        return folders;
    }
}
