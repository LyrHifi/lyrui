using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models;

/// <summary>
/// A 64-bit unsigned counter that travels in JSON as a canonical decimal string, so that JavaScript keeps its
/// precision.
/// </summary>
/// <param name="Value">The counter.</param>
[JsonConverter(typeof(WireU64Converter))]
public readonly record struct WireU64(ulong Value)
{
    /// <summary>Wraps a counter.</summary>
    /// <param name="value">The counter.</param>
    public static implicit operator WireU64(ulong value) => new(value);
}

/// <summary>
/// Writes a <see cref="WireU64"/> as a decimal string and reads only canonical decimal strings: digits without a
/// leading zero unless the value is 0.
/// </summary>
public sealed class WireU64Converter : JsonConverter<WireU64>
{
    /// <inheritdoc/>
    public override WireU64 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("expected a canonical decimal u64 string");
        }
        // The longest u64 has 20 digits, which take at most 120 bytes escaped.
        if ((reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length) > 120)
        {
            throw new JsonException("decimal u64 out of range");
        }
        Span<byte> digits = stackalloc byte[120];
        var length = reader.CopyString(digits);
        var text = digits[..length];
        if (text.IsEmpty || (text.Length > 1 && text[0] == (byte)'0') || text.ContainsAnyExceptInRange((byte)'0', (byte)'9'))
        {
            throw new JsonException("non-canonical decimal u64");
        }
        return Utf8Parser.TryParse(text, out ulong value, out var consumed) && consumed == text.Length
            ? new WireU64(value)
            : throw new JsonException("decimal u64 out of range");
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, WireU64 value, JsonSerializerOptions options)
    {
        Span<byte> digits = stackalloc byte[20];
        value.Value.TryFormat(digits, out var length, provider: null);
        writer.WriteStringValue(digits[..length]);
    }
}
