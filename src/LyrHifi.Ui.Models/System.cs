using System.Net;

namespace LyrHifi.Ui.Models;

/// <summary>What the installation fixed at start: version, listeners, timeouts, engines.</summary>
/// <param name="Version">The server version.</param>
/// <param name="HttpAddress">The address of the API.</param>
/// <param name="PlayerControlAddress">The control listener of the players.</param>
/// <param name="PlayerAudioAddress">The audio listener of the players.</param>
/// <param name="PlayerHeartbeatMs">Time between two heartbeats to a player.</param>
/// <param name="PlayerTimeoutMs">Silence after which a player is dropped.</param>
/// <param name="LoginRequired">A session needs the administrator password.</param>
/// <param name="Engine">The startup verification of sox_ng2.</param>
/// <param name="Vulkan">The startup probe of the Vulkan device of sox_ng2.</param>
/// <param name="Connectors">The connectors to a music server, each with the controls of the server it takes.</param>
public sealed record SystemInfo(
    string Version,
    IPEndPoint HttpAddress,
    IPEndPoint PlayerControlAddress,
    IPEndPoint PlayerAudioAddress,
    ulong PlayerHeartbeatMs,
    ulong PlayerTimeoutMs,
    bool LoginRequired,
    EngineReport Engine,
    VulkanReport Vulkan,
    IReadOnlyList<ConnectorInfo> Connectors);

/// <summary>A connector the server offers.</summary>
/// <param name="Kind">The kind of connector.</param>
/// <param name="Controls">The controls of the server the connector takes.</param>
public sealed record ConnectorInfo(ConnectorKind Kind, IReadOnlyList<ControlKind> Controls);

/// <summary>The check of the bundled SoX.</summary>
/// <param name="Ready">No problem keeps it from processing audio.</param>
/// <param name="Version">The version it reports.</param>
/// <param name="Problems">What keeps it from processing audio.</param>
/// <param name="Effects">The effects verified.</param>
/// <param name="Formats">The formats it reads and writes.</param>
/// <param name="Codecs">The codecs of its decoders.</param>
/// <param name="CpuReferenceProblem">Why <c>--cpu-reference</c> failed its test chain; <see langword="null"/> when it ran.</param>
public sealed record EngineReport(
    bool Ready,
    string Version,
    IReadOnlyList<string> Problems,
    IReadOnlyList<string> Effects,
    IReadOnlyList<string> Formats,
    IReadOnlyList<string> Codecs,
    string? CpuReferenceProblem);

/// <summary>The probe of the Vulkan device of sox_ng2.</summary>
/// <param name="Problem">The first failed step before the device.</param>
/// <param name="Device">The device.</param>
/// <param name="Profiles">Each profile with the reason it failed.</param>
/// <param name="DeviceModulator">sox_ng2 has the <c>sdm-vulkan</c> modulator.</param>
public sealed record VulkanReport(
    string? Problem,
    VulkanDevice? Device,
    IReadOnlyList<VulkanProfileCheck> Profiles,
    bool DeviceModulator);

/// <summary>The Vulkan device.</summary>
/// <param name="Name">Its name.</param>
/// <param name="ApiVersion">The Vulkan version it supports.</param>
/// <param name="ShaderFloat64">It has hardware FP64.</param>
public sealed record VulkanDevice(string Name, string ApiVersion, bool ShaderFloat64);

/// <summary>Whether a device profile runs.</summary>
/// <param name="Profile">The profile.</param>
/// <param name="Available">It runs on the device.</param>
/// <param name="Reason">Why it does not.</param>
public sealed record VulkanProfileCheck(VulkanProfile Profile, bool Available, string? Reason);

/// <summary>A new check of sox_ng2 and of its Vulkan device.</summary>
/// <param name="Engine">The verification of sox_ng2.</param>
/// <param name="Vulkan">The probe of its Vulkan device.</param>
public sealed record EngineCheck(EngineReport Engine, VulkanReport Vulkan);
