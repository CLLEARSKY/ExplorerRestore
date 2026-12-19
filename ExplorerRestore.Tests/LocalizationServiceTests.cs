using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

[Collection("Localization")]
public class LocalizationServiceTests
{
    [Theory]
    [InlineData("en-US", "Settings")]
    [InlineData("ru-RU", "Настройки")]
    [InlineData("de-DE", "Einstellungen")]
    [InlineData("EN-us", "Settings")]
    public void SetLanguage_SwitchesLookup(string code, string expectedSettings)
    {
        LocalizationService.SetLanguage(code);

        Assert.Equal(code, LocalizationService.CurrentCode, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(expectedSettings, LocalizationService.Get("settings"));
    }

    [Fact]
    public void Format_UsesCurrentLanguage()
    {
        LocalizationService.SetLanguage("en-US");
        Assert.Equal("Saved 3 tabs", LocalizationService.Format("saved", 3));

        LocalizationService.SetLanguage("ru-RU");
        Assert.Equal("Сохранено 3 вкладок", LocalizationService.Format("saved", 3));
    }

    [Fact]
    public void Get_UnknownKey_ReturnsKey()
    {
        LocalizationService.SetLanguage("en-US");

        Assert.Equal("missing-key", LocalizationService.Get("missing-key"));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("not-a-language")]
    public void SetLanguage_UnknownCode_FallsBackToRussian(string code)
    {
        LocalizationService.SetLanguage(code);

        Assert.Equal("ru-RU", LocalizationService.CurrentCode);
        Assert.Equal("Настройки", LocalizationService.Get("settings"));
    }

    [Fact]
    public void SetLanguage_EmptyCode_UsesSupportedSystemOrRussianFallback()
    {
        LocalizationService.SetLanguage("en-US");
        LocalizationService.SetLanguage(" ");

        Assert.Contains(LocalizationService.Languages, language => language.Code == LocalizationService.CurrentCode);
        Assert.False(string.IsNullOrWhiteSpace(LocalizationService.Get("settings")));
    }
}

[CollectionDefinition("Localization", DisableParallelization = true)]
public class LocalizationCollection;
