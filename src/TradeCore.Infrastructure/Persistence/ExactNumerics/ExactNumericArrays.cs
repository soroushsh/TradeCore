using System.Buffers.Binary;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Bounded one-dimensional native NUMERIC collections. All copies, iteration and
/// binary parsing share the caller's pinned arena. Unknown enumerables and shapes fail before
/// enumeration; no JSON-array schema or arbitrary collection converter is introduced.</summary>
public static class ExactNumericArrays
{
    private static int Count(object value) => value switch
    {
        BigInteger[] a => a.Length, BigInteger?[] a => a.Length,
        List<BigInteger> a => a.Count, List<BigInteger?> a => a.Count,
        _ => throw new NotSupportedException("Only one-dimensional BigInteger arrays and Lists are supported.")
    };
    private static void ReserveCount(int count, ExactNumericPolicy policy)
    {
        var op = ExactProviderOperation.Require(policy);
        if (policy.MaximumArrayElements == 0) throw new NotSupportedException("An explicit numeric-array count limit is required.");
        if (count < 0 || count > policy.MaximumArrayElements) throw new CapacityExceededException("array-elements");
        // Includes two collection copies, boxed iteration, index metadata and framing.
        op.Reserve(new(0,0,checked(1L+count),0,checked((4096L+128L*count)*policy.Profile.Limits.AllocationSafetyFactor),
            checked((4096L+128L*count)*policy.Profile.Limits.WorkSafetyFactor), checked(20L+4L*count),0));
    }

    /// <summary>Snapshot supported mutable input under explicit count/aggregate limits before
    /// native parameter conversion. Each retained immutable coefficient is checked and prepaid.</summary>
    public static object Snapshot(object value, ExactNumericPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(value); ArgumentNullException.ThrowIfNull(policy);
        var count=Count(value); ReserveCount(count,policy);
        object copy=value switch {
            BigInteger[] a=>a.Clone(), BigInteger?[] a=>a.Clone(),
            List<BigInteger> a=>a.ToArray(), List<BigInteger?> a=>a.ToArray(),
            _=>throw new NotSupportedException()
        };
        if(Count(value)!=count || Count(copy)!=count) throw new InvalidOperationException("Collection changed during snapshot.");
        if(copy is BigInteger[] integers) { foreach(var n in integers) policy.BeforeNativeWrite(n); }
        else foreach(var n in (BigInteger?[])copy) if(n is { } integer) policy.BeforeNativeWrite(integer);
        // Keep the model CLR shape so any existing element converter can run afterwards.
        return value switch {List<BigInteger> _ =>new List<BigInteger>((BigInteger[])copy),
            List<BigInteger?> _ =>new List<BigInteger?>((BigInteger?[])copy),_=>copy};
    }

    /// <summary>Read PostgreSQL's binary NUMERIC[] from a raw field stream. Header/count,
    /// framing and coefficient budgets are checked BEFORE result allocation/BigInteger work.
    /// Socket buffering may already have occurred inside Npgsql and is not a physical cap.</summary>
    public static Array ReadBinary(Stream stream, bool nullableElements, ExactNumericPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(stream); ArgumentNullException.ThrowIfNull(policy);
        var op=ExactProviderOperation.Require(policy); op.FixedCost();
        if(policy.MaximumArrayElements==0) throw new NotSupportedException("An explicit numeric-array count limit is required.");
        var dimensions=Int32(stream);var nullFlag=Int32(stream);var oid=Int32(stream);
        if(dimensions is <0 or >1 || nullFlag is <0 or >1 || oid!=1700) throw new FormatException("Unsupported NUMERIC array header.");
        var count=dimensions==0?0:Int32(stream);var lower=dimensions==0?1:Int32(stream);
        if(lower!=1) throw new NotSupportedException("Nonstandard array lower bounds are unsupported.");
        ReserveCount(count,policy);
        Array result=nullableElements?new BigInteger?[count]:new BigInteger[count];
        for(var i=0;i<count;i++)
        {
            var length=Int32(stream);
            if(length==-1)
            {
                if(nullFlag==0)throw new FormatException("Inconsistent array null flag.");
                if(!nullableElements)throw new InvalidCastException("NULL numeric element requires a nullable array.");
                continue;
            }
            if(length<8 || (length&1)!=0)throw new FormatException("Invalid numeric element length.");
            // Prepay bounded byte scanning before reading the element header/payload.
            op.Reserve(ExactProviderCosts.Codec(0,length,0,policy.Profile.Limits));
            var digits=UInt16(stream);var weight=unchecked((short)UInt16(stream));
            var sign=UInt16(stream);var scale=UInt16(stream); // scale is lexical; integer value is checked below
            if(length!=8+2*digits || scale>16383 || sign is not (0 or 0x4000))throw new InvalidCastException("Finite integral NUMERIC required.");
            var groups=Math.Max(0,(int)weight+1);
            if(groups>checked((policy.MaximumDigits+3)/4+1))throw new ExactArithmeticLimitException("Numeric coefficient exceeds its bit limit.");
            var bits=checked((int)Math.Min(policy.MaximumBits+16L,(4L*Math.Max(1,groups)*332193+99999)/100000+1));
            // We own this bounded base-10000 decoder. No native whole-array decode occurs.
            op.Reserve(ExactProviderCosts.Native(bits,policy.Profile.Limits) with { InputBytes=0 });
            var value=BigInteger.Zero;
            for(var j=0;j<digits;j++)
            {
                var digit=UInt16(stream);if(digit>9999)throw new FormatException("Invalid numeric digit.");
                if(j<groups) { value=value*10000+digit; policy.Validate(value); }
                else if(digit!=0)throw new InvalidCastException("Fractional NUMERIC cannot be an integer component.");
            }
            for(var j=digits;j<groups;j++) { value*=10000;policy.Validate(value); }
            if(sign==0x4000)value=-value;
            value=policy.Validate(value);
            if(nullableElements)((BigInteger?[])result)[i]=value;else((BigInteger[])result)[i]=value;
        }
        if(stream.ReadByte()!=-1)throw new FormatException("Trailing numeric array data.");
        return result;
    }
    private static int Int32(Stream stream) { Span<byte> b=stackalloc byte[4];stream.ReadExactly(b);return BinaryPrimitives.ReadInt32BigEndian(b); }
    private static ushort UInt16(Stream stream) { Span<byte> b=stackalloc byte[2];stream.ReadExactly(b);return BinaryPrimitives.ReadUInt16BigEndian(b); }
}
