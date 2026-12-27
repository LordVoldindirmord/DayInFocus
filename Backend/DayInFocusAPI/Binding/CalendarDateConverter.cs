using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DayInFocusAPI.Binding;

public sealed class CalendarDateConverter : JsonConverter<DateOnly>
{
    private const string Format = "yyyy-MM-dd";

    internal static bool TryParse(
        string? value,
        out DateOnly date) =>
            DateOnly.TryParseExact(
                value,
                Format,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date
            );

    /// <inheritdoc/>
    public override DateOnly Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && TryParse(
            reader.GetString(),
            out var date
        ))
            return date;

        throw new JsonException($"Ожидается календарная дата в формате {Format}");
    }

    /// <inheritdoc/>
    public override void Write(
        Utf8JsonWriter writer,
        DateOnly value,
        JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString(
                Format,
                CultureInfo.InvariantCulture
            ));
}