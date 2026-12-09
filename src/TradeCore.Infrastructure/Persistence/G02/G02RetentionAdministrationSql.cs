using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using TradeCore.Infrastructure.Persistence.G02.Migrations;

namespace TradeCore.Infrastructure.Persistence.G02;

// Controlled protocol CHECK/function/trigger forward installation. Inputs are
// compiled closed definitions, never a caller SQL file or decoded authority.
internal static class G02RetentionAdministrationSql
{
    private sealed record Function(string Signature,string BodyHash,string Result,string Language,bool Definer,bool Strict,char Volatility,char Parallel);
    private sealed record Trigger(string Name,string Table,string Function,int Type,bool Deferred);
    private static readonly Lazy<string> install=new(Build,LazyThreadSafetyMode.ExecutionAndPublication);
    internal static string Install=>install.Value;
    internal static string Definitions=>string.Join("\n",G02RetentionAttemptSql.Install,G02RetentionOutcomeSql.Install,G02RetentionAttemptGuardSql.Install,
        G02RetentionOperatorAuthoritySql.Install,G02RetentionOperatorAuthoritySql.ReceiptReader,G02RetentionAdminApplicationAuthoritySql.Authority,
        G02RetentionAdminApplicationAuthoritySql.ReceiptReader,G02RetentionAdminSqlSyntaxRemediation.Definitions,G02RetentionAdminApplicationSql.Definitions,
        G02RetentionAdminObserverSql.Definitions,G02IsolatedRetentionDispatchSql.Definition);

    // Reuse the exact prior artifact's catalog verifier in a later forward
    // migration. Build/Install and its historical SQL bytes stay unchanged.
    internal static string RequireInstalledInventorySql
    {
        get
        {
            var baseline=Functions(string.Join("\n",new Migration[]{new G02FinancialFoundation(),new G02SealedMembershipClosure(),
                new G02OriginalMemberTransaction(),new G02RetentionCompanions(),new G02RetentionWriter()}
                .SelectMany(m=>m.UpOperations.OfType<SqlOperation>()).Select(x=>x.Sql)));
            return string.Join("\n",baseline.Concat(Functions(Definitions)).Select(RequireFunction)
                .Concat(Triggers(Definitions).Select(RequireTrigger)));
        }
    }

    private static string Build()
    {
        var source=Definitions;var functions=Functions(source);var triggers=Triggers(source);
        var baseline=Functions(string.Join("\n",new Migration[]{new G02FinancialFoundation(),new G02SealedMembershipClosure(),
            new G02OriginalMemberTransaction(),new G02RetentionCompanions(),new G02RetentionWriter()}
            .SelectMany(m=>m.UpOperations.OfType<SqlOperation>()).Select(x=>x.Sql)));
        if(functions.Length!=25 || triggers.Length!=11 || baseline.Length!=35 || functions.Any(f=>baseline.Any(b=>b.Signature==f.Signature)))
            throw new InvalidOperationException("Closed M06 or accepted baseline SQL inventory changed.");
        var sql=new StringBuilder("""
            DO $m06isolation$ BEGIN
              IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
                OR current_user<>session_user OR inet_server_port()<>55435
                OR (tc_test.cluster_pins_v1()->>'system_identifier') IS DISTINCT FROM '7716663408440891312'
                OR (tc_test.cluster_pins_v1()->>'data_directory') IS DISTINCT FROM 'C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51/data' THEN
                RAISE EXCEPTION 'exact isolated migration connection rejected before owner role';
              END IF;
            END $m06isolation$;
            SET LOCAL ROLE tradecore_paper_ledger_owner;
            SET LOCAL search_path=pg_catalog,pg_temp;
            SET LOCAL lock_timeout='2s';
            SET LOCAL statement_timeout='60s';
            SELECT pg_advisory_xact_lock(741620261208);
            DO $m06target$ BEGIN
              IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
                OR current_user<>'tradecore_paper_ledger_owner' OR inet_server_port()<>55435
                OR current_setting('transaction_read_only')<>'off'
                OR current_setting('transaction_isolation')<>'serializable'
                OR ARRAY(SELECT "MigrationId"::text FROM tc_finance."__G02MigrationsHistory" ORDER BY "MigrationId")<>
                  ARRAY['20261203233133_G02FinancialFoundation','20261203235806_G02SealedMembershipClosure',
                    '20261204004832_G02OriginalMemberTransaction','20261204015950_G02RetentionCompanions','20261204195500_G02RetentionWriter']
                OR EXISTS(SELECT 1 FROM pg_roles WHERE rolname IN(session_user,current_user)
                  AND (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls))
                OR NOT EXISTS(SELECT 1 FROM pg_roles WHERE rolname=current_user AND NOT rolcanlogin AND NOT rolinherit)
                OR NOT EXISTS(SELECT 1 FROM pg_auth_members WHERE roleid=current_user::regrole AND member=session_user::regrole
                  AND NOT admin_option AND NOT inherit_option AND set_option)
                OR EXISTS(SELECT 1 FROM pg_auth_members WHERE member=session_user::regrole
                  AND (roleid NOT IN ('tradecore_paper_test_owner'::regrole,'tradecore_paper_ledger_owner'::regrole)
                    OR admin_option OR inherit_option OR NOT set_option)) THEN
                RAISE EXCEPTION 'exact isolated M06 migration target, predecessor history or identity rejected';
              END IF;
            END $m06target$;
            """);
        // All financial DML is excluded during transient function replacement.
        // The fixed table set/order is independent of request/catalog data.
        foreach(var table in G02Catalog.Load().Tables.Select(t=>t.Name).Order(StringComparer.Ordinal))
            sql.AppendLine($"LOCK TABLE tc_finance.\"{table}\" IN ACCESS EXCLUSIVE MODE;");
        sql.AppendLine("DO $m06scope$ DECLARE existing integer; trigger_count integer; BEGIN");
        foreach(var f in baseline)sql.AppendLine(RequireFunction(f));
        sql.Append("SELECT ").Append(string.Join('+',functions.Select(f=>$"(CASE WHEN to_regprocedure({Literal(f.Signature)}) IS NULL THEN 0 ELSE 1 END)"))).AppendLine(" INTO existing;");
        sql.AppendLine($"IF existing NOT IN (0,{functions.Length}) THEN RAISE EXCEPTION 'partial prospective M06 installation rejected'; END IF;");
        sql.AppendLine($"IF (SELECT count(*) FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='tc_finance')<>{baseline.Length}+existing THEN RAISE EXCEPTION 'unknown financial function scope rejected'; END IF;");
        sql.AppendLine("IF existing<>0 THEN");foreach(var f in functions)sql.AppendLine(RequireFunction(f));sql.AppendLine("END IF;");
        sql.AppendLine($"SELECT count(*) INTO trigger_count FROM pg_trigger t WHERE (t.tgname,t.tgrelid) IN ({string.Join(',',triggers.Select(t=>$"({Literal(t.Name)},'tc_finance.\"{t.Table}\"'::regclass)"))});");
        sql.AppendLine($"IF (existing=0 AND trigger_count<>0) OR (existing<>0 AND trigger_count<>{triggers.Length}) THEN RAISE EXCEPTION 'partial prospective M06 trigger scope rejected'; END IF;");
        sql.AppendLine("IF existing<>0 THEN");foreach(var t in triggers)sql.AppendLine(RequireTrigger(t));sql.AppendLine("END IF; END $m06scope$;");
        foreach(var t in triggers)sql.AppendLine($"DROP TRIGGER IF EXISTS {t.Name} ON tc_finance.\"{t.Table}\";");
        // No CASCADE: an unexpected dependency rolls back the complete operation.
        foreach(var f in functions.Reverse())sql.AppendLine($"DROP FUNCTION IF EXISTS {f.Signature};");
        sql.AppendLine(source);
        sql.AppendLine("""
            GRANT USAGE ON SCHEMA tc_finance TO tradecore_financial_test_runtime,tradecore_financial_admin;
            GRANT USAGE ON SCHEMA tc_finance TO tradecore_paper_test_migrator;
            GRANT SELECT ON tc_finance."__G02MigrationsHistory" TO tradecore_paper_test_migrator;
            GRANT EXECUTE ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid),
              tc_finance.load_retention_v1(uuid,uuid,uuid,uuid,bytea,bytea),
              tc_finance.charge_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,timestamptz,timestamptz,bigint,uuid),
              tc_finance.retention_attempt_authority_v1(uuid,uuid,uuid),
              tc_finance.resolve_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea),
              tc_finance.observe_retention_admin_aware_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea),
              tc_finance.retention_require_original_dispatch_v1(uuid,uuid,uuid,uuid,bytea,bytea,uuid)
              TO tradecore_financial_test_runtime;
            """);
        sql.AppendLine($"GRANT EXECUTE ON FUNCTION {G02RetentionStageSql.Signature} TO tradecore_financial_test_runtime;");
        sql.AppendLine("""
            GRANT EXECUTE ON FUNCTION tc_finance.retention_admin_application_authority_v1(uuid,uuid,uuid),
              tc_finance.retention_admin_application_receipt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid),
              tc_finance.retention_admin_decision_probe_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid),
              tc_finance.apply_retention_admin_committed_v1(uuid,uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid,bytea)
              TO tradecore_financial_admin;
            REVOKE EXECUTE ON FUNCTION tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea)
              FROM tradecore_financial_test_runtime,tradecore_financial_test_service,tradecore_financial_admin,tradecore_financial_test_operator;
            """);
        sql.AppendLine("DO $m06post$ BEGIN");foreach(var f in baseline.Concat(functions))sql.AppendLine(RequireFunction(f));
        foreach(var t in triggers)sql.AppendLine(RequireTrigger(t));
        sql.AppendLine("""
            IF EXISTS(SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace CROSS JOIN pg_roles r
              WHERE n.nspname='tc_finance' AND c.relkind='r' AND r.rolname IN
                ('tradecore_financial_test_service','tradecore_financial_test_operator','tradecore_paper_test_runner')
              AND (has_table_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,TRIGGER,REFERENCES')
                OR has_any_column_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,REFERENCES')))
              OR has_function_privilege('tradecore_financial_test_service','tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea)','EXECUTE')
              OR has_function_privilege('tradecore_financial_test_service','tc_finance.apply_retention_admin_committed_v1(uuid,uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid,bytea)','EXECUTE')
              OR has_function_privilege('tradecore_financial_test_operator','tc_finance.observe_retention_admin_aware_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea)','EXECUTE') THEN
              RAISE EXCEPTION 'M06 runtime/admin/data privilege separation rejected';
            END IF;
            END $m06post$;
            """);
        return sql.ToString();
    }

    private static Function[] Functions(string source)
    {
        var result=new Dictionary<string,Function>(StringComparer.Ordinal);
        var matches=Regex.Matches(source,@"CREATE(?:\s+OR\s+REPLACE)?\s+FUNCTION\s+tc_finance\.(?<name>[a-z0-9_]+)\((?<args>[^)]*)\)(?<header>.*?)\bAS\s+\$\$(?<body>.*?)\$\$;",RegexOptions.IgnoreCase|RegexOptions.Singleline,TimeSpan.FromSeconds(2));
        foreach(Match match in matches)
        {
            var args=match.Groups["args"].Value;var types=new List<string>();
            foreach(var arg in args.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
            {
                var parts=Regex.Split(arg.Trim(),@"\s+");if(parts.Length!=2)throw new InvalidOperationException("Closed SQL argument shape changed.");types.Add(parts[1]);
            }
            var signature="tc_finance."+match.Groups["name"].Value+"("+string.Join(',',types)+")";
            var header=match.Groups["header"].Value;var returns=Regex.Match(header,@"\bRETURNS\s+(.*?)\s+LANGUAGE\s+(sql|plpgsql)\b",RegexOptions.Singleline|RegexOptions.IgnoreCase);
            if(!returns.Success)throw new InvalidOperationException("Closed SQL return/language shape changed.");
            bool Has(string keyword)=>Regex.IsMatch(header,@"\b"+keyword+@"\b",RegexOptions.IgnoreCase);
            result[signature]=new(signature,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(match.Groups["body"].Value.Replace("\r\n","\n",StringComparison.Ordinal)))).ToLowerInvariant(),
                NormalizeResult(returns.Groups[1].Value),returns.Groups[2].Value.ToLowerInvariant(),Regex.IsMatch(header,@"SECURITY\s+DEFINER",RegexOptions.IgnoreCase),Has("STRICT"),
                Has("IMMUTABLE")?'i':Has("STABLE")?'s':'v',Regex.IsMatch(header,@"PARALLEL\s+SAFE",RegexOptions.IgnoreCase)?'s':Regex.IsMatch(header,@"PARALLEL\s+RESTRICTED",RegexOptions.IgnoreCase)?'r':'u');
        }
        return result.Values.OrderBy(x=>x.Signature,StringComparer.Ordinal).ToArray();
    }
    private static Trigger[] Triggers(string source)
    {
        var result=new Dictionary<string,Trigger>(StringComparer.Ordinal);
        foreach(Match match in Regex.Matches(source,"CREATE\\s+(?:CONSTRAINT\\s+)?TRIGGER\\s+(?<name>[a-z0-9_]+)\\s+(?<time>BEFORE|AFTER)\\s+(?<events>.*?)\\s+ON\\s+tc_finance\\.\"(?<table>[a-z0-9_]+)\"(?<tail>.*?)EXECUTE\\s+FUNCTION\\s+tc_finance\\.(?<function>[a-z0-9_]+)\\(\\)\\s*;",RegexOptions.IgnoreCase|RegexOptions.Singleline,TimeSpan.FromSeconds(2)))
        {
            var events=match.Groups["events"].Value;var tail=match.Groups["tail"].Value;
            int type=(tail.Contains("FOR EACH ROW",StringComparison.OrdinalIgnoreCase)?1:0)+(match.Groups["time"].Value.Equals("BEFORE",StringComparison.OrdinalIgnoreCase)?2:0);
            foreach(var (name,bit) in new[]{("INSERT",4),("DELETE",8),("UPDATE",16),("TRUNCATE",32)})if(Regex.IsMatch(events,@"\b"+name+@"\b",RegexOptions.IgnoreCase))type+=bit;
            var trigger=new Trigger(match.Groups["name"].Value,match.Groups["table"].Value,match.Groups["function"].Value,type,tail.Contains("DEFERRABLE INITIALLY DEFERRED",StringComparison.OrdinalIgnoreCase));result[trigger.Name]=trigger;
        }
        return result.Values.OrderBy(x=>x.Name,StringComparer.Ordinal).ToArray();
    }
    private static string NormalizeResult(string value)=>Regex.Replace(value.ToLowerInvariant().Replace("timestamp with time zone","timestamptz",StringComparison.Ordinal).Replace("character varying","varchar",StringComparison.Ordinal),@"\s+","");
    private static string RequireFunction(Function f)=>$"""
        IF NOT EXISTS(SELECT 1 FROM pg_proc p JOIN pg_language l ON l.oid=p.prolang WHERE p.oid=to_regprocedure({Literal(f.Signature)})
          AND p.proowner='tradecore_paper_ledger_owner'::regrole AND l.lanname={Literal(f.Language)}
          AND p.prosecdef={Boolean(f.Definer)} AND p.proisstrict={Boolean(f.Strict)} AND p.provolatile='{f.Volatility}' AND p.proparallel='{f.Parallel}'
          AND replace(coalesce(array_to_string(p.proconfig,';'),''),' ','')='search_path=pg_catalog,pg_temp'
          AND encode(sha256(convert_to(replace(p.prosrc,chr(13)||chr(10),chr(10)),'UTF8')),'hex')='{f.BodyHash}'
          AND regexp_replace(replace(replace(lower(pg_get_function_result(p.oid)),'timestamp with time zone','timestamptz'),'character varying','varchar'),'[[:space:]]','','g')={Literal(f.Result)}
          AND NOT EXISTS(SELECT 1 FROM aclexplode(coalesce(p.proacl,acldefault('f',p.proowner))) a WHERE a.grantee=0 AND a.privilege_type='EXECUTE')) THEN
          RAISE EXCEPTION 'exact function source/owner/security rejected: %',{Literal(f.Signature)};
        END IF;
        """;
    private static string RequireTrigger(Trigger t)=>$"""
        IF NOT EXISTS(SELECT 1 FROM pg_trigger t WHERE t.tgname={Literal(t.Name)} AND t.tgrelid='tc_finance."{t.Table}"'::regclass
          AND t.tgfoid='tc_finance.{t.Function}()'::regprocedure AND t.tgtype={t.Type} AND t.tgenabled='O'
          AND t.tgdeferrable={Boolean(t.Deferred)} AND t.tginitdeferred={Boolean(t.Deferred)} AND NOT t.tgisinternal AND t.tgqual IS NULL AND octet_length(t.tgargs)=0) THEN
          RAISE EXCEPTION 'exact M06 trigger binding rejected: %',{Literal(t.Name)};
        END IF;
        """;
    private static string Literal(string value)=>"'"+value.Replace("'","''",StringComparison.Ordinal)+"'";
    private static string Boolean(bool value)=>value?"true":"false";
}
