using System.Text.Json;
using System.Text.Json.Serialization;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Models;

/// <summary>A format a player declares.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "format")]
[JsonDerivedType(typeof(Pcm), "pcm")]
[JsonDerivedType(typeof(Dsd), "dsd")]
public abstract record AudioFormat
{
    /// <summary>PCM samples: <paramref name="ValidBits"/> of every <paramref name="SlotBits"/>-wide sample carry audio.</summary>
    /// <param name="SampleType">Integer or float samples.</param>
    /// <param name="ValidBits">The bits that carry audio.</param>
    /// <param name="SlotBits">The width of a sample.</param>
    /// <param name="Endianness">The byte order.</param>
    /// <param name="SampleRateHz">The sample rate.</param>
    /// <param name="Channels">The channels.</param>
    public sealed record Pcm(
        PcmSampleType SampleType,
        ushort ValidBits,
        ushort SlotBits,
        Endianness Endianness,
        uint SampleRateHz,
        ushort Channels) : AudioFormat;

    /// <summary>Raw interleaved DSD bytes.</summary>
    /// <param name="Packing">The packing of the bits.</param>
    /// <param name="Layout">The layout of the channels.</param>
    /// <param name="BitRateHz">The bit rate per channel.</param>
    /// <param name="Channels">The channels.</param>
    /// <param name="BitOrder">The bit order in a byte.</param>
    public sealed record Dsd(
        DsdPacking Packing,
        DsdLayout Layout,
        uint BitRateHz,
        ushort Channels,
        DsdBitOrder BitOrder) : AudioFormat;
}

/// <summary>Integer or float PCM samples.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PcmSampleType>))]
public enum PcmSampleType
{
    /// <summary>Signed integer samples.</summary>
    SignedInteger,

    /// <summary>IEEE float samples.</summary>
    Float,
}

/// <summary>The byte order of PCM samples.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<Endianness>))]
public enum Endianness
{
    /// <summary>Least significant byte first.</summary>
    Little,

    /// <summary>Most significant byte first.</summary>
    Big,
}

/// <summary>The packing of DSD bits.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DsdPacking>))]
public enum DsdPacking
{
    /// <summary>Eight DSD bits per byte.</summary>
    Raw,
}

/// <summary>The layout of DSD channels.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DsdLayout>))]
public enum DsdLayout
{
    /// <summary>One byte of each channel in turn.</summary>
    Interleaved,
}

/// <summary>The order of the DSD bits in a byte.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DsdBitOrder>))]
public enum DsdBitOrder
{
    /// <summary>The oldest bit is the most significant.</summary>
    MsbFirst,

    /// <summary>The oldest bit is the least significant.</summary>
    LsbFirst,
}

/// <summary>The formats a player accepts.</summary>
/// <param name="Formats">The formats.</param>
/// <param name="MaxAudioPayload">The largest audio payload of a block, in bytes.</param>
public sealed record Capabilities(IReadOnlyList<AudioFormat> Formats, uint MaxAudioPayload);

/// <summary>The output a player opened for an epoch.</summary>
/// <param name="Format">The format opened on the device.</param>
/// <param name="Access">Shared or exclusive access, on a backend that has both.</param>
/// <param name="Volume">Who applies the volume.</param>
/// <param name="DelayUs">Delay between writing a sample and its presentation at the DAC, when the backend declares it.</param>
public sealed record OutputDevice(DeviceFormat Format, DeviceAccess? Access, VolumeControl Volume, uint? DelayUs);

/// <summary>The format a player opened on the device.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "format")]
[JsonDerivedType(typeof(Pcm), "pcm")]
[JsonDerivedType(typeof(Dsd), "dsd")]
public abstract record DeviceFormat
{
    /// <summary>PCM output.</summary>
    /// <param name="SampleRateHz">Rate the player writes, in frames per second.</param>
    /// <param name="Sample">Sample the player writes.</param>
    /// <param name="DeviceRateHz">
    /// Rate the hardware runs at, when the backend knows it: if it differs from <paramref name="SampleRateHz"/> the
    /// operating system converts.
    /// </param>
    public sealed record Pcm(uint SampleRateHz, DeviceSample Sample, uint? DeviceRateHz) : DeviceFormat;

    /// <summary>DSD output.</summary>
    /// <param name="Transport">How DSD reaches the DAC.</param>
    /// <param name="BitRateHz">DSD bits per second per channel.</param>
    public sealed record Dsd(DsdTransport Transport, uint BitRateHz) : DeviceFormat;
}

/// <summary>PCM sample on the output device: as the player writes it, or as the device takes it.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DeviceSample>))]
public enum DeviceSample
{
    /// <summary>16-bit integer, little-endian.</summary>
    [JsonStringEnumMemberName("s16_le")]
    S16Le,

    /// <summary>16-bit integer, big-endian.</summary>
    [JsonStringEnumMemberName("s16_be")]
    S16Be,

    /// <summary>24-bit integer in three bytes, little-endian.</summary>
    [JsonStringEnumMemberName("s24_packed_le")]
    S24PackedLe,

    /// <summary>24-bit integer in three bytes, big-endian.</summary>
    [JsonStringEnumMemberName("s24_packed_be")]
    S24PackedBe,

    /// <summary>24-bit integer in the low three bytes of four, little-endian.</summary>
    [JsonStringEnumMemberName("s24_in32_le")]
    S24In32Le,

    /// <summary>32-bit integer, little-endian.</summary>
    [JsonStringEnumMemberName("s32_le")]
    S32Le,

    /// <summary>32-bit integer, big-endian.</summary>
    [JsonStringEnumMemberName("s32_be")]
    S32Be,

    /// <summary>32-bit float, little-endian.</summary>
    [JsonStringEnumMemberName("f32_le")]
    F32Le,
}

/// <summary>Word of native DSD on the device: 8, 16 or 32 DSD bits per channel and the byte order of the wider words.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DsdWord>))]
public enum DsdWord
{
    /// <summary>8 DSD bits per channel.</summary>
    [JsonStringEnumMemberName("u8")]
    U8,

    /// <summary>16 DSD bits per channel, little-endian.</summary>
    [JsonStringEnumMemberName("u16_le")]
    U16Le,

    /// <summary>16 DSD bits per channel, big-endian.</summary>
    [JsonStringEnumMemberName("u16_be")]
    U16Be,

    /// <summary>32 DSD bits per channel, little-endian.</summary>
    [JsonStringEnumMemberName("u32_le")]
    U32Le,

    /// <summary>32 DSD bits per channel, big-endian.</summary>
    [JsonStringEnumMemberName("u32_be")]
    U32Be,
}

/// <summary>How the player carries DSD to the DAC: native with 8, 16 or 32-bit words, or DoP.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DsdTransport>))]
public enum DsdTransport
{
    /// <summary>Native DSD in 8-bit words.</summary>
    [JsonStringEnumMemberName("native8")]
    Native8,

    /// <summary>Native DSD in 16-bit words.</summary>
    [JsonStringEnumMemberName("native16")]
    Native16,

    /// <summary>Native DSD in 32-bit words.</summary>
    [JsonStringEnumMemberName("native32")]
    Native32,

    /// <summary>DSD over PCM.</summary>
    [JsonStringEnumMemberName("dop")]
    Dop,
}

/// <summary>Whether the player shares the output device or holds it exclusively.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DeviceAccess>))]
public enum DeviceAccess
{
    /// <summary>Through the mixer of the system, with other applications.</summary>
    Shared,

    /// <summary>Held by the player alone.</summary>
    Exclusive,
}

/// <summary>Who applies the volume: the player on the samples, the DAC, or nobody.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<VolumeControl>))]
public enum VolumeControl
{
    /// <summary>The player scales the samples.</summary>
    Software,

    /// <summary>The player writes the volume control of the device.</summary>
    Hardware,

    /// <summary>Nobody: the level stays at unity.</summary>
    Fixed,
}

/// <summary>What a player declares about itself: version, platform, start options and device.</summary>
/// <param name="Version">Its version.</param>
/// <param name="Platform">The platform it runs on.</param>
/// <param name="Options">The start options that shape its output.</param>
/// <param name="Device">Its output device.</param>
public sealed record PlayerInfo(PlayerVersion Version, PlayerPlatform Platform, StartOptions Options, DeviceInfo Device);

/// <summary>The version of a player.</summary>
/// <param name="Version">The version.</param>
/// <param name="Commit">The commit it was built from.</param>
/// <param name="BuildDate">When it was built.</param>
public sealed record PlayerVersion(string Version, string? Commit, string? BuildDate);

/// <summary>The platform a player runs on.</summary>
/// <param name="Os">The operating system.</param>
/// <param name="OsVersion">Its version.</param>
/// <param name="Arch">The processor architecture.</param>
/// <param name="HostName">The host name.</param>
public sealed record PlayerPlatform(string Os, string? OsVersion, string Arch, string? HostName);

/// <summary>The start options that shape the output of a player.</summary>
/// <param name="Dsd">How the player outputs DSD; <see langword="null"/> without DSD output.</param>
/// <param name="RatesHz">The PCM rates the player limits itself to.</param>
/// <param name="PcmSample">The PCM sample the player writes.</param>
/// <param name="Access">Shared or exclusive access.</param>
/// <param name="Volume">Who applies the volume.</param>
/// <param name="FollowsLms">The player follows the volume of LMS.</param>
/// <param name="Mixer">The mixer control of the hardware volume.</param>
/// <param name="OutputBufferBytes">The size of the output buffer, in bytes.</param>
/// <param name="DeviceBuffer">The buffer requested from the device.</param>
/// <param name="DevicePeriod">The period requested from the device.</param>
/// <param name="Io">How the player writes to the device.</param>
/// <param name="RealtimePriority">The real-time priority of the output thread.</param>
/// <param name="RateChangeDelayMs">Silence before a change of rate, in milliseconds.</param>
/// <param name="DsdSwitchDelayMs">Silence before a switch between PCM and DSD, in milliseconds.</param>
public sealed record StartOptions(
    DsdOutput? Dsd,
    IReadOnlyList<uint>? RatesHz,
    DeviceSample? PcmSample,
    DeviceAccess Access,
    VolumeControl Volume,
    bool FollowsLms,
    string? Mixer,
    uint OutputBufferBytes,
    BufferRequest? DeviceBuffer,
    PeriodRequest? DevicePeriod,
    OutputIo? Io,
    uint? RealtimePriority,
    uint RateChangeDelayMs,
    uint DsdSwitchDelayMs);

/// <summary>How a player outputs DSD: native words, or DoP.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "transport")]
[JsonDerivedType(typeof(Native), "native")]
[JsonDerivedType(typeof(Dop), "dop")]
public abstract record DsdOutput
{
    /// <summary>Native DSD.</summary>
    /// <param name="Word">The word of the device.</param>
    public sealed record Native(DsdWord Word) : DsdOutput;

    /// <summary>DSD over PCM.</summary>
    /// <param name="Carrier">The PCM carrier; <see langword="null"/> lets the player choose.</param>
    public sealed record Dop(DeviceSample? Carrier) : DsdOutput;
}

/// <summary>The buffer requested from the device: in milliseconds or in frames, one of the two.</summary>
/// <param name="Milliseconds">The buffer in milliseconds.</param>
/// <param name="Frames">The buffer in frames.</param>
public sealed record BufferRequest(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] uint? Milliseconds = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] uint? Frames = null);

/// <summary>The period requested from the device: as a count per buffer or in frames, one of the two.</summary>
/// <param name="Count">The periods per buffer.</param>
/// <param name="Frames">The period in frames.</param>
public sealed record PeriodRequest(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] uint? Count = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] uint? Frames = null);

/// <summary>How a player writes to the device.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<OutputIo>))]
public enum OutputIo
{
    /// <summary>The backend chooses.</summary>
    Auto,

    /// <summary>Read and write calls.</summary>
    ReadWrite,

    /// <summary>A memory-mapped buffer.</summary>
    MemoryMapped,
}

/// <summary>The output device of a player.</summary>
/// <param name="Backend">The output backend.</param>
/// <param name="Id">The id of the device in the backend.</param>
/// <param name="Name">Its name.</param>
/// <param name="Capabilities">What the device itself takes, whatever the player options.</param>
/// <param name="QueryError">Why the capabilities could not be read.</param>
/// <param name="Applied">The buffer the last open applied.</param>
public sealed record DeviceInfo(
    OutputBackend Backend,
    string Id,
    string? Name,
    DeviceCapabilities? Capabilities,
    string? QueryError,
    AppliedBuffer? Applied);

/// <summary>
/// The output backend of a player: a native one by name, or one supplied by the application the player runs in. In
/// JSON, the name, or <c>{"external":{"provider":…}}</c>.
/// </summary>
/// <param name="Kind">The backend.</param>
/// <param name="Provider">The provider of an external backend.</param>
[JsonConverter(typeof(OutputBackendConverter))]
public sealed record OutputBackend(OutputBackendKind Kind, string? Provider = null);

/// <summary>An output backend.</summary>
public enum OutputBackendKind
{
    /// <summary><c>alsa</c>.</summary>
    Alsa,

    /// <summary><c>oss</c>.</summary>
    Oss,

    /// <summary><c>coreaudio</c>.</summary>
    CoreAudio,

    /// <summary><c>wasapi</c>.</summary>
    Wasapi,

    /// <summary><c>asio</c>.</summary>
    Asio,

    /// <summary><c>stdout</c>.</summary>
    Stdout,

    /// <summary>A backend supplied by the application the player runs in.</summary>
    External,
}

/// <summary>Reads and writes an <see cref="OutputBackend"/> as its name, or the external backend as a map.</summary>
public sealed class OutputBackendConverter : JsonConverter<OutputBackend>
{
    private static readonly string[] Names = ["alsa", "oss", "coreaudio", "wasapi", "asio", "stdout", "external"];

    /// <inheritdoc/>
    public override OutputBackend Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var index = Array.IndexOf(Names, reader.GetString());
            return index is >= 0 and < (int)OutputBackendKind.External
                ? new OutputBackend((OutputBackendKind)index)
                : throw new JsonException("unknown output backend");
        }
        using var document = JsonDocument.ParseValue(ref reader);
        return document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("external", out var external)
            && external.ValueKind == JsonValueKind.Object
            && external.TryGetProperty("provider", out var provider)
            && provider.ValueKind == JsonValueKind.String
                ? new OutputBackend(OutputBackendKind.External, provider.GetString())
                : throw new JsonException("unknown output backend");
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, OutputBackend value, JsonSerializerOptions options)
    {
        if (value.Kind != OutputBackendKind.External)
        {
            writer.WriteStringValue(Names[(int)value.Kind]);
            return;
        }
        writer.WriteStartObject();
        writer.WriteStartObject("external");
        writer.WritePropertyName("provider");
        if (value.Provider is null)
        {
            writer.WriteNullValue();
        }
        else
        {
            writer.WriteStringValue(value.Provider);
        }
        writer.WriteEndObject();
        writer.WriteEndObject();
    }
}

/// <summary>What the device itself takes, whatever the player options.</summary>
/// <param name="Pcm">The PCM samples.</param>
/// <param name="NativeDsd">The native DSD words.</param>
/// <param name="Dop">The PCM carriers that can hold DoP.</param>
public sealed record DeviceCapabilities(
    IReadOnlyList<PcmSupport> Pcm,
    IReadOnlyList<NativeDsdSupport> NativeDsd,
    IReadOnlyList<DopSupport> Dop);

/// <summary>A PCM sample the device takes, at its standard rates and, when declared, its continuous range.</summary>
/// <param name="Sample">The sample.</param>
/// <param name="Access">The access it needs.</param>
/// <param name="RatesHz">The standard rates.</param>
/// <param name="Range">The continuous range of rates.</param>
public sealed record PcmSupport(DeviceSample Sample, DeviceAccess? Access, IReadOnlyList<uint> RatesHz, RateRange? Range);

/// <summary>A continuous range of rates.</summary>
/// <param name="MinHz">The lowest rate.</param>
/// <param name="MaxHz">The highest rate.</param>
public sealed record RateRange(uint MinHz, uint MaxHz);

/// <summary>A native DSD word the device takes, at its bit rates.</summary>
/// <param name="Word">The word.</param>
/// <param name="Access">The access it needs.</param>
/// <param name="BitRatesHz">The bit rates.</param>
public sealed record NativeDsdSupport(DsdWord Word, DeviceAccess? Access, IReadOnlyList<uint> BitRatesHz);

/// <summary>A PCM carrier that can hold DoP, with the DSD bit rates it carries.</summary>
/// <param name="Carrier">The carrier.</param>
/// <param name="Access">The access it needs.</param>
/// <param name="BitRatesHz">The bit rates.</param>
public sealed record DopSupport(DeviceSample Carrier, DeviceAccess? Access, IReadOnlyList<uint> BitRatesHz);

/// <summary>The buffer the last open applied; each size when the backend declares it.</summary>
/// <param name="SampleRateHz">The rate of the open.</param>
/// <param name="BufferFrames">The buffer, in frames.</param>
/// <param name="PeriodFrames">The period, in frames.</param>
/// <param name="DelayUs">The delay of the output, in microseconds.</param>
public sealed record AppliedBuffer(uint SampleRateHz, uint? BufferFrames, uint? PeriodFrames, uint? DelayUs);
