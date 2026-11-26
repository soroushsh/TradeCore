using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TradeCore.Application.FinancialArithmetic;

/// <summary>Opt-in isolated codec for unit-component strings and normalized ratio pairs.
/// No global API serializer or existing decimal converter is changed.</summary>
public static class ExactJson
{
    public static JsonSerializerOptions CreateOptions(ExactInputLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        var options = new JsonSerializerOptions();
        options.Converters.Add(new ComponentConverter<BigInteger>(limits, x => x, x => x));
        options.Converters.Add(new ComponentConverter<PriceUnits>(limits, x => x.Value, x => new(x)));
        options.Converters.Add(new ComponentConverter<QuantityUnits>(limits, x => x.Value, x => new(x)));
        options.Converters.Add(new ComponentConverter<MoneyUnits>(limits, x => x.Value, x => new(x)));
        options.Converters.Add(new RationalConverter(limits));
        return options;
    }

    private static string ReadString(ref Utf8JsonReader reader, ExactInputLimits limits)
    {
        var length = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;
        if (reader.TokenType != JsonTokenType.String || reader.ValueIsEscaped || length > (long)limits.MaxDigits + 1)
            throw new JsonException("A bounded, unescaped canonical integer string is required.");
        return reader.GetString()!;
    }

    private static BigInteger ReadInteger(ref Utf8JsonReader reader, ExactInputLimits limits)
    {
        var text = ReadString(ref reader, limits);
        try { return CanonicalInteger.Parse(text, limits); }
        catch (Exception ex) when (ex is FormatException or ExactArithmeticLimitException)
        { throw new JsonException("Invalid canonical integer component."); }
    }

    private static void WriteInteger(Utf8JsonWriter writer, BigInteger value, ExactInputLimits limits)
    {
        if (BigInteger.Abs(value).GetBitLength() > 4L * limits.MaxDigits)
            throw new JsonException("Integer output exceeds its explicit codec budget.");
        var text = CanonicalInteger.Format(value);
        if (text.Length - (value.Sign < 0 ? 1 : 0) > limits.MaxDigits)
            throw new JsonException("Integer output exceeds its explicit codec budget.");
        writer.WriteStringValue(text);
    }

    private sealed class ComponentConverter<T>(ExactInputLimits limits, Func<T, BigInteger> extract, Func<BigInteger, T> create)
        : JsonConverter<T>
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => create(ReadInteger(ref reader, limits));
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => WriteInteger(writer, extract(value), limits);
    }

    private sealed class RationalConverter(ExactInputLimits limits) : JsonConverter<Rational>
    {
        private static void RequireProperty(ref Utf8JsonReader reader, string name)
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.PropertyName || reader.ValueIsEscaped || !reader.ValueTextEquals(name))
                throw new JsonException("Expected canonical numerator/denominator pair.");
            if (!reader.Read()) throw new JsonException("Missing rational component.");
        }
        public override Rational Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("A rational pair is required.");
            RequireProperty(ref reader, "numerator");
            var numerator = ReadInteger(ref reader, limits);
            RequireProperty(ref reader, "denominator");
            var denominator = ReadInteger(ref reader, limits);
            if (!reader.Read() || reader.TokenType != JsonTokenType.EndObject) throw new JsonException("Unexpected rational member.");
            try { return Rational.FromCanonicalComponents(numerator, denominator); }
            catch (FormatException) { throw new JsonException("Rational must be normalized with a positive denominator."); }
        }
        public override void Write(Utf8JsonWriter writer, Rational value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("numerator"); WriteInteger(writer, value.Numerator, limits);
            writer.WritePropertyName("denominator"); WriteInteger(writer, value.Denominator, limits);
            writer.WriteEndObject();
        }
    }
}
