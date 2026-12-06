using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;

namespace TradeCore.IntegrationTests;

// Explicit privileged synthetic schema fixture; never a runtime financial writer.
// Canonical outer transport is real; its opaque inner test byte is not financial evidence.
internal sealed record G02SchemaFixture(Guid User, Guid Account, Guid Venue, Guid Profile, Guid Operation, byte[] Bytes, byte[] Digest, string Key = "key")
{
    internal static async Task<G02SchemaFixture> Seed(NpgsqlConnection db, NpgsqlTransaction tx)
    {
        var user = Guid.NewGuid(); var account = Guid.NewGuid(); var venue = Guid.NewGuid(); var profile = Guid.NewGuid(); var operation = Guid.NewGuid();
        var profileHash = SHA256.HashData(new byte[] { 1 });
        var scope = new WriterOwnedScope(user, account, venue);
        var input = new WriterEnvelope(scope, "schema-fixture", "key", WriterEnvelopeAction.RetainProtection,
            new(Guid.NewGuid(), null, null, Guid.NewGuid(), null), new(Guid.NewGuid(), Guid.NewGuid(), null, 1, null, Guid.NewGuid()),
            new("schema-fixture", 1, ImmutableArray.CreateRange(profileHash)), [], [], DateTimeOffset.UnixEpoch, null,
            "PDR-S1", "PDR-W1", new(new(), new(), new()), [1]);
        var encoded = WriterEnvelopeCodec.Encode(input, new(WriterEnvelopeCodec.OperationWork));
        await using var cmd = new NpgsqlCommand("""
            SET LOCAL ROLE tradecore_paper_test_owner;
            INSERT INTO public."Users" ("Id","CreatedAtUtc") VALUES (@user,'2000-01-01Z');
            INSERT INTO public."ExchangeAccounts" ("Id","UserId","Name","Exchange","EncryptedCredentials","CreatedAtUtc")
              VALUES (@venue,@user,'synthetic-schema-fixture','Paper','\x'::bytea,'2000-01-01Z');
            SET LOCAL ROLE tradecore_paper_ledger_owner;
            INSERT INTO public."PaperAccounts" ("Id","UserId","Balance","ReservedMargin","Version") VALUES (@account,@user,0,0,0);
            INSERT INTO tc_finance."OwnedVenueBindings" ("UserId","AccountId","VenueAccountId") VALUES (@user,@account,@venue);
            INSERT INTO tc_finance."CapacityProfileHistory" ("ProfileId","ProfileVersion","ProfileHash","TextualId","CanonicalBytes")
              VALUES (@profile,1,@hash,@name,@profileBytes);
            """, db, tx);
        cmd.Parameters.AddWithValue("user", user); cmd.Parameters.AddWithValue("account", account); cmd.Parameters.AddWithValue("venue", venue);
        cmd.Parameters.AddWithValue("profile", profile); cmd.Parameters.AddWithValue("hash", profileHash);
        // Textual profile IDs must be unique per revision, including across committed fixtures.
        cmd.Parameters.AddWithValue("name", Encoding.UTF8.GetBytes(profile.ToString("N"))); cmd.Parameters.AddWithValue("profileBytes", new byte[] { 1 });
        await cmd.ExecuteNonQueryAsync();
        return new(user, account, venue, profile, operation, encoded.Bytes.ToArray(), Convert.FromHexString(encoded.Digest));
    }

    internal NpgsqlCommand Command(NpgsqlConnection db, NpgsqlTransaction tx, string sql, Guid? operation = null)
    {
        var cmd = new NpgsqlCommand(sql, db, tx) { CommandTimeout = 10 };
        cmd.Parameters.AddWithValue("u", User); cmd.Parameters.AddWithValue("a", Account); cmd.Parameters.AddWithValue("v", Venue);
        cmd.Parameters.AddWithValue("p", Profile); cmd.Parameters.AddWithValue("op", operation ?? Operation);
        cmd.Parameters.AddWithValue("bytes", Bytes); cmd.Parameters.AddWithValue("digest", Digest);
        cmd.Parameters.AddWithValue("profileHash", SHA256.HashData(new byte[] { 1 }));
        cmd.Parameters.AddWithValue("name", Encoding.UTF8.GetBytes("schema-fixture")); cmd.Parameters.AddWithValue("key", Encoding.UTF8.GetBytes(Key));
        cmd.Parameters.AddWithValue("sealDigest", SHA256.HashData(Bytes));
        return cmd;
    }

    internal async Task InsertReceipt(NpgsqlConnection db, NpgsqlTransaction tx, Guid? operation = null)
    {
        await using var cmd = Command(db, tx, """
            INSERT INTO tc_finance."FinancialOperationReceipts"
              ("UserId","AccountId","VenueAccountId","OperationId","Namespace","OriginalKey","Action","CanonicalBytes","Digest","Grammar","ResultBytes","ProfileId","ProfileVersion","ProfileHash","EffectCount")
            VALUES (@u,@a,@v,@op,@name,@key,2,@bytes,@digest,@name,'\x01'::bytea,@p,1,@profileHash,0)
            """, operation);
        await cmd.ExecuteNonQueryAsync();
    }

    internal async Task InsertMembers(NpgsqlConnection db, NpgsqlTransaction tx, bool audit = true, bool outbox = true)
    {
        await using (var cmd = Command(db, tx, """
            INSERT INTO tc_finance."OperationSeals" ("UserId","AccountId","VenueAccountId","OperationId","EffectCount","CanonicalWriteSet","Digest")
              VALUES (@u,@a,@v,@op,0,@bytes,@sealDigest)
            """)) await cmd.ExecuteNonQueryAsync();
        if (audit)
        {
            await using var cmd = Command(db, tx, """
                INSERT INTO tc_finance."SecurityAuditEvents" ("AuditEventId","ActorKind","ActorId","UserId","AccountId","VenueAccountId","OperationId","Kind","Evidence","ObservedUtc")
                  VALUES (@op,1,@u,@u,@a,@v,@op,1,'\x01'::bytea,'2000-01-01Z')
                """); await cmd.ExecuteNonQueryAsync();
        }
        if (outbox)
        {
            await using var cmd = Command(db, tx, """
                INSERT INTO tc_finance."FinancialOutbox" ("UserId","AccountId","VenueAccountId","MessageId","OperationId","EventKind","EventOrdinal","Payload")
                  VALUES (@u,@a,@v,@op,@op,1,0,'\x01'::bytea)
                """); await cmd.ExecuteNonQueryAsync();
        }
    }

    internal async Task<long> CountReceiptFromIndependentSession()
    {
        await using var db = await G02SchemaPostgresTests.OpenFixtureConnection(); await using var tx = await db.BeginTransactionAsync();
        await using (var role = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, tx)) await role.ExecuteNonQueryAsync();
        await using var cmd = Command(db, tx, "SELECT count(*) FROM tc_finance.\"FinancialOperationReceipts\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op");
        return (long)(await cmd.ExecuteScalarAsync())!;
    }
}
