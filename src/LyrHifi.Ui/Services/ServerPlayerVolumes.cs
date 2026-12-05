using LyrHifi.Ui.Models;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The volumes of the players as the server reports them, changed with the commands of <see cref="IPlayerControlApi"/>.
/// </summary>
/// <param name="api">The player section of the server API.</param>
public sealed class ServerPlayerVolumes(IPlayerControlApi api) : IPlayerVolumes
{
    /// <inheritdoc />
    public IPlayerVolume Open(PlayerEntry player) => new ServerPlayerVolume(api, player.Id);

    /// <summary>The volume of one player as the server reports it.</summary>
    private sealed class ServerPlayerVolume(IPlayerControlApi api, string playerId) : IPlayerVolume
    {
        /// <inheritdoc />
        public PlayerVolume? Volume { get; private set; }

        /// <inheritdoc />
        public event Action? Changed;

        /// <inheritdoc />
        public void Take(PlayerVolume volume)
        {
            // Each state brings its own scale: an equal one changes nothing.
            if (Volume is { } shown && (shown.Kind, shown.Value, shown.Muted) == (volume.Kind, volume.Value, volume.Muted)
                && (shown.Scale ?? []).SequenceEqual(volume.Scale ?? []))
            {
                return;
            }
            Volume = volume;
            Changed?.Invoke();
        }

        /// <inheritdoc />
        public Task SetLevelAsync(double? level, CancellationToken cancellationToken) =>
            api.SendCommandAsync(playerId, new PlayerCommand.SetVolume(level), cancellationToken);

        /// <inheritdoc />
        public Task SetMutedAsync(bool muted, CancellationToken cancellationToken) =>
            api.SendCommandAsync(playerId, new PlayerCommand.SetMute(muted), cancellationToken);

        /// <inheritdoc />
        public void Dispose() => Changed = null;
    }
}
