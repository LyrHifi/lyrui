using System.Net;
using System.Text.Json.Serialization;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Models;

/// <summary>The runtime settings as the API shows them: the LMS password stays in the server.</summary>
/// <param name="Revision">Revision for optimistic concurrency: an update must carry the current one.</param>
/// <param name="Connector">How LyrDSP takes the music from the server, and its control of the server.</param>
/// <param name="MaxPipelines">Maximum number of concurrent audio pipelines.</param>
/// <param name="Engine">How SoX runs the playback chains.</param>
public sealed record RuntimeSettings(
    long Revision,
    ConnectorSettings Connector,
    ulong MaxPipelines,
    EngineSettings Engine);

/// <summary>The connector to the music server, with the control of the server it carries.</summary>
/// <param name="Kind">The kind of connector.</param>
/// <param name="ServerAddress">The address of the server the connector plays from, the SlimProto one of LMS.</param>
/// <param name="Control">The control of the server; <see langword="null"/> plays without one.</param>
public sealed record ConnectorSettings(ConnectorKind Kind, IPEndPoint ServerAddress, ControlSettings? Control);

/// <summary>A kind of connector to a music server.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ConnectorKind>))]
public enum ConnectorKind
{
    /// <summary>SlimProto: LyrDSP connects to the server as a player.</summary>
    [JsonStringEnumMemberName("slimproto")]
    SlimProto,
}

/// <summary>A kind of control of a music server.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ControlKind>))]
public enum ControlKind
{
    /// <summary>LMS, through its web interface.</summary>
    Lms,

    /// <summary>Roon, through the extension API of its Core.</summary>
    Roon,
}

/// <summary>The control of the server a connector carries, as the API shows it.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Lms), "lms")]
[JsonDerivedType(typeof(Roon), "roon")]
public abstract record ControlSettings
{
    /// <summary>LMS through its web interface, on the host of the server address.</summary>
    /// <param name="Port">The port of the web interface.</param>
    /// <param name="Credentials">The user whose password is stored, when the password protection of LMS is on.</param>
    public sealed record Lms(ushort Port, LmsUser? Credentials) : ControlSettings;

    /// <summary>Roon through the extension API of its Core.</summary>
    /// <param name="Host">The host of the Core; the host of the server address when absent.</param>
    /// <param name="Port">The port of the extension API.</param>
    public sealed record Roon(string? Host, ushort Port) : ControlSettings;
}

/// <summary>The LMS user whose password is stored.</summary>
/// <param name="Username">The user name.</param>
public sealed record LmsUser(string Username);

/// <summary>A save of the settings: credentials without a password keep the stored password of the same user.</summary>
/// <param name="Revision">The revision the settings were edited from.</param>
/// <param name="Connector">The connector and its control.</param>
/// <param name="MaxPipelines">Maximum number of concurrent audio pipelines.</param>
/// <param name="Engine">How SoX runs the playback chains.</param>
public sealed record SettingsUpdate(
    long Revision,
    ConnectorUpdate Connector,
    ulong MaxPipelines,
    EngineSettings Engine);

/// <summary>The connector in a save of the settings.</summary>
/// <param name="Kind">The kind of connector.</param>
/// <param name="ServerAddress">The address of the server.</param>
/// <param name="Control">The control of the server; <see langword="null"/> plays without one.</param>
public sealed record ConnectorUpdate(ConnectorKind Kind, IPEndPoint ServerAddress, ControlUpdate? Control);

/// <summary>The control of the server in a save of the settings.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Lms), "lms")]
[JsonDerivedType(typeof(Roon), "roon")]
public abstract record ControlUpdate
{
    /// <summary>LMS through its web interface.</summary>
    /// <param name="Port">The port of the web interface.</param>
    /// <param name="Credentials">The user and, to change it, the password.</param>
    public sealed record Lms(ushort Port, CredentialsUpdate? Credentials = null) : ControlUpdate;

    /// <summary>Roon through the extension API of its Core.</summary>
    /// <param name="Host">The host of the Core; the host of the server address when absent.</param>
    /// <param name="Port">The port of the extension API.</param>
    public sealed record Roon(string? Host, ushort Port) : ControlUpdate;
}

/// <summary>The LMS user in a save of the settings.</summary>
/// <param name="Username">The user name.</param>
/// <param name="Password">The new password; absent to keep the stored one of the same user.</param>
public sealed record CredentialsUpdate(string Username, string? Password = null)
{
    /// <summary>Lists the user name only: the password never reaches a log.</summary>
    private bool PrintMembers(System.Text.StringBuilder builder)
    {
        builder.Append("Username = ").Append(Username);
        return true;
    }
}

/// <summary>The options of the SoX processes that play.</summary>
public sealed record EngineSettings
{
    /// <summary><c>--multi-threaded</c>: the effects spread their channels over threads.</summary>
    public required bool MultiThreaded { get; init; }

    /// <summary><c>--buffer</c>: samples per processing call; the SoX default when absent.</summary>
    public uint? BufferSamples { get; init; }

    /// <summary>Where the chains run.</summary>
    public required EngineBackend Backend { get; init; }
}

/// <summary>Where sox_ng2 runs the playback chains: on the CPU, in double or double-double, or on the Vulkan device with a profile.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Cpu), "cpu")]
[JsonDerivedType(typeof(CpuReference), "cpu_reference")]
[JsonDerivedType(typeof(Vulkan), "vulkan")]
public abstract record EngineBackend
{
    /// <summary>The CPU, computing in double; members other than the kind are ignored.</summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
    public sealed record Cpu : EngineBackend;

    /// <summary>The CPU computing in double-double, <c>--cpu-reference</c>; members other than the kind are ignored.</summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
    public sealed record CpuReference : EngineBackend;

    /// <summary>The Vulkan device, running the chains under a profile.</summary>
    /// <param name="Profile">The device profile the chains run with.</param>
    public sealed record Vulkan(VulkanProfile Profile) : EngineBackend;
}

/// <summary>A device profile of sox_ng2 on the Vulkan device.</summary>
public enum VulkanProfile
{
    /// <summary>FP32 arithmetic.</summary>
    Fast,

    /// <summary>FP64 where the device has it, double-single FP32 otherwise.</summary>
    Precise,

    /// <summary>FP64 double-double; requires hardware <c>shaderFloat64</c>.</summary>
    Reference,
}

/// <summary>A reachability check of a source address.</summary>
/// <param name="Address">The address, saved or not.</param>
public sealed record SourceCheckRequest(IPEndPoint Address);

/// <summary>The result of a reachability check.</summary>
/// <param name="Address">The address checked.</param>
/// <param name="Reachable">A TCP connection opened.</param>
/// <param name="Error">Why it did not.</param>
/// <param name="Milliseconds">How long the check took.</param>
public sealed record SourceCheck(IPEndPoint Address, bool Reachable, string? Error, ulong Milliseconds);
