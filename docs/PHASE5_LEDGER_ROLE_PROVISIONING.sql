-- REVIEW ONLY: do not execute without separate approval of this exact script and
-- its prerequisites. This prepares roles and grants; it does NOT apply migrations.
-- Test database only. PostgreSQL 16+ is required for per-membership SET options.
-- Run AFTER the separately approved prerequisite migration, never on tradecore.
-- Use a controlled non-superuser CREATEROLE provisioning login that can SET ROLE
-- to the existing test database owner. Its ability to administer the new role is
-- inherently privileged and requires separate operational access control.
-- Safe retries are supported only AFTER prerequisites and BEFORE paper DDL.
-- Existing unsafe roles/ACLs abort; this never repairs unrelated grants.

BEGIN;
SET LOCAL search_path = pg_catalog, pg_temp;
-- PG16+: creator receives ADMIN and explicit SET, never inherited owner rights.
-- This changes only the provisioning session's role-creation policy.
SET LOCAL createrole_self_grant = 'set';

DO $$
DECLARE r record; db_owner name; ledger oid;
BEGIN
  IF current_database() <> 'tradecore_paper_test' OR current_user <> session_user
     OR current_setting('server_version_num')::integer < 160000 THEN
    RAISE EXCEPTION 'unsafe role provisioning target or server version';
  END IF;
  SELECT * INTO r FROM pg_catalog.pg_roles WHERE rolname = session_user;
  IF NOT FOUND OR NOT r.rolcanlogin OR r.rolsuper OR NOT r.rolcreaterole OR r.rolcreatedb OR r.rolreplication OR r.rolbypassrls THEN
    RAISE EXCEPTION 'provisioning requires a controlled non-superuser CREATEROLE login';
  END IF;
  SELECT pg_catalog.pg_get_userbyid(datdba) INTO db_owner FROM pg_catalog.pg_database WHERE datname = current_database();
  IF db_owner <> 'tradecore_paper_test_owner'
     OR NOT pg_catalog.pg_has_role(session_user, 'tradecore_paper_test_owner', 'SET') THEN
    RAISE EXCEPTION 'test database owner or provisioning membership is incorrect';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_owner'
       AND NOT rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls)
     OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_migrator'
       AND rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls)
     OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_app'
       AND NOT rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls)
     OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_runner'
       AND rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls) THEN
    RAISE EXCEPTION 'required test roles are missing or elevated';
  END IF;
  IF pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_paper_test_owner','MEMBER')
     OR pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_test_owner','MEMBER')
     OR pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_paper_test_migrator','MEMBER')
     OR pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_test_migrator','MEMBER') THEN
    RAISE EXCEPTION 'runtime must not be a member of the database owner role';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members a
       JOIN pg_catalog.pg_roles p ON p.oid=a.roleid JOIN pg_catalog.pg_roles m ON m.oid=a.member
       WHERE p.rolname='tradecore_paper_test_owner' AND m.rolname='tradecore_paper_test_migrator'
         AND NOT a.admin_option AND NOT a.inherit_option AND a.set_option)
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members a JOIN pg_catalog.pg_roles m ON m.oid=a.member
       JOIN pg_catalog.pg_roles p ON p.oid=a.roleid WHERE m.rolname='tradecore_paper_test_migrator'
         AND (p.rolname NOT IN ('tradecore_paper_test_owner','tradecore_paper_ledger_owner')
           OR a.admin_option OR a.inherit_option OR NOT a.set_option))
     OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members a
       JOIN pg_catalog.pg_roles p ON p.oid=a.roleid JOIN pg_catalog.pg_roles m ON m.oid=a.member
       WHERE p.rolname='tradecore_paper_test_app' AND m.rolname='tradecore_paper_test_runner'
         AND NOT a.admin_option AND a.inherit_option AND NOT a.set_option)
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles m JOIN pg_catalog.pg_roles p ON p.oid<>m.oid
       AND pg_catalog.pg_has_role(m.oid,p.oid,'MEMBER')
       WHERE m.rolname IN ('tradecore_paper_test_app','tradecore_paper_test_runner')
         AND p.rolname<>'tradecore_paper_test_app') THEN
    RAISE EXCEPTION 'existing migrator or runner membership options require separate review';
  END IF;
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members a JOIN pg_catalog.pg_roles m ON m.oid=a.member
       WHERE m.rolname='tradecore_paper_test_owner') THEN
    RAISE EXCEPTION 'prerequisite owner must not acquire parent roles';
  END IF;
  SELECT oid INTO ledger FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_ledger_owner';
  IF ledger IS NOT NULL THEN
    SELECT * INTO r FROM pg_catalog.pg_roles WHERE oid=ledger;
    IF r.rolcanlogin OR r.rolinherit OR r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members WHERE member=ledger)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_database WHERE datdba=ledger)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspowner=ledger)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_class WHERE relowner=ledger)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc WHERE proowner=ledger)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_shdepend WHERE refclassid='pg_catalog.pg_authid'::regclass
         AND refobjid=ledger AND dbid NOT IN (0,(SELECT oid FROM pg_catalog.pg_database WHERE datname=current_database()))) THEN
      RAISE EXCEPTION 'existing ledger owner attributes, parent roles or cross-database dependencies are unsafe';
    END IF;
    IF NOT pg_catalog.pg_has_role(session_user,ledger,'SET')
       OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members a
         WHERE a.roleid=ledger AND a.member=session_user::regrole::oid AND a.admin_option)
       OR EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members a JOIN pg_catalog.pg_roles m ON m.oid=a.member
         WHERE a.roleid=ledger AND (m.rolname NOT IN ('tradecore_paper_test_migrator',session_user)
           OR (m.rolname='tradecore_paper_test_migrator' AND (a.admin_option OR a.inherit_option OR NOT a.set_option))
           OR (m.rolname=session_user AND (a.inherit_option OR NOT (
             (a.admin_option AND NOT a.set_option AND a.grantor=10)
             OR (NOT a.admin_option AND a.set_option AND a.grantor=a.member)))))) THEN
      RAISE EXCEPTION 'existing ledger membership or provisioning authority is incompatible';
    END IF;
    -- No global-per-database default grants to application/other principals.
    -- PUBLIC EXECUTE is the sole factory default tightened below for this owner.
    IF EXISTS (SELECT 1 FROM pg_catalog.pg_default_acl d,
       LATERAL pg_catalog.aclexplode(d.defaclacl) a WHERE d.defaclrole=ledger AND a.grantee<>ledger
         AND NOT (d.defaclnamespace=0 AND d.defaclobjtype='f' AND a.grantee=0 AND a.privilege_type='EXECUTE')) THEN
      RAISE EXCEPTION 'ledger default privileges require separate review';
    END IF;
    IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
       WHERE n.nspname='public' AND c.relkind IN ('r','p','v','m','f')
         AND (pg_catalog.has_table_privilege(ledger,c.oid,'UPDATE,DELETE,TRUNCATE,TRIGGER')
           OR pg_catalog.has_any_column_privilege(ledger,c.oid,'UPDATE')
           OR (c.relname<>'__EFMigrationsHistory' AND (pg_catalog.has_table_privilege(ledger,c.oid,'SELECT,INSERT')
             OR pg_catalog.has_any_column_privilege(ledger,c.oid,'SELECT,INSERT')))
           OR EXISTS (SELECT 1 FROM pg_catalog.pg_attribute a WHERE a.attrelid=c.oid AND a.attnum>0 AND NOT a.attisdropped
             AND pg_catalog.has_column_privilege(ledger,c.oid,a.attnum,'REFERENCES')
             AND NOT ((c.relname IN ('Users','AspNetUsers') AND a.attname='Id')
               OR (c.relname='RiskDecisionRecords' AND a.attname IN ('Id','UserId')))))) THEN
      RAISE EXCEPTION 'ledger prerequisite privileges exceed the approved column/history grants';
    END IF;
  END IF;
  -- PUBLIC and every other role must lack schema CREATE, including via inheritance.
  -- Cluster superusers remain trusted infrastructure administrators; the owner,
  -- provisioning login and migrator are explicitly trusted migration principals.
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n,
       LATERAL pg_catalog.aclexplode(coalesce(n.nspacl, pg_catalog.acldefault('n', n.nspowner))) a
       WHERE n.nspname='public' AND a.grantee=0 AND a.privilege_type='CREATE')
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles x
       WHERE NOT x.rolsuper AND x.rolname NOT IN ('pg_database_owner','tradecore_paper_test_owner',
         'tradecore_paper_test_migrator','tradecore_paper_ledger_owner',session_user)
       AND pg_catalog.has_schema_privilege(x.oid, 'public', 'CREATE')) THEN
    RAISE EXCEPTION 'public schema CREATE is granted to an untrusted principal; separate review required';
  END IF;
  -- The prerequisite stage must already have run, under separate authorization.
  IF pg_catalog.to_regclass('public."__EFMigrationsHistory"') IS NULL
     OR pg_catalog.to_regclass('public."Users"') IS NULL
     OR pg_catalog.to_regclass('public."RiskDecisionRecords"') IS NULL
     OR pg_catalog.to_regclass('public."AspNetUsers"') IS NULL THEN
    RAISE EXCEPTION 'required public prerequisite relations are absent';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspname='public'
       AND pg_catalog.pg_get_userbyid(nspowner) IN ('pg_database_owner','tradecore_paper_test_owner'))
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
       WHERE n.nspname='public' AND c.relname LIKE 'Paper%')
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
       WHERE n.nspname='public' AND left(p.proname,6)='paper_') THEN
    RAISE EXCEPTION 'unexpected schema owner or paper objects already present; provisioning stage is closed';
  END IF;
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
       WHERE n.nspname='public' AND c.relname IN ('__EFMigrationsHistory','Users','RiskDecisionRecords','AspNetUsers')
       AND pg_catalog.pg_get_userbyid(c.relowner) <> 'tradecore_paper_test_owner') THEN
    RAISE EXCEPTION 'unexpected prerequisite relation owner';
  END IF;
END $$;

-- Catalog inspection needs no inherited table rights. Read prerequisite history
-- explicitly as its owner, so a NOINHERIT provisioning login is supported.
SET LOCAL ROLE tradecore_paper_test_owner;
DO $$
BEGIN
  IF (SELECT array_agg("MigrationId"::text ORDER BY "MigrationId") FROM public."__EFMigrationsHistory") IS DISTINCT FROM
       ARRAY['20261126002458_InitialFoundation','20261126003804_IdentityAndPreferences',
         '20261126010906_RiskProfilesAndPolicies','20261126011030_RiskDecisions',
         '20261126011711_RiskProfileConcurrency','20261126012057_SignalPolicyConcurrency',
         '20261126012548_RiskProfileAccountScope','20261126013707_MessagingOutbox']::text[] THEN
    RAISE EXCEPTION 'exact eight-migration prerequisite history is required';
  END IF;
END $$;
RESET ROLE;

DO $$
BEGIN
  IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_ledger_owner') THEN
    CREATE ROLE tradecore_paper_ledger_owner NOLOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS NOINHERIT;
  END IF;
END $$;
GRANT tradecore_paper_ledger_owner TO tradecore_paper_test_migrator WITH ADMIN FALSE, INHERIT FALSE, SET TRUE;

-- These grants are intentionally narrow and are confined to the test database.
-- They require the provisioning login to SET ROLE to the prerequisite owner.
SET LOCAL ROLE tradecore_paper_test_owner;
GRANT USAGE, CREATE ON SCHEMA public TO tradecore_paper_ledger_owner;
GRANT REFERENCES ("Id") ON public."Users" TO tradecore_paper_ledger_owner;
GRANT REFERENCES ("UserId", "Id") ON public."RiskDecisionRecords" TO tradecore_paper_ledger_owner;
GRANT REFERENCES ("Id") ON public."AspNetUsers" TO tradecore_paper_ledger_owner;
GRANT SELECT, INSERT ON public."__EFMigrationsHistory" TO tradecore_paper_ledger_owner;
RESET ROLE;

-- Defaults apply only to this dedicated owner, in this database. IN SCHEMA alone
-- cannot subtract the global PUBLIC EXECUTE function default. No table, sequence,
-- runtime or administrator execution grants are made. No existing role is altered.
SET LOCAL ROLE tradecore_paper_ledger_owner;
ALTER DEFAULT PRIVILEGES FOR ROLE tradecore_paper_ledger_owner REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
RESET ROLE;

DO $$
BEGIN
  IF pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_paper_ledger_owner','MEMBER')
     OR pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_ledger_owner','MEMBER')
     OR pg_catalog.has_schema_privilege('tradecore_paper_test_app','public','CREATE')
     OR pg_catalog.has_schema_privilege('tradecore_paper_test_runner','public','CREATE')
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles x
       WHERE NOT x.rolsuper AND x.rolname NOT IN ('tradecore_paper_ledger_owner',
         'tradecore_paper_test_migrator', session_user)
       AND pg_catalog.pg_has_role(x.oid, 'tradecore_paper_ledger_owner'::regrole::oid, 'MEMBER')) THEN
    RAISE EXCEPTION 'runtime role can acquire owner privileges or create in public';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members a
       JOIN pg_catalog.pg_roles p ON p.oid=a.roleid JOIN pg_catalog.pg_roles m ON m.oid=a.member
       WHERE p.rolname='tradecore_paper_ledger_owner' AND m.rolname='tradecore_paper_test_migrator'
         AND NOT a.admin_option AND NOT a.inherit_option AND a.set_option)
     OR NOT pg_catalog.has_schema_privilege('tradecore_paper_ledger_owner','public','USAGE')
     OR NOT pg_catalog.has_schema_privilege('tradecore_paper_ledger_owner','public','CREATE')
     OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."Users"','Id','REFERENCES')
     OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."AspNetUsers"','Id','REFERENCES')
     OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."RiskDecisionRecords"','UserId','REFERENCES')
     OR NOT pg_catalog.has_column_privilege('tradecore_paper_ledger_owner','public."RiskDecisionRecords"','Id','REFERENCES')
     OR NOT pg_catalog.has_table_privilege('tradecore_paper_ledger_owner','public."__EFMigrationsHistory"','SELECT')
     OR NOT pg_catalog.has_table_privilege('tradecore_paper_ledger_owner','public."__EFMigrationsHistory"','INSERT') THEN
    RAISE EXCEPTION 'ledger prerequisite grant verification failed';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_default_acl d JOIN pg_catalog.pg_roles r ON r.oid=d.defaclrole
       WHERE r.rolname='tradecore_paper_ledger_owner' AND d.defaclnamespace=0 AND d.defaclobjtype='f'
         AND NOT EXISTS (SELECT 1 FROM pg_catalog.aclexplode(d.defaclacl) a WHERE a.grantee=0 AND a.privilege_type='EXECUTE')) THEN
    RAISE EXCEPTION 'ledger function defaults still expose PUBLIC EXECUTE';
  END IF;
END $$;
COMMIT;

-- After an independently approved migration, separately revoke the temporary
-- CREATE privilege, REFERENCES grants, history grants and migrator membership.
-- Review their actual grantors and dependencies before doing so. The owner of
-- a journal remains intrinsically privileged; it must never be a runtime role.
-- No runtime paper-table permissions or function EXECUTE grants are issued here.
-- In particular paper_admin_adjust is NOT granted: a caller-supplied ActorId is
-- not authentication. Its Identity SELECT and outbox INSERT dependencies are
-- deliberately not granted; decide those only after principal binding is built.
-- Existing schema/PUBLIC privileges are not changed. Unsafe ones stop the script.
-- The only PUBLIC change above is the dedicated ledger owner's future-function
-- default in this test database; existing functions/unrelated defaults are untouched.
-- A concurrent provisioner may cause CREATE ROLE to fail: rollback and inspect;
-- never suppress duplicate-role errors or replay concurrently.
-- Before COMMIT, PostgreSQL transaction rollback covers these role/grant changes.
-- After COMMIT, there is no automatic undo: role removal or revocation requires a
-- separate dependency/grantor review and explicit approval; no DROP OWNED/CASCADE.
-- PG16+ records creator authority in TWO grants: bootstrap role OID 10 grants
-- ADMIN=true/INHERIT=false/SET=false, then createrole_self_grant adds the creator's
-- own ADMIN=false/INHERIT=false/SET=true grant. Only a superuser can change/remove
-- the bootstrap-admin grant; this non-superuser script never attempts that.
