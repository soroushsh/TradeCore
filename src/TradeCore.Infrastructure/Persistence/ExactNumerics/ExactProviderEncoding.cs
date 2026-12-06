using System.Buffers;
using System.Text;
using System.Data.Common;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Strict UTF-8 boundaries. Prepay bounded work before scanning, and reserve
/// actual bytes before encoding/decoding. No replacement fallback or implicit truncation.</summary>
internal static class ExactProviderEncoding
{
    internal static readonly UTF8Encoding Utf8=new(false,true);
    internal static int Measure(string text,ExactNumericPolicy policy,bool output)
    {
        var op=ExactProviderOperation.Require(policy);
        ArgumentNullException.ThrowIfNull(text);
        var maximum=output?policy.Profile.Limits.OutputBytes:policy.Profile.Limits.InputBytes;
        var used=output?op.Budget.Usage.OutputBytes:op.Budget.Usage.InputBytes;
        var remaining=Math.Min(maximum-used,int.MaxValue);
        var resource=output?"output-bytes":"input-bytes";
        // Every UTF-16 code unit requires at least one UTF-8 byte. This also checks
        // cumulative quota before touching even the first character of a huge string.
        if(text.Length>remaining)throw new CapacityExceededException(resource);
        op.Reserve(ExactProviderCosts.Codec(0,checked(4L*text.Length),0,policy.Profile.Limits) with {InputBytes=0});
        var bytes=0;
        var position=0;
        while(position<text.Length)
        {
            // Incremental scalar decoding stops at the first byte-quota crossing;
            // in particular a malformed tail beyond that point is never inspected.
            if(Rune.DecodeFromUtf16(text.AsSpan(position),out var scalar,out var consumed)!=OperationStatus.Done)
                throw new FormatException("Malformed Unicode.");
            if(scalar.Utf8SequenceLength>remaining-bytes)throw new CapacityExceededException(resource);
            bytes=checked(bytes+scalar.Utf8SequenceLength);
            position=checked(position+consumed);
        }
        op.Reserve(ExactProviderCosts.Codec(0,output?0:bytes,output?bytes:0,policy.Profile.Limits));
        return bytes;
    }

    /// <summary>Read a plain UTF-8 PostgreSQL field using its wire length, never a
    /// character-count scan. Npgsql GetBytes with a null buffer only seeks metadata.
    /// Initial network/row buffering remains driver-owned and is not a physical cap.</summary>
    internal static string ReadText(DbDataReader reader,int ordinal,ExactNumericPolicy policy)
    {
        var op=ExactProviderOperation.Require(policy);
        op.FixedCost(); // before any reader/metadata call, including a rejected read
        if(!IsPlainTextMetadata(reader.GetDataTypeName(ordinal)))
            throw new NotSupportedException("Exact text reads require a plain UTF-8 text field.");
        var length=reader.GetBytes(ordinal,0,null,0,0);
        if(length<0 || length>Array.MaxLength || length>policy.Profile.Limits.InputBytes-op.Budget.Usage.InputBytes)
            throw new CapacityExceededException("input-bytes");
        // One atomic reservation includes wire bytes, buffer, strict decoding and
        // resulting UTF-16 string. A concurrent consumer cannot spend these bytes.
        op.Reserve(ExactProviderCosts.Codec(0,length,0,policy.Profile.Limits));
        using var stream=reader.GetFieldValue<Stream>(ordinal);
        var data=new byte[checked((int)length)];
        stream.ReadExactly(data);
        if(stream.ReadByte()!=-1)throw new FormatException("Inconsistent text field length.");
        try {return Utf8.GetString(data);}
        catch(DecoderFallbackException){throw new FormatException("Malformed UTF-8.");}
    }

    // Npgsql 10 canonicalizes bpchar/varchar to character/character varying and
    // appends a size facet. PostgreSQL 18 permits lengths 1..MaxAttrSize (10 MiB).
    // This is a metadata grammar, NOT a payload-size estimate or domain resolver.
    // The existing prepaid 512-unit metadata step covers this bounded scan (<=27
    // UTF-16 units). No substring, regex, general numeric parser or allocation.
    private static bool IsPlainTextMetadata(string type)
    {
        if(type.Length>27)return false;
        // Npgsql 10 reports the existing public extension type as public.citext.
        // Accept this exact alias; arbitrary schemas, domains and arrays stay closed.
        if(type is "text" or "character varying" or "character" or "varchar" or "bpchar" or "name" or "citext" or "public.citext" or "unknown")return true;
        var name=type.AsSpan();
        var prefix=name.StartsWith("character varying(",StringComparison.Ordinal)?18:
            name.StartsWith("character(",StringComparison.Ordinal)?10:0;
        if(prefix==0 || name.Length<prefix+2 || name[^1]!=')')return false;
        var digits=name[prefix..^1];
        if(digits.Length>8 || digits[0]<'1' || digits[0]>'9')return false;
        var length=0;
        foreach(var digit in digits)
        {
            if(digit<'0' || digit>'9')return false;
            // At most eight digits: no integer overflow, including rejected input.
            length=length*10+(digit-'0');
        }
        return length<=10*1024*1024;
    }
}
