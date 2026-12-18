namespace ArgosSharp.Desktop.Shared;

/// <summary>
/// UI localization boundary. The Desktop layer owns languages; Domain and
/// Application contracts remain unchanged.
/// </summary>
public interface IDesktopLocalizer
{
    IReadOnlyList<UiLanguage> SupportedLanguages { get; }

    string CurrentLanguage { get; }

    string Get(string key, params object[] arguments);

    string ResolveErrorMessage(string? message);

    void SetLanguage(string code);

    event EventHandler? LanguageChanged;
}

public sealed record UiLanguage(string Code, string DisplayName);
