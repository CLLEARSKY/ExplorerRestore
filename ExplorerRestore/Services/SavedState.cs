using System.Text.Json.Serialization;

namespace ExplorerRestore.Services;

public class ExplorerWindowInfo
{
    public string Path { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public long Hwnd { get; set; }
    public int WindowGroupId { get; set; }
    public int TabIndex { get; set; }
    public int WindowLeft { get; set; }
    public int WindowTop { get; set; }
    public int WindowWidth { get; set; }
    public int WindowHeight { get; set; }
    public bool IsMaximized { get; set; }
}

public class SavedState
{
    public DateTime SavedAt { get; set; }
    public string? Label { get; set; }
    public bool IsPinned { get; set; }
    public List<ExplorerWindowInfo> Windows { get; set; } = new();

    [JsonIgnore]
    public string? FilePath { get; set; }
}
