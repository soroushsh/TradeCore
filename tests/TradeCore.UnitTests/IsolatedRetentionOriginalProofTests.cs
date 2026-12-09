using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

// Permitted positive canonical DATA checks only. The prohibited malformed-seal
// scenario is neither reproduced nor claimed experimentally verified here.
public sealed class IsolatedRetentionOriginalProofTests
{
    [Theory]
    [InlineData(true,1,false,2)]
    [InlineData(true,8,true,2)]
    [InlineData(true,8,true,4)]
    [InlineData(false,1,false,2)]
    [InlineData(false,8,true,2)]
    [InlineData(false,8,true,4)]
    public void CompleteValidOriginalMatchesImmutableDecisionAtEveryHistoryBoundary(bool admin,int ordinary,bool safety,int statusValue)
    {
        var status=(RetentionAttemptStatus)statusValue;
        var (original,current,root,history)=Fixture(ordinary,safety,status);
        var before=history.Facts.Select(f=>f.Evidence.ToArray()).ToArray();
        var proof=IsolatedRetentionOriginalProof.AssessProjectionData(root.ToJsonString(),current,original,history,
            new(WriterEnvelopeCodec.OperationWork),admin);
        Assert.Equal(original.Context.OriginalOperationId,proof.OperationId);
        Assert.Equal(Convert.FromBase64String(root["result"]!.GetValue<string>()),proof.Result.ToArray());
        Assert.Equal(status,history.Status);Assert.True(history.Held);
        Assert.Equal(before,history.Facts.Select(f=>f.Evidence.ToArray()).ToArray());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DifferentCurrentPrincipalCannotUsePositiveData(bool admin)
    {
        var (original,current,root,history)=Fixture(1,false,RetentionAttemptStatus.Committed);
        Assert.Throws<InvalidOperationException>(()=>IsolatedRetentionOriginalProof.AssessProjectionData(root.ToJsonString(),
            current with { Principal=Guid.NewGuid() },original,history,new(WriterEnvelopeCodec.OperationWork),admin));
    }

    private static (RetentionAttemptStart,TrustedRetentionResolutionIdentity,JsonObject,RetentionAdminHistoryData) Fixture(int ordinary,bool safety,RetentionAttemptStatus status)
    {
        var original=RetentionAttemptProtocolTests.Start();
        // Reuse the existing positive original-proof fixture, without changing
        // its accepted test source or constructing a second validation algorithm.
        var factory=typeof(RetentionAdminApplicationEvidenceTests).GetMethod("Projection",BindingFlags.Static|BindingFlags.NonPublic)!;
        var root=(JsonObject)factory.Invoke(null,[original])!;
        var authority=root["authority"]!;
        var current=new TrustedRetentionResolutionIdentity(original.Context.Owner,authority["principal"]!.GetValue<Guid>(),
            authority["deployment"]!.GetValue<Guid>(),authority["writer"]!.GetValue<Guid>());
        var decision=root["decision"]!.GetValue<Guid>();
        var candidate=RetentionAdminApplicationEvidence.AssessProjectionData(root.ToJsonString(),current,original,
            RetentionAdminCommittedIntentData.CreateData(original,decision,RetentionAttemptStatus.Committed),new(WriterEnvelopeCodec.OperationWork));
        var facts=new List<RetentionAdminHistoryData.FactInput>{new(0,RetentionAttemptFactKind.Start,original.Encode())};
        for(var i=1;i<=ordinary;i++)facts.Add(new(i,RetentionAttemptFactKind.Uncertain,
            RetentionOutcomeEvidence.Uncertain(original,Guid.NewGuid(),RetentionUncertainty.Restart).Encode()));
        if(safety)facts.Add(new(9,RetentionAttemptFactKind.Exhausted,[.."TAEX1\0"u8,..SHA256.HashData(original.Encode()),..Guid.NewGuid().ToByteArray(bigEndian:true),..new byte[32]]));
        facts.Add(new(10,RetentionAttemptFactKind.OperatorDecision,candidate.EncodeCandidateAuditData()));
        return(original,current,root,RetentionAdminHistoryData.CaptureData(original,status,true,facts.ToArray()));
    }
}
