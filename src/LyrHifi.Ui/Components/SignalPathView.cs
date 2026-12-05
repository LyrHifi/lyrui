using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LyrHifi.Ui.Localization;
using LyrHifi.Ui.Models;
using LyrHifi.Ui.Models.Json;
using LyrHifi.Ui.Services;
using Microsoft.Extensions.Localization;

namespace LyrHifi.Ui.Components;

/// <summary>The drawing of a step: one of the icons of the signal path.</summary>
internal enum SignalPathIcon
{
    Source,
    Decode,
    Resample,
    Headroom,
    Filter,
    Quantize,
    Modulate,
    Transport,
    Volume,
    Device,
    Cpu,
    Gpu,
}

/// <summary>A live value next to a step.</summary>
/// <param name="Text">The value.</param>
/// <param name="Danger">Clipping or underruns.</param>
/// <param name="Pulse">A chain that runs.</param>
internal sealed record SignalPathChip(string Text, bool Danger = false, bool Pulse = false);

/// <summary>A parameter or a measurement of a step, shown in its details.</summary>
/// <param name="Label">What it is.</param>
/// <param name="Value">Its value.</param>
internal sealed record SignalPathFact(string Label, string Value);

/// <summary>A row of the path: a step, or the heading of the chain of SoX.</summary>
/// <param name="Key">What keeps the details of the row open across updates.</param>
/// <param name="Icon">The drawing of the row.</param>
/// <param name="Title">The name of the step.</param>
/// <param name="Fact">The one-line fact of the step; empty for a heading.</param>
/// <param name="Chips">The live values.</param>
/// <param name="Details">The parameters and measurements shown on demand.</param>
/// <param name="Code">The SoX command shown on demand; empty for none.</param>
/// <param name="Problem">A live value is a problem.</param>
/// <param name="Steps">The steps of the chain under a heading; empty for a step.</param>
internal sealed record SignalPathRow(
    string Key,
    SignalPathIcon Icon,
    string Title,
    string Fact,
    IReadOnlyList<SignalPathChip> Chips,
    IReadOnlyList<SignalPathFact> Details,
    string Code,
    bool Problem,
    IReadOnlyList<SignalPathRow> Steps)
{
    /// <summary>The row is the heading of the chain of SoX.</summary>
    public bool Band => Key == "chain";
}

/// <summary>The steps of the current track of a player, the chain of SoX under one band, and the problems of the whole path.</summary>
/// <param name="Clipping">A step clips.</param>
/// <param name="Underruns">The underruns of the player.</param>
/// <param name="Route">The format at the source and at the player.</param>
/// <param name="Items">The rows of the path.</param>
internal sealed record SignalPathView(bool Clipping, ulong Underruns, string Route, IReadOnlyList<SignalPathRow> Items)
{
    /// <summary>The view of a path with the live values of its stream.</summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <param name="formats">The labels of numbers and rates.</param>
    /// <param name="path">The path.</param>
    /// <param name="playback">The playback of the player.</param>
    /// <returns>The view.</returns>
    public static SignalPathView Of(IStringLocalizer<Strings> localizer, Formats formats, SignalPathPresence path, PlaybackPresence? playback) =>
        new Builder(localizer, formats).Build(path, playback);

    /// <summary>Describes the steps in the language in use.</summary>
    private sealed class Builder(IStringLocalizer<Strings> l, Formats formats)
    {
        public SignalPathView Build(SignalPathPresence path, PlaybackPresence? playback)
        {
            var live = path.Live;
            var rows = new List<SignalPathRow>(path.Steps.Count);
            for (var index = 0; index < path.Steps.Count; index++)
            {
                var step = path.Steps[index];
                var previous = index > 0 ? path.Steps[index - 1] : null;
                var p = step.Params;
                var format = string.Join(" · ", FormatParts(step.Output, false));
                (SignalPathIcon Icon, string Title, string Fact, List<SignalPathFact> Details) described;
                switch (step.Kind)
                {
                    case StepKind.Source:
                        described = (SignalPathIcon.Source, l["signalPath.source"], string.Join(" · ", [Text(p["container"]).ToUpperInvariant(), .. FormatParts(step.Output, true)]),
                            [new(l["signalPath.container"], Text(p["container"]))]);
                        break;
                    case StepKind.Decode:
                        described = (SignalPathIcon.Decode, l["signalPath.decode"], format, []);
                        break;
                    case StepKind.Resample:
                        described = (SignalPathIcon.Resample, l["signalPath.resample"],
                            $"{(previous is null ? "—" : formats.RateLabel(RateOf(previous.Output)))} → {formats.RateLabel((uint)(Number(p["rate_hz"]) ?? 0))}",
                            [
                                new(l["signalPath.quality"], formats.ResamplerQualityLabel(Text(p["quality"]))),
                                new(l["signalPath.phase"], formats.ResamplerPhaseLabel(Text(p["phase"]))),
                            ]);
                        break;
                    case StepKind.Headroom:
                        described = (SignalPathIcon.Headroom, l["signalPath.headroom"],
                            p["automatic"]?.GetValueKind() == JsonValueKind.True ? $"{SignedDb(p["gain_db"])} · {l["signalPath.auto"]}" : SignedDb(p["gain_db"]), []);
                        break;
                    case StepKind.Equalizer:
                    {
                        var shape = Labelled("elements.shapes.", p["shape"]);
                        List<string> gain = p.ContainsKey("gain_db") ? [SignedDb(p["gain_db"])] : [];
                        described = (SignalPathIcon.Filter, Named(p, l["elements.names.eq"]),
                            string.Join(" · ", [$"{shape} {Number(p["frequency_hz"], 1)} Hz", $"Q {Number(p["q"], 3)}", .. gain]),
                            [
                                new(l["signalPath.shape"], shape),
                                new(l["signalPath.frequency"], $"{Number(p["frequency_hz"], 1)} Hz"),
                                new("Q", Number(p["q"], 3)),
                                .. gain.Select(value => new SignalPathFact(l["signalPath.gain"], value)),
                                new(l["signalPath.channels"], Channels(p["channels"])),
                            ]);
                        break;
                    }
                    case StepKind.Fir:
                        described = (SignalPathIcon.Filter, Named(p, l["elements.names.fir"]), $"{Text(p["impulse_name"])} · {l["signalPath.taps", Number(p["taps"], 0)]}",
                            [
                                new(l["signalPath.variant"], formats.RateLabel((uint)(Number(p["variant_rate_hz"]) ?? 0))),
                                new(l["signalPath.length"], l["signalPath.taps", Number(p["taps"], 0)]),
                                new(l["signalPath.peakOffset"], l["signalPath.samples", Number(p["peak_offset_samples"], 0)]),
                                new(l["signalPath.routes"], Number(p["routes"], 0)),
                            ]);
                        break;
                    case StepKind.Gain:
                        described = (SignalPathIcon.Headroom, Named(p, l["elements.names.gain"]), $"{SignedDb(p["gain_db"])} · {Channels(p["channels"])}", []);
                        break;
                    case StepKind.Delay:
                        described = (SignalPathIcon.Filter, Named(p, l["elements.names.delay"]), $"{Number(p["delay_ms"], 3)} ms · {Channels(p["channels"])}", []);
                        break;
                    case StepKind.Crossfeed:
                    {
                        var preset = Labelled("elements.presets.", p["preset"]);
                        described = (SignalPathIcon.Filter, Named(p, l["elements.names.crossfeed"]), $"{preset} · {Number(p["cutoff_hz"], 0)} Hz · {Number(p["feed_db"], 1)} dB",
                            [
                                new(l["signalPath.preset"], preset),
                                new(l["signalPath.cutoff"], $"{Number(p["cutoff_hz"], 0)} Hz"),
                                new(l["signalPath.level"], $"{Number(p["feed_db"], 1)} dB"),
                            ]);
                        break;
                    }
                    case StepKind.Align:
                        described = (SignalPathIcon.Filter, l["signalPath.align"],
                            p["delays"] is JsonArray delays ? string.Join(" · ", delays.Select(delay => Text(delay))) : "—", []);
                        break;
                    case StepKind.Pad:
                        described = (SignalPathIcon.Filter, l["signalPath.pad"], l["signalPath.samples", Number(p["tail_samples"], 0)], []);
                        break;
                    case StepKind.Dither:
                    {
                        var dither = p["dither"] as JsonObject;
                        var kind = Text(dither?["kind"], string.Empty) switch
                        {
                            "noise_shaping" => l["signalPath.noiseShaping", Text(dither?["filter"], string.Empty)].Value,
                            "sloped_tpdf" => l["signalPath.slopedTpdf"].Value,
                            "tpdf" => "TPDF",
                            _ => l["signalPath.none"].Value,
                        };
                        described = (SignalPathIcon.Quantize, l["signalPath.dither"], $"{l["formats.bits", Number(p["bits"], 0)]} · {kind}", []);
                        break;
                    }
                    case StepKind.Write:
                    {
                        // SoX writes whole bytes: a depth that is not one travels in the integers that hold it.
                        IEnumerable<string> parts = step.Output is StepFormat.Pcm pcm && Number(p["bits"]) is { } bits && bits != pcm.Bits
                            ? [formats.RateLabel(pcm.SampleRateHz), l["formats.bitsInSlot", pcm.Bits, bits]]
                            : FormatParts(step.Output, false);
                        described = (SignalPathIcon.Quantize, l["signalPath.write"], string.Join(" · ", [Carried(step.Output), .. parts]), []);
                        break;
                    }
                    case StepKind.Modulate:
                    {
                        var modulator = Text(p["kind"], string.Empty) == "sdm_vulkan" ? l["output.modulators.sdm_vulkan"].Value
                            : Text(p["filter"], string.Empty) == "default" ? l["signalPath.defaultModulator"].Value
                            : Text(p["filter"]);
                        List<SignalPathFact> facts = p["trellis"] is JsonObject trellis
                            ? [new(l["signalPath.trellis"], l["signalPath.trellisValue", Text(trellis["order"]), Text(trellis["paths"]), Text(trellis["latency"])])]
                            : [];
                        described = (SignalPathIcon.Modulate, l["signalPath.modulate"], $"{modulator} · {formats.RateLabel(RateOf(step.Output))}", facts);
                        break;
                    }
                    case StepKind.Transport:
                        described = (SignalPathIcon.Transport, l["signalPath.transport"], string.Join(" · ", [Carried(step.Output), .. FormatParts(step.Output, false)]), []);
                        break;
                    case StepKind.Device:
                    {
                        var device = p["format"] as JsonObject;
                        var backend = p["backend"] is { } node ? formats.BackendLabel(node.Deserialize(UiJson.Info<OutputBackend>())!) : "—";
                        List<SignalPathFact> facts =
                        [
                            new(l["signalPath.access"], Text(p["access"], string.Empty) switch
                            {
                                "exclusive" => l["signalPath.exclusive"].Value,
                                "shared" => l["signalPath.shared"].Value,
                                _ => "—",
                            }),
                        ];
                        if (Text(device?["sample"], string.Empty) is { Length: > 0 } sample)
                        {
                            facts.Add(new(l["signalPath.sampleFormat"], sample));
                        }
                        if (Number(device?["device_rate_hz"]) is > 0 and var hardwareRate)
                        {
                            facts.Add(new(l["signalPath.hardwareRate"], formats.RateLabel((uint)hardwareRate)));
                        }
                        facts.Add(new(l["signalPath.deviceDelay"], Number(p["delay_us"]) is { } delay ? $"{formats.NumberLabel(delay / 1000, 1)} ms" : l["signalPath.undeclared"]));
                        described = (SignalPathIcon.Device, l["signalPath.device"], $"{Text(p["device"])} · {backend}", facts);
                        break;
                    }
                    case StepKind.Volume:
                    {
                        var device = p["device"] as JsonObject;
                        var muted = device?["muted"]?.GetValueKind() == JsonValueKind.True;
                        var hardwareSilence = Text(p["control"], string.Empty) == "hardware" && p["player_silence"]?.GetValueKind() == JsonValueKind.True;
                        List<string> silence = muted ? [l["signalPath.muted"]] : hardwareSilence ? [l["signalPath.playerSilence"]] : [];
                        var unit = Text(device?["unit"], string.Empty);
                        List<string> level;
                        if (unit == "decibels")
                        {
                            var left = Number(device!["left_centi_db"]);
                            var right = Number(device["right_centi_db"]);
                            level = [left == right ? Centi(left) : $"L {Centi(left)} · R {Centi(right)}", .. silence];
                        }
                        else if (unit == "steps")
                        {
                            var left = Text(device!["left"]);
                            var right = Text(device["right"]);
                            level = [left == right ? l["signalPath.volumeSteps", left, Text(device["minimum"]), Text(device["maximum"])] : $"L {left} · R {right}", .. silence];
                        }
                        else if (hardwareSilence)
                        {
                            level = [l["signalPath.playerSilence"]];
                        }
                        else if (Text(p["dsd"], string.Empty) is { Length: > 0 } dsd)
                        {
                            level = [dsd == "silence" ? l["signalPath.dsdSilence"] : l["signalPath.fullScale"]];
                        }
                        else if (p["gain_db"]?.GetValueKind() == JsonValueKind.Number)
                        {
                            level = [SignedDb(p["gain_db"])];
                        }
                        else
                        {
                            var silent = Number(p["left_q16_16"]) == 0 && Number(p["right_q16_16"]) == 0;
                            level = [Text(p["control"], string.Empty) != "hardware" && silent ? l["signalPath.muted"] : "—"];
                        }
                        described = (SignalPathIcon.Volume, l["signalPath.volumeStep"], string.Join(" · ", [Labelled("signalPath.volume.", p["control"]), .. level]), []);
                        break;
                    }
                    default:
                        described = (SignalPathIcon.Filter, SnakeCaseEnumConverter<StepKind>.Name(step.Kind), format, []);
                        break;
                }
                var details = described.Details;
                var chips = new List<SignalPathChip>();
                if (live is not null)
                {
                    if (step.Kind == StepKind.Source)
                    {
                        chips.Add(new(l["signalPath.aheadChip", Seconds(live.Front.HeldMs)]));
                        details.Add(new(l["signalPath.ahead"], l["signalPath.held", Seconds(live.Front.HeldMs), Seconds(live.Front.CapacityMs)]));
                    }
                    if (step.Kind == StepKind.Transport)
                    {
                        chips.Add(new(l["signalPath.queueChip", $"{formats.NumberLabel(live.OutputQueueMs)} ms"]));
                    }
                    // The clipping: the exact count of each step, else SoX's running total on the step the output clipping goes to.
                    if (live.Clips.FirstOrDefault(clip => clip.Step == index) is { } exact)
                    {
                        chips.Add(new(l["signalPath.clip", formats.NumberLabel(exact.Samples)], Danger: true));
                    }
                    else if (live.Chain is { } chain && chain.ClipStep == index && live.Clips.Count == 0)
                    {
                        chips.Add(chain switch
                        {
                            { Running: true, Clipped: > 0 } => new(l["signalPath.clipAbout", formats.CompactNumberLabel(chain.Clipped.Value)], Danger: true),
                            { Running: true, Clipped: null } => new(l["signalPath.clipUnknown"]),
                            _ => new(l["signalPath.clip", "0"]),
                        });
                    }
                }
                if (step.Kind == StepKind.Device && playback is not null)
                {
                    var rate = playback.OutputFormat switch
                    {
                        AudioFormat.Pcm pcm => pcm.SampleRateHz,
                        AudioFormat.Dsd dsd => dsd.BitRateHz,
                        _ => 0u,
                    };
                    if (rate > 0 && playback.BufferCapacityUnits is { } capacity)
                    {
                        var held = playback.BufferedUnits.Value * 1000.0 / rate;
                        chips.Add(new(l["signalPath.bufferChip", Seconds(held)]));
                        details.Add(new(l["signalPath.buffer"], l["signalPath.held", Seconds(held), Seconds(capacity.Value * 1000.0 / rate)]));
                    }
                    chips.Add(new(l["signalPath.underruns", formats.NumberLabel(playback.Underruns)], Danger: playback.Underruns > 0));
                }
                var code = step.Kind == StepKind.Decode ? "sox " + string.Join(' ', step.Args) : string.Empty;
                rows.Add(new SignalPathRow(index.ToString(CultureInfo.InvariantCulture), described.Icon, described.Title, described.Fact, chips, details, code, chips.Exists(chip => chip.Danger), []));
            }
            var (start, end) = (path.Chain.Start, path.Chain.End);
            var items = new List<SignalPathRow>(rows.Take(end > start ? start : rows.Count));
            if (end > start)
            {
                var vulkan = path.Engine as EngineBackend.Vulkan;
                var chips = new List<SignalPathChip>();
                if (live?.Chain is { } chain)
                {
                    chips.Add(new SignalPathChip(chain.Running ? l["signalPath.running"] : l["signalPath.finished"], Pulse: chain.Running));
                    if (chain.Speed is { } speed)
                    {
                        chips.Add(new SignalPathChip(l["signalPath.speed", formats.NumberLabel(speed, speed < 10 ? 1 : 0)]));
                    }
                }
                List<string> title = [l["signalPath.sox"], vulkan is null ? l["signalPath.cpu"] : l["signalPath.vulkan"]];
                if (vulkan is not null)
                {
                    var profile = SnakeCaseEnumConverter<VulkanProfile>.Name(vulkan.Profile);
                    var known = l["settings.vulkanProfiles." + profile];
                    title.Add(known.ResourceNotFound ? profile : known.Value);
                }
                List<SignalPathFact> details = path.Latency is { } latency
                    ? [new(l["signalPath.latency"], l["signalPath.latencyValue", formats.NumberLabel(latency.Milliseconds, 1), formats.NumberLabel(latency.Samples), formats.RateLabel(latency.RateHz)])]
                    : [];
                items.Add(new SignalPathRow(
                    "chain",
                    vulkan is null ? SignalPathIcon.Cpu : SignalPathIcon.Gpu,
                    string.Join(" · ", title),
                    string.Empty,
                    chips,
                    details,
                    "sox " + string.Join(' ', path.Steps[end - 1].Args),
                    false,
                    rows[start..end]));
                items.AddRange(rows.Skip(end));
            }
            var source = path.Steps.FirstOrDefault(step => step.Kind == StepKind.Source);
            var transport = path.Steps.FirstOrDefault(step => step.Kind == StepKind.Transport);
            var route = source is not null && transport is not null
                ? $"{string.Join(' ', [Text(source.Params["container"], string.Empty).ToUpperInvariant(), .. FormatParts(source.Output, false)])} → {string.Join(' ', [Carried(transport.Output), .. FormatParts(transport.Output, false)])}"
                : string.Empty;
            var clipping = live is not null && (live.Clips.Any(clip => clip.Samples > 0) || live.Chain is { Running: true, Clipped: > 0 });
            return new SignalPathView(clipping, playback?.Underruns ?? 0, route, items);
        }

        /// <summary>The rate, the sample and, when asked, the channels of a format.</summary>
        private List<string> FormatParts(StepFormat format, bool withChannels)
        {
            List<string> parts = format switch
            {
                StepFormat.Dsd dsd => [formats.RateLabel(dsd.BitRateHz), l["formats.megahertz", formats.NumberLabel(dsd.BitRateHz / 1e6, 1)]],
                StepFormat.Pcm { SampleType: PcmSampleType.Float } pcm => [formats.RateLabel(pcm.SampleRateHz), l["formats.float", pcm.Bits]],
                StepFormat.Pcm { Bits: > 0 } pcm => [formats.RateLabel(pcm.SampleRateHz), l["formats.bits", pcm.Bits]],
                StepFormat.Pcm pcm => [formats.RateLabel(pcm.SampleRateHz)],
                _ => [],
            };
            if (withChannels)
            {
                parts.Add(l["signalPath.channelCount", format is StepFormat.Dsd channelsDsd ? channelsDsd.Channels : ((StepFormat.Pcm)format).Channels]);
            }
            return parts;
        }

        private static uint RateOf(StepFormat format) => format is StepFormat.Dsd dsd ? dsd.BitRateHz : ((StepFormat.Pcm)format).SampleRateHz;

        private static string Carried(StepFormat format) => format is StepFormat.Dsd ? "DSD" : "PCM";

        /// <summary>A JSON value as text: a string as it is, anything else as JSON; <paramref name="missing"/> for none.</summary>
        private static string Text(JsonNode? node, string missing = "—") => node switch
        {
            null => missing,
            JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
            _ => node.ToJsonString(),
        };

        /// <summary>A JSON number, or a string that holds one.</summary>
        private static double? Number(JsonNode? node) => node switch
        {
            JsonValue value when value.GetValueKind() == JsonValueKind.Number => value.GetValue<double>(),
            JsonValue value when value.GetValueKind() == JsonValueKind.String
                && double.TryParse(value.GetValue<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };

        /// <summary>A JSON number with at most <paramref name="digits"/> decimals; any other value as text.</summary>
        private string Number(JsonNode? node, int digits) =>
            node is JsonValue value && value.GetValueKind() == JsonValueKind.Number ? formats.NumberLabel(value.GetValue<double>(), digits) : Text(node);

        private string SignedDb(JsonNode? node, int digits = 1) => Number(node) is { } db && double.IsFinite(db)
            ? $"{(db > 0 ? "+" : db < 0 ? "−" : string.Empty)}{formats.NumberLabel(Math.Abs(db), digits)} dB"
            : "—";

        private string Centi(double? centi) => centi is { } value ? SignedDb(JsonValue.Create(value / 100), 2) : "−∞ dB";

        private string Seconds(double milliseconds) => $"{formats.NumberLabel(milliseconds / 1000, 1)} s";

        /// <summary>The label of a value under <paramref name="prefix"/>, or the value itself when it has none.</summary>
        private string Labelled(string prefix, JsonNode? node)
        {
            var value = Text(node);
            var label = l[prefix + value];
            return label.ResourceNotFound ? value : label.Value;
        }

        /// <summary>The name of an element after the name of its kind.</summary>
        private static string Named(JsonObject p, string fallback) =>
            Text(p["name"], string.Empty) is { Length: > 0 } name && p["name"]!.GetValueKind() == JsonValueKind.String ? $"{fallback} · {name}" : fallback;

        private string Channels(JsonNode? node) => node switch
        {
            JsonValue value when value.GetValueKind() == JsonValueKind.String && value.GetValue<string>() == "all" => l["signalPath.allChannels"],
            JsonArray channels => string.Join(", ", channels.Select(channel => Number(channel) switch
            {
                1 => "L",
                2 => "R",
                _ => Text(channel),
            })),
            _ => "—",
        };
    }
}
