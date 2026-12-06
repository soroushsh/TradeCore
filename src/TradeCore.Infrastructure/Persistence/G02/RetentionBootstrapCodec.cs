using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Bounded original synthetic admission artifacts. Consistency is proved by
/// the original pure participants; authentication still belongs to the locked database
/// materializer. This codec cannot admit resources or enable a runtime writer.</summary>
public static class RetentionBootstrapCodec
{
    public sealed record Artifacts(CapacityProfile Profile, ReservationStageReceipt Admission,
        EntryLifecycleCommand InitialCommand, EntryLifecycleState InitialState,
        ProtectedDependencyFacts Dependencies);

    public static byte[] Encode(Artifacts value)
    {
        Validate(value);
        using var buffer = new MemoryStream(); using var writer = new BinaryWriter(buffer, Encoding.UTF8, true);
        writer.Write("TBOOT1\0"u8);
        foreach (var bytes in new[] { RetentionRecordCodec.EncodeProfile(value.Profile),
            RetentionRecordCodec.EncodeAdmission(value.Admission), RetentionRecordCodec.EncodeCommand(value.InitialCommand),
            RetentionRecordCodec.EncodeState(value.InitialState), ProtectedDependencyPersistenceCodec.Encode(value.Dependencies) })
        {
            if (buffer.Length + 4 + bytes.Length > 65_536) throw Invalid();
            writer.Write(bytes.Length); writer.Write(bytes);
        }
        return buffer.ToArray();
    }

    public static Artifacts Decode(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length is < 27 or > 65_536) throw Invalid();
        bytes = bytes.ToArray();
        using var buffer = new MemoryStream(bytes, false); using var reader = new BinaryReader(buffer);
        if (!reader.ReadBytes(7).AsSpan().SequenceEqual("TBOOT1\0"u8)) throw Invalid();
        byte[] Blob()
        {
            if (buffer.Length - buffer.Position < 4) throw Invalid();
            var size = reader.ReadInt32();
            if (size < 1 || size > buffer.Length - buffer.Position) throw Invalid();
            return reader.ReadBytes(size);
        }
        var profile = RetentionRecordCodec.DecodeProfile(Blob());
        var admission = RetentionRecordCodec.DecodeAdmission(Blob());
        var command = RetentionRecordCodec.DecodeCommand(Blob());
        var state = RetentionRecordCodec.DecodeState(Blob());
        var dependencies = ProtectedDependencyPersistenceCodec.Decode(Blob(), command.Order);
        var result = new Artifacts(profile, admission, command, state, dependencies);
        if (buffer.Position != buffer.Length || !Encode(result).AsSpan().SequenceEqual(bytes)) throw Invalid();
        return result;
    }

    public static void Validate(Artifacts value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Profile is null || value.Admission?.Request is not { } admission || value.InitialCommand is not { } command ||
            value.InitialState is null || value.Dependencies is null || admission.Kind != ReservationChangeKind.Admit ||
            admission.ExpectedVersion != 0 || admission.ExpectedHead != Guid.Empty || command.ExpectedVersion != 0 ||
            command.ExpectedHead != Guid.Empty || command.Fill is not null || command.Attribution is not null ||
            command.Cancellation is not null || command.Unused is not null || command.ProfileHistory is not null || command.Dependency is not null ||
            command.Order.Epoch.ProfileVersion != value.Profile.Version || command.Order.Epoch.ProfileHash != value.Profile.Hash ||
            value.Dependencies.Order != command.Order || value.Dependencies.IntegerBits != value.Profile.Limits.IntegerBits)
            throw Invalid();
        var domain = new ReservationAccountingDomain(admission.Epoch.ProfileId, admission.Epoch.ProfileVersion, admission.Epoch.ProfileHash);
        var capture = new AdmissionCapture(admission, domain);
        var prepared = new ReservationParticipant().Stage(capture, admission);
        if (prepared.Status != ReservationStageStatus.Prepared || capture.Prepared is null ||
            capture.Prepared.Next != value.Admission.Next) throw Invalid();
        var snapshot = new EntryLifecycleSnapshot(admission.Identity.Owner, 1, 1, 0, domain, value.Admission.Next,
            value.Admission, null, null, value.Profile, value.Dependencies);
        var initial = EntryLifecyclePlan.Prepare(snapshot, command);
        if (initial.Plan is not { } plan || initial.Status != EntryLifecycleStatus.Staged || plan.Effects.Count != 0 ||
            !plan.IsValidFor(snapshot) || !RetentionRecordCodec.EncodeState(plan.Next).AsSpan()
                .SequenceEqual(RetentionRecordCodec.EncodeState(value.InitialState))) throw Invalid();
        // All four partitions, original profile/order and chronology are checked by
        // the unchanged retention evaluator. No ConfirmedFlat or release is invented.
        Guid ProbeId(byte role) => new(SHA256.HashData([.. command.OperationId.ToByteArray(), role]).AsSpan(0, 16));
        var probe = command with { OperationId = ProbeId(1), ConsumeOperationId = ProbeId(2), ReleaseOperationId = ProbeId(3),
            ExpectedVersion = plan.Next.Version, ExpectedHead = plan.Next.Head,
            EvaluationUtc = value.Dependencies.BoundaryUtc, Dependency = new(value.Profile.Id, value.Dependencies) };
        var retention = EntryLifecyclePlan.Prepare(snapshot with { State = plan.Next }, probe);
        if (retention.Dependency?.Outcome is not (ProtectedDependencyOutcome.Retain or ProtectedDependencyOutcome.Hold) ||
            retention.Plan is null || retention.Plan.Effects.Count != 0) throw Invalid();
    }

    private sealed class AdmissionCapture(ReservationChange original, ReservationAccountingDomain domain) : ICallerOwnedReservationTransaction
    {
        public ReservationOwner Owner => original.Identity.Owner;
        public BigInteger WriterFence => 1;
        public AllowedDirections Directions => AllowedDirections.Both;
        public PreparedReservationChange? Prepared { get; private set; }
        public ReservationTransactionSnapshot Resolve(ReservationIdentity identity, Guid operationId) =>
            new(null, null, original.Amounts, domain, 0, 1, false, UnusedReleaseAuthority.None, original.Amounts.Risk);
        public ReservationStageResult Stage(PreparedReservationChange change)
        {
            if (!change.IsValidFor(Resolve(original.Identity, original.OperationId), Owner, WriterFence, Directions)) throw Invalid();
            Prepared = change;
            return new(ReservationStageStatus.Prepared, "synthetic-original-admission", new(change.Request, change.Next));
        }
    }

    private static ArgumentException Invalid() => new("Invalid original synthetic financial bootstrap.");
}
