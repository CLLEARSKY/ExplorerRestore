using System.Runtime.InteropServices;

namespace ExplorerRestore.Services;

public class ExplorerMonitor
{
    public List<string> GetOpenFolders()
    {
        var folders = new List<string>();

        try
        {
            var type = Type.GetTypeFromProgID("Shell.Application");
            if (type == null) return folders;

            dynamic shell = Activator.CreateInstance(type);
            dynamic windows = shell.Windows();

            int count = windows.Count;
            for (int i = 0; i < count; i++)
            {
                try
                {
                    dynamic win = windows.Item(i);
                    string url = win.LocationURL;
                    if (!string.IsNullOrEmpty(url) && url.StartsWith("file:///"))
                    {
                        string path = Uri.UnescapeDataString(url.Substring(8).Replace('/', '\\'));
                        if (!string.IsNullOrWhiteSpace(path))
                            folders.Add(path);
                    }
                }
                catch { }
            }
        }
        catch { }

        return folders;
    }
}
