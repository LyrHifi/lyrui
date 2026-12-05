using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models;

/// <summary>The body of every API error.</summary>
/// <param name="Error">The failure.</param>
public sealed record ErrorEnvelope(ErrorBody Error);

/// <summary>An API failure.</summary>
/// <param name="Code">The stable code of the failure.</param>
/// <param name="Message">What failed.</param>
/// <param name="Issues">The conversion issues, when a player's conversion caused the failure.</param>
public sealed record ErrorBody(
    string Code,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ConversionIssue>? Issues = null);
