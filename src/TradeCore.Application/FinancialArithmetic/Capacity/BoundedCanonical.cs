using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>Versioned flat UTF-8 byte-length-prefixed fields. Bounds are checked and charged
/// before field materialization, decimal formatting or buffer allocation. No replacement fallback.</summary>
public static class BoundedCanonical
{
    public const string Version = "capacity-utf8-v2";
    internal static readonly UTF8Encoding Utf8 = new(false, true);
    internal const int MaximumFields = 256;

    public static int DecimalDigitsUpperBound(int bits)
    {
        if (bits < 0) throw new ArgumentOutOfRangeException(nameof(bits));
        // 30103/100000 > log10(2); ceil is an integer-only, conservative bound.
        return checked((int)Math.Max(1L, ((long)bits * 30103 + 99999) / 100000));
    }
    internal static long FieldBytes(long utf8Bytes)
    {
        var digits = 1; for (var n = utf8Bytes; n >= 10; n /= 10) digits++;
        return checked(utf8Bytes + digits + 1);
    }
    internal static ResourceRequirements Cost(long bytes, int bits, CapacityLimits l)
    {
        if (bytes <= 0 || bytes > Array.MaxLength) throw new CapacityExceededException("codec-buffer-size");
        // Covers byte output/copy, UTF-16 string output, per-field formatting scratch, SHA,
        // fixed field/boxing metadata. This model is tested against measured allocation.
        return new(0, 0, 1, 0,
            checked((65536L + 16 * bytes + 32L * bits * MaximumFields) * l.AllocationSafetyFactor),
            checked((65536L + 32 * bytes + (long)bits * bits * MaximumFields) * l.WorkSafetyFactor), 0, bytes);
    }
    internal static void RequireId(string value, CapacityLimits limits)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length > limits.IdentifierBytes) throw new CapacityExceededException("identifier-bytes");
        CapacityEncoding.RequireId(value);
    }
    internal static void ValidateUnicode(string value)
    {
        // GetByteCount with throwing fallback validates without allocating an encoded buffer.
        try { _ = Utf8.GetByteCount(value); }
        catch (EncoderFallbackException) { throw new ArgumentException("Malformed Unicode is unsupported."); }
    }

    internal static CanonicalResult Encode(CapacityOperationBudget budget, long maximumBytes, int maximumBits,
        Func<object[]> fields, bool hash = false) => Encode(budget.Profile.Limits, budget, maximumBytes, maximumBits, fields, hash);

    internal static CanonicalResult Encode(CapacityLimits limits, CapacityOperationBudget? budget,
        long maximumBytes, int maximumBits, Func<object[]> fields, bool hash)
    {
        var cost = Cost(maximumBytes, maximumBits, limits);
        if (maximumBits > limits.IntegerBits) throw new CapacityExceededException("codec-integer-bits");
        if (maximumBytes > limits.OutputBytes) throw new CapacityExceededException("output-bytes");
        if (budget is null) ResourceProof.Fits(cost, limits); else budget.Charge(cost);
        // No large formatting/encoding or fields factory runs before the checks above.
        var values = fields();
        if (values.Length > MaximumFields) throw new CapacityExceededException("codec-fields");
        var output = new byte[checked((int)maximumBytes)]; var offset = 0;
        Span<char> length = stackalloc char[20];
        foreach (var value in values)
        {
            string text;
            if (value is BigInteger integer)
            {
                if (integer.GetBitLength() + (integer.Sign < 0 ? 1L : 0L) > maximumBits)
                    throw new CapacityExceededException("codec-integer-bits");
                text = integer.ToString(CultureInfo.InvariantCulture);
            }
            else if (value is string literal) text = literal;
            else if (value is int or long) text = ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
            else throw new ArgumentException("Unsupported canonical field type.");
            // UTF-16 length is a cheap lower bound; reject before scanning oversized values.
            if (text.Length > maximumBytes - offset) throw new CapacityExceededException("codec-field-bytes");
            int count;
            try { count = Utf8.GetByteCount(text); }
            catch (EncoderFallbackException) { throw new ArgumentException("Malformed Unicode is unsupported."); }
            count.TryFormat(length, out var lengthChars, provider: CultureInfo.InvariantCulture);
            if ((long)offset + lengthChars + 1 + count > maximumBytes) throw new CapacityExceededException("codec-field-bytes");
            for (var i = 0; i < lengthChars; i++) output[offset++] = checked((byte)length[i]);
            output[offset++] = (byte)':';
            offset += Utf8.GetBytes(text, output.AsSpan(offset, count));
        }
        var digest = hash ? Convert.ToHexString(SHA256.HashData(output.AsSpan(0, offset))) : "";
        return new(output, offset, digest);
    }
}

internal sealed record CanonicalResult(byte[] Buffer, int Count, string Hash)
{
    internal string Text() => BoundedCanonical.Utf8.GetString(Buffer, 0, Count);
}

/// <summary>Encoded requirements of the Stage 2.1 checkpoint/receipt grammar ONLY.
/// No claim to cover a future SQL ledger or outbox schema.</summary>
public sealed record EvidenceRequirements(long CertificateBytes, long CheckpointBytes, long OperationBytes, long BaseBytes)
{
    internal static EvidenceRequirements Derive(CapacityProfile p, AdmissionEnvelope e, int stateBits)
    {
        var number = BoundedCanonical.FieldBytes(BoundedCanonical.DecimalDigitsUpperBound(stateBits) + 2L);
        var identifier = BoundedCanonical.FieldBytes(p.Limits.IdentifierBytes);
        // Fixed schemas below have fewer than these counts. Spare slots cover version/hash
        // headers, their length prefixes and the extra final-administration envelope.
        var certificate = checked(4096 + 128 * number + BoundedCanonical.FieldBytes(e.ScopeId.Length) + BoundedCanonical.FieldBytes(p.Id.Length));
        var checkpoint = checked(2048 + 24 * number + 2 * identifier);
        // Includes command, previous/next seals, full after-checkpoint, settlement facts,
        // and an optional new certificate for an atomic rebase.
        var operation = checked(4096 + 48 * number + 4 * identifier + checkpoint + certificate);
        var baseBytes = checked(certificate + checkpoint + operation + 256);
        return new(certificate, checkpoint, operation, baseBytes);
    }
}
