using System.Web;
using Microsoft.AspNetCore.Components;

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

    /// <summary>The query parameter that carries a chosen language into the reload of the pages that applies it.</summary>
    private const string ReloadParameter = "language";

    /// <summary>The selectable languages, each named in its own language.</summary>
    public static IReadOnlyList<UiLanguage> All { get; } = [new("en", "English", "en-US"), new("it", "Italiano", "it-IT")];

    /// <summary>The language of <paramref name="code"/>, or the default one.</summary>
    /// <param name="code">A language code, possibly unknown or absent.</param>
    /// <returns>The language.</returns>
    public static UiLanguage Find(string? code) => All.FirstOrDefault(language => language.Code == code) ?? All[0];

    /// <summary>
    /// The address that reloads the current page in <paramref name="code"/>. The host keeps the language when the pages start from it, as
    /// <see cref="Chosen"/> tells: a reload the user refuses, to keep unsaved changes, keeps nothing.
    /// </summary>
    /// <param name="navigation">The navigation of the pages.</param>
    /// <param name="code">The code of a language of <see cref="All"/>.</param>
    /// <returns>The absolute address.</returns>
    public static string ReloadAddress(NavigationManager navigation, string code) => navigation.GetUriWithQueryParameter(ReloadParameter, code);

    /// <summary>The language chosen for the reload the pages started from; none when the pages started otherwise.</summary>
    /// <param name="navigation">The navigation of the pages, as they start.</param>
    /// <returns>The code of a language of <see cref="All"/>, or <see langword="null"/>.</returns>
    public static string? Chosen(NavigationManager navigation)
    {
        var code = ReloadValue(navigation);
        return All.FirstOrDefault(language => language.Code == code)?.Code;
    }

    /// <summary>Removes the language chosen for the reload from the address, once the pages have started from it.</summary>
    /// <param name="navigation">The navigation of the pages, with their router running.</param>
    public static void ClearChosen(NavigationManager navigation)
    {
        if (ReloadValue(navigation) is not null)
        {
            navigation.NavigateTo(navigation.GetUriWithQueryParameter(ReloadParameter, (string?)null), replace: true);
        }
    }

    /// <summary>The value of the parameter of the reload in the current address.</summary>
    private static string? ReloadValue(NavigationManager navigation) => HttpUtility.ParseQueryString(new Uri(navigation.Uri).Query)[ReloadParameter];
}

/// <summary>A language of the interface.</summary>
/// <param name="Code">The code of its texts, as <c>it</c>.</param>
/// <param name="Name">Its name in its own language.</param>
/// <param name="Culture">The culture that formats numbers and dates in it.</param>
public sealed record UiLanguage(string Code, string Name, string Culture);
