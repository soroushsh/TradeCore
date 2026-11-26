using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using TradeCore.Application.Precision;
namespace TradeCore.Api;
public sealed class DecimalStringConverter : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && DecimalPrecision.TryParseExact(reader.GetString(), out var value)) return value;
        if (reader.TokenType == JsonTokenType.Number)
        {
            using var token = JsonDocument.ParseValue(ref reader);
            if (DecimalPrecision.TryParseExact(token.RootElement.GetRawText(), out value, allowExponent: true)) return value;
        }
        throw new JsonException("Unsupported exact decimal representation.");
    }
    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}
