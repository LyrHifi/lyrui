using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models;

/// <summary>The public health check: whether the audio engine is ready.</summary>
/// <param name="Status">Always <c>ok</c>.</param>
/// <param name="AudioReady">The SoX engine passed its startup verification.</param>
/// <param name="AudioProblems">Why the SoX engine failed its startup verification; absent when audio is ready.</param>
public sealed record HealthResponse(
    string Status,
    bool AudioReady,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? AudioProblems = null);

/// <summary>A login with the administrator password.</summary>
/// <param name="Password">The password.</param>
public sealed record LoginRequest(string Password)
{
    /// <summary>Lists nothing: the password never reaches a log.</summary>
    private bool PrintMembers(System.Text.StringBuilder builder) => false;
}

/// <summary>A valid session and the CSRF token its state-changing requests send.</summary>
/// <param name="Authenticated">Always <see langword="true"/>.</param>
/// <param name="CsrfToken">The value of the <c>X-CSRF-Token</c> header.</param>
public sealed record AuthSession(bool Authenticated, string CsrfToken);

/// <summary>What the first-start procedure still needs.</summary>
/// <param name="LoginRequired">The server has an administrator password: a session needs the login.</param>
/// <param name="WizardRequired">The first-start procedure has not been completed yet.</param>
public sealed record SetupState(bool LoginRequired, bool WizardRequired);
