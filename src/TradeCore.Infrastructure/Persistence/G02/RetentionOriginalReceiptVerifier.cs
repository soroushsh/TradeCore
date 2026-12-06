using System.Security.Cryptography;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

// Shared unchanged original-receipt validation. This pure verifier cannot read,
// stage, retry or commit; its caller determines provisional vs committed visibility.
internal static class RetentionOriginalReceiptVerifier
{
    internal static RetainStageResult.Replay Verify(JsonElement root,ReservationOwner owner,WriterEnvelope envelope,
        EntryLifecycleCommand command,byte[] bytes,byte[] commandBytes)
    {
        var result=Convert.FromBase64String(root.GetProperty("result").GetString()!);
        var sealBytes=Convert.FromBase64String(root.GetProperty("seal").GetString()!);
        var seal=RetentionRecordCodec.DecodeWriteSet(sealBytes);var stored=RetentionRecordCodec.DecodeResult(result);
        var before=RetentionRecordCodec.DecodeState(seal.BeforeState);var after=RetentionRecordCodec.DecodeState(seal.AfterState);
        var originalRoot=ProtectedDependencyPersistenceCodec.Decode(envelope.InnerPayload.AsSpan(),command.Order);
        var retained=ReservationAmounts.Zero;foreach(var node in originalRoot.Nodes)retained+=node.Retained;
        var expectedAfter=before with{Version=before.Version+1,Head=command.OperationId,
            ReconciliationRequired=before.ReconciliationRequired || stored.Outcome==2};
        if(seal.Owner!=owner || seal.OperationId!=command.OperationId || stored.OperationId!=command.OperationId ||
            root.GetProperty("operation").GetGuid()!=command.OperationId || !seal.Envelope.AsSpan().SequenceEqual(bytes) ||
            !seal.Command.AsSpan().SequenceEqual(commandBytes) || seal.Work!=stored.Work ||
            !seal.BeforeState.AsSpan().SequenceEqual(Convert.FromBase64String(root.GetProperty("before").GetString()!)) ||
            !seal.AfterState.AsSpan().SequenceEqual(Convert.FromBase64String(root.GetProperty("after").GetString()!)) ||
            seal.Work!=RetentionRecordCodec.DecodeWork(Convert.FromBase64String(root.GetProperty("work").GetString()!)) ||
            stored.LifecycleVersion!=after.Version || stored.LifecycleHead!=after.Head || before.Order!=command.Order || after.Order!=command.Order ||
            stored.DependencyVersion!=seal.BeforeAuthority.DependencyVersion || stored.DependencyHead!=seal.BeforeAuthority.DependencyHead ||
            stored.DependencyVersion!=originalRoot.Version || stored.DependencyHead!=originalRoot.Head || stored.Retained!=retained ||
            (command.Dependency!.Facts is null && stored.Outcome!=2) || (stored.Outcome==2)!=after.ReconciliationRequired ||
            before.Version!=command.ExpectedVersion || before.Head!=command.ExpectedHead ||
            !RetentionRecordCodec.EncodeState(expectedAfter).AsSpan().SequenceEqual(seal.AfterState) ||
            seal.BeforeAuthority.AccountVersion!=envelope.ExpectedVersions[0].Version ||
            seal.BeforeAuthority.ParentVersion!=envelope.ExpectedVersions[1].Version ||
            seal.BeforeAuthority.ReservationVersion!=envelope.ExpectedVersions[3].Version ||
            seal.BeforeAuthority.LifecycleVersion!=before.Version || seal.BeforeAuthority.LifecycleHead!=before.Head ||
            seal.AfterAuthority!=(seal.BeforeAuthority with{AccountVersion=seal.BeforeAuthority.AccountVersion+1,AccountHead=command.OperationId,
                LifecycleVersion=after.Version,LifecycleHead=after.Head}) ||
            !RetentionSnapshotMaterializer.Covers(stored.Work,envelope.Work.Cumulative) || stored.Work.StagePasses<1 || stored.Work.CommitPasses<1 ||
            stored.LifecycleHead!=command.OperationId || stored.LifecycleVersion!=command.ExpectedVersion+1 ||
            !Convert.FromHexString(root.GetProperty("sealDigest").GetString()!).AsSpan().SequenceEqual(SHA256.HashData(sealBytes)))throw Integrity();
        return new RetainStageResult.Replay(stored.OperationId,[..result]);
    }
    private static InvalidOperationException Integrity()=>new("Original retention financial evidence requires UNKNOWN reconciliation.");
}