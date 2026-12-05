using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models.Json;

/// <summary>
/// A number in the shortest form that reads back as the same double, always with a decimal point or an exponent:
/// <c>0.0</c>, <c>12.5</c>, <c>0.0001</c>, <c>1e-7</c>, <c>1.5e16</c>. A value that is not finite is written as
/// <c>null</c>.
/// </summary>
public sealed class ShortestDoubleConverter : JsonConverter<double>
{
    /// <inheritdoc/>
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out var value)
            ? value
            : throw new JsonException("expected a number");

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
    {
        if (!double.IsFinite(value))
        {
            writer.WriteNullValue();
            return;
        }
        // The shortest round-trip digits and their decimal exponent: value = digits × 10^exponent.
        var text = Math.Abs(value).ToString("R", CultureInfo.InvariantCulture);
        var mark = text.IndexOf('E');
        var mantissa = mark < 0 ? text : text[..mark];
        var exponent = mark < 0 ? 0 : int.Parse(text[(mark + 1)..], CultureInfo.InvariantCulture);
        var point = mantissa.IndexOf('.');
        if (point >= 0)
        {
            exponent -= mantissa.Length - point - 1;
            mantissa = mantissa.Remove(point, 1);
        }
        var digits = mantissa.TrimStart('0');
        var trimmed = digits.TrimEnd('0');
        exponent += digits.Length - trimmed.Length;
        digits = trimmed.Length == 0 ? "0" : trimmed;
        // Position of the decimal point from the start of the digits.
        var position = digits.Length + exponent;
        var sign = double.IsNegative(value) ? "-" : "";
        var formatted = exponent >= 0 && position <= 16
            ? $"{digits}{new string('0', exponent)}.0"
            : position is > 0 and <= 16
                ? $"{digits[..position]}.{digits[position..]}"
                : position is > -5 and <= 0
                    ? $"0.{new string('0', -position)}{digits}"
                    : digits.Length == 1
                        ? $"{digits}e{position - 1}"
                        : $"{digits[0]}.{digits[1..]}e{position - 1}";
        writer.WriteRawValue(sign + formatted, skipInputValidation: true);
    }
}
