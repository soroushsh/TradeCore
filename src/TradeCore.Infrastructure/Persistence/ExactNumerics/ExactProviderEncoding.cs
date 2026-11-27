using System.Text;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Strict UTF-8 measurement, with bounded scanning paid before measurement and
/// actual encoded byte counts charged before encoding. No replacement fallback.</summary>
internal static class ExactProviderEncoding
{
    internal static readonly UTF8Encoding Utf8=new(false,true);
    internal static int Measure(string text,ExactNumericPolicy policy,bool output)
    {
        var op=ExactProviderOperation.Require(policy);
        var maximum=output?policy.Profile.Limits.OutputBytes:policy.Profile.Limits.InputBytes;
        if(text.Length>maximum)throw new CapacityExceededException(output?"output-bytes":"input-bytes");
        op.Reserve(ExactProviderCosts.Codec(0,checked(4L*text.Length),0,policy.Profile.Limits) with {InputBytes=0});
        int bytes;
        try {bytes=Utf8.GetByteCount(text);}catch(EncoderFallbackException){throw new FormatException("Malformed Unicode.");}
        op.Reserve(ExactProviderCosts.Codec(0,output?0:bytes,output?bytes:0,policy.Profile.Limits));
        return bytes;
    }
}
