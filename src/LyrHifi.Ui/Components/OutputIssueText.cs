using LyrHifi.Ui.Localization;
using LyrHifi.Ui.Models;
using LyrHifi.Ui.Models.Json;
using LyrHifi.Ui.Services;
using Microsoft.Extensions.Localization;

namespace LyrHifi.Ui.Components;

/// <summary>The texts of the output configuration of a player: its issues and the names of its noise shaping filters.</summary>
internal static class OutputIssueText
{
    /// <summary>What a conversion issue means for the user and what to change.</summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <param name="formats">The labels of rates.</param>
    /// <param name="issue">The issue.</param>
    /// <returns>The message.</returns>
    public static string IssueMessage(this IStringLocalizer<Strings> localizer, Formats formats, ConversionIssue issue)
    {
        var where = issue.Section is { } section
            ? $"{localizer["output.sections." + SnakeCaseEnumConverter<SourceKind>.Name(section)]}: "
            : string.Empty;
        var sources = string.Join(", ", issue.SourceRatesHz.Select(formats.RateLabel));
        var rate = issue.RateHz is { } hz ? formats.RateLabel(hz) : string.Empty;
        LocalizedString? text = issue.Code switch
        {
            IssueCode.NoPcmOutput => localizer["issues.noPcmOutput", where],
            IssueCode.NoDsdOutput => localizer["issues.noDsdOutput." + (issue.DsdCause switch
            {
                DsdCause.DeviceWithoutDsd => "device_without_dsd",
                DsdCause.PlayerWithoutDsd => "player_without_dsd",
                _ => "other",
            }), where],
            IssueCode.RateNotAccepted => rate.Length > 0
                ? localizer["issues.rateNotAccepted", where, rate]
                : localizer["issues.sourcesRateNotAccepted", where, sources],
            IssueCode.DepthNotAccepted => localizer[
                "issues.depthNotAccepted." + (issue.Bits is > 0 ? rate.Length > 0 ? "bitsRate" : "bits" : rate.Length > 0 ? "rate" : "plain"),
                where, issue.Bits ?? 0, rate],
            IssueCode.NoiseShapingUnavailable => localizer["issues.noiseShapingUnavailable", where, localizer.ShapingLabel(issue.Filter), rate],
            IssueCode.DitherNotApplicable => localizer["issues.ditherNotApplicable", where],
            IssueCode.ChoiceNotAllowed => issue.Field switch
            {
                IssueField.RateLimit => localizer["issues.rateLimitNotAllowed", where],
                IssueField.Modulator => localizer["issues.deviceModulatorOptions", where],
                IssueField.Dither => localizer["issues.ditherWhenNeededWithoutDither", where],
                IssueField.Resampler => localizer["issues.resamplerNotAllowed", where],
                _ => localizer["issues.sameAsSourceNotAllowed", where],
            },
            IssueCode.TrellisOutOfRange => localizer["issues.trellisOutOfRange", where],
            IssueCode.ProfileWithBitPerfect => localizer["issues.profileWithBitPerfect"],
            IssueCode.FirVariantMissing => localizer["issues.firVariantMissing", issue.Impulse ?? string.Empty, rate],
            IssueCode.EngineEffectMissing => localizer["issues.engineEffectMissing", issue.Effect ?? string.Empty],
            IssueCode.SourceNotAccepted => localizer["issues.sourceNotAccepted." + (issue.Bits is > 0 ? "bits" : "plain"), sources, issue.Bits ?? 0],
            IssueCode.SourceRateBelowMinimum => localizer["issues.sourceRateBelowMinimum", rate],
            IssueCode.VulkanRequired => localizer["issues.vulkanRequired", where],
            IssueCode.DeviceModulatorMissing => localizer["issues.deviceModulatorMissing", where],
            IssueCode.DsdWithoutLevelControl => localizer["issues.dsdWithoutLevelControl"],
            _ => null,
        };
        return text?.Value ?? where + SnakeCaseEnumConverter<IssueCode>.Name(issue.Code);
    }

    /// <summary>The issues of a list, one after the other.</summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <param name="formats">The labels of rates.</param>
    /// <param name="issues">The issues.</param>
    /// <returns>The messages joined by a space.</returns>
    public static string IssueMessages(this IStringLocalizer<Strings> localizer, Formats formats, IEnumerable<ConversionIssue> issues) =>
        string.Join(' ', issues.Select(issue => localizer.IssueMessage(formats, issue)));

    /// <summary>The name of a SoX noise shaping filter.</summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <param name="filter">The filter; empty for none.</param>
    /// <returns>The name.</returns>
    public static string ShapingLabel(this IStringLocalizer<Strings> localizer, ShapingFilter? filter)
    {
        if (filter is not { } known)
        {
            return string.Empty;
        }
        var name = SnakeCaseEnumConverter<ShapingFilter>.Name(known);
        var label = localizer["output.shaping." + name];
        return label.ResourceNotFound ? name : label.Value;
    }
}
