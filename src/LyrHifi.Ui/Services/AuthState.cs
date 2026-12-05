using System.Net;
using System.Net.Http.Json;
using LyrHifi.Ui.Models;
using Microsoft.Extensions.Logging;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The administrator session and the first-start state. The session is an HttpOnly cookie the host's
/// <see cref="HttpClient"/> sends; the CSRF token is kept in memory only.
/// </summary>
/// <param name="http">The client of the server API, with its cookies.</param>
/// <param name="logger">Where an unreachable server is reported.</param>
public sealed class AuthState(HttpClient http, ILogger<AuthState> logger)
{
    private Task? restoring;

    /// <summary>A session exists.</summary>
    public bool Authenticated { get; private set; }

    /// <summary>The server has an administrator password: a session needs the login.</summary>
    public bool LoginRequired { get; private set; } = true;

    /// <summary>The first-start procedure has not been completed.</summary>
    public bool WizardRequired { get; private set; }

    /// <summary>True until the first session restore completes.</summary>
    public bool Initializing { get; private set; } = true;

    /// <summary>The <c>X-CSRF-Token</c> of the session, sent by every request that changes state.</summary>
    internal string? CsrfToken { get; private set; }

    /// <summary>Raised when any of the states above changes.</summary>
    public event Action? Changed;

    /// <summary>
    /// Reads the setup state and the current session, opening one when the server needs no password; calls made
    /// meanwhile share the restore in flight. Only a server that answers and refuses the session ends it: a server
    /// out of reach leaves the session as it was.
    /// </summary>
    /// <returns>A task that completes with the restore.</returns>
    public Task RestoreSessionAsync()
    {
        if (restoring is not null)
        {
            return restoring;
        }
        var restore = Restore();
        restoring = restore.IsCompleted ? null : restore;
        return restore;

        async Task Restore()
        {
            try
            {
                using var setupResponse = await http.GetAsync("api/setup");
                var setup = await ApiException.ReadAsync<SetupState>(setupResponse, CancellationToken.None);
                LoginRequired = setup.LoginRequired;
                WizardRequired = setup.WizardRequired;
                using var sessionResponse = await http.GetAsync("api/auth/session");
                var session = sessionResponse.StatusCode == HttpStatusCode.Unauthorized && !setup.LoginRequired
                    ? await OpenAsync(string.Empty)
                    : await ApiException.ReadAsync<AuthSession>(sessionResponse, CancellationToken.None);
                Authenticated = session.Authenticated;
                CsrfToken = session.CsrfToken;
            }
            catch (ApiException error) when (error.Status == HttpStatusCode.Unauthorized)
            {
                Authenticated = false;
                CsrfToken = null;
            }
            catch (Exception error) when (error is ApiException or HttpRequestException)
            {
                logger.LogWarning(error, "Session unavailable");
            }
            finally
            {
                restoring = null;
                Initializing = false;
                Changed?.Invoke();
            }
        }
    }

    /// <summary>Restores the session and tells whether one exists; with the server out of reach it keeps the last known answer.</summary>
    /// <returns>Whether a session exists.</returns>
    public async Task<bool> EnsureAuthenticatedAsync()
    {
        await RestoreSessionAsync();
        return Authenticated;
    }

    /// <summary>Opens a session with the administrator password.</summary>
    /// <param name="password">The password.</param>
    /// <returns>A task that completes when the session is open.</returns>
    /// <exception cref="ApiException">The server refused the password (code <c>wrong_password</c>) or failed.</exception>
    public async Task LoginAsync(string password)
    {
        var session = await OpenAsync(password);
        Authenticated = session.Authenticated;
        CsrfToken = session.CsrfToken;
        Changed?.Invoke();
    }

    /// <summary>Closes the session on the server; the session ends here also when the server fails.</summary>
    /// <returns>A task that completes when the server answered.</returns>
    public async Task LogoutAsync()
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");
            if (CsrfToken is not null)
            {
                request.Headers.Add("X-CSRF-Token", CsrfToken);
            }
            using var response = await http.SendAsync(request);
            await ApiException.EnsureSuccessAsync(response, CancellationToken.None);
        }
        finally
        {
            ClearSession();
        }
    }

    /// <summary>Ends the session here, as when the server refused it.</summary>
    public void ClearSession()
    {
        Authenticated = false;
        CsrfToken = null;
        Changed?.Invoke();
    }

    /// <summary>Records that the first-start procedure has been completed on the server.</summary>
    public void CompleteWizard()
    {
        WizardRequired = false;
        Changed?.Invoke();
    }

    /// <summary>Sends the login and returns the session it opened.</summary>
    private async Task<AuthSession> OpenAsync(string password)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(password), UiJson.Info<LoginRequest>());
        return await ApiException.ReadAsync<AuthSession>(response, CancellationToken.None);
    }
}
