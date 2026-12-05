using System.Text.Json.Serialization;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Models;

/// <summary>Log level of the server, from the most severe.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<BridgeLogLevel>))]
public enum BridgeLogLevel
{
    /// <summary>Errors only.</summary>
    Error,

    /// <summary>Warnings and errors.</summary>
    Warn,

    /// <summary>Information, warnings and errors.</summary>
    Info,

    /// <summary>Debugging details too.</summary>
    Debug,

    /// <summary>Everything.</summary>
    Trace,
}

/// <summary>A line of the server log.</summary>
/// <param name="Sequence">Increases by one per line, from 1; the cursor of the next read.</param>
/// <param name="UnixMs">When it was written, in milliseconds since the Unix epoch.</param>
/// <param name="Level">Its level.</param>
/// <param name="Target">The part of the server that wrote it.</param>
/// <param name="PlayerId">The player it concerns.</param>
/// <param name="Message">The text.</param>
public sealed record BridgeLogLine(
    WireU64 Sequence,
    long UnixMs,
    BridgeLogLevel Level,
    string Target,
    string? PlayerId,
    string Message);

/// <summary>A page of server log lines and the sequence of the newest line kept.</summary>
/// <param name="Lines">The lines.</param>
/// <param name="LatestSequence">The sequence of the newest line kept.</param>
public sealed record BridgeLogPage(IReadOnlyList<BridgeLogLine> Lines, WireU64 LatestSequence);

/// <summary>The level of the server log.</summary>
/// <param name="Level">The single level in force; <see langword="null"/> while <c>LYRDSP_LOG_LEVEL</c> sets the filter.</param>
public sealed record LogLevelView(BridgeLogLevel? Level);

/// <summary>A change of the level of the server log.</summary>
/// <param name="Level">The level to set.</param>
public sealed record LogLevelChange(BridgeLogLevel Level);

/// <summary>Log level of a player, from least to most verbose.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PlayerLogLevel>))]
public enum PlayerLogLevel
{
    /// <summary>Warnings and errors.</summary>
    Warn,

    /// <summary>Information, warnings and errors.</summary>
    Info,

    /// <summary>Debug lines and the levels above.</summary>
    Debug,

    /// <summary>Every line.</summary>
    Trace,
}

/// <summary>A page of a player's log lines.</summary>
/// <param name="PlayerId">The player.</param>
/// <param name="Lines">The lines after the requested sequence.</param>
/// <param name="LatestSequence">The sequence of the newest line the player holds.</param>
public sealed record PlayerLogPage(string PlayerId, IReadOnlyList<PlayerLogLine> Lines, WireU64 LatestSequence);

/// <summary>A line of a player's log, relayed by the server.</summary>
/// <param name="Sequence">The place of the line in the player's log.</param>
/// <param name="PlayerJiffies">The player's clock when it wrote the line.</param>
/// <param name="UnixMs">The server's wall time of <paramref name="PlayerJiffies"/>, in milliseconds since the Unix epoch.</param>
/// <param name="Level">The level of the line.</param>
/// <param name="Component">The part of the player that wrote it.</param>
/// <param name="Message">The text.</param>
public sealed record PlayerLogLine(WireU64 Sequence, uint PlayerJiffies, ulong UnixMs, PlayerLogLevel Level, string Component, string Message);

/// <summary>The log level a player applied.</summary>
/// <param name="PlayerId">The player.</param>
/// <param name="Level">The level the player applied.</param>
public sealed record PlayerLogLevelView(string PlayerId, PlayerLogLevel Level);

/// <summary>A change of a player's log level.</summary>
/// <param name="Level">The level to set.</param>
public sealed record PlayerLogLevelChange(PlayerLogLevel Level);
