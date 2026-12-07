using System.Collections.Immutable;
using System.Security.Cryptography;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Bounded structural DATA, not a loaded/locked database history or proof
/// that a decision was applied. Capture does not authenticate any supplied row.</summary>
internal sealed class RetentionAdminHistoryData
{
    internal sealed record FactInput(int Ordinal, RetentionAttemptFactKind Kind, byte[] Evidence);
    internal sealed record FactData(int Ordinal, RetentionAttemptFactKind Kind, ImmutableArray<byte> Evidence);

    internal RetentionAttemptStart Original { get; }
    internal RetentionAttemptStatus Status { get; }
    internal bool Held { get; }
    internal ImmutableArray<FactData> Facts { get; }
    internal int OrdinaryCount { get; }
    internal int EvidenceBytes { get; }
    internal RetentionOperatorDecisionRecord? DecisionData { get; }
    internal bool HasSafety => Facts.Any(f => f.Ordinal == 9);

    private RetentionAdminHistoryData(RetentionAttemptStart original, RetentionAttemptStatus status,
        bool held, ImmutableArray<FactData> facts, int ordinaryCount, int evidenceBytes,
        RetentionOperatorDecisionRecord? decision)
    {
        Original = original; Status = status; Held = held; Facts = facts;
        OrdinaryCount = ordinaryCount; EvidenceBytes = evidenceBytes; DecisionData = decision;
    }

    internal static RetentionAdminHistoryData CaptureData(RetentionAttemptStart original,
        RetentionAttemptStatus status, bool held, FactInput[] facts)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(facts);
        if (!Enum.IsDefined(status) || facts.Length is < 1 or > 11) throw Invalid();
        // Freeze at most eleven immutable row references first. Re-reading the
        // caller's mutable array after validation could select a different row
        // and clone an evidence buffer whose length was never checked.
        var input = facts.ToArray();
        // Check all collection/row ceilings before cloning caller buffers.
        var total = 0;
        var ordinals = new HashSet<int>();
        foreach (var fact in input)
        {
            if (fact is null || fact.Evidence is null || !ordinals.Add(fact.Ordinal)) throw Invalid();
            var maximum = fact.Ordinal switch
            {
                0 => RetentionAttemptStart.MaximumBytes,
                >= 1 and <= 8 => RetentionOutcomeRecordCodec.MaximumBytes,
                9 => 86,
                10 => RetentionOperatorDecisionRecord.MaximumBytes,
                _ => throw Invalid()
            };
            if (fact.Evidence.Length == 0 || fact.Evidence.Length > maximum) throw Invalid();
            total = checked(total + fact.Evidence.Length);
        }
        if (!ordinals.Contains(0) || total > (ordinals.Contains(10) ? 737_575 : 671_830)) throw Invalid();
        var captured = input.OrderBy(f => f.Ordinal)
            .Select(f => new FactData(f.Ordinal, f.Kind, [.. f.Evidence])).ToImmutableArray();
        if (captured[0].Kind != RetentionAttemptFactKind.Start ||
            !captured[0].Evidence.AsSpan().SequenceEqual(original.Encode())) throw Invalid();

        var ids = new HashSet<Guid>();
        var ordinaryCount = 0;
        RetentionOperatorDecisionRecord? decision = null;
        foreach (var fact in captured.Skip(1))
        {
            Guid id;
            if (fact.Ordinal <= 8)
            {
                if (fact.Ordinal != ++ordinaryCount) throw Invalid();
                var observation = RetentionOutcomeRecordCodec.Decode(original, fact.Evidence.ToArray());
                if (fact.Kind != observation.Kind) throw Invalid();
                id = observation.ObservationId;
            }
            else if (fact.Ordinal == 9)
            {
                var bytes = fact.Evidence.AsSpan();
                var header = fact.Kind switch
                {
                    RetentionAttemptFactKind.Contradiction => "TACN1\0"u8,
                    RetentionAttemptFactKind.Exhausted => "TAEX1\0"u8,
                    _ => throw Invalid()
                };
                if (bytes.Length != 86 || !bytes[..6].SequenceEqual(header) ||
                    !bytes.Slice(6, 32).SequenceEqual(SHA256.HashData(original.Encode()))) throw Invalid();
                id = new Guid(bytes.Slice(38, 16), bigEndian: true);
            }
            else
            {
                if (fact.Kind != RetentionAttemptFactKind.OperatorDecision) throw Invalid();
                decision = RetentionOperatorDecisionRecord.DecodeData(original, fact.Evidence.ToArray());
                if (decision.Target != RetentionAttemptStatus.Committed) throw Invalid();
                id = decision.DecisionId;
            }
            if (id == Guid.Empty || !ids.Add(id)) throw Invalid();
        }
        if (decision is not null && (ordinaryCount == 0 || !held ||
            status is not (RetentionAttemptStatus.Committed or RetentionAttemptStatus.Unknown))) throw Invalid();
        if (status == RetentionAttemptStatus.Unknown && (!held || ordinaryCount == 0)) throw Invalid();
        return new(original, status, held, captured, ordinaryCount, total, decision);
    }

    internal FactData? At(int ordinal) => Facts.FirstOrDefault(f => f.Ordinal == ordinal);
    private static ArgumentException Invalid() => new("Invalid bounded administrative history DATA.");
}
