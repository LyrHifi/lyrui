using LyrHifi.Ui.Models;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The player section of the server API: the control of the server, the commands of its players, their queues,
/// browsing, playlists and images. Every request fails with the error <c>control_inactive</c> while the connector
/// carries no control.
/// </summary>
public interface IPlayerControlApi
{
    /// <summary>The control of the server: its kind, state and capabilities.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The control.</returns>
    Task<ControlInfo> GetControlAsync(CancellationToken cancellationToken = default);

    /// <summary>The players of the server, for the selector.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The players.</returns>
    Task<List<PlayerEntry>> GetControlPlayersAsync(CancellationToken cancellationToken = default);

    /// <summary>What a player shows now.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The player.</returns>
    Task<PlayerSnapshot> GetPlayerAsync(string playerId, CancellationToken cancellationToken = default);

    /// <summary>A page of the queue of a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="offset">The index of the first item.</param>
    /// <param name="count">Most items returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<QueuePage> GetQueueAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>Sends a command to a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server took the command.</returns>
    Task SendCommandAsync(string playerId, PlayerCommand command, CancellationToken cancellationToken = default);

    /// <summary>Takes a step of a browsing session.</summary>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>What the step leads to.</returns>
    Task<BrowseOutcome> BrowseAsync(BrowseStep step, CancellationToken cancellationToken = default);

    /// <summary>A page of the current level of a browsing session.</summary>
    /// <param name="session">The session, chosen by the client for each page that browses.</param>
    /// <param name="playerId">The player the session browses for.</param>
    /// <param name="offset">The index of the first item.</param>
    /// <param name="count">Most items returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<BrowsePage> GetBrowsePageAsync(string session, string playerId, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>Changes a saved playlist.</summary>
    /// <param name="playlistId">The playlist.</param>
    /// <param name="edit">The change.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server made the change.</returns>
    Task EditPlaylistAsync(string playlistId, PlaylistEdit edit, CancellationToken cancellationToken = default);

    /// <summary>The address of an image of the server, relative to the base of the API, for an <c>img</c> element.</summary>
    /// <param name="key">The key of the image, from the model.</param>
    /// <param name="size">The size.</param>
    /// <returns>The address.</returns>
    string ImageUrl(string key, ImageSize size);
}
