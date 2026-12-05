using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models.Json;

/// <summary>
/// A socket address as the string <c>IP:port</c>, or <c>[IPv6]:port</c>: the port is required and an IPv4
/// address has its four decimal parts.
/// </summary>
public sealed class SocketAddressConverter : JsonConverter<IPEndPoint>
{
    /// <summary>The address in <paramref name="text"/>, or <see langword="null"/> when it is not one.</summary>
    public static IPEndPoint? Parse(string text)
    {
        var separator = text.LastIndexOf(':');
        if (separator <= 0)
        {
            return null;
        }
        var host = text[..separator];
        var bracketed = host.StartsWith('[') && host.EndsWith(']');
        var dotted = host.Split('.') is { Length: 4 } parts && parts.All(part => part.Length is > 0 and <= 3 && part.All(char.IsAsciiDigit));
        if (!bracketed && !dotted)
        {
            return null;
        }
        return IPEndPoint.TryParse(text, out var endpoint) ? endpoint : null;
    }

    /// <inheritdoc />
    public override IPEndPoint Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Parse(reader.GetString() ?? "") ?? throw new JsonException("invalid socket address");

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, IPEndPoint value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
