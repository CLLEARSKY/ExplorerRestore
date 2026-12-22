using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ExplorerRestore.Services;

namespace ExplorerRestore.LocalizationTests;

[Collection("Localization")]
public class LocalizationServiceTests
{
    [Theory]
    [InlineData("ru-RU")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("es-ES")]
    [InlineData("fr-FR")]
    [InlineData("it-IT")]
    [InlineData("pt-PT")]
    [InlineData("pl-PL")]
    [InlineData("tr-TR")]
    [InlineData("zh-CN")]
    [InlineData("EN-us")]
    [InlineData(" en-US ")]
    [InlineData("  ZH-cn  ")]
    public void SetLanguage_ExactMatch_IsCaseInsensitiveAndTrimmed(string code)
    {
        LocalizationService.SetLanguage(code);

        var expected = code.Trim();
        Assert.Equal(expected, LocalizationService.CurrentCode, StringComparer.OrdinalIgnoreCase);
        Assert.Contains(LocalizationService.Languages, language => language.Code == LocalizationService.CurrentCode);
    }

    [Theory]
    [InlineData("en", "en-US")]
    [InlineData("de", "de-DE")]
    [InlineData("es", "es-ES")]
    [InlineData("fr", "fr-FR")]
    [InlineData("it", "it-IT")]
    [InlineData("pt", "pt-PT")]
    [InlineData("pl", "pl-PL")]
    [InlineData("tr", "tr-TR")]
    [InlineData("ru", "ru-RU")]
    [InlineData("zh", "zh-CN")]
    [InlineData("en-GB", "en-US")]
    [InlineData("pt-BR", "pt-PT")]
    [InlineData("es-MX", "es-ES")]
    [InlineData("zh-Hans", "zh-CN")]
    [InlineData("zh_CN", "zh-CN")]
    [InlineData(" EN-gb ", "en-US")]
    public void SetLanguage_ShortAndRegionalCodes_MapToSupportedLanguage(string code, string expected)
    {
        LocalizationService.SetLanguage(code);

        Assert.Equal(expected, LocalizationService.CurrentCode);
    }

    [Theory]
    [InlineData("xx")]
    [InlineData("ja-JP")]
    [InlineData("not-a-language")]
    [InlineData("-")]
    [InlineData("_")]
    public void SetLanguage_UnknownCode_FallsBackToRussian(string code)
    {
        LocalizationService.SetLanguage(code);

        Assert.Equal("ru-RU", LocalizationService.CurrentCode);
        Assert.Equal("Настройки", LocalizationService.Get("settings"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetLanguage_EmptyOrInvariantCulture_FallsBackToRussian(string? code)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            LocalizationService.SetLanguage(code);

            Assert.Equal("ru-RU", LocalizationService.CurrentCode);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData("de-DE", "de-DE")]
    [InlineData("en-GB", "en-US")]
    [InlineData("zh-Hans", "zh-CN")]
    public void SetLanguage_EmptyCode_UsesSystemUiCulture(string uiCulture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(uiCulture);
            LocalizationService.SetLanguage(null);

            Assert.Equal(expected, LocalizationService.CurrentCode);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Get_ReturnsLocalizedStringAndFallsBackToKey()
    {
        LocalizationService.SetLanguage("en-US");
        Assert.Equal("Settings", LocalizationService.Get("settings"));
        Assert.Equal("missing-key", LocalizationService.Get("missing-key"));

        LocalizationService.SetLanguage("ru-RU");
        Assert.Equal("Настройки", LocalizationService.Get("settings"));
        Assert.Equal("missing-key", LocalizationService.Get("missing-key"));
    }

    [Fact]
    public void Format_UsesCurrentLanguageAndFallsBackToKey()
    {
        LocalizationService.SetLanguage("en-US");
        Assert.Equal("Saved 3 tabs", LocalizationService.Format("saved", 3));
        Assert.Equal("Window 1: Documents", LocalizationService.Format("windowLine", 1, "Documents"));
        Assert.Equal("missing-key", LocalizationService.Format("missing-key", 3));

        LocalizationService.SetLanguage("ru-RU");
        Assert.Equal("Сохранено 3 вкладок", LocalizationService.Format("saved", 3));
        Assert.Equal("missing-key", LocalizationService.Format("missing-key", 3));
    }

    [Fact]
    public void TextTable_HasCompleteNonEmptyTranslationsAndMatchingPlaceholders()
    {
        var text = GetTextTable();
        var placeholderPattern = new Regex(@"\{\d+\}", RegexOptions.CultureInvariant);

        Assert.NotEmpty(text);
        foreach (var (key, translations) in text)
        {
            Assert.Equal(LocalizationService.Languages.Count, translations.Length);
            Assert.All(translations, translation => Assert.False(string.IsNullOrWhiteSpace(translation), key));

            var expectedPlaceholders = Placeholders(placeholderPattern, translations[0]);
            foreach (var translation in translations.Skip(1))
                Assert.Equal(expectedPlaceholders, Placeholders(placeholderPattern, translation));
        }
    }

    private static Dictionary<string, string[]> GetTextTable()
    {
        var field = typeof(LocalizationService).GetField("Text", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        return Assert.IsType<Dictionary<string, string[]>>(field.GetValue(null));
    }

    private static string[] Placeholders(Regex pattern, string value) =>
        pattern.Matches(value).Select(match => match.Value).OrderBy(item => item, StringComparer.Ordinal).ToArray();
}

[CollectionDefinition("Localization", DisableParallelization = true)]
public class LocalizationCollection;
