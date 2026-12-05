using System.Net;
using LyrHifi.Ui.Localization;
using Microsoft.Extensions.Localization;

namespace LyrHifi.Ui.Services;

/// <summary>The texts shown for a failed request.</summary>
public static class ApiErrorText
{
    /// <summary>
    /// The message for a failed request: the text of an expired session or of an error code with a fixed meaning
    /// (<c>errors.codes.&lt;code&gt;</c>), else the server's message, else <paramref name="fallback"/>.
    /// </summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <param name="error">What the request threw.</param>
    /// <param name="fallback">The text when the error carries none; <c>errors.generic</c> when absent.</param>
    /// <returns>The message.</returns>
    public static string ApiErrorMessage(this IStringLocalizer<Strings> localizer, Exception error, string? fallback = null)
    {
        if (error is ApiException api)
        {
            if (api.Status == HttpStatusCode.Unauthorized)
            {
                return localizer["errors.sessionExpired"];
            }
            if (api.Code is not null)
            {
                var known = localizer["errors.codes." + api.Code];
                if (!known.ResourceNotFound)
                {
                    return known;
                }
            }
            if (!string.IsNullOrWhiteSpace(api.ServerMessage))
            {
                return api.ServerMessage;
            }
        }
        return fallback ?? localizer["errors.generic"];
    }

    /// <summary>The stable code of the error body of a failed request.</summary>
    /// <param name="error">What the request threw.</param>
    /// <returns>The code, or <see langword="null"/>.</returns>
    public static string? ApiErrorCode(this Exception error) => (error as ApiException)?.Code;
}
