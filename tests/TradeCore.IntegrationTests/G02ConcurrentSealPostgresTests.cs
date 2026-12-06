using System.Data;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;

namespace TradeCore.IntegrationTests;

public sealed class G02ConcurrentSealPostgresTests
{
    [Theory]
    [InlineData(IsolationLevel.ReadCommitted, false)]
    [InlineData(IsolationLevel.ReadCommitted, true)]
    [InlineData(IsolationLevel.RepeatableRead, false)]
    [InlineData(IsolationLevel.RepeatableRead, true)]
    [InlineData(IsolationLevel.Serializable, false)]
    [InlineData(IsolationLevel.Serializable, true)]
    [InlineData(IsolationLevel.ReadUncommitted, false)]
    [InlineData(IsolationLevel.ReadUncommitted, true)]
    public async Task MemberInsertedBeforeSealVisibilityCannotCommitInAnotherTransaction(IsolationLevel isolation, bool beforeSeal)
    {
        await using var a = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture f;
        await using (var seed = await a.BeginTransactionAsync()) { f = await G02SchemaFixture.Seed(a, seed); await seed.CommitAsync(); }
        await using var b = await G02SchemaPostgresTests.OpenFixtureConnection();
        await using var ta = await a.BeginTransactionAsync(isolation); await using var tb = await b.BeginTransactionAsync(isolation);
        await SetOwner(a, ta); await SetOwner(b, tb); await f.InsertReceipt(a, ta);
        if (!beforeSeal) await f.InsertMembers(a, ta);
        await InsertSource(f, b, tb);
        if (beforeSeal) await f.InsertMembers(a, ta);
        await ta.CommitAsync();
        var error = await Assert.ThrowsAsync<PostgresException>(() => tb.CommitAsync());
        Assert.Contains(error.SqlState, new[] { "23514", "23503", "40001" });
        Assert.Equal(0L, await Count(f, "OperationSourceUses"));
        Assert.Equal(1L, await f.CountReceiptFromIndependentSession());
    }

    [Theory]
    [InlineData(IsolationLevel.ReadCommitted)]
    [InlineData(IsolationLevel.RepeatableRead)]
    [InlineData(IsolationLevel.Serializable)]
    [InlineData(IsolationLevel.ReadUncommitted)]
    public async Task SameTransactionCanInsertDeclaredSourceBeforeReceiptAndSeal(IsolationLevel isolation)
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection();
        await using var tx = await db.BeginTransactionAsync(isolation); var f = await G02SchemaFixture.Seed(db, tx);
        await InsertSource(f, db, tx); await f.InsertReceipt(db, tx); await f.InsertMembers(db, tx); await tx.CommitAsync();
        Assert.Equal(1L, await Count(f, "OperationSourceUses"));
    }

    [Theory]
    [InlineData(IsolationLevel.ReadCommitted)]
    [InlineData(IsolationLevel.RepeatableRead)]
    [InlineData(IsolationLevel.Serializable)]
    [InlineData(IsolationLevel.ReadUncommitted)]
    public async Task DependencyChildOfUncommittedSnapshotNeverBecomesALateMember(IsolationLevel isolation)
    {
        await using var a = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture f;
        await using (var seed = await a.BeginTransactionAsync()) { f = await G02SchemaFixture.Seed(a, seed); await seed.CommitAsync(); }
        await using var b = await G02SchemaPostgresTests.OpenFixtureConnection();
        await using var ta = await a.BeginTransactionAsync(isolation); await using var tb = await b.BeginTransactionAsync(isolation);
        await SetOwner(a, ta); await SetOwner(b, tb); await f.InsertReceipt(a, ta);
        var root = await G02DependencySchemaFixture.Insert(f, a, ta); await f.InsertMembers(a, ta);
        await using var insert = f.Command(b, tb, """
            INSERT INTO tc_finance."DependencyBuckets" ("UserId","AccountId","VenueAccountId","ReservationId","DependencyVersion","BucketId","DimensionCode","DomainId","UnitId","UnitVersion","Amount")
              VALUES (@u,@a,@v,@reservation,1,'\x61'::bytea,1,@domain,@unit,1,0)
            """); insert.Parameters.AddWithValue("reservation", root.Reservation); insert.Parameters.AddWithValue("domain", root.Domain); insert.Parameters.AddWithValue("unit", root.Unit);
        var pending = insert.ExecuteNonQueryAsync();
        await ObserveLock(b.ProcessID, pending); await ta.CommitAsync();
        PostgresException? rejection = null;
        try { await pending; await tb.CommitAsync(); }
        catch (PostgresException error) { rejection = error; }
        Assert.NotNull(rejection); Assert.Contains(rejection.SqlState, new[] { "23514", "23503", "40001" });
        await using var verify = await G02SchemaPostgresTests.OpenFixtureConnection(); await using var view = await verify.BeginTransactionAsync(); await SetOwner(verify, view);
        await using var count = f.Command(verify, view, "SELECT count(*) FROM tc_finance.\"DependencyBuckets\" WHERE \"ReservationId\"=@reservation"); count.Parameters.AddWithValue("reservation", root.Reservation);
        Assert.Equal(0L, await count.ExecuteScalarAsync());
    }

    private static async Task SetOwner(NpgsqlConnection db, NpgsqlTransaction tx)
    { await using var c = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, tx); await c.ExecuteNonQueryAsync(); }
    private static async Task InsertSource(G02SchemaFixture f, NpgsqlConnection db, NpgsqlTransaction tx)
    {
        await using var c = f.Command(db, tx, """
            INSERT INTO tc_finance."OperationSourceUses" ("UserId","AccountId","VenueAccountId","SourceNamespace","CanonicalSourceId","OperationId","OriginalRevision","OriginalEvidence")
              VALUES (@u,@a,@v,@name,@key,@op,@name,@bytes)
            """); await c.ExecuteNonQueryAsync();
    }
    private static async Task<long> Count(G02SchemaFixture f, string table)
    {
        if (table != "OperationSourceUses") throw new InvalidOperationException();
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); await using var tx = await db.BeginTransactionAsync(); await SetOwner(db, tx);
        await using var c = f.Command(db, tx, "SELECT count(*) FROM tc_finance.\"OperationSourceUses\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op"); return (long)(await c.ExecuteScalarAsync())!;
    }
    private static async Task ObserveLock(int pid, Task command)
    {
        await using var observer = await G02SchemaPostgresTests.OpenFixtureConnection(); var limit = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < limit && !command.IsCompleted)
        {
            await using var c = new NpgsqlCommand("SELECT wait_event_type='Lock' FROM pg_catalog.pg_stat_activity WHERE pid=@pid", observer); c.Parameters.AddWithValue("pid", pid);
            if (await c.ExecuteScalarAsync() is true) return;
            await Task.Delay(10);
        }
        if (!command.IsCompleted) Assert.Fail("Dependency child neither completed nor entered an independently observed parent wait.");
    }

    [Theory]
    [InlineData(IsolationLevel.ReadCommitted)]
    [InlineData(IsolationLevel.RepeatableRead)]
    [InlineData(IsolationLevel.Serializable)]
    [InlineData(IsolationLevel.ReadUncommitted)]
    public async Task DependencyObservationCannotCommitAfterAnInvisibleConcurrentSeal(IsolationLevel isolation)
    {
        await using var a = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture original; G02DependencySchemaFixture.Root root;
        await using (var seed = await a.BeginTransactionAsync())
        {
            original = await G02SchemaFixture.Seed(a, seed); await original.InsertReceipt(a, seed);
            root = await G02DependencySchemaFixture.Insert(original, a, seed); await original.InsertMembers(a, seed); await seed.CommitAsync();
        }
        var key = Guid.NewGuid().ToString("N"); var scope = new WriterOwnedScope(original.User, original.Account, original.Venue);
        var envelope = WriterEnvelopeCodec.Decode(original.Bytes, scope, new(WriterEnvelopeCodec.OperationWork));
        var encoded = WriterEnvelopeCodec.Encode(envelope with { IdempotencyKey = key }, new(WriterEnvelopeCodec.OperationWork));
        var f = original with { Operation = Guid.NewGuid(), Key = key, Bytes = encoded.Bytes.ToArray(), Digest = Convert.FromHexString(encoded.Digest) };
        await using var b = await G02SchemaPostgresTests.OpenFixtureConnection();
        await using var ta = await a.BeginTransactionAsync(isolation); await using var tb = await b.BeginTransactionAsync(isolation);
        await SetOwner(a, ta); await SetOwner(b, tb); await f.InsertReceipt(a, ta); await f.InsertMembers(a, ta);
        await using var member = f.Command(b, tb, """
            INSERT INTO tc_finance."DependencyObservations" ("UserId","AccountId","VenueAccountId","ReservationId","ObservationId","DependencyVersion","OperationId","Status","Reason","OriginalBytes")
              VALUES (@u,@a,@v,@reservation,@observation,1,@op,1,@name,@bytes)
            """); member.Parameters.AddWithValue("reservation", root.Reservation); var observation = Guid.NewGuid(); member.Parameters.AddWithValue("observation", observation);
        Assert.Equal(1, await member.ExecuteNonQueryAsync()); await ta.CommitAsync();
        var error = await Assert.ThrowsAsync<PostgresException>(() => tb.CommitAsync()); Assert.Contains(error.SqlState, new[] { "23514", "23503", "40001" });
        await using var verify = await G02SchemaPostgresTests.OpenFixtureConnection(); await using var view = await verify.BeginTransactionAsync(); await SetOwner(verify, view);
        await using var count = f.Command(verify, view, "SELECT count(*) FROM tc_finance.\"DependencyObservations\" WHERE \"ObservationId\"=@observation"); count.Parameters.AddWithValue("observation", observation); Assert.Equal(0L, await count.ExecuteScalarAsync());
    }
}
