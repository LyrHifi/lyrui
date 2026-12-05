using LyrHifi.Ui.Models;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The player section of the live hub (<c>/hubs/live</c>), on the connection of <see cref="ILiveChannel"/>: the
/// players of the server for the selector, and the player the connection follows. The lists and the players share one
/// revision counter: a client ignores one whose revision is not above the highest one it has seen. After each
/// <see cref="ILiveChannel.Opened"/> the client follows its player again and reads the players again.
/// </summary>
public interface IPlayerChannel
{
    /// <summary>Raised with each state of the followed player the server sends (hub event <c>Player</c>).</summary>
    event Func<PlayerSnapshot?, ulong, Task>? PlayerChanged;

    /// <summary>Raised with each list of the players of the server (hub event <c>Players</c>).</summary>
    event Func<List<PlayerEntry>, ulong, Task>? PlayersChanged;

    /// <summary>
    /// Follows a player of the server in place of the one followed so far, or none (hub method <c>Follow</c>).
    /// </summary>
    /// <param name="playerId">The player; <see langword="null"/> to follow none.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The state of the player now, with its revision.</returns>
    Task<PlayerLive> FollowAsync(string? playerId, CancellationToken cancellationToken);

    /// <summary>The players of the server with their revision (hub method <c>Players</c>).</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The players.</returns>
    Task<PlayerListLive> GetPlayersAsync(CancellationToken cancellationToken);
}
