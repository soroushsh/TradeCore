$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Push-Location $repo
$oldConnection = [Environment]::GetEnvironmentVariable('TRADECORE_MIGRATION_CONNECTION')
try {
    # Capture secrets in memory only. Never print the connection or credential values.
    $entry = dotnet user-secrets list --project src/TradeCore.Api/TradeCore.Api.csproj |
        Where-Object { $_ -like 'ConnectionStrings:PaperTradingMigrator = *' } | Select-Object -First 1
    if (-not $entry) { throw 'Dedicated paper migrator configuration is missing.' }
    $value = $entry.Substring('ConnectionStrings:PaperTradingMigrator = '.Length)
    $connection = [System.Data.Common.DbConnectionStringBuilder]::new()
    try { $connection.set_ConnectionString($value) }
    catch { throw 'Dedicated paper migrator configuration is invalid.' }
    $allowed = @('host','port','database','username','password')
    foreach ($key in $connection.Keys) {
        if ($allowed -notcontains $key.ToLowerInvariant()) { throw 'Unsupported paper migrator connection option; review it before use.' }
    }
    if ($connection['Host'] -ne 'localhost' -or [int]$connection['Port'] -ne 5432 -or
        $connection['Database'] -ne 'tradecore_paper_test' -or $connection['Username'] -ne 'tradecore_paper_test_migrator') {
        throw 'Unexpected paper test target or role.'
    }
    $env:TRADECORE_MIGRATION_CONNECTION = $value
    $wrapper = @'
-- REVIEW ONLY. No execution is authorized.
BEGIN;
-- pg_catalog is implicitly searched first; pg_temp is explicitly last.
-- public remains the creation schema, and cannot shadow built-in functions.
SET LOCAL search_path = public, pg_temp;
DO $$
DECLARE schema_oid oid;
BEGIN
  IF current_database() <> 'tradecore_paper_test' OR session_user <> 'tradecore_paper_test_migrator' OR current_user <> '__OWNER__'
     OR NOT pg_catalog.pg_has_role(session_user, current_user, 'MEMBER')
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname IN (session_user,current_user)
        AND (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls))
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname=current_user AND rolcanlogin)
     OR pg_catalog.current_schema() IS DISTINCT FROM 'public' THEN
    RAISE EXCEPTION 'unsafe paper test migration identity or schema';
  END IF;
  SELECT oid INTO schema_oid FROM pg_catalog.pg_namespace WHERE nspname='public'
      AND pg_catalog.pg_get_userbyid(nspowner) IN ('pg_database_owner','tradecore_paper_test_owner');
  IF schema_oid IS NULL OR
     EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n,
       LATERAL pg_catalog.aclexplode(coalesce(n.nspacl,pg_catalog.acldefault('n',n.nspowner))) a
       WHERE n.oid=schema_oid AND a.grantee=0 AND a.privilege_type='CREATE') OR
     EXISTS (SELECT 1 FROM pg_catalog.pg_roles r WHERE NOT r.rolsuper AND
       r.rolname NOT IN ('pg_database_owner','tradecore_paper_test_owner','tradecore_paper_test_migrator','tradecore_paper_ledger_owner')
       AND pg_catalog.has_schema_privilege(r.oid,schema_oid,'CREATE')) THEN
    RAISE EXCEPTION 'unsafe public schema ownership or CREATE privilege';
  END IF;
  __CHECK__
END $$;
'@
    $prerequisiteCheck = @'
IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public')
   OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='public')
   OR EXISTS (SELECT 1 FROM pg_catalog.pg_type t JOIN pg_catalog.pg_namespace n ON n.oid=t.typnamespace WHERE n.nspname='public') THEN
    RAISE EXCEPTION 'test prerequisite target is not empty';
  END IF;
'@
    $paperCheck = @'
IF pg_catalog.to_regclass('public."__EFMigrationsHistory"') IS NULL OR
     pg_catalog.to_regclass('public."Users"') IS NULL OR
     pg_catalog.to_regclass('public."RiskDecisionRecords"') IS NULL OR
     pg_catalog.to_regclass('public."AspNetUsers"') IS NULL THEN
    RAISE EXCEPTION 'paper prerequisites are absent from public';
  END IF;
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='public') THEN
    RAISE EXCEPTION 'unexpected public function requires separate review';
  END IF;
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
       WHERE n.nspname='public' AND c.relname IN ('__EFMigrationsHistory','Users','RiskDecisionRecords','AspNetUsers')
       AND (c.relkind NOT IN ('r','p') OR pg_catalog.pg_get_userbyid(c.relowner) <> 'tradecore_paper_test_owner')) THEN
    RAISE EXCEPTION 'unexpected prerequisite relation type or owner';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM public."__EFMigrationsHistory" WHERE "MigrationId"='20261126013707_MessagingOutbox') THEN
    RAISE EXCEPTION 'paper prerequisite migration is missing';
  END IF;
'@
    $paperPostcheck = @'
DO $$ BEGIN
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_constraint con
      JOIN pg_catalog.pg_class child ON child.oid=con.conrelid
      JOIN pg_catalog.pg_namespace child_ns ON child_ns.oid=child.relnamespace
      JOIN pg_catalog.pg_class parent ON parent.oid=con.confrelid
      JOIN pg_catalog.pg_namespace parent_ns ON parent_ns.oid=parent.relnamespace
      WHERE con.contype='f' AND child_ns.nspname='public' AND child.relname LIKE 'Paper%'
        AND (parent_ns.nspname <> 'public' OR NOT con.convalidated)) THEN
    RAISE EXCEPTION 'paper foreign key references an unexpected schema or is unvalidated';
  END IF;
END $$;
'@
    $jobs = @(
        @{ Name='PHASE5_TEST_PREREQUISITES.sql'; From='0'; To='20261126013707_MessagingOutbox'; Owner='tradecore_paper_test_owner'; Check=$prerequisiteCheck; Post='' },
        @{ Name='PHASE5_PAPER_LEDGER_MIGRATION.sql'; From='20261126013707_MessagingOutbox'; To='20261126112351_PaperIntegrityConstraints'; Owner='tradecore_paper_ledger_owner'; Check=$paperCheck; Post=$paperPostcheck }
    )
    foreach ($job in $jobs) {
        $relative = 'docs/' + $job.Name
        dotnet tool run dotnet-ef migrations script $job.From $job.To --project src/TradeCore.Infrastructure --startup-project src/TradeCore.Infrastructure --no-build --no-transactions --output $relative
        if ($LASTEXITCODE -ne 0) { throw 'EF SQL generation failed.' }
        $path = Join-Path $repo $relative
        $body = [IO.File]::ReadAllText($path)
        $prefix = $wrapper.Replace('__OWNER__',$job.Owner).Replace('__CHECK__',$job.Check)
        [IO.File]::WriteAllText($path, $prefix + "`n" + $body + "`n" + $job.Post + "`nCOMMIT;`n", [Text.UTF8Encoding]::new($false))
    }
} finally {
    [Environment]::SetEnvironmentVariable('TRADECORE_MIGRATION_CONNECTION', $oldConnection)
    Pop-Location
}
