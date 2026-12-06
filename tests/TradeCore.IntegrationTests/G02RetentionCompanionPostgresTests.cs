using System.Text;
using Npgsql;

namespace TradeCore.IntegrationTests;

// Relational-only zero-cash fixtures. Prefix-only byte arrays below are deliberately
// not claimed to be valid lifecycle/command financial authority or a runtime writer.
public sealed class G02RetentionCompanionPostgresTests
{
    [Fact]
    public async Task CompanionConstraintsAndRuntimeDenialAreActuallyInstalled()
    {
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var cmd = new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
              WHERE n.nspname='tc_finance' AND c.relname IN ('ServiceAccountBindings','EntryLifecycleHeads','RetainOperationEvidence')
                AND c.relkind='r' AND pg_catalog.pg_get_userbyid(c.relowner)='tradecore_paper_ledger_owner'
                AND NOT pg_catalog.has_table_privilege(current_user,c.oid,'INSERT,UPDATE,DELETE,TRUNCATE,TRIGGER,REFERENCES')),
              (SELECT count(*) FROM pg_catalog.pg_constraint c JOIN pg_catalog.pg_class t ON t.oid=c.conrelid
                JOIN pg_catalog.pg_namespace n ON n.oid=t.relnamespace WHERE n.nspname='tc_finance'
                AND t.relname='RetainOperationEvidence' AND c.conname IN ('FK_T45_1','FK_T45_2')
                AND c.convalidated AND c.condeferrable AND c.condeferred),
              (SELECT count(*) FROM pg_catalog.pg_trigger t JOIN pg_catalog.pg_class c ON c.oid=t.tgrelid
                JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='tc_finance'
                AND c.relname='RetainOperationEvidence' AND NOT t.tgisinternal AND t.tgenabled='O')
            """, db);
        await using var reader = await cmd.ExecuteReaderAsync(); Assert.True(await reader.ReadAsync());
        Assert.Equal(3L, reader.GetInt64(0)); Assert.Equal(2L, reader.GetInt64(1)); Assert.Equal(3L, reader.GetInt64(2));
    }

    [Fact]
    public async Task SameTransactionEvidenceCommitsAndLaterMutationOrAppendRejects()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture f;
        await using (var tx = await db.BeginTransactionAsync())
        {
            f = await G02SchemaFixture.Seed(db, tx); await f.InsertReceipt(db, tx);
            await InsertEvidence(f, db, tx); await f.InsertMembers(db, tx); await tx.CommitAsync();
        }
        Assert.Equal(1L, await Count(f));
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Owner(db, tx);
            var error = await Assert.ThrowsAsync<PostgresException>(() => InsertEvidence(f, db, tx));
            Assert.Equal("23514", error.SqlState); await tx.RollbackAsync();
        }
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Owner(db, tx);
            await using var update = f.Command(db, tx, "UPDATE tc_finance.\"RetainOperationEvidence\" SET \"AfterState\"=\"BeforeState\" WHERE \"OperationId\"=@op");
            var error = await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync());
            Assert.Equal("23514", error.SqlState); await tx.RollbackAsync();
        }
        Assert.Equal(1L, await Count(f));
    }

    [Fact]
    public async Task CallerRollbackLeavesNoEvidenceOrReceipt()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture f;
        await using (var tx = await db.BeginTransactionAsync())
        {
            f = await G02SchemaFixture.Seed(db, tx); await f.InsertReceipt(db, tx);
            await InsertEvidence(f, db, tx); await f.InsertMembers(db, tx); await tx.RollbackAsync();
        }
        Assert.Equal(0L, await Count(f)); Assert.Equal(0L, await f.CountReceiptFromIndependentSession());
    }

    [Fact]
    public async Task EvidenceCannotBorrowAnotherOwnersSeal()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); G02SchemaFixture a; G02SchemaFixture b;
        await using (var seed = await db.BeginTransactionAsync())
        {
            a = await G02SchemaFixture.Seed(db, seed); b = await G02SchemaFixture.Seed(db, seed);
            await a.InsertReceipt(db, seed); await a.InsertMembers(db, seed); await seed.CommitAsync();
        }
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Owner(db, tx); await InsertEvidence(b with { Operation = a.Operation }, db, tx);
            var error = await Assert.ThrowsAsync<PostgresException>(() => tx.CommitAsync());
            Assert.Contains(error.SqlState, new[] { "23503", "23514" });
        }
        Assert.Equal(0L, await Count(b with { Operation = a.Operation })); Assert.Equal(0L, await Count(a));
    }

    private static async Task Owner(NpgsqlConnection db, NpgsqlTransaction tx)
    { await using var cmd = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, tx); await cmd.ExecuteNonQueryAsync(); }

    private static async Task InsertEvidence(G02SchemaFixture f, NpgsqlConnection db, NpgsqlTransaction tx)
    {
        await using var cmd = f.Command(db, tx, """
            INSERT INTO tc_finance."RetainOperationEvidence" ("UserId","AccountId","VenueAccountId","OperationId","OriginalCommand","BeforeState","AfterState","FinalWork")
              VALUES (@u,@a,@v,@op,@command,@state,@state,@work)
            """);
        cmd.Parameters.AddWithValue("command", Encoding.UTF8.GetBytes("TLCMD1\0"));
        cmd.Parameters.AddWithValue("state", Encoding.UTF8.GetBytes("TCLS1\0"));
        var work = new byte[86]; Encoding.UTF8.GetBytes("TWRK1\0").CopyTo(work, 0); cmd.Parameters.AddWithValue("work", work);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> Count(G02SchemaFixture f)
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); await using var tx = await db.BeginTransactionAsync(); await Owner(db, tx);
        await using var cmd = f.Command(db, tx, "SELECT count(*) FROM tc_finance.\"RetainOperationEvidence\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op");
        return (long)(await cmd.ExecuteScalarAsync())!;
    }
}
