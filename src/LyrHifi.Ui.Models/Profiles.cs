using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Models;

/// <summary>A DSP profile as it is saved, exported and imported: a name, a headroom and an ordered chain of elements.</summary>
/// <param name="Format">Always <c>lyrhifi-dsp-profile</c>.</param>
/// <param name="Version">The schema version.</param>
/// <param name="Name">The name the user gave the profile.</param>
/// <param name="AutoHeadroom">
/// The server computes the headroom of every compiled chain from its peak gain; <paramref name="HeadroomDb"/>
/// applies only when this is off.
/// </param>
/// <param name="HeadroomDb">The gain at the start of the chain, in dB, when the headroom is set by hand.</param>
/// <param name="Elements">The chain, in processing order.</param>
public sealed record ProfileDocument(
    string Format,
    uint Version,
    string Name,
    bool AutoHeadroom,
    double HeadroomDb,
    IReadOnlyList<ProfileElement> Elements);

/// <summary>One element of the chain.</summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
[JsonConverter(typeof(ProfileElementConverter))]
public abstract record ProfileElement(string Id, string Name, bool Bypass);

/// <summary>
/// Reads and writes an element as one object: <c>id</c>, <c>name</c> and <c>bypass</c>, then <c>type</c> and the
/// fields of that type, whose unknown fields are refused. Of a field given twice the last one counts.
/// </summary>
public sealed class ProfileElementConverter : JsonConverter<ProfileElement>
{
    /// <summary>A <c>null</c> element is refused like any other value that is not an element.</summary>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override ProfileElement Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"invalid type: {document.RootElement.ValueKind.ToString().ToLowerInvariant()}, expected an element object");
        }
        var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            fields[property.Name] = property.Value;
        }
        foreach (var common in (string[])["id", "name", "bypass"])
        {
            if (!fields.ContainsKey(common))
            {
                throw new JsonException($"missing field `{common}`");
            }
        }
        if (!fields.Remove("type", out var tag))
        {
            throw new JsonException("missing field `type`");
        }
        var name = tag.ValueKind == JsonValueKind.String ? tag.GetString() : tag.GetRawText();
        var type = name switch
        {
            "eq" => typeof(EqElement),
            "fir" => typeof(FirElement),
            "gain" => typeof(GainElement),
            "delay" => typeof(DelayElement),
            "crossfeed" => typeof(CrossfeedElement),
            "firfit" => typeof(FirfitElement),
            "biquad" => typeof(BiquadElement),
            _ => throw new JsonException(
                $"unknown variant `{name}`, expected one of `eq`, `fir`, `gain`, `delay`, `crossfeed`, `firfit`, `biquad`"),
        };
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            foreach (var (field, value) in fields)
            {
                writer.WritePropertyName(field);
                value.WriteTo(writer);
            }
            writer.WriteEndObject();
        }
        return (ProfileElement)JsonSerializer.Deserialize(buffer.WrittenSpan, options.GetTypeInfo(type))!;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ProfileElement value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("id", value.Id);
        writer.WriteString("name", value.Name);
        writer.WriteBoolean("bypass", value.Bypass);
        writer.WriteString(
            "type",
            value switch
            {
                EqElement => "eq",
                FirElement => "fir",
                GainElement => "gain",
                DelayElement => "delay",
                CrossfeedElement => "crossfeed",
                FirfitElement => "firfit",
                BiquadElement => "biquad",
                _ => throw new JsonException("unknown element type"),
            });
        using var kind = JsonSerializer.SerializeToDocument(value, options.GetTypeInfo(value.GetType()));
        foreach (var property in kind.RootElement.EnumerateObject())
        {
            if (property.Name is not ("id" or "name" or "bypass"))
            {
                property.WriteTo(writer);
            }
        }
        writer.WriteEndObject();
    }
}

/// <summary>A biquad equalizer band.</summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
/// <param name="Channels">The channels the band applies to.</param>
/// <param name="Shape">The filter shape.</param>
/// <param name="FrequencyHz">The centre or corner frequency.</param>
/// <param name="Q">The quality factor.</param>
/// <param name="GainDb">The gain of the shapes that take one.</param>
public sealed record EqElement(
    string Id,
    string Name,
    bool Bypass,
    Channels Channels,
    EqShape Shape,
    double FrequencyHz,
    double Q,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? GainDb = null)
    : ProfileElement(Id, Name, Bypass);

/// <summary>A FIR filter; routing and variants come from the impulse.</summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
/// <param name="ImpulseId">The impulse of the library.</param>
public sealed record FirElement(string Id, string Name, bool Bypass, string ImpulseId) : ProfileElement(Id, Name, Bypass);

/// <summary>A gain.</summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
/// <param name="Channels">The channels the gain applies to.</param>
/// <param name="GainDb">The gain.</param>
public sealed record GainElement(string Id, string Name, bool Bypass, Channels Channels, double GainDb)
    : ProfileElement(Id, Name, Bypass);

/// <summary>A delay.</summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
/// <param name="Channels">The channels the delay applies to.</param>
/// <param name="DelayMs">The delay, in milliseconds.</param>
public sealed record DelayElement(string Id, string Name, bool Bypass, Channels Channels, double DelayMs)
    : ProfileElement(Id, Name, Bypass);

/// <summary>
/// The Bauer stereophonic-to-binaural filter for headphones: each channel receives the low frequencies of the
/// other.
/// </summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
/// <param name="Preset">A named preset, or custom levels.</param>
/// <param name="CutoffHz">Cutoff of the crossfed lows.</param>
/// <param name="FeedDb">Level of the crossfed lows below the direct signal: a higher value is a weaker crossfeed.</param>
public sealed record CrossfeedElement(
    string Id,
    string Name,
    bool Bypass,
    CrossfeedPreset Preset,
    double CutoffHz,
    double FeedDb)
    : ProfileElement(Id, Name, Bypass);

/// <summary>
/// An equalizer curve: a linear-phase FIR whose response follows a spline through the knots, on every channel.
/// </summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
/// <param name="Knots">The knots, by strictly increasing frequency.</param>
public sealed record FirfitElement(string Id, string Name, bool Bypass, IReadOnlyList<FirfitKnot> Knots)
    : ProfileElement(Id, Name, Bypass);

/// <summary>A knot of an equalizer curve.</summary>
/// <param name="FrequencyHz">The frequency.</param>
/// <param name="GainDb">The gain there.</param>
public sealed record FirfitKnot(double FrequencyHz, double GainDb);

/// <summary>A biquad given by its coefficients, the same at every working rate.</summary>
/// <param name="Id">Unique in the document.</param>
/// <param name="Name">The name the user gave the element.</param>
/// <param name="Bypass">Keeps the element in the document without compiling it.</param>
/// <param name="Channels">The channels the biquad applies to.</param>
/// <param name="B0">The coefficient of the input.</param>
/// <param name="B1">The coefficient of the input one sample before.</param>
/// <param name="B2">The coefficient of the input two samples before.</param>
/// <param name="A0">The coefficient of the output, which the others are divided by.</param>
/// <param name="A1">The coefficient of the output one sample before.</param>
/// <param name="A2">The coefficient of the output two samples before.</param>
public sealed record BiquadElement(
    string Id,
    string Name,
    bool Bypass,
    Channels Channels,
    double B0,
    double B1,
    double B2,
    double A0,
    double A1,
    double A2)
    : ProfileElement(Id, Name, Bypass);

/// <summary>The levels of a crossfeed.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<CrossfeedPreset>))]
public enum CrossfeedPreset
{
    /// <summary>The bs2b default, 700 Hz and 4.5 dB.</summary>
    Bauer,

    /// <summary>The Chu Moy levels, 700 Hz and 6 dB.</summary>
    ChuMoy,

    /// <summary>The Jan Meier levels, 650 Hz and 9.5 dB.</summary>
    Meier,

    /// <summary>The levels of the element.</summary>
    Custom,
}

/// <summary>The shape of an equalizer band.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<EqShape>))]
public enum EqShape
{
    /// <summary>A peaking band.</summary>
    Peak,

    /// <summary>A low shelf.</summary>
    LowShelf,

    /// <summary>A high shelf.</summary>
    HighShelf,

    /// <summary>A second-order high pass.</summary>
    HighPass,

    /// <summary>A second-order low pass.</summary>
    LowPass,

    /// <summary>A band reject.</summary>
    Notch,

    /// <summary>An all pass.</summary>
    AllPass,
}

/// <summary>
/// The channels an element applies to: every channel of the stream, or the listed ones by index from 1.
/// In JSON, <c>"all"</c> or the list.
/// </summary>
/// <param name="List">The listed channels; <see langword="null"/> for all.</param>
[JsonConverter(typeof(ChannelsConverter))]
public sealed record Channels(IReadOnlyList<ushort>? List);

/// <summary>Reads and writes <see cref="Channels"/> as <c>"all"</c> or the list of indices.</summary>
public sealed class ChannelsConverter : JsonConverter<Channels>
{
    /// <inheritdoc/>
    public override Channels Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && reader.ValueTextEquals("all"u8))
        {
            return new Channels(null);
        }
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("channels must be \"all\" or a list of channel indices");
        }
        var list = new List<ushort>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            list.Add(reader.TokenType == JsonTokenType.Number && reader.TryGetUInt16(out var channel)
                ? channel
                : throw new JsonException("a channel index is an integer from 0 to 65535"));
        }
        return new Channels(list);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Channels value, JsonSerializerOptions options)
    {
        if (value.List is null)
        {
            writer.WriteStringValue("all");
            return;
        }
        writer.WriteStartArray();
        foreach (var channel in value.List)
        {
            writer.WriteNumberValue(channel);
        }
        writer.WriteEndArray();
    }
}

/// <summary>A saved profile.</summary>
/// <param name="Id">The profile id.</param>
/// <param name="Revision">The revision; a save based on an older one is refused.</param>
/// <param name="Document">The document.</param>
/// <param name="UpdatedAt">The last save, as SQLite writes it.</param>
public sealed record AudioProfile(string Id, long Revision, ProfileDocument Document, string UpdatedAt);

/// <summary>A saved profile with the players it is assigned to.</summary>
/// <param name="Id">The profile id.</param>
/// <param name="Revision">The revision; a save based on an older one is refused.</param>
/// <param name="Document">The document.</param>
/// <param name="UpdatedAt">The last save, as SQLite writes it.</param>
/// <param name="Players">The players it is assigned to.</param>
public sealed record ProfileListing(string Id, long Revision, ProfileDocument Document, string UpdatedAt, IReadOnlyList<PlayerRef> Players);

/// <summary>A player a profile is assigned to.</summary>
/// <param name="Id">The player id.</param>
/// <param name="Name">The player name.</param>
public sealed record PlayerRef(string Id, string Name);

/// <summary>A save of a profile.</summary>
/// <param name="Revision">The revision the document was edited from.</param>
/// <param name="Document">The document.</param>
public sealed record ProfileUpdate(long Revision, ProfileDocument Document);

/// <summary>A profile file read by the server, and whether it can be saved as it is.</summary>
/// <param name="Document">The document, with its name normalized once the name is valid.</param>
/// <param name="Validation">Whether the document would save.</param>
public sealed record ProfileImportPreview(ProfileDocument Document, ImportValidation Validation);

/// <summary>Whether an imported document would save, and the error it would fail with.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "status")]
[JsonDerivedType(typeof(Valid), "valid")]
[JsonDerivedType(typeof(Invalid), "invalid")]
public abstract record ImportValidation
{
    /// <summary>The document would save.</summary>
    public sealed record Valid : ImportValidation;

    /// <summary>The document would not save.</summary>
    /// <param name="Error">The error the save would fail with.</param>
    public sealed record Invalid(ImportError Error) : ImportValidation;
}

/// <summary>The error a save would fail with.</summary>
/// <param name="Code">The stable code of the failure.</param>
/// <param name="Message">What failed.</param>
public sealed record ImportError(string Code, string Message);

/// <summary>A frequency response request for an unsaved profile document, or one of its elements.</summary>
/// <param name="RequestId">Echoed in the response, so the client can match it.</param>
/// <param name="Document">The document.</param>
/// <param name="Scope">What the response covers.</param>
/// <param name="AnalysisRateHz">The working rate the document is compiled at.</param>
/// <param name="Grid">The frequencies; by default the grid for the rate.</param>
public sealed record ResponseRequest(string RequestId, ProfileDocument Document, ResponseScope Scope, uint AnalysisRateHz, FrequencyGrid? Grid = null);

/// <summary>What a response covers: the whole chain or one element.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Chain), "chain")]
[JsonDerivedType(typeof(Element), "element")]
public abstract record ResponseScope
{
    /// <summary>The whole chain.</summary>
    public sealed record Chain : ResponseScope;

    /// <summary>One element of the document.</summary>
    /// <param name="ElementId">The id of the element.</param>
    public sealed record Element(string ElementId) : ResponseScope;
}

/// <summary>Logarithmic frequency grid requested for an analysis.</summary>
/// <param name="MinimumHz">The first frequency.</param>
/// <param name="MaximumHz">The last frequency.</param>
/// <param name="Points">The frequencies, from 2 to 1024.</param>
public sealed record FrequencyGrid(double MinimumHz, double MaximumHz, ulong Points);

/// <summary>The response the server computed for a request, echoing its id.</summary>
/// <param name="RequestId">The id of the request.</param>
/// <param name="HeadroomDb">
/// The headroom of the chain at the analysis rate: the document's, or the computed one without rate conversion.
/// </param>
/// <param name="Scope">What the analysis covers.</param>
/// <param name="ProcessingRateHz">The rate of the chain.</param>
/// <param name="FrequencyHz">The analysed frequencies.</param>
/// <param name="Transfers">Every input to every output.</param>
/// <param name="AnalysisHash">Identity of the analysed chain.</param>
/// <param name="Method">How it was computed.</param>
public sealed record ProfileResponse(
    string RequestId,
    double HeadroomDb,
    ResponseScope Scope,
    uint ProcessingRateHz,
    IReadOnlyList<double> FrequencyHz,
    IReadOnlyList<ResponseTransfer> Transfers,
    string AnalysisHash,
    AnalysisMethod Method);

/// <summary>Response from one input channel to one output channel, at each analysed frequency.</summary>
/// <param name="InputChannel">The input, from 1.</param>
/// <param name="OutputChannel">The output, from 1.</param>
/// <param name="Real">The real part.</param>
/// <param name="Imaginary">The imaginary part.</param>
/// <param name="MagnitudeDb">The magnitude; <see langword="null"/> where it is zero.</param>
/// <param name="PhaseRad">The phase.</param>
public sealed record ResponseTransfer(
    ushort InputChannel,
    ushort OutputChannel,
    IReadOnlyList<double> Real,
    IReadOnlyList<double> Imaginary,
    IReadOnlyList<double?> MagnitudeDb,
    IReadOnlyList<double> PhaseRad);

/// <summary>How an analysis was computed.</summary>
/// <param name="Kind">The source of the response.</param>
/// <param name="SoxFingerprint">The engine that exported the filter coefficients.</param>
/// <param name="FrequencySampling">How the frequencies were chosen.</param>
public sealed record AnalysisMethod(string Kind, string SoxFingerprint, string FrequencySampling);

/// <summary>What the server accepts in a profile document; members in name order.</summary>
/// <param name="Elements">The values each element type accepts.</param>
/// <param name="Format">The format of the documents.</param>
/// <param name="HeadroomDb">The accepted headroom, in dB.</param>
/// <param name="Limits">The size limits of a document.</param>
/// <param name="Version">The schema version of the documents.</param>
public sealed record ProfileCatalog(
    IReadOnlyList<ElementCatalog> Elements,
    string Format,
    ValueRange HeadroomDb,
    CatalogLimits Limits,
    uint Version);

/// <summary>The values one element type accepts; members in name order, those the type does not take absent.</summary>
/// <param name="CutoffHz">The crossfeed cutoff, in Hz.</param>
/// <param name="DelayMs">The delay, in milliseconds.</param>
/// <param name="FeedDb">The crossfeed feed, in dB.</param>
/// <param name="FrequencyHz">The equalizer frequency, in Hz.</param>
/// <param name="GainDb">The gain, in dB.</param>
/// <param name="Presets">The crossfeed presets.</param>
/// <param name="Q">The equalizer quality factor.</param>
/// <param name="Shapes">The equalizer shapes.</param>
/// <param name="Type">The element type.</param>
public sealed record ElementCatalog(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ValueRange? CutoffHz = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ValueRange? DelayMs = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ValueRange? FeedDb = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ValueRange? FrequencyHz = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ValueRange? GainDb = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<CrossfeedLevels>? Presets = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ValueRange? Q = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<EqShape>? Shapes = null,
    string Type = "");

/// <summary>The levels of a crossfeed preset; members in name order, absent for the custom preset.</summary>
/// <param name="CutoffHz">The cutoff, in Hz.</param>
/// <param name="FeedDb">The feed, in dB.</param>
/// <param name="Preset">The preset.</param>
public sealed record CrossfeedLevels(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? CutoffHz = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? FeedDb = null,
    CrossfeedPreset Preset = default);

/// <summary>An accepted range; members in name order.</summary>
/// <param name="Maximum">The largest value.</param>
/// <param name="Minimum">The smallest value.</param>
public sealed record ValueRange(double Maximum, double Minimum);

/// <summary>The size limits of a profile document; members in name order.</summary>
/// <param name="MaximumElements">Most elements a chain may hold.</param>
/// <param name="MaximumIdBytes">Longest element id, in bytes.</param>
/// <param name="MaximumNameCharacters">Longest profile or element name, in characters.</param>
public sealed record CatalogLimits(int MaximumElements, int MaximumIdBytes, int MaximumNameCharacters);
