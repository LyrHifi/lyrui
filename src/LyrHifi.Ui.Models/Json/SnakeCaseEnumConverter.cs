using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models.Json;

/// <summary>
/// An enumeration as the exact <c>snake_case</c> name of a member, or the name a
/// <see cref="JsonStringEnumMemberNameAttribute"/> gives it: other spellings, numbers and lists of members are
/// rejected.
/// </summary>
/// <typeparam name="T">The enumeration.</typeparam>
public sealed class SnakeCaseEnumConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] T> : JsonConverter<T>
    where T : struct, Enum
{
    private static readonly Dictionary<T, string> Names = Enum.GetValues<T>()
        .ToDictionary(
            value => value,
            value => typeof(T).GetField(value.ToString())?.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
                ?? JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()));

    private static readonly Dictionary<string, T> Values = Names.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    /// <summary>The JSON name of <paramref name="value"/>.</summary>
    /// <param name="value">The member.</param>
    /// <returns>Its name in JSON.</returns>
    public static string Name(T value) => Names[value];

    /// <inheritdoc/>
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"expected one of {string.Join(", ", Values.Keys.Select(name => $"`{name}`"))}");
        }
        var name = reader.GetString()!;
        return Values.TryGetValue(name, out var value)
            ? value
            : throw new JsonException($"unknown variant `{name}`, expected one of {string.Join(", ", Values.Keys.Select(known => $"`{known}`"))}");
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Names[value]);
}
