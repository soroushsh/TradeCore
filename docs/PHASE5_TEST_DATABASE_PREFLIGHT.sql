-- REVIEW ONLY. No migration, provisioning, financial write or cleanup is authorized.
-- Run only through an independently reviewed client that reads exclusively
-- ConnectionStrings:PaperTradingMigrator. SQL cannot verify a client secret's origin.
\set ON_ERROR_STOP on
BEGIN READ ONLY;
SET LOCAL search_path = pg_catalog, pg_temp;

DO $$
DECLARE login_role record; owner_role record;
BEGIN
  IF current_database() <> 'tradecore_paper_test' OR session_user <> 'tradecore_paper_test_migrator'
     OR current_user <> session_user OR current_setting('server_version_num')::integer < 160000 THEN
    RAISE EXCEPTION 'Unexpected test database or migrator identity';
  END IF;
  SELECT * INTO login_role FROM pg_catalog.pg_roles WHERE rolname=session_user;
  SELECT * INTO owner_role FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_owner';
  IF login_role.rolsuper OR login_role.rolcreatedb OR login_role.rolcreaterole OR login_role.rolreplication OR login_role.rolbypassrls
     OR NOT login_role.rolcanlogin OR owner_role.rolcanlogin OR owner_role.rolsuper OR owner_role.rolcreatedb
     OR owner_role.rolcreaterole OR owner_role.rolreplication OR owner_role.rolbypassrls
     OR NOT pg_catalog.pg_has_role(session_user,'tradecore_paper_test_owner','SET') THEN
    RAISE EXCEPTION 'Migrator or prerequisite owner privileges are unsafe';
  END IF;
  IF (SELECT pg_catalog.pg_get_userbyid(datdba) FROM pg_catalog.pg_database WHERE datname=current_database())
       IS DISTINCT FROM 'tradecore_paper_test_owner' THEN
    RAISE EXCEPTION 'Unexpected test database owner';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_runner' AND rolcanlogin
      AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls)
     OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_app' AND NOT rolcanlogin
      AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls)
     OR pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_test_owner','MEMBER')
     OR pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_test_migrator','MEMBER')
     OR pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_paper_test_owner','MEMBER')
     OR pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_paper_test_migrator','MEMBER') THEN
    RAISE EXCEPTION 'Runtime role separation is unsafe';
  END IF;
END $$;

-- Assume only the already-provisioned NOLOGIN prerequisite owner after checking membership.
SET LOCAL ROLE tradecore_paper_test_owner;
DO $$
DECLARE schema_oid oid; ledger_exists boolean; ids text[]; expected text[] := ARRAY[
 '20261126002458_InitialFoundation','20261126003804_IdentityAndPreferences',
 '20261126010906_RiskProfilesAndPolicies','20261126011030_RiskDecisions',
 '20261126011711_RiskProfileConcurrency','20261126012057_SignalPolicyConcurrency',
 '20261126012548_RiskProfileAccountScope','20261126013707_MessagingOutbox'];
BEGIN
  IF current_database() <> 'tradecore_paper_test' OR session_user <> 'tradecore_paper_test_migrator'
     OR current_user <> 'tradecore_paper_test_owner' THEN
    RAISE EXCEPTION 'Unexpected effective preflight role';
  END IF;
  SELECT oid INTO schema_oid FROM pg_catalog.pg_namespace WHERE nspname='public'
    AND pg_catalog.pg_get_userbyid(nspowner) IN ('pg_database_owner','tradecore_paper_test_owner');
  IF schema_oid IS NULL OR NOT pg_catalog.has_schema_privilege(current_user,schema_oid,'USAGE')
     OR NOT pg_catalog.has_schema_privilege(current_user,schema_oid,'CREATE')
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n,
       LATERAL pg_catalog.aclexplode(coalesce(n.nspacl,pg_catalog.acldefault('n',n.nspowner))) a
       WHERE n.oid=schema_oid AND a.grantee=0 AND a.privilege_type='CREATE')
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles r WHERE NOT r.rolsuper AND
       r.rolname NOT IN ('pg_database_owner','tradecore_paper_test_owner','tradecore_paper_test_migrator','tradecore_paper_ledger_owner')
       AND pg_catalog.has_schema_privilege(r.oid,schema_oid,'CREATE')) THEN
    RAISE EXCEPTION 'Public schema ownership or CREATE privileges are unsafe';
  END IF;
  IF pg_catalog.to_regclass('public."__EFMigrationsHistory"') IS NULL THEN
    IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c WHERE c.relnamespace=schema_oid)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p WHERE p.pronamespace=schema_oid)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_type t WHERE t.typnamespace=schema_oid) THEN
      RAISE EXCEPTION 'Public schema is not empty and has no migration history';
    END IF;
    RAISE NOTICE 'State: empty; prerequisite SQL is the next review stage';
  ELSE
    IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_class c WHERE c.oid=pg_catalog.to_regclass('public."__EFMigrationsHistory"')
        AND c.relkind IN ('r','p') AND pg_catalog.pg_get_userbyid(c.relowner)='tradecore_paper_test_owner') THEN
      RAISE EXCEPTION 'Migration history relation is not the expected owner and type';
    END IF;
    EXECUTE 'SELECT coalesce(array_agg("MigrationId" ORDER BY "MigrationId"), ARRAY[]::text[]) FROM public."__EFMigrationsHistory"' INTO ids;
    IF ids IS DISTINCT FROM expected THEN
      RAISE EXCEPTION 'Migration history is partial, unexpected, or already includes paper migrations';
    END IF;
    IF pg_catalog.to_regclass('public."Users"') IS NULL OR pg_catalog.to_regclass('public."AspNetUsers"') IS NULL
       OR pg_catalog.to_regclass('public."RiskDecisionRecords"') IS NULL THEN
      RAISE EXCEPTION 'Prerequisite relations are missing';
    END IF;
    IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c WHERE c.relnamespace=schema_oid
       AND c.relname IN ('PaperAccounts','PaperOrders','PaperPositions','PaperFills','PaperProtections','PaperBalanceEntries',
                         'PaperReceipts','PaperJournals','PaperJournalLines','PaperJournalSeals','PaperFundingAudits')) THEN
      RAISE EXCEPTION 'Paper objects already exist; separate review required';
    END IF;
    SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_ledger_owner') INTO ledger_exists;
    IF NOT ledger_exists THEN
      RAISE NOTICE 'State: prerequisites complete; ledger owner provisioning requires separate approval';
    ELSE
      IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_ledger_owner'
           AND NOT rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls)
         OR NOT pg_catalog.pg_has_role(session_user,'tradecore_paper_ledger_owner','SET')
         OR pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_ledger_owner','MEMBER')
         OR pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_paper_ledger_owner','MEMBER')
         OR NOT pg_catalog.has_schema_privilege('tradecore_paper_ledger_owner',schema_oid,'USAGE')
         OR NOT pg_catalog.has_schema_privilege('tradecore_paper_ledger_owner',schema_oid,'CREATE')
         OR NOT pg_catalog.has_table_privilege('tradecore_paper_ledger_owner','public."__EFMigrationsHistory"','SELECT')
         OR NOT pg_catalog.has_table_privilege('tradecore_paper_ledger_owner','public."__EFMigrationsHistory"','INSERT')
         OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."Users"','Id','REFERENCES')
         OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."AspNetUsers"','Id','REFERENCES')
         OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."RiskDecisionRecords"','UserId','REFERENCES')
         OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."RiskDecisionRecords"','Id','REFERENCES') THEN
        RAISE EXCEPTION 'Ledger owner, role separation, or required privileges are unsafe';
      END IF;
      RAISE NOTICE 'State: prerequisite history and ledger-owner privileges present; paper SQL still requires approval';
    END IF;
  END IF;
END $$;
COMMIT;
