using System.Globalization;
using System.Text;
using LyrHifi.Ui.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

namespace LyrHifi.Ui.Components;

/// <summary>Magnitude and phase on a logarithmic frequency axis, with zoom, a readout cursor, and draggable EQ bands and curve knots.</summary>
public sealed partial class ResponseGraph : IAsyncDisposable
{
    private static readonly double[] PeqMagnitudeTicks = [-36, -24, -12, 0, 12, 24];
    private static readonly int[] PhaseTicks = [-180, -90, 0, 90, 180];
    private static readonly string[] Colors =
    [
        "var(--colorBrandForeground1)", "var(--colorPaletteDarkOrangeForeground1)",
        "var(--colorPaletteBerryForeground3)", "var(--colorPalettePurpleForeground2)",
    ];
    private static readonly KeyCode[] ProbeKeys = [KeyCode.Left, KeyCode.Right, KeyCode.Down, KeyCode.Up, KeyCode.Home, KeyCode.End, KeyCode.Escape];
    private static readonly KeyCode[] ProbeMoveKeys = [KeyCode.Left, KeyCode.Right, KeyCode.Down, KeyCode.Up, KeyCode.Home, KeyCode.End];
    private static readonly KeyCode[] GainPointKeys = [KeyCode.Left, KeyCode.Right, KeyCode.Up, KeyCode.Down];
    private static readonly KeyCode[] FrequencyPointKeys = [KeyCode.Left, KeyCode.Right];
    private const double PlotTop = 20;
    private const double AxisRoom = 40;
    private const int MaxZoom = 5;
    private const double ZoomRatio = 1.5;
    private static int nextPlotId;

    private readonly string plotClipId = "lyr-response-plot-" + Interlocked.Increment(ref nextPlotId);
    private readonly Dictionary<string, bool> visibility = [];
    private readonly Dictionary<string, ElementReference> pointHits = [];
    private ResponseGraphData? plottedResponse;
    private bool plottedByPath;
    private bool plottedWithPoints;
    private double graphWidth = 800;
    private double graphHeight = 300;
    private double plotLeft = 44;
    private string? selectedBandId;
    private double[] magnitudeTicks = PeqMagnitudeTicks;
    private double[] baseMagnitudeTicks = PeqMagnitudeTicks;
    private int magnitudeZoom;
    private int frequencyZoom;
    private List<GraphSeries> series = [];
    private ResponseView view = ResponseView.Outputs;
    private PlotRange magnitudeRange = new(-36, 24);
    private PlotRange frequencyRange = new(Math.Log(20), Math.Log(20000));
    private double frequencyCenter = .5;
    private double magnitudeCenter;
    private List<CurveGroup>? cachedCurveGroups;
    private PointDrag? dragging;
    private KnotMove? movedKnot;
    private string? focusPointKey;
    private double? probeFrequency;
    private bool probeFocused;
    private bool probePinned;
    private bool pointerInPlot;
    private ElementReference graph;
    private ElementReference probeTarget;
    private string? observedGraphId;
    private Task<IJSObjectReference>? module;
    private IJSObjectReference? sizeObserver;
    private DotNetObjectReference<ResponseGraph>? receiver;
    private bool disposed;

    /// <summary>The response drawn; without it only the heading is shown.</summary>
    [Parameter]
    public ResponseGraphData? Response { get; set; }

    /// <summary>EQ bands drawn as points; dragging one or moving it with the arrow keys raises <see cref="BandChange"/>.</summary>
    [Parameter]
    public IReadOnlyList<EqElement> Bands { get; set; } = [];

    /// <summary>The knots of a fitted curve drawn as points; dragging one or moving it with the arrow keys raises <see cref="KnotChange"/>.</summary>
    [Parameter]
    public IReadOnlyList<FirfitKnot> Knots { get; set; } = [];

    /// <summary>Dims the curves while a newer response is being computed.</summary>
    [Parameter]
    public bool Pending { get; set; }

    /// <summary>
    /// Draws each transfer on its own, with a choice of the ones shown, for paths that are not the channels of a chain,
    /// as the channels of an impulse file; otherwise the graph shows the outputs of the chain, or the outputs together.
    /// </summary>
    [Parameter]
    public bool ByPath { get; set; }

    /// <summary>The band selected by the parent; without it the graph keeps its own selection.</summary>
    [Parameter]
    public string? ActiveBandId { get; set; }

    /// <summary>Raised with the id of the band the user selects on the graph.</summary>
    [Parameter]
    public EventCallback<string> BandSelected { get; set; }

    /// <summary>Raised with the new frequency and gain of a band dragged or moved with the arrow keys.</summary>
    [Parameter]
    public EventCallback<ResponseGraphBandChange> BandChange { get; set; }

    /// <summary>Raised with the new frequency and gain of a knot dragged or moved with the arrow keys.</summary>
    [Parameter]
    public EventCallback<ResponseGraphKnotChange> KnotChange { get; set; }

    /// <summary>The heading of the graph and its fields, at the start of the toolbar.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Attributes of the root element, as <c>class</c>.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private double PlotRight => Math.Max(plotLeft + 1, graphWidth - 48);

    private double PlotWidth => PlotRight - plotLeft;

    private double PlotBottom => Math.Max(PlotTop + 1, graphHeight - AxisRoom);

    private double PlotHeight => PlotBottom - PlotTop;

    private bool HasPoints => Bands.Count > 0 || Knots.Count > 0;

    private string RootClass => AdditionalAttributes?.TryGetValue("class", out var extra) == true ? "response-graph " + extra : "response-graph";

    private IEnumerable<KeyValuePair<string, object>>? OtherAttributes => AdditionalAttributes?.Where(attribute => attribute.Key != "class");

    /// <summary>The script of the graph, imported on first use.</summary>
    private Task<IJSObjectReference> Module => module ??= JS.InvokeAsync<IJSObjectReference>("import", "./_content/LyrHifi.Ui/Components/ResponseGraph.razor.js").AsTask();

    /// <summary>Takes the size the graph has on the page, so labels and touch targets keep their size.</summary>
    /// <param name="width">The width in CSS pixels.</param>
    /// <param name="height">The height in CSS pixels.</param>
    [JSInvokable]
    public void Resize(double width, double height)
    {
        if (graphWidth == width && graphHeight == height)
        {
            return;
        }
        graphWidth = width;
        graphHeight = height;
        cachedCurveGroups = null;
        StateHasChanged();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        disposed = true;
        // The observer goes with the graph's element; only the references are released.
        if (sizeObserver is not null)
        {
            await sizeObserver.DisposeAsync();
        }
        // An import still under way or failed has no reference to release.
        if (module is { IsCompletedSuccessfully: true })
        {
            await module.Result.DisposeAsync();
        }
        receiver?.Dispose();
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        var responseChanged = !(Response?.HasSameCurves(plottedResponse) ?? plottedResponse is null);
        if (responseChanged)
        {
            plottedResponse = Response;
            UpdateFrequencyRange();
        }
        if (responseChanged || ByPath != plottedByPath || HasPoints != plottedWithPoints)
        {
            plottedByPath = ByPath;
            plottedWithPoints = HasPoints;
            PlotSeries();
        }
        // The parent keeps the knots in frequency order, so a knot moved past another one comes back at a new position.
        if (movedKnot is { } move && !ReferenceEquals(Knots, move.Before))
        {
            movedKnot = null;
            var index = Knots.Select((knot, position) => knot == move.Value ? position : -1).FirstOrDefault(position => position >= 0, -1);
            if (index >= 0 && "knot-" + index != move.Key)
            {
                if (dragging is not null)
                {
                    dragging.PointKey = "knot-" + index;
                }
                else
                {
                    focusPointKey = "knot-" + index;
                }
            }
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (focusPointKey is { } key && pointHits.TryGetValue(key, out var hit))
        {
            focusPointKey = null;
            await hit.FocusAsync();
        }
        // The graph is marked before the first await, so a render during the import does not observe it twice.
        if (Response is not null && observedGraphId != graph.Id)
        {
            observedGraphId = graph.Id;
            await StopObservingAsync();
            var script = await Module;
            // A graph disposed during the import or the start of the observer leaves nothing behind.
            if (disposed)
            {
                return;
            }
            receiver ??= DotNetObjectReference.Create(this);
            sizeObserver = await script.InvokeAsync<IJSObjectReference>("observeSize", graph, receiver);
            if (disposed)
            {
                await StopObservingAsync();
            }
        }
        else if (Response is null && observedGraphId is not null)
        {
            observedGraphId = null;
            await StopObservingAsync();
        }
    }

    private async Task StopObservingAsync()
    {
        var observer = sizeObserver;
        sizeObserver = null;
        if (observer is not null)
        {
            await observer.InvokeVoidAsync("disconnect");
            await observer.DisposeAsync();
        }
    }

    private void ViewChanged(string? tabId)
    {
        // The tabs report changes also while they are removed with the response; only the tabs shown are the user's choice.
        if (Response is null || ByPath)
        {
            return;
        }
        var next = tabId == plotClipId + "-overall" ? ResponseView.Overall
            : tabId == plotClipId + "-outputs" ? ResponseView.Outputs
            : view;
        if (next == view)
        {
            return;
        }
        view = next;
        PlotSeries();
    }

    private string ChannelName(int channel) =>
        channel == 1 ? L["graph.left"] : channel == 2 ? L["graph.right"] : L["graph.channel", channel];

    /// <summary>The curves of the response in the view shown, and the magnitude scale that fits them.</summary>
    private void PlotSeries()
    {
        var frequencies = Response?.FrequencyHz ?? [];
        var bins = frequencies.Count;
        var transfers = Response?.Transfers ?? [];
        var outputs = transfers.Select(transfer => (int)transfer.OutputChannel).Distinct().Order().ToList();
        series = [];
        if (ByPath)
        {
            foreach (var transfer in transfers)
            {
                var phase = new double?[transfer.PhaseRad.Count];
                for (var bin = 0; bin < phase.Length; bin++)
                {
                    phase[bin] = transfer.PhaseRad[bin];
                }
                series.Add(new GraphSeries(
                    transfer.InputChannel + ":" + transfer.OutputChannel,
                    () => transfer.Label ?? ChannelName(transfer.InputChannel) + " → " + ChannelName(transfer.OutputChannel),
                    Colors[((transfer.InputChannel - 1) * 2 + transfer.OutputChannel - 1) % Colors.Length],
                    transfer.MagnitudeDb,
                    phase,
                    frequencies));
            }
        }
        else if (view == ResponseView.Outputs)
        {
            foreach (var output in outputs)
            {
                var (magnitude, phase) = SumTransfers(transfers.Where(transfer => transfer.OutputChannel == output).ToList(), bins, 1);
                series.Add(new GraphSeries("output-" + output, () => ChannelName(output), Colors[(output - 1) * 2 % Colors.Length], magnitude, phase, frequencies));
            }
        }
        else if (outputs.Count > 0)
        {
            // The mean of the outputs: a chain that changes nothing stays at 0 dB.
            var (magnitude, phase) = SumTransfers(transfers, bins, 1.0 / outputs.Count);
            series.Add(new GraphSeries("overall", () => L["graph.overall"], Colors[0], magnitude, phase, frequencies));
        }
        if (HasPoints)
        {
            baseMagnitudeTicks = PeqMagnitudeTicks;
        }
        else
        {
            // A scale that fits every curve, at least from -12 to 12 dB.
            double minimum = -12, maximum = 12;
            foreach (var curve in series)
            {
                foreach (var value in curve.Magnitude)
                {
                    if (value is { } db && double.IsFinite(db))
                    {
                        minimum = Math.Min(minimum, db);
                        maximum = Math.Max(maximum, db);
                    }
                }
            }
            var padding = (maximum - minimum) * 0.04;
            var step = NiceMagnitudeStep((maximum - minimum + 2 * padding) / 6);
            var first = (int)Math.Floor((minimum - padding) / step);
            var last = (int)Math.Ceiling((maximum + padding) / step);
            baseMagnitudeTicks = [.. Enumerable.Range(first, last - first + 1).Select(index => index * step)];
        }
        UpdateMagnitudeRange();
        cachedCurveGroups = null;
    }

    /// <summary>
    /// The complex sum of <paramref name="transfers"/> scaled by <paramref name="scale"/>, as magnitude in dB and phase in
    /// radians: the response to the same signal on every input they come from. A missing transfer adds nothing.
    /// </summary>
    private static (double?[] Magnitude, double?[] Phase) SumTransfers(IReadOnlyList<ResponseGraphTransfer> transfers, int bins, double scale)
    {
        var magnitude = new double?[bins];
        var phase = new double?[bins];
        for (var bin = 0; bin < bins; bin++)
        {
            double real = 0, imaginary = 0;
            var present = false;
            foreach (var transfer in transfers)
            {
                if (bin >= transfer.MagnitudeDb.Count || bin >= transfer.PhaseRad.Count || transfer.MagnitudeDb[bin] is not { } db
                    || !double.IsFinite(db) || !double.IsFinite(transfer.PhaseRad[bin]))
                {
                    continue;
                }
                var rad = transfer.PhaseRad[bin];
                var transferAmplitude = Math.Pow(10, db / 20);
                real += transferAmplitude * Math.Cos(rad);
                imaginary += transferAmplitude * Math.Sin(rad);
                present = true;
            }
            var amplitude = Math.Sqrt(real * real + imaginary * imaginary) * scale;
            if (present && amplitude > 0)
            {
                magnitude[bin] = 20 * Math.Log10(amplitude);
                phase[bin] = Math.Atan2(imaginary, real);
            }
        }
        return (magnitude, phase);
    }

    private bool IsVisible(GraphSeries curve) => curve.HasSignal && (!ByPath || visibility.GetValueOrDefault(curve.Key, true));

    private void Toggle(GraphSeries curve, bool visible)
    {
        if (!curve.HasSignal)
        {
            return;
        }
        visibility[curve.Key] = visible;
        cachedCurveGroups = null;
    }

    private double MinimumFrequency()
    {
        foreach (var frequency in Response?.FrequencyHz ?? [])
        {
            if (frequency > 0)
            {
                return frequency;
            }
        }
        return 20;
    }

    private double MaximumFrequency() => Response?.FrequencyHz is { Count: > 0 } frequencies ? frequencies[^1] : 20000;

    private PlotRange FullLogRange()
    {
        var minimum = MinimumFrequency();
        return new PlotRange(Math.Log(minimum), Math.Log(Math.Max(minimum, MaximumFrequency())));
    }

    private static PlotRange CenteredRange(PlotRange full, double center, double fraction)
    {
        var width = (full.Max - full.Min) * fraction;
        var min = Math.Max(full.Min, Math.Min(full.Max - width, center - width / 2));
        return new PlotRange(min, min + width);
    }

    private void UpdateFrequencyRange()
    {
        var full = FullLogRange();
        frequencyRange = CenteredRange(full, full.Min + frequencyCenter * (full.Max - full.Min), Math.Pow(ZoomRatio, -frequencyZoom));
        cachedCurveGroups = null;
    }

    private void UpdateMagnitudeRange()
    {
        var previous = magnitudeRange;
        magnitudeRange = CenteredRange(new PlotRange(baseMagnitudeTicks[0], baseMagnitudeTicks[^1]), magnitudeCenter, Math.Pow(ZoomRatio, -magnitudeZoom));
        if (magnitudeZoom == 0)
        {
            magnitudeTicks = baseMagnitudeTicks;
        }
        else
        {
            var step = NiceMagnitudeStep((magnitudeRange.Max - magnitudeRange.Min) / 6);
            var first = (int)Math.Ceiling(magnitudeRange.Min / step);
            var last = (int)Math.Floor(magnitudeRange.Max / step);
            magnitudeTicks = [.. Enumerable.Range(first, Math.Max(0, last - first + 1)).Select(index => index * step)];
        }
        var width = magnitudeTicks.Aggregate(44.0, (left, value) => Math.Max(left, Formats.NumberLabel(value, 1).Length * 7 + 12));
        if (previous != magnitudeRange || width != plotLeft)
        {
            cachedCurveGroups = null;
        }
        plotLeft = width;
    }

    private void ZoomMagnitude(int direction)
    {
        if (direction > 0 && magnitudeZoom == 0)
        {
            // The selected band, the reading, or the first curve shown at the frequency closest to 1 kHz.
            var center = SelectedBand() is { } band ? band.GainDb ?? 0
                : ProbeReading()?.Values.FirstOrDefault(value => value.Magnitude is not null)?.Magnitude;
            if (center is null)
            {
                center = 0;
                var curve = series.FirstOrDefault(IsVisible);
                var frequencies = Response?.FrequencyHz ?? [];
                var closest = double.PositiveInfinity;
                for (var bin = 0; curve is not null && bin < curve.Magnitude.Count && bin < frequencies.Count; bin++)
                {
                    if (curve.Magnitude[bin] is not { } value || !double.IsFinite(value) || frequencies[bin] <= 0)
                    {
                        continue;
                    }
                    var distance = Math.Abs(Math.Log(frequencies[bin] / 1000));
                    if (distance < closest)
                    {
                        closest = distance;
                        center = value;
                    }
                }
            }
            magnitudeCenter = center.Value;
        }
        magnitudeZoom = Math.Clamp(magnitudeZoom + direction, 0, MaxZoom);
        UpdateMagnitudeRange();
    }

    private void ZoomFrequency(int direction)
    {
        var previous = frequencyZoom;
        frequencyZoom = Math.Clamp(previous + direction, 0, MaxZoom);
        var full = FullLogRange();
        if (frequencyZoom == 0 || full.Max <= full.Min)
        {
            frequencyCenter = .5;
        }
        else
        {
            var anchor = probeFrequency ?? SelectedBand()?.FrequencyHz;
            var center = previous == 0 && anchor is > 0 ? Math.Log(anchor.Value) : (frequencyRange.Min + frequencyRange.Max) / 2;
            frequencyCenter = (center - full.Min) / (full.Max - full.Min);
        }
        UpdateFrequencyRange();
    }

    private bool CanPanFrequency(int direction)
    {
        var full = FullLogRange();
        return frequencyZoom > 0 && (direction < 0 ? frequencyRange.Min > full.Min + 1e-9 : frequencyRange.Max < full.Max - 1e-9);
    }

    private void PanFrequency(int direction)
    {
        if (!CanPanFrequency(direction))
        {
            return;
        }
        var full = FullLogRange();
        var width = frequencyRange.Max - frequencyRange.Min;
        var center = Math.Max(full.Min + width / 2, Math.Min(full.Max - width / 2, (frequencyRange.Min + frequencyRange.Max) / 2 + direction * width / 2));
        frequencyCenter = (center - full.Min) / (full.Max - full.Min);
        UpdateFrequencyRange();
    }

    private void ResetZoom()
    {
        magnitudeZoom = frequencyZoom = 0;
        frequencyCenter = .5;
        magnitudeCenter = 0;
        UpdateMagnitudeRange();
        UpdateFrequencyRange();
    }

    private double X(double frequency)
    {
        var span = frequencyRange.Max - frequencyRange.Min;
        return plotLeft + PlotWidth * (Math.Log(frequency) - frequencyRange.Min) / (span == 0 ? 1 : span);
    }

    private double FrequencyAt(double x)
    {
        var ratio = Math.Clamp((x - plotLeft) / PlotWidth, 0, 1);
        return Math.Exp(frequencyRange.Min + ratio * (frequencyRange.Max - frequencyRange.Min));
    }

    private double Y(double value) => PlotBottom - PlotHeight * (value - magnitudeRange.Min) / (magnitudeRange.Max - magnitudeRange.Min);

    private double PhaseY(double degrees) => PlotBottom - PlotHeight * (degrees + 180) / 360;

    private bool PointInPlot(double frequency, double gain)
    {
        var x = X(frequency);
        var y = Y(gain);
        return x >= plotLeft - 1e-6 && x <= PlotRight + 1e-6 && y >= PlotTop - 1e-6 && y <= PlotBottom + 1e-6;
    }

    private List<double> FrequencyTicks()
    {
        var minimum = ProbeMinimum();
        var maximum = ProbeMaximum();
        if (maximum <= minimum || PlotWidth < 90)
        {
            return [maximum];
        }
        double[] multipliers = frequencyZoom == 0 ? [1, 2, 5] : [1, 1.25, 1.6, 2, 2.5, 3.15, 4, 5, 6.3, 8];
        List<double> ticks = [minimum];
        for (var decade = (int)Math.Floor(Math.Log10(minimum)); decade <= (int)Math.Floor(Math.Log10(maximum)); decade++)
        {
            foreach (var multiplier in multipliers)
            {
                var value = multiplier * Math.Pow(10, decade);
                if (X(value) - X(ticks[^1]) >= 57 && X(maximum) - X(value) >= 57)
                {
                    ticks.Add(value);
                }
            }
        }
        ticks.Add(maximum);
        return ticks;
    }

    private string FrequencyLabel(double value) =>
        value >= 1000 ? Formats.NumberLabel(value / 1000, 1) + "k" : Formats.NumberLabel(value, 1);

    private void PointerProbe(PointerEventArgs args)
    {
        if (args.PointerType != "touch" && args.Buttons == 0)
        {
            InspectPointer(args);
        }
    }

    private void InspectPointer(MouseEventArgs args)
    {
        pointerInPlot = args.OffsetX >= plotLeft && args.OffsetX <= PlotRight && args.OffsetY >= PlotTop && args.OffsetY <= PlotBottom;
        if (dragging is not null)
        {
            return;
        }
        if (pointerInPlot)
        {
            probeFrequency = FrequencyAt(args.OffsetX);
        }
        else
        {
            LeaveProbe();
        }
    }

    private async Task ClickProbeAsync(MouseEventArgs args)
    {
        if (args.OffsetX < plotLeft || args.OffsetX > PlotRight || args.OffsetY < PlotTop || args.OffsetY > PlotBottom)
        {
            return;
        }
        InspectPointer(args);
        probePinned = probeFrequency is not null;
        await probeTarget.FocusAsync();
    }

    private void LeavePointer()
    {
        pointerInPlot = false;
        LeaveProbe();
    }

    private void LeaveProbe()
    {
        if (!probeFocused && !probePinned)
        {
            probeFrequency = null;
        }
    }

    private void FocusProbe()
    {
        probeFocused = true;
        probeFrequency ??= FrequencyAt(plotLeft + PlotWidth / 2);
    }

    private void BlurProbe()
    {
        probeFocused = false;
        LeaveProbe();
    }

    private (int First, int Last)? FrequencyBinBounds()
    {
        var frequencies = Response?.FrequencyHz;
        if (frequencies is not { Count: > 0 })
        {
            return null;
        }
        var first = LowerBin(frequencies, Math.Exp(frequencyRange.Min) * (1 - 1e-10));
        var last = LowerBin(frequencies, Math.Exp(frequencyRange.Max) * (1 + 1e-10)) - 1;
        return first <= last ? (first, last) : null;
    }

    private static int LowerBin(IReadOnlyList<double> frequencies, double target)
    {
        int low = 0, high = frequencies.Count;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (frequencies[middle] < target)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }
        return low;
    }

    private static int NearestBin(IReadOnlyList<double> frequencies, (int First, int Last) bounds, double target)
    {
        var index = Math.Max(bounds.First, Math.Min(bounds.Last, LowerBin(frequencies, target)));
        return index > bounds.First && Math.Abs(Math.Log(target / frequencies[index - 1])) < Math.Abs(Math.Log(frequencies[index] / target))
            ? index - 1
            : index;
    }

    private double ProbeMinimum() => frequencyZoom == 0 ? MinimumFrequency() : Math.Exp(frequencyRange.Min);

    private double ProbeMaximum() => frequencyZoom == 0 ? MaximumFrequency() : Math.Exp(frequencyRange.Max);

    private void KeyProbe(FluentKeyCodeEventArgs args)
    {
        if (args.Key == KeyCode.Escape)
        {
            probePinned = false;
            probeFrequency = null;
            return;
        }
        var frequencies = Response?.FrequencyHz;
        if (frequencies is null || FrequencyBinBounds() is not { } bounds)
        {
            return;
        }
        if (args.Key is KeyCode.Home or KeyCode.End)
        {
            probeFrequency = frequencies[args.Key == KeyCode.Home ? bounds.First : bounds.Last];
            return;
        }
        var direction = args.Key is KeyCode.Left or KeyCode.Down ? -1 : 1;
        var current = NearestBin(frequencies, bounds, probeFrequency ?? ProbeMinimum());
        var target = FrequencyAt(X(frequencies[current]) + direction * PlotWidth / 30);
        var index = NearestBin(frequencies, bounds, target);
        probeFrequency = frequencies[Math.Clamp(index == current ? current + direction : index, bounds.First, bounds.Last)];
    }

    private Reading? ProbeReading()
    {
        var frequencies = Response?.FrequencyHz;
        if (frequencies is null || probeFrequency is not { } probe || dragging is not null || FrequencyBinBounds() is not { } bounds)
        {
            return null;
        }
        var sample = NearestBin(frequencies, bounds, probe);
        List<ProbeValue> values = [];
        foreach (var curve in series)
        {
            if (!IsVisible(curve))
            {
                continue;
            }
            double? magnitude = sample < curve.Magnitude.Count && curve.Magnitude[sample] is { } db && double.IsFinite(db) ? db : null;
            double? phase = magnitude is not null && sample < curve.Phase.Count && curve.Phase[sample] is { } rad && double.IsFinite(rad)
                ? rad * 180 / Math.PI
                : null;
            values.Add(new ProbeValue(curve, magnitude, phase));
        }
        return new Reading(frequencies[sample], values);
    }

    private string ProbeValueText(Reading? reading)
    {
        if (reading is null)
        {
            return L["graph.readHint"];
        }
        var parts = new List<string> { Formats.NumberLabel(reading.Frequency, 1) + " Hz" };
        foreach (var value in reading.Values)
        {
            parts.Add(value.Series.Label() + ": " + (value.Magnitude is not { } magnitude
                ? L["graph.noSignalValue"]
                : Formats.NumberLabel(magnitude, 1) + " dB" + (value.Phase is { } phase ? ", " + Formats.NumberLabel(phase, 1) + " " + L["graph.degrees"] : "")));
        }
        return string.Join("; ", parts);
    }

    /// <summary>
    /// The visible curves as paths, phases first; coincident curves share one path, drawn as nested strokes so each
    /// colour stays visible.
    /// </summary>
    private List<CurveGroup> CurveGroups()
    {
        if (cachedCurveGroups is not null)
        {
            return cachedCurveGroups;
        }
        var phases = GroupsFor(true);
        var magnitudes = GroupsFor(false);
        foreach (var phase in phases)
        {
            if (magnitudes.Find(group => group.Path == phase.Path) is { } magnitude)
            {
                phase.InnerWidth = magnitude.InnerWidth + magnitude.Indices.Count * 2.5;
            }
        }
        return cachedCurveGroups = [.. phases, .. magnitudes];
    }

    private List<CurveGroup> GroupsFor(bool phase)
    {
        List<CurveGroup> groups = [];
        var frequencies = Response?.FrequencyHz ?? [];
        var builder = new StringBuilder();
        for (var index = 0; index < series.Count; index++)
        {
            if (!IsVisible(series[index]))
            {
                continue;
            }
            // Breaks where there is no signal and where the phase wraps.
            var curve = series[index];
            double? previous = null;
            builder.Clear();
            for (var bin = 0; bin < frequencies.Count; bin++)
            {
                var frequency = frequencies[bin];
                var magnitude = bin < curve.Magnitude.Count ? curve.Magnitude[bin] : null;
                var value = phase ? (bin < curve.Phase.Count ? curve.Phase[bin] : null) : magnitude;
                if (magnitude is not { } db || !double.IsFinite(db) || value is not { } point || !double.IsFinite(point)
                    || !double.IsFinite(frequency) || frequency <= 0)
                {
                    previous = null;
                    continue;
                }
                var wrapped = phase && previous is { } last && Math.Abs(point - last) > Math.PI;
                if (builder.Length > 0)
                {
                    builder.Append(' ');
                }
                builder.Append(previous is null || wrapped ? 'M' : 'L')
                    .Append(X(frequency).ToString("F2", CultureInfo.InvariantCulture))
                    .Append(',')
                    .Append((phase ? PhaseY(point * 180 / Math.PI) : Y(point)).ToString("F2", CultureInfo.InvariantCulture));
                previous = point;
            }
            var path = builder.ToString();
            if (path.Length == 0)
            {
                continue;
            }
            if (groups.Find(group => group.Path == path) is { } coincident)
            {
                coincident.Indices.Add(index);
            }
            else
            {
                groups.Add(new CurveGroup((phase ? "phase-" : "magnitude-") + index, phase, path, [index], phase ? 1.5 : 2));
            }
        }
        return groups;
    }

    private static double NiceMagnitudeStep(double idealStep)
    {
        var decade = Math.Pow(10, Math.Floor(Math.Log10(idealStep)));
        foreach (var candidate in (double[])[1, 2, 2.5, 5, 10])
        {
            if (candidate * decade >= idealStep)
            {
                return candidate * decade;
            }
        }
        return 10 * decade;
    }

    private EqElement? SelectedBand()
    {
        var selectedId = ActiveBandId ?? selectedBandId;
        foreach (var band in Bands)
        {
            if (band.Id == selectedId)
            {
                return band;
            }
        }
        return Bands.Count > 0 ? Bands[0] : null;
    }

    private IEnumerable<GraphPoint> Points() =>
        Bands.Select(band => new GraphPoint("band-" + band.Id, band, -1, band.FrequencyHz, band.GainDb))
            .Concat(Knots.Select((knot, index) => new GraphPoint("knot-" + index, null, index, knot.FrequencyHz, knot.GainDb)));

    private async Task SelectPointAsync(GraphPoint point)
    {
        if (point.Band is { } band && (ActiveBandId ?? selectedBandId) != band.Id)
        {
            selectedBandId = band.Id;
            await BandSelected.InvokeAsync(band.Id);
        }
    }

    private async Task MovePointAsync(GraphPoint point, double frequencyHz, double gainDb)
    {
        if (point.Band is { } band)
        {
            await BandChange.InvokeAsync(new ResponseGraphBandChange(band.Id, frequencyHz, gainDb));
            return;
        }
        movedKnot = new KnotMove(point.Key, new FirfitKnot(frequencyHz, gainDb), Knots);
        await KnotChange.InvokeAsync(new ResponseGraphKnotChange(point.Knot, frequencyHz, gainDb));
    }

    private async Task StartDragAsync(PointerEventArgs args, GraphPoint point)
    {
        if (args.Button != 0 || dragging is not null)
        {
            return;
        }
        dragging = new PointDrag(args.PointerId, point.Key, args.ClientX, args.ClientY, X(point.FrequencyHz), Y(point.GainDb ?? 0));
        await (await Module).InvokeVoidAsync("capturePointer", pointHits[point.Key], args.PointerId);
        await SelectPointAsync(point);
    }

    private async Task DragAsync(PointerEventArgs args)
    {
        // The point dragged is found by its key: a knot keeps being dragged when the parent moves it to a new position.
        var drag = dragging;
        if (drag is null || drag.PointerId != args.PointerId || Points().FirstOrDefault(item => item.Key == drag.PointKey) is not { } point)
        {
            return;
        }
        if (!drag.Moved && Math.Sqrt(Math.Pow(args.ClientX - drag.ClientX, 2) + Math.Pow(args.ClientY - drag.ClientY, 2)) < 3)
        {
            return;
        }
        drag.Moved = true;
        // The viewBox has the size of the graph on the page, so a pointer offset in CSS pixels is an offset in the plot.
        var y = Math.Clamp((drag.PointY + args.ClientY - drag.ClientY - PlotTop) / PlotHeight, 0, 1);
        var frequency = FrequencyAt(drag.PointX + args.ClientX - drag.ClientX);
        var frequencyHz = args.ClientX == drag.ClientX ? point.FrequencyHz : Math.Clamp(Math.Floor(frequency + .5), ProbeMinimum(), ProbeMaximum());
        var gainDb = point.GainDb is null ? 0 : Math.Floor((magnitudeRange.Max - y * (magnitudeRange.Max - magnitudeRange.Min)) * 10 + .5) / 10;
        if (frequencyHz == point.FrequencyHz && gainDb == (point.GainDb ?? 0))
        {
            return;
        }
        await MovePointAsync(point, frequencyHz, gainDb);
    }

    private async Task EndDragAsync(PointerEventArgs args, bool released)
    {
        if (dragging?.PointerId != args.PointerId)
        {
            return;
        }
        if (released)
        {
            await DragAsync(args);
        }
        // The focus goes with a knot dragged to a new position, so the arrow keys move it on.
        if (dragging.PointKey != dragging.HitKey)
        {
            focusPointKey = dragging.PointKey;
        }
        dragging = null;
    }

    private async Task KeyPointAsync(FluentKeyCodeEventArgs args, GraphPoint point)
    {
        var gain = point.GainDb;
        if (gain is null && args.Key is KeyCode.Up or KeyCode.Down)
        {
            return;
        }
        var frequency = args.Key == KeyCode.Left ? Math.Floor(point.FrequencyHz / 1.02 + .5)
            : args.Key == KeyCode.Right ? Math.Floor(point.FrequencyHz * 1.02 + .5)
            : point.FrequencyHz;
        var nextGain = (gain ?? 0) + (args.Key == KeyCode.Up ? 0.1 : args.Key == KeyCode.Down ? -0.1 : 0);
        await MovePointAsync(
            point,
            Math.Max(ProbeMinimum(), Math.Min(ProbeMaximum(), frequency)),
            magnitudeZoom == 0 || gain is null ? nextGain : Math.Max(magnitudeRange.Min, Math.Min(magnitudeRange.Max, nextGain)));
    }

    private static string Svg(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>The response at each output of the chain, or the outputs together.</summary>
    private enum ResponseView
    {
        Outputs,
        Overall,
    }

    private readonly record struct PlotRange(double Min, double Max);

    /// <summary>A curve: magnitude in dB and phase in radians per analysed frequency, null where there is no signal.</summary>
    private sealed class GraphSeries(
        string key,
        Func<string> label,
        string color,
        IReadOnlyList<double?> magnitude,
        IReadOnlyList<double?> phase,
        IReadOnlyList<double> frequencies)
    {
        public string Key { get; } = key;

        public Func<string> Label { get; } = label;

        public string Color { get; } = color;

        public IReadOnlyList<double?> Magnitude { get; } = magnitude;

        public IReadOnlyList<double?> Phase { get; } = phase;

        public bool HasSignal { get; } = magnitude
            .Where((value, index) => value is { } db && double.IsFinite(db) && index < frequencies.Count && frequencies[index] > 0)
            .Any();
    }

    private sealed record ProbeValue(GraphSeries Series, double? Magnitude, double? Phase);

    private sealed record Reading(double Frequency, IReadOnlyList<ProbeValue> Values);

    private sealed class CurveGroup(string key, bool phase, string path, List<int> indices, double innerWidth)
    {
        public string Key { get; } = key;

        public bool Phase { get; } = phase;

        public string Path { get; } = path;

        public List<int> Indices { get; } = indices;

        public double InnerWidth { get; set; } = innerWidth;
    }

    /// <summary>A point the user moves on the graph: an EQ band, or the knot at a position of <see cref="Knots"/>.</summary>
    private sealed record GraphPoint(string Key, EqElement? Band, int Knot, double FrequencyHz, double? GainDb);

    /// <summary>A knot value raised for the knot drawn with <paramref name="Key"/>, while the knots were <paramref name="Before"/>.</summary>
    private sealed record KnotMove(string Key, FirfitKnot Value, IReadOnlyList<FirfitKnot> Before);

    private sealed class PointDrag(long pointerId, string pointKey, double clientX, double clientY, double pointX, double pointY)
    {
        public long PointerId { get; } = pointerId;

        public string HitKey { get; } = pointKey;

        public string PointKey { get; set; } = pointKey;

        public double ClientX { get; } = clientX;

        public double ClientY { get; } = clientY;

        public double PointX { get; } = pointX;

        public double PointY { get; } = pointY;

        public bool Moved { get; set; }
    }
}
