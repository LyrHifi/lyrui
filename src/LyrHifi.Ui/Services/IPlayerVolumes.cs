using LyrHifi.Ui.Models;

namespace LyrHifi.Ui.Services;

/// <summary>
/// Opens the volume of a player of the server for the Player page. <see cref="ServerPlayerVolumes"/>, registered by
/// <see cref="UiServiceCollectionExtensions.AddLyrUi"/>, shows the volume the server reports and sends the changes to
/// the server. A host that plays through LyrDSP itself registers its own after <c>AddLyrUi</c> to drive the volume of
/// its player on its device: <see cref="PlayerEntry.LyrDspPlayerId"/> tells which player of the server is its own, and
/// it opens the other players with <see cref="ServerPlayerVolumes"/>.
/// </summary>
public interface IPlayerVolumes
{
    /// <summary>Opens the volume of <paramref name="player"/>; the page disposes it when it follows another player.</summary>
    /// <param name="player">The player of the server.</param>
    /// <returns>The volume.</returns>
    IPlayerVolume Open(PlayerEntry player);
}

/// <summary>The volume of one player as the Player page shows and changes it.</summary>
public interface IPlayerVolume : IDisposable
{
    /// <summary>The volume shown; <see langword="null"/> until it is known.</summary>
    PlayerVolume? Volume { get; }

    /// <summary>Raised when <see cref="Volume"/> changed; it can be raised outside the renderer's thread.</summary>
    event Action? Changed;

    /// <summary>Takes the volume the server reports in each state of the player.</summary>
    /// <param name="volume">The volume of the server.</param>
    void Take(PlayerVolume volume);

    /// <summary>Sets the level.</summary>
    /// <param name="level">The level in dB, one of <see cref="PlayerVolume.Scale"/>; <see langword="null"/> is silence.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the level is taken.</returns>
    Task SetLevelAsync(double? level, CancellationToken cancellationToken);

    /// <summary>Mutes or unmutes.</summary>
    /// <param name="muted">Whether the player is muted.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the change is taken.</returns>
    Task SetMutedAsync(bool muted, CancellationToken cancellationToken);
}
