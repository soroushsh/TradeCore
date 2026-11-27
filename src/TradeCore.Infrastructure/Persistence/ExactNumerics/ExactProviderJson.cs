using System.Numerics;
using System.Text;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Metered Stage 1 JSON: exact component strings, or ordered lowercase
/// numerator/denominator string pairs. No alternate array/number schema or global options.</summary>
public static class ExactProviderJson
{
    private const string Start="{\"numerator\":\"", Middle="\",\"denominator\":\"", End="\"}";
    private static Type Supported(Type type)
    {
        type=Nullable.GetUnderlyingType(type)??type;
        if(type!=typeof(BigInteger)&&type!=typeof(PriceUnits)&&type!=typeof(QuantityUnits)&&type!=typeof(MoneyUnits)&&
            type!=typeof(Rational)&&type!=typeof(ExactRationalComponents))throw new NotSupportedException("Unsupported exact JSON type.");
        return type;
    }
    public static string Serialize<T>(T value, ExactNumericPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);var op=ExactProviderOperation.Require(policy);var type=Supported(typeof(T));
        if(value is null) {op.Reserve(ExactProviderCosts.Codec(0,0,4,policy.Profile.Limits));return "null";}
        if(type==typeof(Rational)||type==typeof(ExactRationalComponents))
        {
            var r=value is ExactRationalComponents pair?pair.ToRational(policy):(Rational)(object)value;
            // Stage 1's immutable Rational already guarantees reduction. Validate its
            // retained component bounds without repeating an unnecessary Euclidean pass.
            policy.ValidateNumerator(r.Numerator);policy.ValidateDenominator(r.Denominator);
            policy.CheckOutputLowerBound(checked((long)Start.Length+Middle.Length+End.Length+
                policy.MinimumComponentLength(r.Numerator)+policy.MinimumComponentLength(r.Denominator)));
            var n=policy.PrepareFormat(r.Numerator);var d=policy.PrepareFormat(r.Denominator);
            op.Reserve(ExactProviderCosts.Codec(0,0,checked(Start.Length+Middle.Length+End.Length+n+d),policy.Profile.Limits));
            return string.Concat(Start,CanonicalInteger.Format(r.Numerator),Middle,CanonicalInteger.Format(r.Denominator),End);
        }
        var integer=value switch {BigInteger n=>n,PriceUnits n=>n.Value,QuantityUnits n=>n.Value,MoneyUnits n=>n.Value,_=>throw new NotSupportedException()};
        policy.CheckOutputLowerBound(checked(2L+policy.MinimumComponentLength(integer)));
        var length=policy.PrepareFormat(integer);
        op.Reserve(ExactProviderCosts.Codec(0,0,checked(length+2L),policy.Profile.Limits));
        return string.Concat("\"",CanonicalInteger.Format(integer),"\"");
    }

    public static T Deserialize<T>(string json, ExactNumericPolicy policy)
    {
        try { return DeserializeCore<T>(json,policy); }
        catch(JsonException ex) when(ex.GetType()!=typeof(JsonException))
        { throw new JsonException("Invalid canonical JSON."); }
    }

    private static T DeserializeCore<T>(string json, ExactNumericPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);var op=ExactProviderOperation.Require(policy);var type=Supported(typeof(T));
        ArgumentNullException.ThrowIfNull(json);
        // UTF-8 byte count validates surrogates without allocating an encoded buffer.
        try { _=ExactProviderEncoding.Measure(json,policy,false); }catch(FormatException){throw new JsonException("Malformed Unicode.");}
        var data=ExactProviderEncoding.Utf8.GetBytes(json);var reader=new Utf8JsonReader(data);if(!reader.Read())throw new JsonException("Missing exact JSON value.");
        object? result;
        if(reader.TokenType==JsonTokenType.Null)
        {
            if(Nullable.GetUnderlyingType(typeof(T)) is null && typeof(T).IsValueType)throw new JsonException("Required exact value is null.");
            result=null;
        }
        else if(type==typeof(Rational)||type==typeof(ExactRationalComponents))
        {
            if(reader.TokenType!=JsonTokenType.StartObject)throw new JsonException("A canonical rational pair is required.");
            Property(ref reader,"numerator");var n=Integer(ref reader,policy);
            Property(ref reader,"denominator");var d=Integer(ref reader,policy);
            if(!reader.Read()||reader.TokenType!=JsonTokenType.EndObject)throw new JsonException("Unexpected rational member.");
            Rational r;
            try {r=policy.ReadRational(n,d);}catch(ArgumentException){throw new JsonException("Noncanonical rational pair.");}
            result=type==typeof(Rational)?r:ExactRationalComponents.From(r,policy);
        }
        else
        {
            var n=Integer(ref reader,policy);
            result=type==typeof(BigInteger)?n:type==typeof(PriceUnits)?new PriceUnits(n):type==typeof(QuantityUnits)?new QuantityUnits(n):new MoneyUnits(n);
        }
        if(reader.Read())throw new JsonException("Trailing exact JSON data.");
        return result is null?default!:(T)result;
    }
    private static void Property(ref Utf8JsonReader reader,string name)
    {
        if(!reader.Read()||reader.TokenType!=JsonTokenType.PropertyName||reader.ValueIsEscaped||!reader.ValueTextEquals(name)||!reader.Read())
            throw new JsonException("Expected ordered canonical rational members.");
    }
    private static BigInteger Integer(ref Utf8JsonReader reader,ExactNumericPolicy policy)
    {
        if(reader.TokenType!=JsonTokenType.String||reader.ValueIsEscaped)throw new JsonException("Unescaped canonical integer string required.");
        // Match Stage 1's lexical preflight before GetString allocates a component copy.
        var token=reader.ValueSpan;
        if(token.Length-(token.Length>0&&token[0]=='-'?1:0)>policy.MaximumDigits)
            throw new ExactArithmeticLimitException("Integer input exceeds its digit budget.");
        try {return policy.ParseComponent(reader.GetString()!,false);}
        catch(FormatException){throw new JsonException("Invalid canonical integer component.");}
    }
}
