using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Models;

/// <summary>A connected player as the control plane reports it.</summary>
/// <param name="Id">The player id.</param>
/// <param name="Name">The name the player declares.</param>
/// <param name="Status">Always <c>connected</c>: the list holds only players with both connections.</param>
/// <param name="Profile">The id of the assigned profile.</param>
/// <param name="Conversion">The saved conversion and what keeps it from playing.</param>
/// <param name="Info">The player information of its <c>Hello</c>, or of its last <c>PlayerInfoChanged</c>.</param>
/// <param name="Addresses">Where its connections come from.</param>
/// <param name="Capabilities">The formats the player accepts now.</param>
/// <param name="DsdCause">Why the player takes no DSD, when it takes none and the cause is known.</param>
/// <param name="Output">The output the player opened for the playing epoch.</param>
/// <param name="Playback">The last playback status.</param>
/// <param name="Source">The connection to the player's music server.</param>
/// <param name="ProfileRevision">The revision of the assigned profile, and the one the last track was prepared with.</param>
/// <param name="SignalPath">The path of the playing epoch.</param>
/// <param name="CapacityWait">The player waits for a free pipeline before it can play.</param>
/// <param name="PlayerJiffies">The latest reading of the player's clock, in milliseconds.</param>
public sealed record PlayerStatus(
    string Id,
    string Name,
    string Status,
    string? Profile,
    ConversionPresence Conversion,
    PlayerInfo Info,
    PlayerAddresses Addresses,
    Capabilities Capabilities,
    DsdCause? DsdCause,
    OutputDevice? Output,
    PlaybackPresence? Playback,
    SourcePresence Source,
    ProfileRevisionPresence? ProfileRevision,
    SignalPathPresence? SignalPath,
    bool CapacityWait,
    uint PlayerJiffies);

/// <summary>The addresses the player's connections come from, as text.</summary>
/// <param name="Control">The address of the control connection.</param>
/// <param name="Audio">The address of the audio connection; <see langword="null"/> until it is attached.</param>
public sealed record PlayerAddresses(string Control, string? Audio);

/// <summary>The conversion of a connected player and what keeps it from playing with the capabilities it declares now.</summary>
/// <param name="BitPerfect">The player asks for bit perfect.</param>
/// <param name="Issues">Why the saved conversion does not hold.</param>
public sealed record ConversionPresence(bool BitPerfect, IReadOnlyList<ConversionIssue> Issues);

/// <summary>The state of the connection to the player's music server.</summary>
/// <param name="Connected">The session with the source is open.</param>
/// <param name="Error">Why it is not.</param>
/// <param name="VolumeError">Why the source did not take the volume set on the player's device.</param>
public sealed record SourcePresence(bool Connected, string? Error, string? VolumeError);

/// <summary>The revision of the assigned profile, and the one the last track was prepared with.</summary>
/// <param name="Desired">The revision assigned.</param>
/// <param name="Applied">The revision of the last track; <see langword="null"/> until a track uses <paramref name="Desired"/>.</param>
public sealed record ProfileRevisionPresence(long Desired, long? Applied);

/// <summary>The last playback status of a player.</summary>
/// <param name="State">What the player is doing.</param>
/// <param name="Position">The position in the epoch.</param>
/// <param name="PositionQuality">How exact <paramref name="Position"/> is.</param>
/// <param name="OutputFormat">The format of the playing epoch.</param>
/// <param name="BufferedUnits">The audio the player holds.</param>
/// <param name="BufferCapacityUnits">The audio the player's buffer holds when full, in the units of <paramref name="BufferedUnits"/>.</param>
/// <param name="Underruns">Times the player's output ran out of audio while playing, since it connected.</param>
/// <param name="Error">Why the track failed.</param>
/// <param name="ErrorCode">The stable code of <paramref name="Error"/> for a failed track.</param>
/// <param name="Issues">Why the conversion refused the track.</param>
public sealed record PlaybackPresence(
    PlaybackState State,
    WireU64 Position,
    PositionQuality PositionQuality,
    AudioFormat? OutputFormat,
    WireU64 BufferedUnits,
    WireU64? BufferCapacityUnits,
    ulong Underruns,
    string? Error,
    PlaybackErrorCode? ErrorCode,
    IReadOnlyList<ConversionIssue> Issues);

/// <summary>The state of an epoch on the player.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PlaybackState>))]
public enum PlaybackState
{
    /// <summary>The epoch is prepared and playback has not started.</summary>
    Idle,

    /// <summary>Started, filling the output before playing.</summary>
    Buffering,

    /// <summary>The output is playing.</summary>
    Playing,

    /// <summary>Paused, or paused for a time.</summary>
    Paused,

    /// <summary>Waiting for the deadline of a resume.</summary>
    Scheduled,

    /// <summary>A skip in progress.</summary>
    Skipping,

    /// <summary>The player is emptying its output.</summary>
    Draining,

    /// <summary>The output has drained.</summary>
    Ended,

    /// <summary>The epoch was closed by a local output or engine failure.</summary>
    Failed,
}

/// <summary>How the player obtained a reported position.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PositionQuality>))]
public enum PositionQuality
{
    /// <summary>No position is known.</summary>
    Unavailable,

    /// <summary>Computed by the player without an observation of the device.</summary>
    Estimated,

    /// <summary>Observed on the device.</summary>
    Measured,
}

/// <summary>Where a track failed.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PlaybackErrorCode>))]
public enum PlaybackErrorCode
{
    /// <summary>The source, the conversion or the chain.</summary>
    PipelineFailed,

    /// <summary>The output of the player.</summary>
    PlayerOutputFailed,
}

/// <summary>The steps the playing epoch goes through.</summary>
/// <param name="Steps">The stages from the source to the player.</param>
/// <param name="Latency">The common delay the FIRs declare, in samples at the working rate.</param>
/// <param name="CompiledHash">The hash of the compiled chain.</param>
/// <param name="Chain">The steps of <paramref name="Steps"/> the chain runs.</param>
/// <param name="Engine">The SoX build that runs the chain.</param>
/// <param name="BitPerfect">The player asks for bit perfect and the server neither converts the rate nor runs effects.</param>
/// <param name="Live">What the measurements of the stream show at the snapshot.</param>
public sealed record SignalPathPresence(
    IReadOnlyList<SignalStep> Steps,
    LatencyPresence? Latency,
    string CompiledHash,
    StepRange Chain,
    EngineBackend Engine,
    bool BitPerfect,
    SignalLive? Live);

/// <summary>A range of steps, from <paramref name="Start"/> included to <paramref name="End"/> excluded.</summary>
/// <param name="Start">The first step.</param>
/// <param name="End">The step after the last.</param>
public sealed record StepRange(int Start, int End);

/// <summary>A delay in samples at <paramref name="RateHz"/>, and in milliseconds.</summary>
/// <param name="Samples">The delay in samples.</param>
/// <param name="RateHz">The rate of <paramref name="Samples"/>.</param>
/// <param name="Milliseconds">The delay in milliseconds.</param>
public sealed record LatencyPresence(ulong Samples, uint RateHz, double Milliseconds);

/// <summary>The measurements of the playing stream at one instant.</summary>
/// <param name="Front">The decoded source the server holds ahead of the chain.</param>
/// <param name="OutputQueueMs">Output waiting in the server for the player's credit, in milliseconds.</param>
/// <param name="Chain">The SoX chain of the playing track, while one runs it.</param>
/// <param name="Clips">The steps that clipped in the playing track, with SoX's exact counts.</param>
public sealed record SignalLive(BufferView Front, double OutputQueueMs, ChainLive? Chain, IReadOnlyList<StepClip> Clips);

/// <summary>The fill of a buffer.</summary>
/// <param name="HeldMs">The audio it holds, in milliseconds.</param>
/// <param name="CapacityMs">The audio it holds when full, in milliseconds.</param>
public sealed record BufferView(double HeldMs, double CapacityMs);

/// <summary>The SoX chain of the playing track.</summary>
/// <param name="Running">The chain runs.</param>
/// <param name="Speed">Seconds of audio produced per second of processing.</param>
/// <param name="Clipped">SoX's running count of clipped samples, at three significant digits, when its progress line shows it.</param>
/// <param name="ClipStep">The step the running count belongs to.</param>
public sealed record ChainLive(bool Running, double? Speed, ulong? Clipped, int ClipStep);

/// <summary>Clipped samples of the current track at one step of the path.</summary>
/// <param name="Step">Index of the step in the path.</param>
/// <param name="Samples">The clipped samples.</param>
public sealed record StepClip(int Step, ulong Samples);

/// <summary>One stage of the signal path.</summary>
/// <param name="Kind">What the stage does.</param>
/// <param name="Params">The main parameters of the stage.</param>
/// <param name="Effects">The step's SoX effects, exactly as the process receives them.</param>
/// <param name="Args">
/// The arguments of the SoX process the step stands for: the reading of the source, and the chain with all its
/// effects on its write step. Empty for the other steps.
/// </param>
/// <param name="Output">The signal format at the step's output.</param>
public sealed record SignalStep(
    StepKind Kind,
    JsonObject Params,
    IReadOnlyList<IReadOnlyList<string>> Effects,
    IReadOnlyList<string> Args,
    StepFormat Output);

/// <summary>What a stage of the signal path does.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<StepKind>))]
public enum StepKind
{
    /// <summary>The file or stream that arrives from the source.</summary>
    Source,

    /// <summary>A SoX process reads the source into float 64.</summary>
    Decode,

    /// <summary>A rate conversion.</summary>
    Resample,

    /// <summary>The headroom gain of the profile.</summary>
    Headroom,

    /// <summary>An equalizer band of the profile.</summary>
    Equalizer,

    /// <summary>A FIR filter of the profile.</summary>
    Fir,

    /// <summary>A gain of the profile.</summary>
    Gain,

    /// <summary>A delay of the profile.</summary>
    Delay,

    /// <summary>A crossfeed of the profile.</summary>
    Crossfeed,

    /// <summary>An equalizer curve of the profile.</summary>
    Firfit,

    /// <summary>A biquad of the profile given by its coefficients.</summary>
    Biquad,

    /// <summary>The delay that aligns the channels to the slowest FIR.</summary>
    Align,

    /// <summary>The trailing silence that lets the FIR delay out.</summary>
    Pad,

    /// <summary>The dither to the output depth.</summary>
    Dither,

    /// <summary>The modulator that produces DSD.</summary>
    Modulate,

    /// <summary>
    /// The SoX process of the chain writes the output format: the PCM integer at the depth the player declares, or
    /// the DSD bitstream.
    /// </summary>
    Write,

    /// <summary>The format the bridge delivers to the player.</summary>
    Transport,

    /// <summary>The format the player opened on the device.</summary>
    Device,

    /// <summary>The volume of the player.</summary>
    Volume,
}

/// <summary>The signal format at the output of a stage.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "format")]
[JsonDerivedType(typeof(Pcm), "pcm")]
[JsonDerivedType(typeof(Dsd), "dsd")]
public abstract record StepFormat
{
    /// <summary>PCM samples.</summary>
    /// <param name="SampleRateHz">The sample rate.</param>
    /// <param name="SampleType">Integer or float samples.</param>
    /// <param name="Bits">The valid bits of a sample; 0 when the source does not tell.</param>
    /// <param name="Channels">The channels.</param>
    public sealed record Pcm(uint SampleRateHz, PcmSampleType SampleType, ushort Bits, ushort Channels) : StepFormat;

    /// <summary>The DSD bitstream.</summary>
    /// <param name="BitRateHz">The bit rate per channel.</param>
    /// <param name="Channels">The channels.</param>
    public sealed record Dsd(uint BitRateHz, ushort Channels) : StepFormat;
}

/// <summary>A player the server keeps the identity and the settings of, connected or not.</summary>
/// <param name="Id">The player id.</param>
/// <param name="Name">The name it declared last.</param>
/// <param name="Profile">The id of the assigned profile.</param>
public sealed record RegisteredPlayer(string Id, string Name, string? Profile);

/// <summary>The assignment of a profile to a player.</summary>
/// <param name="ProfileId">The profile to assign; <see langword="null"/> clears the assignment.</param>
public sealed record AssignmentRequest(string? ProfileId = null);

/// <summary>The result of assigning a profile.</summary>
/// <param name="PlayerId">The player.</param>
/// <param name="ProfileId">The profile assigned, or <see langword="null"/>.</param>
/// <param name="DesiredRevision">The revision of the assigned profile.</param>
/// <param name="Status"><c>pending_apply</c> for a connected player, <c>offline</c> otherwise.</param>
public sealed record ProfileAssignmentResponse(string PlayerId, string? ProfileId, long? DesiredRevision, string Status);

/// <summary>
/// The state of the control plane: the connected players, the settings, the profile revision and the state of the
/// control of the server.
/// </summary>
/// <param name="Players">The connected players.</param>
/// <param name="Settings">The runtime settings.</param>
/// <param name="ProfilesVersion">
/// A counter that changes whenever the profiles or the players may have changed; it restarts with the server, so
/// only a change means something.
/// </param>
/// <param name="Control">The state of the control of the server the connector carries.</param>
public sealed record ControlSnapshot(
    List<PlayerStatus> Players,
    RuntimeSettings Settings,
    ulong ProfilesVersion,
    ControlState Control);

/// <summary>The state of the control plane with its revision, as the live channel returns it on request.</summary>
/// <param name="Snapshot">The state.</param>
/// <param name="Revision">
/// Grows by one on every state the server publishes, from 1 when the server starts: a client ignores a change whose
/// revision is not above the highest one it has seen.
/// </param>
public sealed record LiveSnapshot(ControlSnapshot Snapshot, ulong Revision);
