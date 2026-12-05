namespace LyrHifi.Ui.Services;

/// <summary>The language of the interface, chosen by the user and kept by the host.</summary>
public interface IUiLanguage
{
    /// <summary>The code of the language in use, one of <see cref="UiLanguages.All"/>.</summary>
    string Current { get; }

    /// <summary>Keeps <paramref name="code"/> as the language and shows the interface in it.</summary>
    /// <param name="code">The code of a language of <see cref="UiLanguages.All"/>.</param>
    /// <returns>A task that completes when the language is applied.</returns>
    Task ChangeAsync(string code);
}

/// <summary>The languages of the interface.</summary>
public static class UiLanguages
{
    /// <summary>The language used when none was chosen.</summary>
    public const string Default = "en";

    /// <summary>The key under which a browser host keeps the choice.</summary>
    public const string StorageKey = "lyrdsp.language";

    /// <summary>The selectable languages, each named in its own language.</summary>
    public static IReadOnlyList<UiLanguage> All { get; } = [new("en", "English", "en-US"), new("it", "Italiano", "it-IT")];

    /// <summary>The language of <paramref name="code"/>, or the default one.</summary>
    /// <param name="code">A language code, possibly unknown or absent.</param>
    /// <returns>The language.</returns>
    public static UiLanguage Find(string? code) => All.FirstOrDefault(language => language.Code == code) ?? All[0];
}

/// <summary>A language of the interface.</summary>
/// <param name="Code">The code of its texts, as <c>it</c>.</param>
/// <param name="Name">Its name in its own language.</param>
/// <param name="Culture">The culture that formats numbers and dates in it.</param>
public sealed record UiLanguage(string Code, string Name, string Culture);
