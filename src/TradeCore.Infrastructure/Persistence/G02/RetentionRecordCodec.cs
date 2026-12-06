using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Closed, bounded companion grammars. No CLR type metadata, arbitrary reflection
/// contract, mutable alias, JSON fallback or inference from hashes. Financial validation
/// remains the original pure evaluator plus the controlled database transaction.</summary>
public static class RetentionRecordCodec
{
    public const int MaximumStateBytes = 1_048_576;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private sealed record Field(PropertyInfo Property, bool Optional);
    private static Field[] Fields<T>(string names) => names.Split(' ').Select(n =>
        new Field(typeof(T).GetProperty(n.TrimEnd('?')) ?? throw new InvalidOperationException("Unknown codec field."), n.EndsWith('?'))).ToArray();
    // Explicit schema, in frozen declaration order. Computed convenience properties and
    // compiler-generated record fields are not serialized or discovered automatically.
    private static readonly IReadOnlyDictionary<Type, Field[]> Schema = new Dictionary<Type, Field[]>
    {
        [typeof(ReservationOwner)] = Fields<ReservationOwner>("UserId AccountId VenueAccountId"),
        [typeof(SignalOrigin)] = Fields<SignalOrigin>("SourceId SignalId"),
        [typeof(ReservationIdentity)] = Fields<ReservationIdentity>("Owner ParentTradeId StageId ReservationId InstrumentId Signal Direction PositionMode LegId"),
        [typeof(ReservationEpoch)] = Fields<ReservationEpoch>("EpochId ProfileId ProfileVersion ProfileHash"),
        [typeof(MoneyUnits)] = Fields<MoneyUnits>("Value"),
        [typeof(QuantityUnits)] = Fields<QuantityUnits>("Value"),
        [typeof(ReservationAmounts)] = Fields<ReservationAmounts>("Margin Risk Logical ProtectedClose"),
        [typeof(ReservationAccountState)] = Fields<ReservationAccountState>("Identity Epoch Version Head Granted Remaining Consumed Released"),
        [typeof(ReservationChange)] = Fields<ReservationChange>("OperationId Identity Epoch ExpectedVersion ExpectedHead Kind Amounts"),
        [typeof(ReservationStageReceipt)] = Fields<ReservationStageReceipt>("Request Next"),
        [typeof(EntryDeadlinePolicy)] = Fields<EntryDeadlinePolicy>("Minutes ParentDeadline StageDeadline"),
        [typeof(ValidatedEntryReceipt)] = Fields<ValidatedEntryReceipt>("Identity OriginOperationId ValidationEvidenceId ConfigurationRevision SignalRevision ReceivedUtc DeadlineUtc Policy"),
        [typeof(EntryOrderFacts)] = Fields<EntryOrderFacts>("Receipt Epoch OrderId OrderGeneration AcceptedQuantity"),
        [typeof(EntryFillFact)] = Fields<EntryFillFact>("Order FillId Revision Quantity ExecutedUtc EvidenceId"),
        [typeof(EntryResourceAttribution)] = Fields<EntryResourceAttribution>("Order FillId Quantity AttributionRevision Consumed"),
        [typeof(EntryCancellationEvidence)] = Fields<EntryCancellationEvidence>("Order CancellationId EvidenceId Kind FinalRevision EffectiveUtc FilledQuantity CancelledQuantity CoveredFillIds"),
        [typeof(EntryUnusedAttribution)] = Fields<EntryUnusedAttribution>("Order CancellationEvidenceId AttributionRevision ProvenUnused Retained"),
        [typeof(EntryUnusedSupersession)] = Fields<EntryUnusedSupersession>("Observation ResolvingEvidenceId"),
        [typeof(EntryEligibilityState)] = Fields<EntryEligibilityState>("Receipt LatestEvaluationUtc ExpirationLatched Eligibility"),
        [typeof(EntryLifecycleState)] = Fields<EntryLifecycleState>("Order Version Head Eligibility Fills Attributions CancellationEvidence Unused? Cancellation ReconciliationRequired PermanentHold Consumed Released UnusedObservations ValidatedUnusedHistory UnusedSupersessions"),
        [typeof(EntryProfileHistoryEvidence)] = Fields<EntryProfileHistoryEvidence>("CapacityProfileId Order Epoch LifecycleVersion LifecycleHead Retained"),
        [typeof(ProtectedDependencyRequest)] = Fields<ProtectedDependencyRequest>("CapacityProfileId Facts? RequestedChange RequestedAmounts?"),
        [typeof(EntryLifecycleCommand)] = Fields<EntryLifecycleCommand>("OperationId ConsumeOperationId ReleaseOperationId Order ExpectedVersion ExpectedHead EvaluationUtc Fill? Attribution? Cancellation? Unused? ProfileHistory? Dependency?"),
        [typeof(CapacityLimits)] = Fields<CapacityLimits>("IntegerBits NumeratorBits DenominatorBits ProductBits GcdSteps Operations EstimatedBytes InputBytes OutputBytes WorkUnits AllocationSteps LifetimeWorkUnits EvidenceBytes EvidenceBytesPerOperation AllocationSafetyFactor WorkSafetyFactor IdentifierBytes RecoveryOperations"),
        [typeof(CapacityProfile)] = Fields<CapacityProfile>("Id Version AdmissionAnchorBits CalibrationId Assumptions Limits Hash"),
        [typeof(RetentionObligationCertificate)] = Fields<RetentionObligationCertificate>("Owner ReservationId EpochId DependencyVersion DependencyHead MemberId ObligationId ParentId StageId PositionId ProtectionId Status Retained Version Head ProducingOperation GenerationId WriterGrantId")
    };

    public static byte[] EncodeState(EntryLifecycleState state) => Encode("TCLS1\0", state, MaximumStateBytes);
    public static EntryLifecycleState DecodeState(byte[] bytes) => Decode<EntryLifecycleState>("TCLS1\0", bytes, MaximumStateBytes);
    public static byte[] EncodeCommand(EntryLifecycleCommand command) => Encode("TLCMD1\0", command, 65_536);
    public static EntryLifecycleCommand DecodeCommand(byte[] bytes) => Decode<EntryLifecycleCommand>("TLCMD1\0", bytes, 65_536);
    public static byte[] EncodeAdmission(ReservationStageReceipt receipt) => Encode("TADM1\0", receipt, 65_536);
    public static ReservationStageReceipt DecodeAdmission(byte[] bytes) => Decode<ReservationStageReceipt>("TADM1\0", bytes, 65_536);
    public static byte[] EncodeProfile(CapacityProfile profile) => Encode("TCPR1\0", profile, 65_536);
    public static CapacityProfile DecodeProfile(byte[] bytes) => Decode<CapacityProfile>("TCPR1\0", bytes, 65_536);
    internal static byte[] EncodeObligation(RetentionObligationCertificate value) => Encode("TOBL1\0", value, 65_536);
    internal static RetentionObligationCertificate DecodeObligation(byte[] bytes) => Decode<RetentionObligationCertificate>("TOBL1\0", bytes, 65_536);
    internal static byte[] EncodeObligationVector(ReservationAmounts value) => Encode("TOV1\0", value, 65_536);

    public static byte[] EncodeWork(ProtectedDependencyWork work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (!work.IsWithinLimit) throw Invalid();
        using var buffer = new BoundedBuffer(86); using var writer = new BinaryWriter(buffer, Utf8, true);
        writer.Write("TWRK1\0"u8);
        foreach (var value in new[] { work.Nodes, work.Edges, work.Records, work.Identifiers, work.IdentifierBytes,
            work.Bytes, work.Vectors, work.StagePasses, work.CommitPasses, work.Checks }) writer.Write(value);
        return buffer.ToArray();
    }

    public static ProtectedDependencyWork DecodeWork(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length != 86 || !bytes.AsSpan(0, 6).SequenceEqual("TWRK1\0"u8)) throw Invalid();
        using var buffer = new MemoryStream(bytes.ToArray(), writable: false); buffer.Position = 6;
        using var reader = new BinaryReader(buffer, Utf8, true);
        var result = new ProtectedDependencyWork(reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt64(),
            reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt64());
        if (!result.IsWithinLimit) throw Invalid(); return result;
    }

    public sealed record StoredResult(Guid OperationId, int Outcome, BigInteger LifecycleVersion, Guid LifecycleHead,
        long DependencyVersion, Guid DependencyHead, ReservationAmounts Retained, ProtectedDependencyWork Work);

    public sealed record AuthorityTuple(BigInteger RecoveryVersion, BigInteger AuthorizationVersion,
        Guid AuthorizationHead, Guid PermissionRevision, BigInteger AccountVersion, Guid AccountHead,
        BigInteger WriterAuthorityVersion, BigInteger LifecycleVersion, Guid LifecycleHead,
        BigInteger ParentVersion, Guid ParentHead, BigInteger ReservationVersion, Guid ReservationHead,
        long DependencyVersion, Guid DependencyHead);

    // Kind is a seal-membership label, not a financial OperationEffects.Kind. The
    // fixed order is receipt, event, four amounts, effect, observation, evidence,
    // audit, outbox, seal. Amount ordinals are the four dimension codes.
    public sealed record SealMember(int Kind, Guid Id, int Ordinal);
    public static IReadOnlyList<SealMember> CreateSealMembers(Guid operation)
    {
        if (operation == Guid.Empty) throw Invalid();
        Guid Member(string role)
        {
            var digest=SHA256.HashData([.."TradeCore.RetainMember.v1\0"u8,..operation.ToByteArray(bigEndian:true),..Utf8.GetBytes(role)]);
            digest[6]=(byte)((digest[6]&15)|128); digest[8]=(byte)((digest[8]&63)|128);
            return new Guid(digest.AsSpan(0,16),bigEndian:true);
        }
        var e=Member("event");
        return new SealMember[] {new(1,operation,0),new(2,e,0),new(3,e,1),new(3,e,2),new(3,e,3),new(3,e,4),
            new(4,operation,0),new(5,Member("observation"),0),new(6,operation,0),new(7,Member("audit"),0),new(8,Member("outbox"),0),new(9,operation,0)};
    }
    public sealed record WriteSet(ReservationOwner Owner, Guid OperationId, byte[] Envelope,
        byte[] Command, byte[] BeforeState, byte[] AfterState, AuthorityTuple BeforeAuthority,
        AuthorityTuple AfterAuthority, IReadOnlyList<SealMember> Members, ProtectedDependencyWork Work);

    public static byte[] EncodeWriteSet(WriteSet value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Owner is null || value.Owner.UserId == Guid.Empty || value.Owner.AccountId == Guid.Empty ||
            value.Owner.VenueAccountId == Guid.Empty || value.OperationId == Guid.Empty ||
            value.Envelope is null || value.Envelope.Length is < 6 or > MaximumStateBytes ||
            value.Command is null || value.Command.Length is < 7 or > 65_536 ||
            value.BeforeState is null || value.BeforeState.Length is < 6 or > MaximumStateBytes ||
            value.AfterState is null || value.AfterState.Length is < 6 or > MaximumStateBytes ||
            value.Members is null || value.Members.Count != 12) throw Invalid();
        if (!value.Members.SequenceEqual(CreateSealMembers(value.OperationId))) throw Invalid();
        using var buffer = new BoundedBuffer(MaximumStateBytes); using var writer = new BinaryWriter(buffer, Utf8, true);
        writer.Write("TRW1\0"u8); Write(writer, typeof(ReservationOwner), value.Owner, false, 0);
        writer.Write(value.OperationId.ToByteArray()); Blob(writer, value.Envelope); Blob(writer, value.Command);
        Blob(writer, value.BeforeState); Blob(writer, value.AfterState);
        Authority(value.BeforeAuthority); Authority(value.AfterAuthority);
        writer.Write((uint)value.Members.Count);
        foreach (var member in value.Members) { writer.Write(member.Kind); writer.Write(member.Id.ToByteArray()); writer.Write(member.Ordinal); }
        writer.Write(EncodeWork(value.Work)); return buffer.ToArray();

        void Authority(AuthorityTuple a)
        {
            if (a is null || a.PermissionRevision == Guid.Empty || a.DependencyVersion <= 0 ||
                new[] { a.RecoveryVersion, a.AuthorizationVersion, a.AccountVersion, a.WriterAuthorityVersion,
                    a.LifecycleVersion, a.ParentVersion, a.ReservationVersion }.Any(n => n.Sign < 0 || n.GetByteCount() > 512) ||
                new[] { a.AuthorizationHead, a.AccountHead, a.LifecycleHead, a.ParentHead, a.ReservationHead, a.DependencyHead }.Any(g => g == Guid.Empty)) throw Invalid();
            foreach (var field in new object[] { a.RecoveryVersion, a.AuthorizationVersion, a.AuthorizationHead,
                a.PermissionRevision, a.AccountVersion, a.AccountHead, a.WriterAuthorityVersion, a.LifecycleVersion,
                a.LifecycleHead, a.ParentVersion, a.ParentHead, a.ReservationVersion, a.ReservationHead,
                a.DependencyVersion, a.DependencyHead }) Write(writer, field.GetType(), field, false, 0);
        }
    }

    public static WriteSet DecodeWriteSet(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length is < 5 or > MaximumStateBytes || !bytes.AsSpan(0, 5).SequenceEqual("TRW1\0"u8)) throw Invalid();
        bytes = bytes.ToArray(); using var buffer = new MemoryStream(bytes, writable: false); buffer.Position = 5;
        using var reader = new BinaryReader(buffer, Utf8, true);
        var owner = (ReservationOwner)Read(reader, typeof(ReservationOwner), false, 0)!;
        var operation = G(); var envelope = Blob(reader, MaximumStateBytes); var command = Blob(reader, 65_536);
        var before = Blob(reader, MaximumStateBytes); var after = Blob(reader, MaximumStateBytes);
        var beforeAuthority = Authority(); var afterAuthority = Authority();
        Available(reader, 4); if (reader.ReadUInt32() != 12) throw Invalid();
        var members = new SealMember[12];
        for (var i = 0; i < members.Length; i++) { Available(reader, 24); members[i] = new(reader.ReadInt32(), G(), reader.ReadInt32()); }
        Available(reader, 86); var work = DecodeWork(reader.ReadBytes(86));
        var result = new WriteSet(owner, operation, envelope, command, before, after, beforeAuthority, afterAuthority, members, work);
        if (buffer.Position != buffer.Length || !EncodeWriteSet(result).AsSpan().SequenceEqual(bytes)) throw Invalid();
        return result;
        Guid G() => (Guid)Read(reader, typeof(Guid), false, 0)!;
        BigInteger N() => (BigInteger)Read(reader, typeof(BigInteger), false, 0)!;
        long L() => (long)Read(reader, typeof(long), false, 0)!;
        AuthorityTuple Authority() => new(N(), N(), G(), G(), N(), G(), N(), N(), G(), N(), G(), N(), G(), L(), G());
    }

    public static byte[] EncodeResult(StoredResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.OperationId == Guid.Empty || result.Outcome is not (1 or 2) || result.LifecycleVersion.Sign < 0 ||
            result.LifecycleHead == Guid.Empty || result.DependencyVersion <= 0 || result.DependencyHead == Guid.Empty ||
            result.Retained is null || !result.Retained.IsNonnegative) throw Invalid();
        using var buffer = new BoundedBuffer(65_536); using var writer = new BinaryWriter(buffer, Utf8, true);
        writer.Write("TRR1\0"u8);
        Write(writer, typeof(Guid), result.OperationId, false, 0); Write(writer, typeof(int), result.Outcome, false, 0);
        Write(writer, typeof(BigInteger), result.LifecycleVersion, false, 0); Write(writer, typeof(Guid), result.LifecycleHead, false, 0);
        Write(writer, typeof(long), result.DependencyVersion, false, 0); Write(writer, typeof(Guid), result.DependencyHead, false, 0);
        Write(writer, typeof(ReservationAmounts), result.Retained, false, 0); writer.Write(EncodeWork(result.Work));
        return buffer.ToArray();
    }

    public static StoredResult DecodeResult(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length is < 5 or > 65_536 || !bytes.AsSpan(0, 5).SequenceEqual("TRR1\0"u8)) throw Invalid();
        bytes = bytes.ToArray(); using var buffer = new MemoryStream(bytes, writable: false); buffer.Position = 5;
        using var reader = new BinaryReader(buffer, Utf8, true);
        var result = new StoredResult((Guid)Read(reader, typeof(Guid), false, 0)!, (int)Read(reader, typeof(int), false, 0)!,
            (BigInteger)Read(reader, typeof(BigInteger), false, 0)!, (Guid)Read(reader, typeof(Guid), false, 0)!,
            (long)Read(reader, typeof(long), false, 0)!, (Guid)Read(reader, typeof(Guid), false, 0)!,
            (ReservationAmounts)Read(reader, typeof(ReservationAmounts), false, 0)!, DecodeWork(ReadWork()));
        if (buffer.Position != buffer.Length || !EncodeResult(result).AsSpan().SequenceEqual(bytes)) throw Invalid();
        return result;
        byte[] ReadWork() { Available(reader, 86); return reader.ReadBytes(86); }
    }

    private static byte[] Encode<T>(string grammar, T value, int maximum)
    {
        using var buffer = new BoundedBuffer(maximum);
        using var writer = new BinaryWriter(buffer, Utf8, true);
        writer.Write(Utf8.GetBytes(grammar)); Write(writer, typeof(T), value, false, 0);
        return buffer.ToArray();
    }

    private static T Decode<T>(string grammar, byte[] bytes, int maximum)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        var header = Utf8.GetBytes(grammar);
        if (bytes.Length > maximum || bytes.Length < header.Length || !bytes.AsSpan(0, header.Length).SequenceEqual(header)) throw Invalid();
        bytes = bytes.ToArray(); // One captured bounded image; caller mutation cannot change later parse/equality.
        using var buffer = new MemoryStream(bytes, writable: false); buffer.Position = header.Length;
        using var reader = new BinaryReader(buffer, Utf8, true);
        T value;
        try { value = (T)Read(reader, typeof(T), false, 0)!; }
        catch (Exception ex) when (ex is TargetInvocationException or ArithmeticException or ArgumentOutOfRangeException or EndOfStreamException)
        { throw Invalid(); }
        if (buffer.Position != buffer.Length || !Encode(grammar, value, maximum).AsSpan().SequenceEqual(bytes)) throw Invalid();
        return value;
    }

    private static void Write(BinaryWriter writer, Type type, object? value, bool optional, int depth)
    {
        if (depth > 48) throw Invalid();
        var underlying = Nullable.GetUnderlyingType(type);
        if (optional || underlying is not null)
        {
            writer.Write((byte)(value is null ? 0 : 1));
            if (value is null) return;
            type = underlying ?? type;
        }
        if (value is null) throw Invalid();
        if (type == typeof(bool)) { writer.Write((bool)value ? (byte)1 : (byte)0); return; }
        if (type == typeof(int)) { writer.Write((int)value); return; }
        if (type == typeof(long)) { writer.Write((long)value); return; }
        if (type == typeof(Guid)) { writer.Write(((Guid)value).ToByteArray()); return; }
        if (type == typeof(DateTimeOffset))
        {
            var time = (DateTimeOffset)value; if (time.Offset != TimeSpan.Zero) throw Invalid(); writer.Write(time.Ticks); return;
        }
        if (type == typeof(BigInteger))
        {
            var number = (BigInteger)value;
            if (number.GetBitLength() > 65536 || number.Sign < 0 && (-number).GetBitLength() > 65536) throw Invalid();
            Blob(writer, number.ToByteArray()); return;
        }
        if (type == typeof(string))
        {
            var text = (string)value;
            if (text.Length > 65_536 || Utf8.GetByteCount(text) > 65_536) throw Invalid();
            Blob(writer, Utf8.GetBytes(text)); return;
        }
        if (type.IsEnum) { if (!Enum.IsDefined(type, value)) throw Invalid(); writer.Write(Convert.ToInt32(value)); return; }
        if (type == typeof(ProtectedDependencyFacts))
        {
            var facts = (ProtectedDependencyFacts)value;
            Write(writer, typeof(EntryOrderFacts), facts.Order, false, depth + 1);
            Blob(writer, ProtectedDependencyPersistenceCodec.Encode(facts)); return;
        }
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(EntryFacts<>))
        {
            var count = (int)type.GetProperty("Count")!.GetValue(value)!;
            if (count is < 0 or > 128) throw Invalid(); writer.Write((uint)count);
            foreach (var item in (IEnumerable)value) Write(writer, type.GenericTypeArguments[0], item, false, depth + 1);
            return;
        }
        if (!Schema.TryGetValue(type, out var fields)) throw Invalid();
        foreach (var field in fields) Write(writer, field.Property.PropertyType, field.Property.GetValue(value), field.Optional, depth + 1);
    }

    private static object? Read(BinaryReader reader, Type type, bool optional, int depth)
    {
        if (depth > 48) throw Invalid();
        var underlying = Nullable.GetUnderlyingType(type);
        if (optional || underlying is not null)
        {
            Available(reader, 1); var tag = reader.ReadByte(); if (tag == 0) return null; if (tag != 1) throw Invalid();
            type = underlying ?? type;
        }
        if (type == typeof(bool)) { Available(reader, 1); return reader.ReadByte() switch { 0 => false, 1 => true, _ => throw Invalid() }; }
        if (type == typeof(int)) { Available(reader, 4); return reader.ReadInt32(); }
        if (type == typeof(long)) { Available(reader, 8); return reader.ReadInt64(); }
        if (type == typeof(Guid)) { Available(reader, 16); return new Guid(reader.ReadBytes(16)); }
        if (type == typeof(DateTimeOffset)) { Available(reader, 8); return new DateTimeOffset(reader.ReadInt64(), TimeSpan.Zero); }
        if (type == typeof(BigInteger))
        {
            var bytes = Blob(reader, 8193); if (bytes.Length == 0) throw Invalid(); var number = new BigInteger(bytes);
            if (!number.ToByteArray().AsSpan().SequenceEqual(bytes) || number.GetBitLength() > 65536 || number.Sign < 0 && (-number).GetBitLength() > 65536) throw Invalid();
            return number;
        }
        if (type == typeof(string)) return Utf8.GetString(Blob(reader, 65_536));
        if (type.IsEnum)
        {
            Available(reader, 4); var number = reader.ReadInt32(); if (!Enum.IsDefined(type, number)) throw Invalid(); return Enum.ToObject(type, number);
        }
        if (type == typeof(ProtectedDependencyFacts))
        {
            var order = (EntryOrderFacts)Read(reader, typeof(EntryOrderFacts), false, depth + 1)!;
            return ProtectedDependencyPersistenceCodec.Decode(Blob(reader, 65_536), order);
        }
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(EntryFacts<>))
        {
            Available(reader, 4); var count = reader.ReadUInt32(); if (count > 128) throw Invalid();
            var element = type.GenericTypeArguments[0]; var array = Array.CreateInstance(element, (int)count);
            for (var i = 0; i < count; i++) array.SetValue(Read(reader, element, false, depth + 1), i);
            return Activator.CreateInstance(type, new object[] { array });
        }
        if (!Schema.TryGetValue(type, out var fields)) throw Invalid();
        var values = fields.Select(f => type==typeof(RetentionObligationCertificate) && f.Property.Name==nameof(RetentionObligationCertificate.MemberId)
            ? Utf8.GetString(Blob(reader,256)) : Read(reader, f.Property.PropertyType, f.Optional, depth + 1)).ToArray();
        if (type == typeof(ValidatedEntryReceipt))
        {
            var receipt = ValidatedEntryReceipt.Create((ReservationIdentity)values[0]!, (Guid)values[1]!, (Guid)values[2]!,
                (Guid)values[3]!, (int)values[4]!, (DateTimeOffset)values[5]!, (EntryDeadlinePolicy)values[7]!);
            if (receipt.DeadlineUtc != (DateTimeOffset)values[6]!) throw Invalid(); return receipt;
        }
        if (type == typeof(CapacityProfile))
        {
            var profile = new CapacityProfile((string)values[0]!, (int)values[1]!, (int)values[2]!, (string)values[3]!, (string)values[4]!, (CapacityLimits)values[5]!);
            if (profile.Hash != (string)values[6]!) throw Invalid(); return profile;
        }
        var constructorCount = type == typeof(EntryLifecycleState) ? 13 : fields.Length;
        var constructor = type.GetConstructor(fields.Take(constructorCount).Select(f => f.Property.PropertyType).ToArray()) ?? throw Invalid();
        var instance = constructor.Invoke(values.Take(constructorCount).ToArray());
        if (instance is EntryLifecycleState state)
            return state with { UnusedObservations = (EntryFacts<EntryUnusedAttribution>)values[13]!, ValidatedUnusedHistory = (EntryFacts<EntryUnusedAttribution>)values[14]!, UnusedSupersessions = (EntryFacts<EntryUnusedSupersession>)values[15]! };
        return instance;
    }

    private static void Blob(BinaryWriter writer, byte[] bytes) { writer.Write((uint)bytes.Length); writer.Write(bytes); }
    private static byte[] Blob(BinaryReader reader, int maximum)
    {
        Available(reader, 4); var count = reader.ReadUInt32(); if (count > maximum) throw Invalid(); Available(reader, count); return reader.ReadBytes((int)count);
    }
    private static void Available(BinaryReader reader, long count) { if (count < 0 || count > reader.BaseStream.Length - reader.BaseStream.Position) throw Invalid(); }
    private static ArgumentException Invalid() => new("Invalid bounded retention carrier.");
    private sealed class BoundedBuffer(int maximum) : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count) { Check(count); base.Write(buffer, offset, count); }
        public override void Write(ReadOnlySpan<byte> buffer) { Check(buffer.Length); base.Write(buffer); }
        public override void WriteByte(byte value) { Check(1); base.WriteByte(value); }
        private void Check(int count) { if (count < 0 || Length + count > maximum) throw Invalid(); }
    }
}
