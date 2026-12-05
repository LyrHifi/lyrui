using System.Text.Json;
using LyrHifi.Ui.Models;
using Microsoft.Extensions.Logging;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The live state of players and settings, kept up to date through the <see cref="ILiveChannel"/> while a session
/// exists. On every opening of the channel the state is read whole with its revision; then each published state with
/// a higher revision replaces it, and a skipped revision reads the whole state again. When the server refuses the
/// session the channel stops, and the session is checked: the pages go to the login only when the server ends it.
/// </summary>
/// <remarks>
/// A player, or the settings, equal to the ones already shown keeps the same instance, and a state equal to the one
/// shown raises nothing: a page compares instances with <see cref="object.ReferenceEquals"/> to skip work on what
/// did not change. <see cref="Changed"/> can be raised outside the renderer's thread: a component handles it with
/// <c>InvokeAsync(StateHasChanged)</c>.
/// </remarks>
public sealed class LiveState : IDisposable
{
    private readonly ILiveChannel channel;
    private readonly AuthState auth;
    private readonly ILogger<LiveState> logger;
    private readonly Dictionary<string, (PlayerStatus Player, byte[] Json)> players = [];
    private byte[] settingsJson = [];
    private CancellationTokenSource? running;

    /// <summary>Connects the state to the channel and follows the session.</summary>
    /// <param name="channel">The connection to the live hub.</param>
    /// <param name="auth">The session.</param>
    /// <param name="logger">Where a failed read of the state is reported.</param>
    public LiveState(ILiveChannel channel, AuthState auth, ILogger<LiveState> logger)
    {
        this.channel = channel;
        this.auth = auth;
        this.logger = logger;
        channel.Opened += OnOpened;
        channel.Interrupted += OnInterrupted;
        channel.Refused += OnRefusedAsync;
        channel.Changed += OnChanged;
        auth.Changed += Follow;
        Follow();
    }

    /// <summary>The last state, or <see langword="null"/> before the first one.</summary>
    public ControlSnapshot? Snapshot { get; private set; }

    /// <summary>The revision of <see cref="Snapshot"/>; 0 while the state of a new connection has not arrived.</summary>
    public ulong Revision { get; private set; }

    /// <summary>
    /// True until the first state and while the channel is down: <see cref="Snapshot"/> may be old, and the controls
    /// that write to the server are disabled.
    /// </summary>
    public bool Stale { get; private set; } = true;

    /// <summary>Raised when <see cref="Snapshot"/> or <see cref="Stale"/> changed.</summary>
    public event Action? Changed;

    /// <inheritdoc />
    public void Dispose()
    {
        auth.Changed -= Follow;
        channel.Opened -= OnOpened;
        channel.Interrupted -= OnInterrupted;
        channel.Refused -= OnRefusedAsync;
        channel.Changed -= OnChanged;
        running?.Cancel();
        running?.Dispose();
    }

    /// <summary>Opens the channel while a session exists and closes it when the session ends.</summary>
    private void Follow()
    {
        if (auth.Authenticated && running is null)
        {
            running = new CancellationTokenSource();
            _ = channel.StartAsync(running.Token);
        }
        else if (!auth.Authenticated && running is not null)
        {
            running.Cancel();
            running.Dispose();
            running = null;
            _ = channel.StopAsync();
            MarkStale();
        }
    }

    private Task OnOpened()
    {
        // A server that restarted counts its revisions from 1 again.
        Revision = 0;
        if (running is { } connection)
        {
            _ = RefreshAsync(connection.Token);
        }
        return Task.CompletedTask;
    }

    private Task OnInterrupted()
    {
        MarkStale();
        return Task.CompletedTask;
    }

    private async Task OnRefusedAsync()
    {
        MarkStale();
        if (await auth.EnsureAuthenticatedAsync() && running is { } connection)
        {
            _ = channel.StartAsync(connection.Token);
        }
    }

    private Task OnChanged(ControlSnapshot snapshot, ulong revision)
    {
        if (revision <= Revision)
        {
            return Task.CompletedTask;
        }
        var skipped = Revision != 0 && revision != Revision + 1;
        Apply(snapshot, revision);
        if (skipped && running is { } connection)
        {
            _ = RefreshAsync(connection.Token);
        }
        return Task.CompletedTask;
    }

    /// <summary>Reads the whole state; a failure waits for the next opening of the channel.</summary>
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            var live = await channel.GetSnapshotAsync(cancellationToken);
            if (live.Revision >= Revision)
            {
                Apply(live.Snapshot, live.Revision);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning(error, "Live state unavailable");
        }
    }

    /// <summary>Shows a state, keeping the instances of the parts equal to the ones shown.</summary>
    private void Apply(ControlSnapshot snapshot, ulong revision)
    {
        Revision = revision;
        var json = JsonSerializer.SerializeToUtf8Bytes(snapshot.Settings, UiJson.Info<RuntimeSettings>());
        var sameSettings = Snapshot is not null && json.AsSpan().SequenceEqual(settingsJson);
        var settings = sameSettings ? Snapshot!.Settings : snapshot.Settings;
        settingsJson = json;
        var shown = new List<PlayerStatus>(snapshot.Players.Count);
        var samePlayers = Snapshot is not null && Snapshot.Players.Count == snapshot.Players.Count;
        var seen = new Dictionary<string, (PlayerStatus Player, byte[] Json)>(snapshot.Players.Count);
        foreach (var player in snapshot.Players)
        {
            var playerJson = JsonSerializer.SerializeToUtf8Bytes(player, UiJson.Info<PlayerStatus>());
            var kept = players.TryGetValue(player.Id, out var previous) && playerJson.AsSpan().SequenceEqual(previous.Json)
                ? previous.Player
                : player;
            samePlayers = samePlayers && ReferenceEquals(kept, Snapshot!.Players[shown.Count]);
            shown.Add(kept);
            seen[player.Id] = (kept, playerJson);
        }
        players.Clear();
        foreach (var (id, entry) in seen)
        {
            players[id] = entry;
        }
        var unchanged = sameSettings && samePlayers && Snapshot!.ProfilesVersion == snapshot.ProfilesVersion
            && Snapshot.Control == snapshot.Control;
        if (unchanged && !Stale)
        {
            return;
        }
        if (!unchanged)
        {
            Snapshot = new ControlSnapshot(shown, settings, snapshot.ProfilesVersion, snapshot.Control);
        }
        Stale = false;
        Changed?.Invoke();
    }

    private void MarkStale()
    {
        if (!Stale)
        {
            Stale = true;
            Changed?.Invoke();
        }
    }
}
