using System.Globalization;
using System.Text.RegularExpressions;
using LyrHifi.Ui.Localization;
using LyrHifi.Ui.Models;
using Microsoft.Extensions.Localization;

namespace LyrHifi.Ui.Services;

/// <summary>
/// Rates, sample formats, numbers and times as the interface shows them, in the language and with the culture in
/// use.
/// </summary>
/// <param name="localizer">The texts of the interface.</param>
public sealed partial class Formats(IStringLocalizer<Strings> localizer)
{
    private static readonly Dictionary<uint, string> DsdNames = new()
    {
        [2_822_400] = "DSD64",
        [5_644_800] = "DSD128",
        [11_289_600] = "DSD256",
        [22_579_200] = "DSD512",
        [45_158_400] = "DSD1024",
    };

    private static readonly (decimal Size, string Key)[] CompactUnits =
    [
        (1e3m, "formats.compact.thousands"),
        (1e6m, "formats.compact.millions"),
        (1e9m, "formats.compact.billions"),
        (1e12m, "formats.compact.trillions"),
    ];

    /// <summary>
    /// The CLDR minimum grouping digits of the languages whose value is not 1: how many digits the integer part needs
    /// beyond the first group before it is grouped, so that Italian writes <c>1024</c> but <c>10.240</c>.
    /// </summary>
    private static readonly Dictionary<string, int> MinimumGroupingDigits = new() { ["it"] = 2 };

    /// <summary>
    /// The short date with a two-digit year and the short time of the culture in use, as <c>12/5/26, 1:01 AM</c> and
    /// <c>05/12/26, 01:01</c>.
    /// </summary>
    private static string ShortDateTimePattern
    {
        get
        {
            var format = CultureInfo.CurrentCulture.DateTimeFormat;
            return $"{format.ShortDatePattern.Replace("yyyy", "yy")}, {format.ShortTimePattern}";
        }
    }

    /// <summary>The name of a SoX resampler quality, or the value itself when it has none.</summary>
    /// <param name="quality">The quality as the server names it, as <c>very_high</c>.</param>
    /// <returns>The label.</returns>
    public string ResamplerQualityLabel(string quality) => KnownOr("formats.resamplerQuality." + quality, quality);

    /// <summary>The name of a SoX resampler filter phase, or the value itself when it has none.</summary>
    /// <param name="phase">The phase as the server names it, as <c>linear</c>.</param>
    /// <returns>The label.</returns>
    public string ResamplerPhaseLabel(string phase) => KnownOr("formats.resamplerPhase." + phase, phase);

    /// <summary>The output backend of a player as the interface shows it.</summary>
    /// <param name="backend">The backend.</param>
    /// <returns>The label.</returns>
    public string BackendLabel(OutputBackend backend) => backend.Kind == OutputBackendKind.External
        ? localizer["formats.externalBackend", backend.Provider ?? string.Empty]
        : backend.Kind.ToString().ToLowerInvariant();

    /// <summary>
    /// A number in the language in use, with at most <paramref name="digits"/> decimals and group separators from the
    /// minimum grouping digits of the language.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="digits">The most decimals shown.</param>
    /// <returns>The label.</returns>
    public string NumberLabel(double value, int digits = 0) => Grouped(value, digits, 1);

    /// <summary>A PCM rate in kHz, or the DSD name of a DSD bit rate.</summary>
    /// <param name="hz">The rate.</param>
    /// <returns>The label.</returns>
    public string RateLabel(uint hz) => DsdNames.TryGetValue(hz, out var name)
        ? name
        : localizer["formats.kilohertz", Grouped(hz / 1000.0, 3, 1)];

    /// <summary>The format a signal path step outputs.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The label.</returns>
    public string StepFormatLabel(StepFormat format)
    {
        switch (format)
        {
            case StepFormat.Dsd dsd:
                return $"DSD {RateLabel(dsd.BitRateHz)} · {ChannelsLabel(dsd.Channels)}";
            case StepFormat.Pcm pcm:
                var sample = pcm.SampleType == PcmSampleType.Float ? localizer["formats.float", pcm.Bits]
                    : pcm.Bits != 0 ? localizer["formats.bits", pcm.Bits]
                    : localizer["formats.integer"];
                return $"PCM {RateLabel(pcm.SampleRateHz)} · {sample} · {ChannelsLabel(pcm.Channels)}";
            default:
                throw new ArgumentOutOfRangeException(nameof(format));
        }
    }

    /// <summary>The sample type and width of a PCM format.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The label.</returns>
    public string SampleLabel(AudioFormat.Pcm format) =>
        format.SampleType == PcmSampleType.Float ? localizer["formats.float", format.SlotBits]
        : format.ValidBits == format.SlotBits ? localizer["formats.bits", format.ValidBits]
        : localizer["formats.bitsInSlot", format.ValidBits, format.SlotBits];

    /// <summary>A short local date and time.</summary>
    /// <param name="unixMs">The time in Unix milliseconds.</param>
    /// <returns>The label.</returns>
    public string DateTimeLabel(long unixMs) =>
        DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime().ToString(ShortDateTimePattern, CultureInfo.CurrentCulture);

    /// <summary>A short local date and time of a server timestamp, or the timestamp itself when it is not one.</summary>
    /// <param name="timestamp">An ISO 8601 time, or a SQLite one, which is UTC without a zone; empty for none.</param>
    /// <returns>The label; <c>—</c> for none.</returns>
    public string DateTimeLabel(string timestamp)
    {
        if (timestamp.Length == 0)
        {
            return "—";
        }
        var zone = timestamp.Contains('T') ? DateTimeStyles.AssumeLocal : DateTimeStyles.AssumeUniversal;
        return DateTimeOffset.TryParse(timestamp, CultureInfo.InvariantCulture, zone, out var time)
            ? time.ToLocalTime().ToString(ShortDateTimePattern, CultureInfo.CurrentCulture)
            : timestamp;
    }

    /// <summary>The local time of a log line, to the millisecond, with the day and month when it is not today.</summary>
    /// <param name="unixMs">The time in Unix milliseconds.</param>
    /// <returns>The label.</returns>
    public string LogTimeLabel(long unixMs)
    {
        var time = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime();
        var clock = time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        if (time.Date == DateTime.Today)
        {
            return clock;
        }
        // The day and month in the order and with the separator of the culture's short date.
        var dayMonth = TwoDigits().Replace(YearPart().Replace(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern, ""), part => new string(part.Value[0], 2));
        return $"{time.ToString(dayMonth, CultureInfo.CurrentCulture)} {clock}";
    }

    /// <summary>A volume level in dB with one decimal, <c>-∞ dB</c> for silence.</summary>
    /// <param name="level">The level, <see langword="null"/> for silence.</param>
    /// <returns>The label.</returns>
    public string LevelLabel(double? level) =>
        (level is { } db ? NumberLabel(db, 1) : CultureInfo.CurrentCulture.NumberFormat.NegativeInfinitySymbol) + " dB";

    /// <summary>The parts of a line that have a text, joined by a middle dot: <c>Mira Volante · Northern Lights</c>.</summary>
    /// <param name="parts">The parts, in order; blank ones are left out.</param>
    /// <returns>The line.</returns>
    public static string JoinedParts(params IEnumerable<string?> parts) =>
        string.Join(" · ", parts.Where(part => !string.IsNullOrEmpty(part)));

    /// <summary>A time within a track, or the duration of one: <c>4:52</c>, <c>1:02:07</c>.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <returns>The label.</returns>
    public static string TrackTimeLabel(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Floor(Math.Max(0, seconds)));
        return time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A count in the short compact notation of the language in use, at three significant digits: <c>1.23K</c>,
    /// <c>12,3 Mln</c>.
    /// </summary>
    /// <param name="value">The count.</param>
    /// <returns>The label.</returns>
    public string CompactNumberLabel(ulong value)
    {
        var rounded = (decimal)value;
        var digits = value.ToString(CultureInfo.InvariantCulture).Length;
        if (digits > 3)
        {
            var step = (decimal)Math.Pow(10, digits - 3);
            rounded = Math.Round(rounded / step, MidpointRounding.AwayFromZero) * step;
        }
        var unit = CompactUnits.LastOrDefault(unit => rounded >= unit.Size);
        if (unit.Key is null)
        {
            return rounded.ToString(CultureInfo.CurrentCulture);
        }
        // As in the compact notation of the browsers, the digits group from at least two digits beyond the first group.
        return localizer[unit.Key, Grouped((double)(rounded / unit.Size), 2, 2)];
    }

    /// <summary>
    /// A number in the culture in use with at most <paramref name="digits"/> decimals, grouped when its rounded integer
    /// part has more digits than the first group plus the minimum grouping digits of the language, or
    /// <paramref name="leastMinimum"/> when that is greater.
    /// </summary>
    private static string Grouped(double value, int digits, int leastMinimum)
    {
        var culture = CultureInfo.CurrentCulture;
        var minimum = Math.Max(leastMinimum, MinimumGroupingDigits.GetValueOrDefault(culture.TwoLetterISOLanguageName, 1));
        var grouped = Math.Round(Math.Abs(value), digits, MidpointRounding.AwayFromZero) >= Math.Pow(10, culture.NumberFormat.NumberGroupSizes[0] + minimum - 1);
        return value.ToString((grouped ? "#,0" : "0") + (digits == 0 ? "" : "." + new string('#', digits)), culture);
    }

    private string ChannelsLabel(ushort channels) => channels switch
    {
        1 => localizer["formats.mono"],
        2 => localizer["formats.stereo"],
        _ => localizer["formats.channels", channels],
    };

    private string KnownOr(string key, string value)
    {
        var known = localizer[key];
        return known.ResourceNotFound ? value : known;
    }

    [GeneratedRegex("[^dM]*y+[^dM]*")]
    private static partial Regex YearPart();

    [GeneratedRegex("d+|M+")]
    private static partial Regex TwoDigits();
}
