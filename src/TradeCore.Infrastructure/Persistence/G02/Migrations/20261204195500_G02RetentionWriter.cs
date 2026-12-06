using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.G02.Migrations;

// Additive function installation only. Runtime EXECUTE stays revoked; authenticated
// positive fixtures lease the three exact endpoints separately and preserve evidence.
public partial class G02RetentionWriter : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            SET LOCAL ROLE tradecore_paper_ledger_owner;
            SET LOCAL search_path=pg_catalog,pg_temp;
            SET LOCAL lock_timeout='2s';
            SET LOCAL statement_timeout='60s';
            SELECT pg_catalog.pg_advisory_xact_lock(741620241204);
            DO $$ BEGIN
              IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
                OR current_user<>'tradecore_paper_ledger_owner'
                OR ARRAY(SELECT "MigrationId"::text FROM tc_finance."__G02MigrationsHistory" ORDER BY "MigrationId")<>
                  ARRAY['20261203233133_G02FinancialFoundation','20261203235806_G02SealedMembershipClosure',
                    '20261204004832_G02OriginalMemberTransaction','20261204015950_G02RetentionCompanions']
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                  WHERE n.nspname='tc_finance' AND (p.proname LIKE 'retention_%' OR p.proname IN
                    ('capture_retention_v1','load_retention_v1','stage_retain_protection_v1'))) THEN
                RAISE EXCEPTION 'retention writer migration prerequisite or identity rejected';
              END IF;
            END $$;

            """ + G02RetentionBinarySql.Install + G02RetentionEnvelopeSql.Install + G02RetentionWriterSql.ReadBoundary
            + G02RetentionWriterSql.LockedSnapshot + G02RetentionStageSql.Install + """

            DO $$ BEGIN
              IF EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                  CROSS JOIN pg_catalog.pg_roles r WHERE n.nspname='tc_finance'
                    AND r.rolname IN ('tradecore_financial_test_runtime','tradecore_financial_test_service')
                    AND pg_catalog.has_function_privilege(r.oid,p.oid,'EXECUTE'))
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                  WHERE n.nspname='tc_finance' AND (p.proname LIKE 'retention_%' OR p.proname IN
                    ('capture_retention_v1','load_retention_v1','stage_retain_protection_v1'))
                    AND (p.proowner<>'tradecore_paper_ledger_owner'::regrole::oid
                      OR replace(coalesce(array_to_string(p.proconfig,';'),''),' ','')<>'search_path=pg_catalog,pg_temp'))
                OR (SELECT count(*) FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                  WHERE n.nspname='tc_finance' AND p.proname IN ('capture_retention_v1','load_retention_v1','stage_retain_protection_v1') AND p.prosecdef)<>3 THEN
                RAISE EXCEPTION 'retention writer owner, fixed path or effective runtime-denial postcondition rejected';
              END IF;
            END $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => throw new System.NotSupportedException("Retained financial writer history requires a reviewed forward migration.");
}
