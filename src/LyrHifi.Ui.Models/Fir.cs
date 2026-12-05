using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models;

/// <summary>An impulse of the FIR library, with one variant per sample rate.</summary>
/// <param name="Id">The id.</param>
/// <param name="Name">The name the user gave it.</param>
/// <param name="Channels">The channels of its files.</param>
/// <param name="ChannelMap">What each file channel represents.</param>
/// <param name="CreatedAt">The creation, as SQLite writes it.</param>
/// <param name="Variants">The variants, by rate.</param>
public sealed record FirImpulse(
    string Id,
    string Name,
    ushort Channels,
    IReadOnlyList<FirChannelRole> ChannelMap,
    string CreatedAt,
    IReadOnlyList<FirVariant> Variants);

/// <summary>The coefficients of an impulse at one sample rate.</summary>
/// <param name="SampleRateHz">The rate of the variant.</param>
/// <param name="Taps">Taps per channel.</param>
/// <param name="Sha256">Identity of the coefficient files.</param>
/// <param name="Origin">Uploaded or generated.</param>
/// <param name="PeakOffsetSamples">Distance of the main peak from the centre <c>fir</c> compensates.</param>
/// <param name="PeakOffsetSeconds">The same distance in seconds.</param>
/// <param name="CreatedAt">The creation, as SQLite writes it.</param>
public sealed record FirVariant(
    uint SampleRateHz,
    uint Taps,
    string Sha256,
    FirVariantOrigin Origin,
    long PeakOffsetSamples,
    double PeakOffsetSeconds,
    string CreatedAt);

/// <summary>What one channel of the impulse files represents.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(EveryChannel), "every_channel")]
[JsonDerivedType(typeof(Route), "route")]
public abstract record FirChannelRole
{
    /// <summary>The only channel of the file, applied to each stream channel on its own.</summary>
    public sealed record EveryChannel : FirChannelRole;

    /// <summary>The path from one stream input channel to one output channel.</summary>
    /// <param name="InputChannel">The stream input, from 1.</param>
    /// <param name="OutputChannel">The stream output, from 1.</param>
    public sealed record Route(ushort InputChannel, ushort OutputChannel) : FirChannelRole;
}

/// <summary>Whether a variant was uploaded or resampled from another variant.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Uploaded), "uploaded")]
[JsonDerivedType(typeof(Generated), "generated")]
public abstract record FirVariantOrigin
{
    /// <summary>An uploaded file.</summary>
    /// <param name="Filename">The name of the uploaded file.</param>
    public sealed record Uploaded(string Filename) : FirVariantOrigin;

    /// <summary>Resampled from the uploaded variant at <paramref name="FromSampleRateHz"/>.</summary>
    /// <param name="FromSampleRateHz">The rate of the source variant.</param>
    public sealed record Generated(uint FromSampleRateHz) : FirVariantOrigin;
}

/// <summary>Fields of an impulse an update may change.</summary>
public sealed record ImpulseUpdate
{
    /// <summary>The new name.</summary>
    public string? Name { get; init; }

    /// <summary>The new channel description.</summary>
    public IReadOnlyList<FirChannelRole>? ChannelMap { get; init; }
}

/// <summary>Frequency response of each file channel of a variant.</summary>
/// <param name="SampleRateHz">The rate of the variant.</param>
/// <param name="FrequencyHz">The analysed frequencies.</param>
/// <param name="Transfers">One per file channel.</param>
public sealed record VariantResponse(uint SampleRateHz, IReadOnlyList<double> FrequencyHz, IReadOnlyList<ChannelTransfer> Transfers);

/// <summary>Response of one file channel, with its phase referred to the nominal centre that SoX <c>fir</c> compensates.</summary>
/// <param name="FileChannel">The channel, from 1.</param>
/// <param name="Role">What it represents.</param>
/// <param name="MagnitudeDb">The magnitude; <see langword="null"/> where it is zero.</param>
/// <param name="PhaseRad">The phase.</param>
public sealed record ChannelTransfer(ushort FileChannel, FirChannelRole Role, IReadOnlyList<double?> MagnitudeDb, IReadOnlyList<double> PhaseRad);

/// <summary>A list of sample rates.</summary>
/// <param name="SampleRatesHz">The rates, in Hz.</param>
public sealed record SampleRates(IReadOnlyList<uint> SampleRatesHz);
