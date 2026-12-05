using System.Text.Json.Serialization;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Models;

/// <summary>The output configuration of a player: bit perfect, automatic, or one section per source kind.</summary>
/// <param name="BitPerfect">The player asks for bit perfect.</param>
/// <param name="Mode">How the sources are converted.</param>
public sealed record PlayerConversion(bool BitPerfect, ConversionMode Mode);

/// <summary>How the sources of a player are converted.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Automatic), "automatic")]
[JsonDerivedType(typeof(PerSource), "per_source")]
public abstract record ConversionMode
{
    /// <summary>The server picks the output for each source.</summary>
    public sealed record Automatic : ConversionMode;

    /// <summary>One section for PCM sources and one for DSD sources.</summary>
    /// <param name="Pcm">The conversion of PCM sources.</param>
    /// <param name="Dsd">The conversion of DSD sources.</param>
    public sealed record PerSource(ConversionSection Pcm, ConversionSection Dsd) : ConversionMode;
}

/// <summary>How sources of one kind are converted, to PCM or to DSD.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "output")]
[JsonDerivedType(typeof(Pcm), "pcm")]
[JsonDerivedType(typeof(Dsd), "dsd")]
public abstract record ConversionSection
{
    /// <summary>PCM output.</summary>
    public sealed record Pcm : ConversionSection
    {
        /// <summary>The output rate.</summary>
        public required PcmRate Rate { get; init; }

        /// <summary>The highest rate the output may reach.</summary>
        public uint? RateLimitHz { get; init; }

        /// <summary>The output bit depth.</summary>
        public required Depth Depth { get; init; }

        /// <summary>The dither to the output depth.</summary>
        public required Dither Dither { get; init; }

        /// <summary>The rate conversion.</summary>
        public required Resampler Resampler { get; init; }
    }

    /// <summary>DSD output.</summary>
    /// <param name="Rate">The output rate.</param>
    /// <param name="Modulator">The modulator that produces DSD.</param>
    /// <param name="Resampler">The rate conversion ahead of the modulator.</param>
    public sealed record Dsd(DsdRate Rate, Modulator Modulator, Resampler Resampler) : ConversionSection;
}

/// <summary>
/// The output rate of a PCM section: the source rate, the player's maximum, the highest rate of the source's family,
/// or a fixed rate.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Source), "source")]
[JsonDerivedType(typeof(DacMaximum), "dac_maximum")]
[JsonDerivedType(typeof(FamilyMaximum), "family_maximum")]
[JsonDerivedType(typeof(Fixed), "fixed")]
public abstract record PcmRate
{
    /// <summary>The rate of the source.</summary>
    public sealed record Source : PcmRate;

    /// <summary>The highest rate the player accepts.</summary>
    public sealed record DacMaximum : PcmRate;

    /// <summary>The highest rate of the family of the source rate.</summary>
    public sealed record FamilyMaximum : PcmRate;

    /// <summary>A fixed rate.</summary>
    /// <param name="Hz">The rate.</param>
    public sealed record Fixed(uint Hz) : PcmRate;
}

/// <summary>The output rate of a DSD section.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Source), "source")]
[JsonDerivedType(typeof(DacMaximum), "dac_maximum")]
[JsonDerivedType(typeof(Fixed), "fixed")]
public abstract record DsdRate
{
    /// <summary>The rate of the source.</summary>
    public sealed record Source : DsdRate;

    /// <summary>The highest rate the player accepts.</summary>
    public sealed record DacMaximum : DsdRate;

    /// <summary>A fixed rate.</summary>
    /// <param name="Hz">The bit rate per channel.</param>
    public sealed record Fixed(uint Hz) : DsdRate;
}

/// <summary>The output bit depth: the player's maximum, or a fixed depth.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Automatic), "automatic")]
[JsonDerivedType(typeof(Fixed), "fixed")]
public abstract record Depth
{
    /// <summary>The highest depth the player accepts.</summary>
    public sealed record Automatic : Depth;

    /// <summary>A fixed depth.</summary>
    /// <param name="Bits">The bits.</param>
    public sealed record Fixed(ushort Bits) : Depth;
}

/// <summary>The dither of a PCM section; noise shaping names its SoX filter.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(None), "none")]
[JsonDerivedType(typeof(Tpdf), "tpdf")]
[JsonDerivedType(typeof(SlopedTpdf), "sloped_tpdf")]
[JsonDerivedType(typeof(NoiseShaping), "noise_shaping")]
public abstract record Dither
{
    /// <summary><c>dither -a</c>: the dither runs only where the samples need it.</summary>
    public bool WhenNeeded { get; init; }

    /// <summary>No dither.</summary>
    public sealed record None : Dither;

    /// <summary>Triangular dither.</summary>
    public sealed record Tpdf : Dither;

    /// <summary>Sloped triangular dither.</summary>
    public sealed record SlopedTpdf : Dither;

    /// <summary>Noise-shaped dither.</summary>
    /// <param name="Filter">The SoX shaping filter.</param>
    public sealed record NoiseShaping(ShapingFilter Filter) : Dither;
}

/// <summary>A noise-shaping filter of the SoX fork, named as its <c>dither -f</c> option names it.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ShapingFilter>))]
public enum ShapingFilter
{
    /// <summary>Lipshitz, designed for 44.1 kHz.</summary>
    [JsonStringEnumMemberName("lipshitz")]
    Lipshitz,

    /// <summary>F-weighted, designed for 46 kHz.</summary>
    [JsonStringEnumMemberName("f-weighted")]
    FWeighted,

    /// <summary>Modified E-weighted, designed for 46 kHz.</summary>
    [JsonStringEnumMemberName("modified-e-weighted")]
    ModifiedEWeighted,

    /// <summary>Improved E-weighted, designed for 46 kHz.</summary>
    [JsonStringEnumMemberName("improved-e-weighted")]
    ImprovedEWeighted,

    /// <summary>Gesemann, designed for 44.1 and 48 kHz.</summary>
    [JsonStringEnumMemberName("gesemann")]
    Gesemann,

    /// <summary>Shibata, designed for the rates from 8 to 48 kHz.</summary>
    [JsonStringEnumMemberName("shibata")]
    Shibata,

    /// <summary>Low Shibata, designed for 44.1 and 48 kHz.</summary>
    [JsonStringEnumMemberName("low-shibata")]
    LowShibata,

    /// <summary>High Shibata, designed for 44.1 kHz.</summary>
    [JsonStringEnumMemberName("high-shibata")]
    HighShibata,

    /// <summary>Shibata A0 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-A0")]
    ShibataA0,

    /// <summary>Shibata A1 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-A1")]
    ShibataA1,

    /// <summary>Shibata A2 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-A2")]
    ShibataA2,

    /// <summary>Shibata A3 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-A3")]
    ShibataA3,

    /// <summary>Shibata A4 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-A4")]
    ShibataA4,

    /// <summary>Shibata A5 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-A5")]
    ShibataA5,

    /// <summary>Shibata A6 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-A6")]
    ShibataA6,

    /// <summary>Shibata B0 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-B0")]
    ShibataB0,

    /// <summary>Shibata B1 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-B1")]
    ShibataB1,

    /// <summary>Shibata B2 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-B2")]
    ShibataB2,

    /// <summary>Shibata B3 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-B3")]
    ShibataB3,

    /// <summary>Shibata B4 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-B4")]
    ShibataB4,

    /// <summary>Shibata B5 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-B5")]
    ShibataB5,

    /// <summary>Shibata B6 from SSRC.</summary>
    [JsonStringEnumMemberName("shibata-B6")]
    ShibataB6,
}

/// <summary>The SoX resampler quality and filter phase.</summary>
/// <param name="Quality">The quality.</param>
/// <param name="Phase">The filter phase.</param>
public sealed record Resampler(Quality Quality, Phase Phase);

/// <summary>The quality of the <c>rate</c> filter.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<Quality>))]
public enum Quality
{
    /// <summary><c>rate -q</c>, about 30 dB at a quarter of the rate.</summary>
    Quick,

    /// <summary><c>rate -l</c>, 100 dB.</summary>
    Low,

    /// <summary><c>rate -m</c>, 100 dB.</summary>
    Medium,

    /// <summary><c>rate -g</c>, 100 dB, 16 bits.</summary>
    Generic,

    /// <summary><c>rate -h</c>, 125 dB, 20 bits.</summary>
    High,

    /// <summary><c>rate -e</c>, 150 dB, 24 bits.</summary>
    Extreme,

    /// <summary><c>rate -v</c>, 175 dB, 28 bits.</summary>
    VeryHigh,

    /// <summary><c>rate -u</c>, 200 dB, 32 bits.</summary>
    Ultra,

    /// <summary><c>rate -x</c>, 275 dB, 46 bits.</summary>
    Float,

    /// <summary><c>rate -z</c>, 578 dB, 96 bits, in double-double.</summary>
    [JsonStringEnumMemberName("dd")]
    DoubleDouble,
}

/// <summary>The phase response of the <c>rate</c> filter.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<Phase>))]
public enum Phase
{
    /// <summary>Linear phase, the default of <c>rate</c>.</summary>
    Linear,

    /// <summary><c>rate -I</c>.</summary>
    Intermediate,

    /// <summary><c>rate -M</c>.</summary>
    Minimum,
}

/// <summary>The DSD modulator: its kind, a SoX SDM filter and an optional trellis search.</summary>
public sealed record Modulator
{
    /// <summary>The CPU modulator, or the one on the device.</summary>
    public required ModulatorKind Kind { get; init; }

    /// <summary>The SDM filter; <c>default</c> picks one for the rate.</summary>
    public required SdmFilter Filter { get; init; }

    /// <summary>The trellis search.</summary>
    public Trellis? Trellis { get; init; }
}

/// <summary>The modulator effect of the SoX fork.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ModulatorKind>))]
public enum ModulatorKind
{
    /// <summary><c>sdm</c>, on the CPU, with its filters and trellis search.</summary>
    Sdm,

    /// <summary>
    /// <c>sdm-vulkan</c>, on the Vulkan device: a fixed second-order MASH that takes no options and lowers the level
    /// by 3 dB.
    /// </summary>
    SdmVulkan,
}

/// <summary>The filter of <c>sdm</c>, named as its <c>-f</c> option names it.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<SdmFilter>))]
public enum SdmFilter
{
    /// <summary>The modulator the SoX fork picks for the rate.</summary>
    [JsonStringEnumMemberName("default")]
    Default,

    /// <summary>Fourth-order modulator.</summary>
    [JsonStringEnumMemberName("sdm-4")]
    Sdm4,

    /// <summary>Fifth-order modulator.</summary>
    [JsonStringEnumMemberName("sdm-5")]
    Sdm5,

    /// <summary>Sixth-order modulator.</summary>
    [JsonStringEnumMemberName("sdm-6")]
    Sdm6,

    /// <summary>Seventh-order modulator.</summary>
    [JsonStringEnumMemberName("sdm-7")]
    Sdm7,

    /// <summary>Eighth-order modulator.</summary>
    [JsonStringEnumMemberName("sdm-8")]
    Sdm8,

    /// <summary>Fourth-order CLANS modulator.</summary>
    [JsonStringEnumMemberName("clans-4")]
    Clans4,

    /// <summary>Fifth-order CLANS modulator.</summary>
    [JsonStringEnumMemberName("clans-5")]
    Clans5,

    /// <summary>Sixth-order CLANS modulator.</summary>
    [JsonStringEnumMemberName("clans-6")]
    Clans6,

    /// <summary>Seventh-order CLANS modulator.</summary>
    [JsonStringEnumMemberName("clans-7")]
    Clans7,

    /// <summary>Eighth-order CLANS modulator.</summary>
    [JsonStringEnumMemberName("clans-8")]
    Clans8,
}

/// <summary>The trellis search of the DSD modulator.</summary>
/// <param name="Order">The order.</param>
/// <param name="Paths">The paths.</param>
/// <param name="Latency">The latency.</param>
public sealed record Trellis(byte Order, byte Paths, ushort Latency);

/// <summary>A player's configuration with its options and issues.</summary>
/// <param name="PlayerId">The player.</param>
/// <param name="Conversion">The saved or received conversion.</param>
/// <param name="Connected">Options and checks need the capabilities of a connected player.</param>
/// <param name="Options">The valid choices with the declared capabilities; <see langword="null"/> when not connected.</param>
/// <param name="Issues">Why the conversion does not hold.</param>
public sealed record ConversionView(
    string PlayerId,
    PlayerConversion Conversion,
    bool Connected,
    ConversionOptions? Options,
    IReadOnlyList<ConversionIssue> Issues);

/// <summary>The choices the player's formats allow for each source kind, and the resampler and modulator settings.</summary>
/// <param name="Pcm">The choices for PCM sources.</param>
/// <param name="Dsd">The choices for DSD sources.</param>
/// <param name="Phases">The resampler phases.</param>
/// <param name="SdmFilters">The SDM filters.</param>
/// <param name="Trellis">The default trellis and the range of each of its settings.</param>
public sealed record ConversionOptions(
    SectionOptions Pcm,
    SectionOptions Dsd,
    IReadOnlyList<Phase> Phases,
    IReadOnlyList<SdmFilter> SdmFilters,
    TrellisRanges Trellis);

/// <summary>The choices the player's formats allow for sources of one kind.</summary>
/// <param name="Defaults">The default section of each output.</param>
/// <param name="Rates">The PCM rates.</param>
/// <param name="RateLimitsHz">The rate limits; <see langword="null"/> for none.</param>
/// <param name="Depths">The depths.</param>
/// <param name="Dithers">The dithers.</param>
/// <param name="DsdRates">The DSD rates.</param>
/// <param name="Modulators">The modulators.</param>
/// <param name="Qualities">The resampler qualities for the source kind.</param>
public sealed record SectionOptions(
    SectionDefaults Defaults,
    IReadOnlyList<PcmRate> Rates,
    IReadOnlyList<uint?> RateLimitsHz,
    IReadOnlyList<Depth> Depths,
    IReadOnlyList<Dither> Dithers,
    IReadOnlyList<DsdRate> DsdRates,
    IReadOnlyList<ModulatorKind> Modulators,
    IReadOnlyList<Quality> Qualities);

/// <summary>The default section of each output for sources of one kind.</summary>
/// <param name="Pcm">The default PCM section; <see langword="null"/> when PCM output is not possible.</param>
/// <param name="Dsd">The default DSD section; <see langword="null"/> when DSD output is not possible.</param>
public sealed record SectionDefaults(ConversionSection? Pcm, ConversionSection? Dsd);

/// <summary>The default trellis and the minimum and maximum of each of its settings.</summary>
/// <param name="Default">The default trellis.</param>
/// <param name="Order">The minimum and maximum order.</param>
/// <param name="Paths">The minimum and maximum paths.</param>
/// <param name="Latency">The minimum and maximum latency.</param>
public sealed record TrellisRanges(Trellis Default, IReadOnlyList<uint> Order, IReadOnlyList<uint> Paths, IReadOnlyList<uint> Latency);

/// <summary>Why a configuration cannot play; the other fields name what is involved.</summary>
/// <param name="Code">What is wrong.</param>
/// <param name="Section">The section of the source kind involved.</param>
/// <param name="Field">The field involved.</param>
/// <param name="SourceRatesHz">The source rates involved.</param>
/// <param name="RateHz">The rate involved.</param>
/// <param name="Bits">The depth involved.</param>
/// <param name="Filter">The shaping filter involved.</param>
/// <param name="Impulse">The FIR impulse involved.</param>
/// <param name="Effect">The SoX effect involved.</param>
/// <param name="DsdCause">Why the player takes no DSD.</param>
public sealed record ConversionIssue(
    IssueCode Code,
    SourceKind? Section,
    IssueField? Field,
    IReadOnlyList<uint> SourceRatesHz,
    uint? RateHz,
    ushort? Bits,
    ShapingFilter? Filter,
    string? Impulse,
    string? Effect,
    DsdCause? DsdCause);

/// <summary>The kind of a source, and of the settings section that applies to it.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<SourceKind>))]
public enum SourceKind
{
    /// <summary>PCM sources.</summary>
    Pcm,

    /// <summary>DSD sources.</summary>
    Dsd,
}

/// <summary>The settings field an issue concerns.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<IssueField>))]
public enum IssueField
{
    /// <summary>Bit perfect.</summary>
    BitPerfect,

    /// <summary>The kind of output of a section.</summary>
    Output,

    /// <summary>The output rate.</summary>
    Rate,

    /// <summary>The ceiling of the output rate.</summary>
    RateLimit,

    /// <summary>The output depth.</summary>
    Depth,

    /// <summary>The dither.</summary>
    Dither,

    /// <summary>The modulator.</summary>
    Modulator,

    /// <summary>The resampler.</summary>
    Resampler,

    /// <summary>The profile assigned to the player.</summary>
    Profile,
}

/// <summary>Why a conversion cannot work.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<IssueCode>))]
public enum IssueCode
{
    /// <summary>The player declares no PCM format the bridge can render.</summary>
    NoPcmOutput,

    /// <summary>A DSD output on a player that declares no DSD the modulator produces.</summary>
    NoDsdOutput,

    /// <summary>The rate the choice leads to is not declared, or the choice leads to none.</summary>
    RateNotAccepted,

    /// <summary>The depth is not declared at the output rate.</summary>
    DepthNotAccepted,

    /// <summary>The noise-shaping filter has no design near the output rate.</summary>
    NoiseShapingUnavailable,

    /// <summary>Dither chosen where every output has 24 bits or more.</summary>
    DitherNotApplicable,

    /// <summary>A value the section does not offer.</summary>
    ChoiceNotAllowed,

    /// <summary>Trellis parameters outside the ranges the SoX fork accepts.</summary>
    TrellisOutOfRange,

    /// <summary>A profile on a bit-perfect player.</summary>
    ProfileWithBitPerfect,

    /// <summary>An impulse of the profile has no variant at a working rate.</summary>
    FirVariantMissing,

    /// <summary>The engine lacks an optional effect the profile uses.</summary>
    EngineEffectMissing,

    /// <summary>Bit perfect: the player does not accept the source format.</summary>
    SourceNotAccepted,

    /// <summary>A choice that runs on the Vulkan device, with the CPU engine.</summary>
    VulkanRequired,

    /// <summary>The device modulator, with a sox_ng2 that does not expose it.</summary>
    DeviceModulatorMissing,

    /// <summary>
    /// Bit perfect: a DSD source, while nobody sets the level of the DSD output: the player has software volume and
    /// the source no fixed level.
    /// </summary>
    DsdWithoutLevelControl,

    /// <summary>The source rate is below the lowest the bridge plays.</summary>
    SourceRateBelowMinimum,
}

/// <summary>Why a player declares no DSD.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DsdCause>))]
public enum DsdCause
{
    /// <summary>The device accepts neither native DSD nor a DoP PCM carrier.</summary>
    DeviceWithoutDsd,

    /// <summary>The player was started without DSD output; the device accepts native DSD or a DoP PCM carrier.</summary>
    PlayerWithoutDsd,
}
