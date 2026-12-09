using System.Security.Cryptography;
using System.Text;

namespace TradeCore.Infrastructure.Persistence.G02;

// Separate forward revision: never recompiles or rewrites migration six's SQL.
internal static class G02CurrentOriginalProofMigrationSql
{
    internal static string Install
    {
        get
        {
            var definition=G02RetentionOriginalProofSql.Definition;
            var body=definition[(definition.IndexOf("AS $$",StringComparison.Ordinal)+5)..definition.IndexOf("END $$;",StringComparison.Ordinal)]+"END ";
            var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body.Replace("\r\n","\n",StringComparison.Ordinal)))).ToLowerInvariant();
            var sql=new StringBuilder("""
                DO $proof_identity$ BEGIN
                  IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
                    OR current_user<>session_user OR inet_server_port()<>55435
                    OR (SELECT oid FROM pg_database WHERE datname=current_database())<>16392
                    OR current_setting('server_version_num')<>'180007'
                    OR NOT (SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid())
                    OR current_setting('fsync')<>'on' OR current_setting('full_page_writes')<>'on' OR current_setting('synchronous_commit')<>'on'
                    OR (tc_test.cluster_pins_v1()->>'system_identifier') IS DISTINCT FROM '7716663408440891312'
                    OR (tc_test.cluster_pins_v1()->>'data_directory') IS DISTINCT FROM 'C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51/data'
                    OR current_setting('transaction_isolation')<>'serializable' OR current_setting('transaction_read_only')<>'off'
                    OR EXISTS(SELECT 1 FROM pg_roles WHERE rolname=session_user AND
                      (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls OR rolinherit))
                    OR NOT EXISTS(SELECT 1 FROM pg_auth_members WHERE roleid='tradecore_paper_ledger_owner'::regrole AND member=session_user::regrole
                      AND NOT admin_option AND NOT inherit_option AND set_option)
                    OR EXISTS(SELECT 1 FROM pg_auth_members WHERE member=session_user::regrole AND
                      (roleid NOT IN ('tradecore_paper_test_owner'::regrole,'tradecore_paper_ledger_owner'::regrole)
                       OR admin_option OR inherit_option OR NOT set_option)) THEN
                    RAISE EXCEPTION 'exact isolated current-original-proof migration identity rejected';
                  END IF;
                END $proof_identity$;
                SET LOCAL ROLE tradecore_paper_ledger_owner;
                SET LOCAL search_path=pg_catalog,pg_temp;
                SET LOCAL lock_timeout='2s';
                SET LOCAL statement_timeout='60s';
                SELECT pg_advisory_xact_lock(741620261208);
                DO $proof_history$ BEGIN
                  IF ARRAY(SELECT "MigrationId"::text FROM tc_finance."__G02MigrationsHistory"
                      WHERE "MigrationId"<>'20261208190000_G02CurrentOriginalProof' ORDER BY "MigrationId")<>
                    ARRAY['20261203233133_G02FinancialFoundation','20261203235806_G02SealedMembershipClosure',
                      '20261204004832_G02OriginalMemberTransaction','20261204015950_G02RetentionCompanions',
                      '20261204195500_G02RetentionWriter','20261208030000_G02RetentionAdministration']
                    OR NOT EXISTS(SELECT 1 FROM pg_roles WHERE rolname=current_user AND NOT rolcanlogin AND NOT rolinherit
                      AND NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)) THEN
                    RAISE EXCEPTION 'exact six-migration predecessor or owner rejected';
                  END IF;
                END $proof_history$;
                """);
            foreach(var table in G02Catalog.Load().Tables.Select(t=>t.Name).Order(StringComparer.Ordinal))
                sql.AppendLine($"LOCK TABLE tc_finance.\"{table}\" IN ACCESS EXCLUSIVE MODE;");
            sql.AppendLine("DO $proof_catalog$ BEGIN");
            sql.AppendLine(G02RetentionAdministrationSql.RequireInstalledInventorySql);
            sql.AppendLine($"""
                IF (SELECT count(*) FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='tc_finance')<>
                  60+(CASE WHEN to_regprocedure('{G02RetentionOriginalProofSql.Signature}') IS NULL THEN 0 ELSE 1 END) THEN
                  RAISE EXCEPTION 'unknown current-original-proof function inventory rejected';
                END IF;
                IF EXISTS(SELECT 1 FROM tc_finance."__G02MigrationsHistory" WHERE "MigrationId"='20261208190000_G02CurrentOriginalProof')
                  AND to_regprocedure('{G02RetentionOriginalProofSql.Signature}') IS NULL THEN
                  RAISE EXCEPTION 'applied current-original-proof function is missing';
                END IF;
                IF to_regprocedure('{G02RetentionOriginalProofSql.Signature}') IS NOT NULL THEN
                  {RequireFunction(hash)}
                END IF;
                END $proof_catalog$;
                """);
            sql.AppendLine(definition.Replace("CREATE FUNCTION","CREATE OR REPLACE FUNCTION",StringComparison.Ordinal));
            sql.AppendLine($"GRANT EXECUTE ON FUNCTION {G02RetentionOriginalProofSql.Signature} TO tradecore_financial_admin,tradecore_financial_test_runtime;");
            sql.AppendLine("DO $proof_complete$ BEGIN");
            sql.AppendLine(G02RetentionAdministrationSql.RequireInstalledInventorySql);sql.AppendLine(RequireFunction(hash));
            sql.AppendLine("""
                IF EXISTS(SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace CROSS JOIN pg_roles r
                  WHERE n.nspname='tc_finance' AND c.relkind='r' AND r.rolname IN
                    ('tradecore_financial_test_service','tradecore_financial_test_operator','tradecore_paper_test_runner')
                  AND (has_table_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,TRIGGER,REFERENCES')
                    OR has_any_column_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,REFERENCES')))
                  OR has_function_privilege('tradecore_financial_test_service','tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea)','EXECUTE')
                  OR has_function_privilege('tradecore_financial_test_service','tc_finance.apply_retention_admin_committed_v1(uuid,uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid,bytea)','EXECUTE')
                  OR has_function_privilege('tradecore_financial_test_operator','tc_finance.observe_retention_admin_aware_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea)','EXECUTE') THEN
                  RAISE EXCEPTION 'current-original-proof runtime/admin/data privilege separation rejected';
                END IF;
                END $proof_complete$;
                """);
            return sql.ToString();
        }
    }

    private static string RequireFunction(string hash)=>$"""
        IF NOT EXISTS(SELECT 1 FROM pg_proc p WHERE p.oid=to_regprocedure('{G02RetentionOriginalProofSql.Signature}')
          AND p.proowner='tradecore_paper_ledger_owner'::regrole AND p.prolang=(SELECT oid FROM pg_language WHERE lanname='plpgsql')
          AND p.prosecdef AND NOT p.proisstrict AND p.provolatile='v' AND p.proparallel='u'
          AND pg_get_function_result(p.oid)='jsonb'
          AND replace(coalesce(array_to_string(p.proconfig,';'),''),' ','')='search_path=pg_catalog,pg_temp'
          AND encode(sha256(convert_to(replace(p.prosrc,chr(13)||chr(10),chr(10)),'UTF8')),'hex')='{hash}'
          AND NOT EXISTS(SELECT 1 FROM aclexplode(coalesce(p.proacl,acldefault('f',p.proowner))) a WHERE a.grantee=0 AND a.privilege_type='EXECUTE')) THEN
          RAISE EXCEPTION 'exact current-original-proof function rejected';
        END IF;
        """;
}
