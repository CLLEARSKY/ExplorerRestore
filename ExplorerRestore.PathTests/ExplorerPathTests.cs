using ExplorerRestore.Services;

namespace ExplorerRestore.PathTests;

public class ExplorerPathTests
{
    [Fact]
    public void GetFolderPath_ExistingFile_ReturnsParentDirectory()
    {
        var folder = CreateTempDirectory();
        var file = Path.Combine(folder, "archive.zip");
        File.WriteAllText(file, "zip");
        try
        {
            Assert.Equal(folder, ExplorerWindowAutomation.GetFolderPath(file));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void GetFolderPath_DirectoryOrMissingPath_ReturnsOriginalPath()
    {
        var folder = CreateTempDirectory();
        try
        {
            var missing = Path.Combine(folder, "missing");

            Assert.Equal(folder, ExplorerWindowAutomation.GetFolderPath(folder));
            Assert.Equal(missing, ExplorerWindowAutomation.GetFolderPath(missing));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void BuildExplorerArguments_ExistingFile_UsesParentDirectory()
    {
        var folder = CreateTempDirectory();
        var file = Path.Combine(folder, "archive.zip");
        File.WriteAllText(file, "zip");
        try
        {
            Assert.Equal($"/n, \"{folder}\"", ExplorerWindowAutomation.BuildExplorerArguments(file));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void BuildExplorerArguments_Directory_KeepsFolderPath()
    {
        var folder = CreateTempDirectory();
        try
        {
            Assert.Equal($"/n, \"{folder}\"", ExplorerWindowAutomation.BuildExplorerArguments(folder));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void BuildExplorerArguments_EmptyOrWhitespace_ReturnsNull(string path)
    {
        Assert.Null(ExplorerWindowAutomation.BuildExplorerArguments(path));
    }

    private static string CreateTempDirectory()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ExplorerRestorePathTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }
}
