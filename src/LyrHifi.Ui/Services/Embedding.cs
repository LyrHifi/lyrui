using System.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The pages inside LyrDroid, which opens them in its WebView with <c>?embedded=light</c> or <c>?embedded=dark</c>,
/// the theme of the app, and with the language of the phone. Embedded, the pages take the theme of the app and the
/// session the app opened: they have no choice of the language and no sign out. The address the pages start from
/// decides it for as long as they run.
/// </summary>
/// <param name="navigation">The navigation of the pages, as they start.</param>
public sealed class Embedding(NavigationManager navigation)
{
    /// <summary>The query parameter that carries the theme of the app.</summary>
    private const string Parameter = "embedded";

    /// <summary>The theme of the app the pages are in; <see langword="null"/> in a browser, where the pages follow the
    /// system.</summary>
    public ThemeMode? Theme { get; } = HttpUtility.ParseQueryString(new Uri(navigation.Uri).Query)[Parameter] switch
    {
        "light" => ThemeMode.Light,
        "dark" => ThemeMode.Dark,
        _ => null,
    };

    /// <summary>The pages are inside LyrDroid.</summary>
    public bool Embedded => Theme is not null;

    /// <summary>Gives the pages the theme of the app before they start; in a browser they keep following the
    /// system.</summary>
    /// <param name="themes">The theme of the pages.</param>
    /// <returns>A task that completes when the theme is applied.</returns>
    public async Task ApplyThemeAsync(IThemeService themes)
    {
        if (Theme is { } theme)
        {
            await themes.SetThemeAsync(theme);
        }
    }
}
