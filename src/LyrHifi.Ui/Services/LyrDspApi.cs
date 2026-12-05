using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LyrHifi.Ui.Models;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Services;

/// <summary>
/// Client of the server API, except the session (<see cref="AuthState"/>). Requests carry the session cookie the
/// host's <see cref="HttpClient"/> keeps; those that change state also send the CSRF token. An answer that refuses
/// the session ends it in <see cref="AuthState"/>, which brings the pages back to the login. A failed request throws
/// <see cref="ApiException"/>, also for an answer that is not the expected model, or <see cref="HttpRequestException"/>
/// when the server is out of reach.
/// </summary>
/// <param name="http">The client of the server API, with its cookies.</param>
/// <param name="auth">The session.</param>
public sealed class LyrDspApi(HttpClient http, AuthState auth) : IPlayerControlApi
{
    private Task<ProfileCatalog>? catalog;

    /// <summary>The public health check.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Whether the audio engine is ready.</returns>
    public Task<HealthResponse> GetHealthAsync(CancellationToken cancellationToken = default) =>
        SendAsync<HealthResponse>(HttpMethod.Get, "api/health", null, cancellationToken);

    /// <summary>What the installation fixed at start.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Version, listeners, timeouts and engines.</returns>
    public Task<SystemInfo> GetSystemAsync(CancellationToken cancellationToken = default) =>
        SendAsync<SystemInfo>(HttpMethod.Get, "api/system", null, cancellationToken);

    /// <summary>Checks both engines again.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new check.</returns>
    public Task<EngineCheck> VerifyEngineAsync(CancellationToken cancellationToken = default) =>
        SendAsync<EngineCheck>(HttpMethod.Post, "api/engine/verify", EmptyObject, cancellationToken);

    /// <summary>Checks that the server reaches a music source.</summary>
    /// <param name="address">The SlimProto address of the source.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The result of the check.</returns>
    public Task<SourceCheck> CheckSourceAsync(IPEndPoint address, CancellationToken cancellationToken = default) =>
        SendAsync<SourceCheck>(HttpMethod.Post, "api/settings/source-check", Json(new SourceCheckRequest(address)), cancellationToken);

    /// <summary>Records that the first-start procedure has been completed.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes with the request.</returns>
    public Task CompleteWizardAsync(CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, "api/setup/wizard", EmptyObject, cancellationToken);

    /// <summary>The connected players.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The players.</returns>
    public Task<List<PlayerStatus>> GetPlayersAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<PlayerStatus>>(HttpMethod.Get, "api/players", null, cancellationToken);

    /// <summary>The FIR impulses of the library.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The impulses.</returns>
    public Task<List<FirImpulse>> GetImpulsesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<FirImpulse>>(HttpMethod.Get, "api/fir-impulses", null, cancellationToken);

    /// <summary>Imports a file as a new impulse.</summary>
    /// <param name="name">The name of the impulse.</param>
    /// <param name="file">The file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The impulse.</returns>
    public Task<FirImpulse> CreateImpulseAsync(string name, ImpulseFile file, CancellationToken cancellationToken = default) =>
        SendAsync<FirImpulse>(HttpMethod.Post, $"api/fir-impulses?{file.Query}&name={Uri.EscapeDataString(name)}", file.Content(), cancellationToken);

    /// <summary>Imports a file as further variants of an impulse.</summary>
    /// <param name="id">The impulse.</param>
    /// <param name="file">The file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The impulse with its variants.</returns>
    public Task<FirImpulse> AddImpulseVariantAsync(string id, ImpulseFile file, CancellationToken cancellationToken = default) =>
        SendAsync<FirImpulse>(HttpMethod.Post, $"api/fir-impulses/{Uri.EscapeDataString(id)}/variants?{file.Query}", file.Content(), cancellationToken);

    /// <summary>Changes fields of an impulse.</summary>
    /// <param name="id">The impulse.</param>
    /// <param name="change">The fields to change.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The impulse.</returns>
    public Task<FirImpulse> UpdateImpulseAsync(string id, ImpulseUpdate change, CancellationToken cancellationToken = default) =>
        SendAsync<FirImpulse>(HttpMethod.Patch, $"api/fir-impulses/{Uri.EscapeDataString(id)}", Json(change), cancellationToken);

    /// <summary>Deletes an impulse with its variants.</summary>
    /// <param name="id">The impulse.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes with the request.</returns>
    public Task DeleteImpulseAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"api/fir-impulses/{Uri.EscapeDataString(id)}", null, cancellationToken);

    /// <summary>Deletes a variant of an impulse.</summary>
    /// <param name="id">The impulse.</param>
    /// <param name="sampleRateHz">The rate of the variant.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes with the request.</returns>
    public Task DeleteImpulseVariantAsync(string id, uint sampleRateHz, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"api/fir-impulses/{Uri.EscapeDataString(id)}/variants/{sampleRateHz}", null, cancellationToken);

    /// <summary>The reference rates the impulse has no variant for.</summary>
    /// <param name="id">The impulse.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The rates.</returns>
    public Task<SampleRates> GetMissingRatesAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<SampleRates>(HttpMethod.Get, $"api/fir-impulses/{Uri.EscapeDataString(id)}/missing-rates", null, cancellationToken);

    /// <summary>Resamples the impulse to the given rates.</summary>
    /// <param name="id">The impulse.</param>
    /// <param name="rates">The rates of the new variants.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The impulse with the new variants.</returns>
    public Task<FirImpulse> GenerateVariantsAsync(string id, SampleRates rates, CancellationToken cancellationToken = default) =>
        SendAsync<FirImpulse>(HttpMethod.Post, $"api/fir-impulses/{Uri.EscapeDataString(id)}/generate", Json(rates), cancellationToken);

    /// <summary>The frequency response of a variant.</summary>
    /// <param name="id">The impulse.</param>
    /// <param name="sampleRateHz">The rate of the variant.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The response.</returns>
    public Task<VariantResponse> GetVariantResponseAsync(string id, uint sampleRateHz, CancellationToken cancellationToken = default) =>
        SendAsync<VariantResponse>(HttpMethod.Get, $"api/fir-impulses/{Uri.EscapeDataString(id)}/variants/{sampleRateHz}/response", null, cancellationToken);

    /// <summary>The runtime settings.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The settings.</returns>
    public Task<RuntimeSettings> GetSettingsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<RuntimeSettings>(HttpMethod.Get, "api/settings", null, cancellationToken);

    /// <summary>Saves the runtime settings.</summary>
    /// <param name="settings">The settings, with the revision they were edited from.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved settings.</returns>
    public Task<RuntimeSettings> UpdateSettingsAsync(SettingsUpdate settings, CancellationToken cancellationToken = default) =>
        SendAsync<RuntimeSettings>(HttpMethod.Put, "api/settings", Json(settings), cancellationToken);

    /// <summary>The players the server keeps, connected or not.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The players.</returns>
    public Task<List<RegisteredPlayer>> GetRegisteredPlayersAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<RegisteredPlayer>>(HttpMethod.Get, "api/registered-players", null, cancellationToken);

    /// <summary>Removes a player that is not connected, with its settings.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes with the request.</returns>
    public Task ForgetPlayerAsync(string playerId, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"api/players/{Uri.EscapeDataString(playerId)}", null, cancellationToken);

    /// <summary>Assigns a profile to a player, or clears the assignment.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="profileId">The profile, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The assignment.</returns>
    public Task<ProfileAssignmentResponse> AssignProfileAsync(string playerId, string? profileId, CancellationToken cancellationToken = default) =>
        SendAsync<ProfileAssignmentResponse>(HttpMethod.Put, $"api/players/{Uri.EscapeDataString(playerId)}/profile", Json(new AssignmentRequest(profileId)), cancellationToken);

    /// <summary>The saved conversion of a player and its options.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The conversion.</returns>
    public Task<ConversionView> GetConversionAsync(string playerId, CancellationToken cancellationToken = default) =>
        SendAsync<ConversionView>(HttpMethod.Get, $"api/players/{Uri.EscapeDataString(playerId)}/conversion", null, cancellationToken);

    /// <summary>Checks a conversion against the player without saving it.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="conversion">The conversion.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The conversion with its issues.</returns>
    public Task<ConversionView> CheckConversionAsync(string playerId, PlayerConversion conversion, CancellationToken cancellationToken = default) =>
        SendAsync<ConversionView>(HttpMethod.Post, $"api/players/{Uri.EscapeDataString(playerId)}/conversion/check", Json(conversion), cancellationToken);

    /// <summary>Saves the conversion of a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="conversion">The conversion.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved conversion.</returns>
    public Task<ConversionView> SaveConversionAsync(string playerId, PlayerConversion conversion, CancellationToken cancellationToken = default) =>
        SendAsync<ConversionView>(HttpMethod.Put, $"api/players/{Uri.EscapeDataString(playerId)}/conversion", Json(conversion), cancellationToken);

    /// <summary>
    /// Server log lines after the <paramref name="after"/> sequence, the oldest of them or with
    /// <paramref name="newest"/> the newest; <c>0</c> starts from the oldest line kept.
    /// </summary>
    /// <param name="after">The sequence the lines follow.</param>
    /// <param name="level">Only lines at this level or above.</param>
    /// <param name="player">Only lines of this player.</param>
    /// <param name="limit">At most this many lines.</param>
    /// <param name="newest">The newest lines instead of the oldest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The lines.</returns>
    public Task<BridgeLogPage> GetBridgeLogsAsync(
        string after,
        BridgeLogLevel? level = null,
        string? player = null,
        int? limit = null,
        bool newest = false,
        CancellationToken cancellationToken = default)
    {
        var query = $"after={Uri.EscapeDataString(after)}";
        if (level is { } chosen)
        {
            query += $"&level={SnakeCaseEnumConverter<BridgeLogLevel>.Name(chosen)}";
        }
        if (!string.IsNullOrEmpty(player))
        {
            query += $"&player={Uri.EscapeDataString(player)}";
        }
        if (limit is > 0)
        {
            query += $"&limit={limit}";
        }
        if (newest)
        {
            query += "&newest=true";
        }
        return SendAsync<BridgeLogPage>(HttpMethod.Get, $"api/logs?{query}", null, cancellationToken);
    }

    /// <summary>The level of the server log.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The level, absent when set at the start of the server.</returns>
    public Task<LogLevelView> GetBridgeLogLevelAsync(CancellationToken cancellationToken = default) =>
        SendAsync<LogLevelView>(HttpMethod.Get, "api/log-level", null, cancellationToken);

    /// <summary>Sets the level of the server log.</summary>
    /// <param name="level">The level.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The level set.</returns>
    public Task<LogLevelView> SetBridgeLogLevelAsync(BridgeLogLevel level, CancellationToken cancellationToken = default) =>
        SendAsync<LogLevelView>(HttpMethod.Put, "api/log-level", Json(new LogLevelChange(level)), cancellationToken);

    /// <summary>A page of a player's log lines after a sequence.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="after">The sequence the lines follow.</param>
    /// <param name="limit">At most this many lines.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The lines.</returns>
    public Task<PlayerLogPage> GetPlayerLogsAsync(string playerId, string after, int limit = 32, CancellationToken cancellationToken = default) =>
        SendAsync<PlayerLogPage>(
            HttpMethod.Get,
            $"api/players/{Uri.EscapeDataString(playerId)}/logs?after={Uri.EscapeDataString(after)}&limit={limit}",
            null,
            cancellationToken);

    /// <summary>Sets the log level of a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="level">The level.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The level the player applied.</returns>
    public Task<PlayerLogLevelView> SetPlayerLogLevelAsync(string playerId, PlayerLogLevel level, CancellationToken cancellationToken = default) =>
        SendAsync<PlayerLogLevelView>(HttpMethod.Put, $"api/players/{Uri.EscapeDataString(playerId)}/log-level", Json(new PlayerLogLevelChange(level)), cancellationToken);

    /// <summary>The catalog of the profile elements; it is fixed while the server runs, so it is read once successfully.</summary>
    /// <returns>The catalog.</returns>
    public Task<ProfileCatalog> GetProfileCatalogAsync()
    {
        // A read that failed is not kept: the next call reads again.
        if (catalog is null || catalog.IsFaulted || catalog.IsCanceled)
        {
            catalog = SendAsync<ProfileCatalog>(HttpMethod.Get, "api/profiles/catalog", null, CancellationToken.None);
        }
        return catalog;
    }

    /// <summary>The saved profiles with their players.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The profiles.</returns>
    public Task<List<ProfileListing>> GetProfilesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<ProfileListing>>(HttpMethod.Get, "api/profiles", null, cancellationToken);

    /// <summary>A saved profile.</summary>
    /// <param name="id">The profile.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The profile.</returns>
    public Task<AudioProfile> GetProfileAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<AudioProfile>(HttpMethod.Get, $"api/profiles/{Uri.EscapeDataString(id)}", null, cancellationToken);

    /// <summary>The document of a profile as a file to export.</summary>
    /// <param name="id">The profile.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The document.</returns>
    public Task<ProfileDocument> ExportProfileAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<ProfileDocument>(HttpMethod.Get, $"api/profiles/{Uri.EscapeDataString(id)}/export", null, cancellationToken);

    /// <summary>Deletes a profile.</summary>
    /// <param name="id">The profile.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes with the request.</returns>
    public Task DeleteProfileAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"api/profiles/{Uri.EscapeDataString(id)}", null, cancellationToken);

    /// <summary>Creates a profile when <paramref name="profile"/> is <see langword="null"/>, otherwise updates it at its current revision.</summary>
    /// <param name="document">The document.</param>
    /// <param name="profile">The saved profile the document was edited from.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved profile.</returns>
    public Task<AudioProfile> SaveProfileAsync(ProfileDocument document, AudioProfile? profile, CancellationToken cancellationToken = default) =>
        profile is null
            ? SendAsync<AudioProfile>(HttpMethod.Post, "api/profiles", Json(document), cancellationToken)
            : SendAsync<AudioProfile>(HttpMethod.Put, $"api/profiles/{Uri.EscapeDataString(profile.Id)}", Json(new ProfileUpdate(profile.Revision, document)), cancellationToken);

    /// <summary>Reads a profile file without saving it.</summary>
    /// <param name="json">The text of the file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The document and whether it would save.</returns>
    public Task<ProfileImportPreview> PreviewProfileImportAsync(string json, CancellationToken cancellationToken = default) =>
        SendAsync<ProfileImportPreview>(
            HttpMethod.Post,
            "api/profiles/import-preview",
            new StringContent(json, new MediaTypeHeaderValue("application/json")),
            cancellationToken);

    /// <summary>Computes the frequency response of a document, or of one of its elements.</summary>
    /// <param name="request">The document, what the response covers, the id of the request and the analysis rate.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The response.</returns>
    public Task<ProfileResponse> GetProfileResponseAsync(ResponseRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<ProfileResponse>(HttpMethod.Post, "api/profiles/response", Json(request), cancellationToken);

    /// <inheritdoc />
    public Task<ControlInfo> GetControlAsync(CancellationToken cancellationToken = default) =>
        SendAsync<ControlInfo>(HttpMethod.Get, "api/player", null, cancellationToken);

    /// <inheritdoc />
    public Task<List<PlayerEntry>> GetControlPlayersAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<PlayerEntry>>(HttpMethod.Get, "api/player/players", null, cancellationToken);

    /// <inheritdoc />
    public Task<PlayerSnapshot> GetPlayerAsync(string playerId, CancellationToken cancellationToken = default) =>
        SendAsync<PlayerSnapshot>(HttpMethod.Get, $"api/player/{Uri.EscapeDataString(playerId)}", null, cancellationToken);

    /// <inheritdoc />
    public Task<QueuePage> GetQueueAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<QueuePage>(
            HttpMethod.Get,
            FormattableString.Invariant($"api/player/{Uri.EscapeDataString(playerId)}/queue?offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task SendCommandAsync(string playerId, PlayerCommand command, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"api/player/{Uri.EscapeDataString(playerId)}/command", Json<PlayerCommand>(command), cancellationToken);

    /// <inheritdoc />
    public Task<Page<Artist>> GetArtistsAsync(int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Artist>>(HttpMethod.Get, LibraryPath("artists", null, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Album>> GetAlbumsAsync(int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Album>>(HttpMethod.Get, LibraryPath("albums", null, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Track>> GetTracksAsync(int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Track>>(HttpMethod.Get, LibraryPath("tracks", null, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Genre>> GetGenresAsync(int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Genre>>(HttpMethod.Get, LibraryPath("genres", null, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Playlist>> GetPlaylistsAsync(int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Playlist>>(HttpMethod.Get, LibraryPath("playlists", null, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Album>> GetNewMusicAsync(int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Album>>(HttpMethod.Get, LibraryPath("new-music", null, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Album>> GetRecentlyPlayedAsync(int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Album>>(HttpMethod.Get, LibraryPath("recently-played", null, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<CatalogItem>> GetFavoritesAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<CatalogItem>>(
            HttpMethod.Get,
            FormattableString.Invariant($"api/player/{Uri.EscapeDataString(playerId)}/favorites?offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task<Page<CatalogItem>> GetFolderAsync(
        string playerId, string folderRef, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<CatalogItem>>(
            HttpMethod.Get,
            FormattableString.Invariant(
                $"api/player/{Uri.EscapeDataString(playerId)}/folders/{Uri.EscapeDataString(folderRef)}?offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task<Page<Service>> GetServicesAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Service>>(
            HttpMethod.Get,
            FormattableString.Invariant($"api/player/{Uri.EscapeDataString(playerId)}/services?offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task<CatalogDetail> GetServiceAsync(
        string playerId, string serviceRef, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<CatalogDetail>(
            HttpMethod.Get,
            FormattableString.Invariant(
                $"api/player/{Uri.EscapeDataString(playerId)}/services/{Uri.EscapeDataString(serviceRef)}?offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task<Page<CatalogItem>> SearchServiceAsync(
        string playerId, string serviceRef, string text, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<CatalogItem>>(
            HttpMethod.Get,
            FormattableString.Invariant(
                $"api/player/{Uri.EscapeDataString(playerId)}/services/{Uri.EscapeDataString(serviceRef)}/search?text={Uri.EscapeDataString(text)}&offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task<CatalogDetail> GetRadioAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<CatalogDetail>(
            HttpMethod.Get,
            FormattableString.Invariant($"api/player/{Uri.EscapeDataString(playerId)}/radio?offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task<Page<CatalogItem>> SearchRadioAsync(
        string playerId, string text, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<CatalogItem>>(
            HttpMethod.Get,
            FormattableString.Invariant(
                $"api/player/{Uri.EscapeDataString(playerId)}/radio/search?text={Uri.EscapeDataString(text)}&offset={offset}&count={count}"),
            null,
            cancellationToken);

    /// <inheritdoc />
    public Task<ArtistDetail> GetArtistAsync(string artistRef, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<ArtistDetail>(HttpMethod.Get, LibraryPath("artists", artistRef, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<AlbumDetail> GetAlbumAsync(string albumRef, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<AlbumDetail>(HttpMethod.Get, LibraryPath("albums", albumRef, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<GenreDetail> GetGenreAsync(string genreRef, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<GenreDetail>(HttpMethod.Get, LibraryPath("genres", genreRef, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<PlaylistDetail> GetPlaylistAsync(string playlistRef, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<PlaylistDetail>(HttpMethod.Get, LibraryPath("playlists", playlistRef, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Artist>> SearchArtistsAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Artist>>(HttpMethod.Get, SearchPath(playerId, "artists", text, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Album>> SearchAlbumsAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Album>>(HttpMethod.Get, SearchPath(playerId, "albums", text, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Track>> SearchTracksAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Track>>(HttpMethod.Get, SearchPath(playerId, "tracks", text, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public Task<Page<Playlist>> SearchPlaylistsAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default) =>
        SendAsync<Page<Playlist>>(HttpMethod.Get, SearchPath(playerId, "playlists", text, offset, count), null, cancellationToken);

    /// <inheritdoc />
    public async Task<ActionOutcome> PlayAsync(string playerId, ItemPlay play, CancellationToken cancellationToken = default) =>
        (await SendAsync<ItemPlayResult>(
            HttpMethod.Post, $"api/player/{Uri.EscapeDataString(playerId)}/play", Json(play), cancellationToken)).Outcome;

    /// <inheritdoc />
    public Task EditPlaylistAsync(string playlistRef, PlaylistEdit edit, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"api/playlists/{Uri.EscapeDataString(playlistRef)}/edit", Json<PlaylistEdit>(edit), cancellationToken);

    /// <inheritdoc />
    public string ImageUrl(string key, ImageSize size) =>
        $"api/images/{Uri.EscapeDataString(key)}?size={SnakeCaseEnumConverter<ImageSize>.Name(size)}";

    /// <summary>
    /// The address of a list of the library of <paramref name="kind"/>, or of the item <paramref name="itemRef"/> of that
    /// kind, with the page from <paramref name="offset"/>.
    /// </summary>
    private static string LibraryPath(string kind, string? itemRef, int offset, int count) =>
        FormattableString.Invariant(
            $"api/library/{kind}{(itemRef is null ? "" : "/" + Uri.EscapeDataString(itemRef))}?offset={offset}&count={count}");

    /// <summary>
    /// The address of the matches of <paramref name="kind"/> of the search of <paramref name="text"/> for a player,
    /// with the page from <paramref name="offset"/>.
    /// </summary>
    private static string SearchPath(string playerId, string kind, string text, int offset, int count) =>
        FormattableString.Invariant(
            $"api/player/{Uri.EscapeDataString(playerId)}/search/{kind}?text={Uri.EscapeDataString(text)}&offset={offset}&count={count}");

    /// <summary>The body <c>{}</c> of the requests that change state without data.</summary>
    private static StringContent EmptyObject => new("{}", new MediaTypeHeaderValue("application/json"));

    /// <summary>The JSON body of a model.</summary>
    private static JsonContent Json<T>(T value) => JsonContent.Create(value, UiJson.Info<T>());

    /// <summary>Sends a request and reads the model of its answer.</summary>
    private async Task<T> SendAsync<T>(HttpMethod method, string uri, HttpContent? content, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, content, cancellationToken);
        return await ApiException.ReadAsync<T>(response, cancellationToken);
    }

    /// <summary>Sends a request whose answer has no body to read.</summary>
    private async Task SendAsync(HttpMethod method, string uri, HttpContent? content, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, content, cancellationToken);
        await ApiException.EnsureSuccessAsync(response, cancellationToken);
    }

    /// <summary>Sends a request with the CSRF token when it changes state, and ends the session the server refused.</summary>
    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string uri, HttpContent? content, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri) { Content = content };
        if (method != HttpMethod.Get && method != HttpMethod.Head && auth.CsrfToken is { } token)
        {
            request.Headers.Add("X-CSRF-Token", token);
        }
        var response = await http.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            auth.ClearSession();
        }
        return response;
    }
}
