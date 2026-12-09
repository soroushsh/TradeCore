using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

// Offline source/layout checks only. These do not execute SQL, establish a prior
// commit, authenticate an operator or prove PostgreSQL trigger/lock semantics.
public sealed class RetentionAdminDeferredGuardSqlTests
{
    [Fact]
    public void DefinitionFactoryRetainsOriginalAbortAndOrdinaryPriorReceiptPredicates()
    {
        var source = G02RetentionAdminDeferredGuardSql.Completion;
        Assert.StartsWith("CREATE OR REPLACE FUNCTION tc_finance.retention_attempt_completion_guard_v1()", source);
        var original = G02RetentionAttemptGuardSql.Install.Replace("\r\n", "\n");
        var abort = original[original.IndexOf("IF c.\"Status\"=3 AND", StringComparison.Ordinal)..
            original.IndexOf("RETURN NULL;\nEND $$;", original.IndexOf("IF c.\"Status\"=3 AND", StringComparison.Ordinal), StringComparison.Ordinal)];
        Assert.Contains(abort, source);
        Assert.Contains("IF decision_count=0 AND c.\"Status\" IN (2,3) AND NOT EXISTS", source);
        Assert.Contains("IF decision_count=0 AND c.\"Status\"=2 AND NOT EXISTS", source);
        Assert.Contains("s.\"CreatingTransaction\"<>pg_current_xact_id()::text::bigint", source);
        Assert.Contains("substring(f.\"Evidence\" FROM 151)=r.\"ResultBytes\"", source);
    }

    [Fact]
    public void NoMutationGrantOrSlotOpeningIsRenderedAndOriginalImmediateGuardsStayClosed()
    {
        var sql = G02RetentionAdminDeferredGuardSql.Definitions;
        Assert.DoesNotMatch(@"(?im)^\s*(GRANT|INSERT\s+INTO|UPDATE\s+tc_finance|DELETE\s+FROM|ALTER|DROP|TRUNCATE)\b", sql);
        Assert.DoesNotContain("SET ROLE", sql);
        Assert.DoesNotContain("set_config", sql);
        Assert.DoesNotContain("current_setting", sql);
        Assert.Equal(6, Regex.Matches(sql, @"CREATE (?:OR REPLACE )?FUNCTION ").Count);
        Assert.Equal(6, Regex.Matches(sql, @"REVOKE ALL ON FUNCTION .* FROM PUBLIC;").Count);
        Assert.Equal(6, Regex.Matches(sql, @"SET search_path=pg_catalog,pg_temp").Count);
        Assert.Contains("operator resolution boundary not enabled", G02RetentionAttemptGuardSql.Install);
        Assert.Contains("OLD.\"Status\"=1 AND NEW.\"Status\" IN (2,3)", G02RetentionAttemptGuardSql.Install);
        Assert.DoesNotContain("retention_control_identity_guard_v1", sql);
        Assert.DoesNotContain("retention_fact_shape_guard_v1", sql);
        Console.WriteLine("A4_SQL_BASE64:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(sql.Replace("\r\n", "\n"))));
    }

    [Fact]
    public void TwoDistinctDeferredEventsRequireFinalCommittedAndSameInsertedAuditImage()
    {
        var sql = G02RetentionAdminDeferredGuardSql.EventGuards;
        Assert.Contains("OLD.\"Status\"=4 AND NEW.\"Status\"=2", sql);
        Assert.Contains("NEW.\"OperationId\",NULL)", sql);
        Assert.Contains("NEW.\"OperationId\",NEW.\"Evidence\")", sql);
        Assert.Contains("NEW.\"FactOrdinal\"=10 AND EXISTS", sql);
        Assert.Contains("c.\"Namespace\"=convert_to('g02.retain-protection.v1','UTF8')", sql);
        Assert.Equal(2, Regex.Matches(sql, "DEFERRABLE INITIALLY DEFERRED").Count);
        Assert.Contains("AFTER UPDATE ON tc_finance.\"OperationControls\"", sql);
        Assert.Contains("AFTER INSERT ON tc_finance.\"OperationAttemptFacts\"", sql);
        var check = G02RetentionAdminDeferredGuardSql.RequireCommitted;
        Assert.Contains("c.\"Status\"<>2", check);
        Assert.Contains("decision.\"Evidence\" IS DISTINCT FROM expected_audit", check);
        Assert.Contains("AND h.\"Held\" FOR UPDATE", check);
        Assert.Contains("s.\"CreatingTransaction\"<>pg_current_xact_id()::text::bigint", check);
    }

    [Theory]
    [InlineData(1, 0, 0, 2)]
    [InlineData(1, 0, 1, 3)]
    [InlineData(1, 1, 1, 4)]
    [InlineData(8, 0, 1, 10)]
    [InlineData(8, 1, 1, 11)]
    public void DenseOrdinaryAndIndependentReservedSlotsUseCodecDerivedCountAndByteCeilings(int ordinary, int safety, int decision, int total)
    {
        Assert.Equal(total, 1 + ordinary + safety + decision);
        Assert.Equal(737575, RetentionAttemptStart.MaximumBytes + 8 * RetentionOutcomeRecordCodec.MaximumBytes + 86 + RetentionOperatorDecisionRecord.MaximumBytes);
        Assert.Equal(671830, RetentionAttemptStart.MaximumBytes + 8 * RetentionOutcomeRecordCodec.MaximumBytes + 86);
        var sql = G02RetentionAdminDeferredGuardSql.Completion;
        Assert.Contains("total<>1+ordinary_count+safety_count+decision_count", sql);
        Assert.Contains("coalesce(normal_last,0)<>ordinary_count", sql);
        Assert.Contains("total>CASE WHEN decision_count=1 THEN 11 ELSE 10 END", sql);
        Assert.Contains("bytes>CASE WHEN decision_count=1 THEN 737575 ELSE 671830 END", sql);
        Assert.Contains("ordinary_count NOT BETWEEN 0 AND 8", sql);
        Assert.DoesNotContain("total=last_ordinal+1", sql);
    }

    [Fact]
    public void InvalidatedAuditRetainsGrammarAndHoldWithoutRequiringFreshPositiveProof()
    {
        var sql = G02RetentionAdminDeferredGuardSql.Completion;
        var grammar = sql.IndexOf("PERFORM tc_finance.retention_admin_audit_proof_v1", StringComparison.Ordinal);
        var currentProof = sql.IndexOf("IF c.\"Status\"=2 THEN", StringComparison.Ordinal);
        Assert.True(grammar > 0 && currentProof > grammar);
        Assert.Contains("O requires bounded ordinary history and T-or-U/Held", sql);
        Assert.Contains("owned original and O required even after invalidation", sql);
        Assert.Contains("h.\"Status\"=4 OR EXISTS", sql);
        Assert.Contains("o.\"FactOrdinal\"=10", sql);
        Assert.Contains("c.\"Status\"=1 AND total<>1", sql);
        Assert.Contains("safety_count=1 AND decision_count=0 AND c.\"Status\"<>4", sql);
    }

    [Fact]
    public void FrozenHistoryAndIdentityCollisionsCoverOrdinarySafetyAndDecisionIds()
    {
        var sql = G02RetentionAdminDeferredGuardSql.FreezeGuards;
        Assert.Contains("O plus UNKNOWN can never restore Committed", sql);
        Assert.Contains("ordinary history freezes at O", sql);
        Assert.Contains("NEW.\"FactOrdinal\" BETWEEN 1 AND 8 AND EXISTS", sql);
        Assert.Contains("f.\"FactOrdinal\" BETWEEN 1 AND 10", sql);
        Assert.Contains("WHEN NEW.\"FactOrdinal\"=9 THEN 39 ELSE 87", sql);
        Assert.Contains("WHEN f.\"FactOrdinal\"=9 THEN 39 ELSE 87", sql);
        // A BEFORE UPDATE already owns its row; acquiring account here would
        // invert lock order. Only the fact branch acquires those two locks.
        var branch = sql.IndexOf("ELSE\n", sql.IndexOf("IF TG_TABLE_NAME", StringComparison.Ordinal), StringComparison.Ordinal);
        var accountLock = sql.IndexOf("PERFORM 1 FROM tc_finance.\"AccountAuthorityHeads\"", StringComparison.Ordinal);
        var controlLock = sql.IndexOf("FOR UPDATE;", accountLock + 1, StringComparison.Ordinal);
        Assert.True(branch < accountLock && accountLock < controlLock);
        Assert.DoesNotContain("FOR UPDATE", sql[..branch]);
    }

    [Fact]
    public void CommittedPredicateLocksAccountBeforeControlAndRejectsPriorPositiveContradictions()
    {
        var sql = G02RetentionAdminDeferredGuardSql.RequireCommitted;
        Assert.True(sql.IndexOf("AccountAuthorityHeads", StringComparison.Ordinal) < sql.IndexOf("SELECT * INTO c", StringComparison.Ordinal));
        Assert.Contains("f.\"Kind\"=4 OR", sql);
        Assert.Contains("substring(f.\"Evidence\" FROM 151) IS DISTINCT FROM substring(proof FROM 151)", sql);
        Assert.Contains("r.\"Namespace\"=c.\"Namespace\" AND r.\"OriginalKey\"=c.\"OriginalKey\" AND r.\"CanonicalBytes\"=c.\"CanonicalBytes\"", sql);
        Assert.Contains("r.\"ResultBytes\"=substring(proof FROM 151)", sql);
        Assert.DoesNotContain("ON CONFLICT", sql);
    }

    [Fact]
    public void AuditSqlOffsetsAndLengthEquationsMatchUnchangedCanonicalCodecs()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var observationId = Guid.Parse("83ccae8f-a0da-4a6d-955a-f96fa09a8831");
        var command = RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var result = RetentionRecordCodec.EncodeResult(new(original.Context.OriginalOperationId,1,command.ExpectedVersion+1,
            original.Context.OriginalOperationId,original.Context.Expected.DependencyVersion,original.Context.Expected.DependencyHead,
            TradeCore.Application.FinancialArithmetic.Reservations.ReservationAmounts.Zero,
            original.Work + new TradeCore.Application.FinancialArithmetic.Reservations.ProtectedDependencyWork(StagePasses:1,CommitPasses:1)));
        var proof = RetentionOutcomeRecordCodec.Encode(original,new(observationId,RetentionAttemptFactKind.VerifiedReceipt,
            RetentionAttemptObservation.OriginalCommittedReceipt,RetentionUncertainty.None,[..result]));
        const string actor = "tradecore_financial_test_operator";
        var audit = RetentionOperatorDecisionRecord.CreateData(original,observationId,actor,RetentionAttemptStatus.Committed,proof).Encode();
        var actorSize = BinaryPrimitives.ReadUInt32LittleEndian(audit.AsSpan(138,4));
        var proofSize = BinaryPrimitives.ReadUInt32LittleEndian(audit.AsSpan(142+(int)actorSize,4));
        Assert.Equal(Encoding.UTF8.GetBytes(actor),audit.AsSpan(142,(int)actorSize).ToArray());
        Assert.Equal(SHA256.HashData(original.Encode()),audit.AsSpan(106,32).ToArray());
        Assert.Equal(proof,audit.AsSpan(146+(int)actorSize,(int)proofSize).ToArray());
        Assert.Equal(audit.AsSpan(6,80).ToArray(),proof.AsSpan(6,80).ToArray());
        Assert.Equal(result,proof[150..]);
        Assert.Equal(audit.Length,146+(int)actorSize+(int)proofSize);
        Assert.Equal(2u,BinaryPrimitives.ReadUInt32LittleEndian(audit.AsSpan(102,4)));
        var sql = G02RetentionAdminDeferredGuardSql.AuditProof;
        Assert.Contains("attempt_u32_v1(b,138)",sql);
        Assert.Contains("attempt_u32_v1(b,(142+actor_size)::integer)",sql);
        Assert.Contains("146+actor_size+proof_size<>size",sql);
        Assert.Contains("substring(b FROM (147+actor_size)::integer",sql);
        Assert.Contains("substring(b FROM 107 FOR 32)<>sha256(original_start)",sql);
        Assert.Contains("substring(proof FROM 115 FOR 32)<>sha256(original_start)",sql);
        Assert.Contains("attempt_u32_v1(proof,146)<>proof_size-150",sql);
    }

    [Fact]
    public void BoundsAndNullsPrecedeAllVariableOffsetReadsAndNoDecodedActorMeansAuthentication()
    {
        var sql = G02RetentionAdminDeferredGuardSql.AuditProof;
        Assert.DoesNotContain("STRICT",sql);
        Assert.Contains("original_start IS NULL OR b IS NULL",sql);
        Assert.Contains("size NOT BETWEEN 297 AND 65745",sql);
        Assert.Contains("actor_size NOT BETWEEN 1 AND 63",sql);
        Assert.Contains("proof_size NOT BETWEEN 151 AND 65536",sql);
        Assert.True(sql.IndexOf("146+actor_size>size",StringComparison.Ordinal) < sql.IndexOf("attempt_u32_v1(b,(142+actor_size)",StringComparison.Ordinal));
        Assert.True(sql.IndexOf("146+actor_size+proof_size<>size",StringComparison.Ordinal) < sql.IndexOf("proof:=substring",StringComparison.Ordinal));
        Assert.DoesNotContain("session_user",sql);
        Assert.DoesNotContain("authority",sql);
        Assert.Contains("attempt_u32_v1(b,102)<>2",sql);
        Assert.Contains("attempt_u32_v1(proof,102)<>3",sql);
    }
}
