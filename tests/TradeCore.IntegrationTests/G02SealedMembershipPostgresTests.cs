using Npgsql;

namespace TradeCore.IntegrationTests;

public sealed class G02SealedMembershipPostgresTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task MissingAuditOrOutboxRollsBackReceiptAndAllFixtureRows(bool audit, bool outbox)
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection();
        G02SchemaFixture f;
        await using (var tx = await db.BeginTransactionAsync())
        {
            f = await G02SchemaFixture.Seed(db, tx); await f.InsertReceipt(db, tx); await f.InsertMembers(db, tx, audit, outbox);
            var error = await Assert.ThrowsAsync<PostgresException>(() => tx.CommitAsync());
            Assert.Equal("23514", error.SqlState);
        }
        Assert.Equal(0L, await f.CountReceiptFromIndependentSession());
    }

    [Fact]
    public async Task MissingSealCannotCommitReceipt()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture f;
        await using (var tx = await db.BeginTransactionAsync())
        {
            f = await G02SchemaFixture.Seed(db, tx); await f.InsertReceipt(db, tx);
            var error = await Assert.ThrowsAsync<PostgresException>(() => tx.CommitAsync()); Assert.Equal("23503", error.SqlState);
        }
        Assert.Equal(0L, await f.CountReceiptFromIndependentSession());
    }

    [Fact]
    public async Task CompleteSchemaFixtureCommitsOnceAndCannotGainLateOutboxMembers()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture f;
        await using (var tx = await db.BeginTransactionAsync())
        { f = await G02SchemaFixture.Seed(db, tx); await f.InsertReceipt(db, tx); await f.InsertMembers(db, tx); await tx.CommitAsync(); }
        Assert.Equal(1L, await f.CountReceiptFromIndependentSession());
        await using var late = await db.BeginTransactionAsync();
        await using (var role = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, late)) await role.ExecuteNonQueryAsync();
        await using var cmd = f.Command(db, late, """
            INSERT INTO tc_finance."FinancialOutbox" ("UserId","AccountId","VenueAccountId","MessageId","OperationId","EventKind","EventOrdinal","Payload")
              VALUES (@u,@a,@v,@message,@op,1,1,'\x01'::bytea)
            """); cmd.Parameters.AddWithValue("message", Guid.NewGuid());
        var error = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync()); Assert.Equal("23514", error.SqlState);
        await late.RollbackAsync(); Assert.Equal(1L, await f.CountReceiptFromIndependentSession());
    }

    [Fact]
    public async Task OwnedBindingRejectsAnExistingAccountUnderAForeignUser()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); await using var tx = await db.BeginTransactionAsync();
        var f = await G02SchemaFixture.Seed(db, tx);
        await using var cmd = f.Command(db, tx, "INSERT INTO tc_finance.\"OwnedVenueBindings\" (\"UserId\",\"AccountId\",\"VenueAccountId\") VALUES (@foreign,@a,@v)");
        cmd.Parameters.AddWithValue("foreign", Guid.NewGuid());
        var error = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync()); Assert.Equal("23503", error.SqlState); await tx.RollbackAsync();
    }

    [Fact]
    public async Task ImmutableProfileRejectsEvenAnOwnerUpdate()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); await using var tx = await db.BeginTransactionAsync();
        var f = await G02SchemaFixture.Seed(db, tx);
        await using var cmd = f.Command(db, tx, "UPDATE tc_finance.\"CapacityProfileHistory\" SET \"CanonicalBytes\"='\x02'::bytea WHERE \"ProfileId\"=@p");
        var error = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync()); Assert.Equal("23514", error.SqlState); await tx.RollbackAsync();
    }

    [Fact]
    public async Task CompetingOriginalKeysHaveOneDatabaseWinnerAndNoAutomaticRetry()
    {
        await using var first = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture f;
        await using (var seed = await first.BeginTransactionAsync()) { f = await G02SchemaFixture.Seed(first, seed); await seed.CommitAsync(); }
        await using var second = await G02SchemaPostgresTests.OpenFixtureConnection();
        await using var tx1 = await first.BeginTransactionAsync(); await using var tx2 = await second.BeginTransactionAsync();
        foreach (var pair in new[] { (first, tx1), (second, tx2) })
        { await using var role = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", pair.Item1, pair.Item2); await role.ExecuteNonQueryAsync(); }
        await f.InsertReceipt(first, tx1); await f.InsertMembers(first, tx1);
        var competing = f.InsertReceipt(second, tx2, Guid.NewGuid());
        await using var observer = await G02SchemaPostgresTests.OpenFixtureConnection();
        var observedLock = false; var limit = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < limit && !competing.IsCompleted)
        {
            await using var check = new NpgsqlCommand("SELECT wait_event_type='Lock' FROM pg_catalog.pg_stat_activity WHERE pid=@pid", observer);
            check.Parameters.AddWithValue("pid", second.ProcessID);
            if (await check.ExecuteScalarAsync() is true) { observedLock = true; break; }
            await Task.Delay(10);
        }
        Assert.True(observedLock, "Competing unique-key insert was not independently observed waiting on a database lock.");
        await tx1.CommitAsync();
        var error = await Assert.ThrowsAsync<PostgresException>(() => competing); Assert.Equal("23505", error.SqlState);
        await tx2.RollbackAsync(); Assert.Equal(1L, await f.CountReceiptFromIndependentSession());
    }
}
