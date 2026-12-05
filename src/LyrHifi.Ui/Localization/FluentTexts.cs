using System.Globalization;
using System.Resources;
using Microsoft.FluentUI.AspNetCore.Components;

namespace LyrHifi.Ui.Localization;

/// <summary>
/// The texts that FluentUI components render on their own, such as the close button of a toast, read from
/// <see cref="Strings"/> under <c>fluentui.</c> followed by the FluentUI key; a key without an entry keeps the
/// FluentUI text.
/// </summary>
internal sealed class FluentTexts : IFluentLocalizer
{
    private readonly ResourceManager resources = new(typeof(Strings));

    /// <inheritdoc />
    public string this[string key, params object[] arguments] =>
        resources.GetString("fluentui." + key, CultureInfo.CurrentUICulture) is { } text
            ? string.Format(CultureInfo.CurrentCulture, text, arguments)
            : IFluentLocalizer.GetDefault(key, arguments);
}
