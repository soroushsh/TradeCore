using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Bounded representation binding for immutable lifecycle history. This does
/// not authenticate a JSON response, validate a financial plan, or replace original
/// ValidateCallerHistory. The host must separately verify seals and current authority.</summary>
public static class RetentionHistoryCodec
{
    // Supplied by the host from the corresponding original immutable snapshot/receipt
    // provenance, including Hold with missing command Facts. This record itself does
    // not authenticate that provenance; the locked materializer must verify its source.
    public sealed record DependencyIdentity(long Version, Guid Head);
    public sealed record Entry(byte[] Command, byte[] BeforeState, byte[] AfterState, byte[] Work, byte[] Result,
        DependencyIdentity OriginalDependency);

    public static EntryFacts<EntryLifecycleReceipt> Decode(IReadOnlyList<Entry> entries,
        EntryLifecycleState current, ReservationAmounts remaining)
        => DecodeCore(entries, current, remaining, null);

    // The host authenticates the original TBOOT1 initialization separately. It is
    // a real pure initial plan, not an invented dependency operation at version zero.
    public static EntryFacts<EntryLifecycleReceipt> DecodeWithOriginal(IReadOnlyList<Entry> entries,
        EntryLifecycleState current, ReservationAmounts remaining, EntryLifecycleReceipt original)
        => DecodeCore(entries, current, remaining, original ?? throw Invalid());

    private static EntryFacts<EntryLifecycleReceipt> DecodeCore(IReadOnlyList<Entry> entries,
        EntryLifecycleState current, ReservationAmounts remaining, EntryLifecycleReceipt? original)
    {
        ArgumentNullException.ThrowIfNull(entries); ArgumentNullException.ThrowIfNull(current); ArgumentNullException.ThrowIfNull(remaining);
        if (entries.Count > ProtectedDependencyBounds.Records-(original is null?0:1) || (original is null && entries.Count==0)) throw Invalid();
        if (original is not null && (original.Next.Version!=1 || original.Request.ExpectedVersion!=0 ||
            original.Request.ExpectedHead!=Guid.Empty || original.Next.Head!=original.Request.OperationId ||
            original.Next.Order!=current.Order || original.Outcome!=EntryLifecycleStatus.Staged)) throw Invalid();
        var captured=new Entry[entries.Count]; long total=0;
        for(var i=0;i<captured.Length;i++)
        {
            var e=entries[i]??throw Invalid();
            var anchor=e.OriginalDependency??throw Invalid();
            if(anchor.Version<=0 || anchor.Head==Guid.Empty)throw Invalid();
            captured[i]=new(Copy(e.Command,65536),Copy(e.BeforeState,RetentionRecordCodec.MaximumStateBytes),
                Copy(e.AfterState,RetentionRecordCodec.MaximumStateBytes),Copy(e.Work,86),Copy(e.Result,65536),anchor);
        }
        var offset=original is null?0:1;
        var receipts=new EntryLifecycleReceipt[captured.Length+offset];
        byte[]? previous=original is null?null:RetentionRecordCodec.EncodeState(original.Next);
        var currentBytes=RetentionRecordCodec.EncodeState(current);var operations=new HashSet<Guid>();
        if(original is not null)
        {
            operations.Add(original.Request.OperationId);
            if(captured.Length==0)
            {
                if(!previous!.AsSpan().SequenceEqual(currentBytes))throw Invalid();
                original=original with{Next=current};
            }
            receipts[0]=original;
        }
        for(var i=0;i<captured.Length;i++)
        {
            var e=captured[i];var command=RetentionRecordCodec.DecodeCommand(e.Command);
            var before=RetentionRecordCodec.DecodeState(e.BeforeState);var after=RetentionRecordCodec.DecodeState(e.AfterState);
            var work=RetentionRecordCodec.DecodeWork(e.Work);var result=RetentionRecordCodec.DecodeResult(e.Result);
            if(result.DependencyVersion!=e.OriginalDependency.Version || result.DependencyHead!=e.OriginalDependency.Head ||
                (command.Dependency?.Facts is { } facts && (facts.Version!=e.OriginalDependency.Version || facts.Head!=e.OriginalDependency.Head)) ||
                (command.Dependency is { Facts:null } && result.Outcome!=2))throw Invalid();
            if(command.OperationId==Guid.Empty || !operations.Add(command.OperationId) ||
                command.Order!=current.Order || before.Order!=current.Order || after.Order!=current.Order ||
                command.ConsumeOperationId==Guid.Empty || command.ReleaseOperationId==Guid.Empty ||
                new[]{command.OperationId,command.ConsumeOperationId,command.ReleaseOperationId,current.Order.Receipt.OriginOperationId}.Distinct().Count()!=4 ||
                before.Version!=i+offset || command.ExpectedVersion!=before.Version || command.ExpectedHead!=before.Head ||
                after.Version!=before.Version+BigInteger.One || after.Head!=command.OperationId ||
                (i==0 && original is null ? before.Head!=Guid.Empty : previous is null || !e.BeforeState.AsSpan().SequenceEqual(previous)) ||
                result.OperationId!=command.OperationId || result.LifecycleVersion!=after.Version || result.LifecycleHead!=after.Head ||
                result.Retained!=remaining || result.Work!=work || (result.Outcome==2)!=after.ReconciliationRequired)
                throw Invalid();
            // The original caller-history verifier deliberately uses ReferenceEquals for
            // its final state. Reuse that object only after complete canonical byte equality.
            if(i==captured.Length-1)
            {
                if(!e.AfterState.AsSpan().SequenceEqual(currentBytes))throw Invalid();
                after=current;
            }
            receipts[i+offset]=new(command,after,result.Outcome==2?EntryLifecycleStatus.Held:EntryLifecycleStatus.Staged);
            previous=e.AfterState;
        }
        return new(receipts);

        byte[] Copy(byte[]? value,int maximum)
        {
            if(value is null || value.Length<1 || value.Length>maximum || (total+=value.Length)>RetentionRecordCodec.MaximumStateBytes)throw Invalid();
            return value.ToArray();
        }
    }
    private static ArgumentException Invalid()=>new("Invalid bounded lifecycle history carrier.");
}
