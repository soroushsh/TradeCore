using Npgsql;

namespace TradeCore.DbMigrator;

public static class G02SchemaReadiness
{
    public static async Task<bool> InspectAsync(NpgsqlConnection db, TextWriter output, CancellationToken cancellationToken = default, int expectedMigrations = 5)
    {
        await using (var present = new NpgsqlCommand("SELECT pg_catalog.to_regclass('tc_finance.\"__G02MigrationsHistory\"') IS NOT NULL", db))
            if (await present.ExecuteScalarAsync(cancellationToken) is not true) return false;
        await using var cmd = new NpgsqlCommand("""
            SELECT ARRAY(SELECT "MigrationId" FROM tc_finance."__G02MigrationsHistory" ORDER BY "MigrationId"),
              (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname='tc_finance' AND c.relkind='r' AND c.relname<>'__G02MigrationsHistory'),
              (SELECT count(*) FROM pg_catalog.pg_attribute a JOIN pg_catalog.pg_class c ON c.oid=a.attrelid
                JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='tc_finance' AND c.relkind='r'
                AND c.relname<>'__G02MigrationsHistory' AND a.attnum>0 AND NOT a.attisdropped),
              NOT EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                CROSS JOIN pg_catalog.pg_roles r WHERE n.nspname='tc_finance' AND c.relkind='r'
                AND r.rolname IN ('tradecore_paper_test_app','tradecore_paper_test_runner')
                AND pg_catalog.has_table_privilege(r.oid,c.oid,'INSERT,UPDATE,DELETE,TRUNCATE,TRIGGER,REFERENCES')),
              NOT EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                CROSS JOIN pg_catalog.pg_roles r WHERE n.nspname='tc_finance'
                AND r.rolname IN ('tradecore_paper_test_app','tradecore_paper_test_runner')
                AND pg_catalog.has_function_privilege(r.oid,p.oid,'EXECUTE')),
              (SELECT count(*) FROM pg_catalog.pg_roles r WHERE r.rolname IN ('tradecore_financial_admin','tradecore_financial_recovery')
                AND NOT (r.rolcanlogin OR r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls))=2
                AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles r CROSS JOIN pg_catalog.pg_roles p
                  WHERE r.rolname IN ('tradecore_paper_test_app','tradecore_paper_test_runner')
                    AND p.rolname IN ('tradecore_financial_admin','tradecore_financial_recovery') AND pg_catalog.pg_has_role(r.oid,p.oid,'MEMBER')),
              EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspname='tc_finance' AND pg_catalog.pg_get_userbyid(nspowner)='tradecore_paper_test_owner'),
              NOT EXISTS (SELECT 1 FROM pg_catalog.pg_constraint c JOIN pg_catalog.pg_namespace n ON n.oid=c.connamespace
                WHERE n.nspname='tc_finance' AND NOT c.convalidated)
            """, db);
        await using var r = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await r.ReadAsync(cancellationToken)) return false;
        if (expectedMigrations is not (2 or 3 or 4 or 5)) throw new ArgumentOutOfRangeException(nameof(expectedMigrations));
        var ids = r.GetFieldValue<string[]>(0);
        var safe = r.GetInt64(1) == (expectedMigrations < 4 ? 42 : 45) && r.GetInt64(2) == (expectedMigrations < 4 ? 455 : 484) && Enumerable.Range(3, 5).All(r.GetBoolean)
            && ids.SequenceEqual(new[] { "20261203233133_G02FinancialFoundation", "20261203235806_G02SealedMembershipClosure", "20261204004832_G02OriginalMemberTransaction", "20261204015950_G02RetentionCompanions", "20261204195500_G02RetentionWriter" }.Take(expectedMigrations));
        await output.WriteLineAsync($"Exact financial schema: tables={r.GetInt64(1)}; columns={r.GetInt64(2)}; migration identities={string.Join(", ", ids)}; restricted readiness={safe}.");
        return safe;
    }
}
