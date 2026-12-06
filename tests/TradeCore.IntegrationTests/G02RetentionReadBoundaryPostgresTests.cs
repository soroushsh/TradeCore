using System.Reflection;
using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.IntegrationTests;

// Prospective SQL syntax/prefix/identity probes, not a financial writer acceptance.
// Before installation DDL is caller-transaction-local and always rolled back. After
// installation the same cases exercise the installed exact signatures without replacing them.
public sealed class G02RetentionReadBoundaryPostgresTests
{
    private static async Task<int> Inventory(NpgsqlConnection db, NpgsqlTransaction? tx = null)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT (CASE WHEN to_regprocedure('tc_finance.retention_key_v1(bytea,uuid,uuid,uuid)') IS NULL THEN 0 ELSE 1 END)
              +(CASE WHEN to_regprocedure('tc_finance.retention_authority_v1(uuid,uuid,uuid)') IS NULL THEN 0 ELSE 1 END)
              +(CASE WHEN to_regprocedure('tc_finance.load_retention_v1(uuid,uuid,uuid,uuid,bytea,bytea)') IS NULL THEN 0 ELSE 1 END)
            """, db, tx);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    internal static async Task Prepare(NpgsqlConnection db, NpgsqlTransaction tx, int before)
    {
        Assert.True(before is 0 or 3);
        await using (var role = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, tx)) await role.ExecuteNonQueryAsync();
        var installed=await Inventory(db,tx);
        if (installed == 3) return;
        Assert.Equal(before,installed);
        var binaryType = typeof(G02FinancialDbContext).Assembly.GetType("TradeCore.Infrastructure.Persistence.G02.G02RetentionBinarySql", throwOnError: true)!;
        var binary = (string)binaryType.GetField("Install", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
        var type = typeof(G02FinancialDbContext).Assembly.GetType("TradeCore.Infrastructure.Persistence.G02.G02RetentionWriterSql", throwOnError: true)!;
        var sql = binary + G02RetentionEnvelopeSql.Install + string.Concat(new[] { "ReadBoundary", "LockedSnapshot" }.Select(name =>
            (string)type.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!)) + G02RetentionStageSql.Install;
        await using var install = new NpgsqlCommand(sql, db, tx); await install.ExecuteNonQueryAsync();
        Assert.Equal(3, await Inventory(db, tx));
    }

    [Fact]
    public async Task CanonicalOwnedEnvelopePrefixExtractsItsExactKeyAndRollbackPreservesInventory()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); var before = await Inventory(db);
        await using (var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f = await G02SchemaFixture.Seed(db, tx); await Prepare(db, tx, before);
            var scope = new WriterOwnedScope(f.User, f.Account, f.Venue);
            var e = WriterEnvelopeCodec.Decode(f.Bytes, scope, new(WriterEnvelopeCodec.OperationWork));
            var bytes = WriterEnvelopeCodec.Encode(e with { Namespace = "g02.retain-protection.v1", IdempotencyKey = "α\0e\u0301" }, new(WriterEnvelopeCodec.OperationWork)).Bytes.ToArray();
            await using var cmd = new NpgsqlCommand("SELECT tc_finance.retention_key_v1(@bytes,@u,@a,@v)", db, tx);
            cmd.Parameters.AddWithValue("bytes", bytes); cmd.Parameters.AddWithValue("u", f.User);
            cmd.Parameters.AddWithValue("a", f.Account); cmd.Parameters.AddWithValue("v", f.Venue);
            Assert.Equal(Encoding.UTF8.GetBytes("α\0e\u0301"), await cmd.ExecuteScalarAsync());
            await tx.RollbackAsync();
        }
        await using var verify = await G02SchemaPostgresTests.OpenFixtureConnection(); Assert.Equal(before, await Inventory(verify));
    }

    [Fact]
    public async Task MigratorCannotBecomeAnApplicationWriterThroughSecurityDefinerOwnership()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); var before = await Inventory(db);
        await using (var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            await Prepare(db, tx, before);
            await using var cmd = new NpgsqlCommand("SELECT tc_finance.retention_authority_v1(@u,@a,@v)", db, tx);
            cmd.Parameters.AddWithValue("u", Guid.NewGuid()); cmd.Parameters.AddWithValue("a", Guid.NewGuid()); cmd.Parameters.AddWithValue("v", Guid.NewGuid());
            var error = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteScalarAsync()); Assert.Equal("TC004", error.SqlState);
            await tx.RollbackAsync();
        }
        await using var verify = await G02SchemaPostgresTests.OpenFixtureConnection(); Assert.Equal(before, await Inventory(verify));
    }

    [Theory]
    [InlineData(0,false)]
    [InlineData(1,false)]
    [InlineData(2,false)]
    [InlineData(3,false)]
    [InlineData(4,false)]
    [InlineData(0,true)]
    [InlineData(1,true)]
    [InlineData(2,true)]
    [InlineData(3,true)]
    [InlineData(4,true)]
    public async Task CaptureRejectsMissingScopeBeforeAuthorityLookup(int missing,bool empty)
    {
        await using var db=await G02SchemaPostgresTests.OpenFixtureConnection();var before=await Inventory(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            await Prepare(db,tx,before);
            await using var cmd=new NpgsqlCommand("SELECT tc_finance.capture_retention_v1(@u,@a,@v,@r,@o)",db,tx);
            var names=new[]{"u","a","v","r","o"};
            for(var i=0;i<names.Length;i++)cmd.Parameters.AddWithValue(names[i],NpgsqlDbType.Uuid,i==missing?(empty?(object)Guid.Empty:DBNull.Value):Guid.NewGuid());
            var error=await Assert.ThrowsAsync<PostgresException>(()=>cmd.ExecuteScalarAsync());Assert.Equal("TC001",error.SqlState);
            await tx.RollbackAsync();
        }
        await using var fresh=await G02SchemaPostgresTests.OpenFixtureConnection();Assert.Equal(before,await Inventory(fresh));
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("negative")]
    [InlineData("weighted-total")]
    [InlineData("truncated")]
    public async Task ServerWholeSetMatchesIndependentVectorAndRejectsInvalidWork(string variant)
    {
        using var json=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Fixtures","retention-companions-v1.json")));
        var expected=Convert.FromBase64String(json.RootElement.GetProperty("vectors").GetProperty("writeSet").GetProperty("base64").GetString()!);
        var set=RetentionRecordCodec.DecodeWriteSet(expected); var work=RetentionRecordCodec.EncodeWork(set.Work);
        if(variant=="negative") work[13]=255;
        if(variant=="weighted-total") {work=RetentionRecordCodec.EncodeWork(new());BinaryPrimitives.WriteInt64LittleEndian(work.AsSpan(6+6*8),25001);}
        if(variant=="truncated") work=work[..^1];
        await using var db=await G02SchemaPostgresTests.OpenFixtureConnection();var before=await Inventory(db);
        await using(var tx=await db.BeginTransactionAsync())
        {
            await Prepare(db,tx,before);
            await using var cmd=new NpgsqlCommand("SELECT tc_finance.retention_write_set_v1(@u,@a,@v,@op,@envelope,@command,@before,@after,@ba,@aa,@work)",db,tx);
            foreach(var (key,value) in new (string,object)[]{("u",set.Owner.UserId),("a",set.Owner.AccountId),("v",set.Owner.VenueAccountId),
                ("op",set.OperationId),("envelope",set.Envelope),("command",set.Command),("before",set.BeforeState),("after",set.AfterState),("work",work)})cmd.Parameters.AddWithValue(key,value);
            cmd.Parameters.AddWithValue("ba",NpgsqlDbType.Jsonb,AuthorityJson(set.BeforeAuthority));
            cmd.Parameters.AddWithValue("aa",NpgsqlDbType.Jsonb,AuthorityJson(set.AfterAuthority));
            if(variant=="valid")Assert.Equal(expected,(byte[])(await cmd.ExecuteScalarAsync())!);
            else {var error=await Assert.ThrowsAsync<PostgresException>(()=>cmd.ExecuteScalarAsync());Assert.Equal(variant=="truncated"?"TC001":"TC006",error.SqlState);}
            await tx.RollbackAsync();
        }
        await using var fresh=await G02SchemaPostgresTests.OpenFixtureConnection();Assert.Equal(before,await Inventory(fresh));
    }

    private static string AuthorityJson(RetentionRecordCodec.AuthorityTuple a)=>JsonSerializer.Serialize(new {
        recoveryVersion=a.RecoveryVersion.ToString(),authorizationVersion=a.AuthorizationVersion.ToString(),authorizationHead=a.AuthorizationHead,
        permissionRevision=a.PermissionRevision,accountVersion=a.AccountVersion.ToString(),accountHead=a.AccountHead,writerVersion=a.WriterAuthorityVersion.ToString(),
        lifecycleVersion=a.LifecycleVersion.ToString(),lifecycleHead=a.LifecycleHead,parentVersion=a.ParentVersion.ToString(),parentHead=a.ParentHead,
        reservationVersion=a.ReservationVersion.ToString(),reservationHead=a.ReservationHead,dependencyVersion=a.DependencyVersion,dependencyHead=a.DependencyHead});

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task TransactionScopeCanBeReenteredButCannotChangeAnyOwnedIdentity(int changedIdentity)
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); var before = await Inventory(db);
        await using (var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            await Prepare(db, tx, before);
            var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
            async Task Bind()
            {
                await using var cmd = new NpgsqlCommand("SELECT tc_finance.retention_scope_v1(@u,@a,@v,@r,@o)", db, tx);
                foreach (var (name,index) in new[] { ("u",0),("a",1),("v",2),("r",3),("o",4) }) cmd.Parameters.AddWithValue(name,ids[index]);
                await cmd.ExecuteNonQueryAsync();
            }
            await Bind(); await Bind();
            ids[changedIdentity]=Guid.NewGuid();
            var error=await Assert.ThrowsAsync<PostgresException>(Bind); Assert.Equal("TC001",error.SqlState);
            await tx.RollbackAsync();
        }
        await using var verify = await G02SchemaPostgresTests.OpenFixtureConnection(); Assert.Equal(before, await Inventory(verify));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ServerTemplateMatchesCanonicalSuccessorAndKeepsAllOtherFields(bool complex, bool held)
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "retention-companions-v1.json")));
        var state = RetentionRecordCodec.DecodeState(Convert.FromBase64String(json.RootElement.GetProperty("vectors").GetProperty("state").GetProperty("base64").GetString()!));
        if (complex)
        {
            var fill = Guid.NewGuid(); var evidence = Guid.NewGuid(); var time = state.Order.Receipt.ReceivedUtc.AddMinutes(1);
            var unused = new EntryUnusedAttribution(state.Order, evidence, Guid.NewGuid(), ReservationAmounts.Zero, ReservationAmounts.Zero);
            state = state with
            {
                Fills = new([new(state.Order, fill, 1, new(1), time, evidence)]),
                Attributions = new([new(state.Order, fill, new(1), Guid.NewGuid(), ReservationAmounts.Zero)]),
                CancellationEvidence = new([new(state.Order, Guid.NewGuid(), evidence, EntryCancellationKind.Final, 1, time, new(1), new(9), new([fill]))]),
                Unused = unused, Cancellation = EntryCancellationKind.Final, PermanentHold = true,
                UnusedObservations = new([unused]), ValidatedUnusedHistory = new([unused]), UnusedSupersessions = new([new(unused, evidence)])
            };
        }
        // Complex records above are representation fixtures, not a financial admission.
        var operation = Guid.NewGuid(); var expected = state with { Version = state.Version + 1, Head = operation, ReconciliationRequired = state.ReconciliationRequired || held };
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); var before = await Inventory(db);
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Prepare(db, tx, before);
            var wide = BigInteger.One << 4094;
            await using var cmd = new NpgsqlCommand("""
                SELECT tc_finance.retention_after_state_v1(@state,@version,@head,@op,@held),
                  tc_finance.retention_pack_integer_v1(@wide),tc_finance.retention_member_id_v1(@op,'outbox')
                """, db, tx);
            cmd.Parameters.AddWithValue("state", RetentionRecordCodec.EncodeState(state)); cmd.Parameters.AddWithValue("version", state.Version);
            cmd.Parameters.AddWithValue("head", state.Head); cmd.Parameters.AddWithValue("op", operation); cmd.Parameters.AddWithValue("held", held); cmd.Parameters.AddWithValue("wide", wide);
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync()); Assert.Equal(RetentionRecordCodec.EncodeState(expected), reader.GetFieldValue<byte[]>(0));
                var raw = wide.ToByteArray(); var packed = new byte[4 + raw.Length]; BinaryPrimitives.WriteUInt32LittleEndian(packed, (uint)raw.Length); raw.CopyTo(packed, 4);
                Assert.Equal(packed, reader.GetFieldValue<byte[]>(1));
                var network = new byte[16]; operation.TryWriteBytes(network, bigEndian: true, out _);
                var digest = SHA256.HashData([.. Encoding.UTF8.GetBytes("TradeCore.RetainMember.v1\0"), .. network, .. "outbox"u8]);
                digest[6] = (byte)((digest[6] & 15) | 128); digest[8] = (byte)((digest[8] & 63) | 128);
                Assert.Equal(new Guid(digest.AsSpan(0, 16), bigEndian: true), reader.GetGuid(2));
            }
            await tx.RollbackAsync();
        }
        await using var verify = await G02SchemaPostgresTests.OpenFixtureConnection(); Assert.Equal(before, await Inventory(verify));
    }
}
