using Npgsql;

namespace TradeCore.DbMigrator;

// Catalog inspection only. No role switching, DDL, grants or migration execution.
public static class LedgerRoleReview
{
    public const string Owner = "tradecore_paper_ledger_owner";
    public static readonly string[] Names = ["tradecore_paper_test_owner", Preflight.Login, Owner,
        "tradecore_paper_test_app", "tradecore_paper_test_runner"];

    public sealed record Role(string Name, bool Login, bool Inherit, bool Elevated);
    public sealed record Membership(string Parent, string Member, bool Admin, bool Inherit, bool Set);
    public sealed record Result(bool Safe, bool FinalReady);

    public static bool SafeRole(Role role) => Names.Contains(role.Name) && !role.Elevated &&
        role.Login == (role.Name is Preflight.Login or "tradecore_paper_test_runner") &&
        (role.Name != Owner || !role.Inherit);

    public static bool SafeMigrationMembership(Membership membership) =>
        membership.Member == Preflight.Login && membership.Parent is "tradecore_paper_test_owner" or Owner &&
        !membership.Admin && !membership.Inherit && membership.Set;

    public static bool SafeRunnerMembership(Membership membership) =>
        membership.Member == "tradecore_paper_test_runner" && membership.Parent == "tradecore_paper_test_app" &&
        !membership.Admin && membership.Inherit && !membership.Set;

    public static async Task<Result> InspectAsync(NpgsqlConnection db, TextWriter output,
        Action<PreflightStage> stage, CancellationToken cancellationToken)
    {
        var safe = true;
        var complete = true;
        stage(PreflightStage.RoleArchitectureQuery);
        await using (var command = new NpgsqlCommand("""
            SELECT r.rolname, r.rolcanlogin, r.rolinherit,
              r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls,
              pg_catalog.has_database_privilege(r.oid,current_database(),'CONNECT'),
              pg_catalog.has_database_privilege(r.oid,current_database(),'CREATE'),
              pg_catalog.has_database_privilege(r.oid,current_database(),'TEMP'),
              pg_catalog.has_schema_privilege(r.oid,'public','USAGE'),
              pg_catalog.has_schema_privilege(r.oid,'public','CREATE')
            FROM pg_catalog.pg_roles r WHERE r.rolname=ANY(@roles) ORDER BY r.rolname
            """, db))
        {
            command.Parameters.AddWithValue("roles", Names);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var found = new HashSet<string>();
            while (await reader.ReadAsync(cancellationToken))
            {
                var role = new Role(reader.GetString(0), reader.GetBoolean(1), reader.GetBoolean(2), reader.GetBoolean(3));
                found.Add(role.Name);
                safe &= SafeRole(role);
                if (role.Name is "tradecore_paper_test_app" or "tradecore_paper_test_runner")
                    safe &= !reader.GetBoolean(5) && !reader.GetBoolean(8);
                await output.WriteLineAsync($"Role {role.Name}: LOGIN={role.Login}; INHERIT={role.Inherit}; elevated={role.Elevated}; CONNECT={reader.GetBoolean(4)}; database CREATE={reader.GetBoolean(5)}; TEMP={reader.GetBoolean(6)}; public USAGE={reader.GetBoolean(7)}; public CREATE={reader.GetBoolean(8)}.");
            }
            complete &= found.Count == Names.Length;
            safe &= Names.Where(n => n != Owner).All(found.Contains);
        }

        stage(PreflightStage.MembershipArchitectureQuery);
        await using (var command = new NpgsqlCommand("""
            SELECT parent.rolname, member.rolname, a.admin_option, a.inherit_option, a.set_option,
              grantor.rolname
            FROM pg_catalog.pg_auth_members a
              JOIN pg_catalog.pg_roles parent ON parent.oid=a.roleid
              JOIN pg_catalog.pg_roles member ON member.oid=a.member
              JOIN pg_catalog.pg_roles grantor ON grantor.oid=a.grantor
            WHERE parent.rolname=ANY(@roles) OR member.rolname=ANY(@roles)
            ORDER BY parent.rolname,member.rolname,grantor.rolname
            """, db))
        {
            command.Parameters.AddWithValue("roles", Names);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var ownerMembership = false;
            var ledgerMembership = false;
            var runnerMembership = false;
            while (await reader.ReadAsync(cancellationToken))
            {
                var m = new Membership(reader.GetString(0), reader.GetString(1), reader.GetBoolean(2), reader.GetBoolean(3), reader.GetBoolean(4));
                if (m.Member == Preflight.Login)
                {
                    safe &= SafeMigrationMembership(m);
                    ownerMembership |= m.Parent == "tradecore_paper_test_owner" && SafeMigrationMembership(m);
                    ledgerMembership |= m.Parent == Owner && SafeMigrationMembership(m);
                }
                if (m.Member is "tradecore_paper_test_runner" or "tradecore_paper_test_app")
                {
                    var allowed = SafeRunnerMembership(m);
                    safe &= allowed;
                    runnerMembership |= allowed;
                }
                // Owner roles must not inherit/acquire other roles. Incoming provisioning
                // authority is audited separately below, including transitive memberships.
                if (m.Member is Owner or "tradecore_paper_test_owner") safe = false;
                var parent = Names.Contains(m.Parent) ? m.Parent : "external role";
                var member = Names.Contains(m.Member) ? m.Member : "external provisioning authority";
                await output.WriteLineAsync($"Membership {member} -> {parent}: ADMIN={m.Admin}; INHERIT={m.Inherit}; SET={m.Set}; grantor={reader.GetString(5)}.");
            }
            safe &= ownerMembership && runnerMembership;
            complete &= ledgerMembership;
        }

        stage(PreflightStage.LedgerPrivilegesQuery);
        // A missing relation is pending, never resolved via a development schema or role.
        // Functions/relations are catalogued without invoking any application function.
        var requirements = """
            WITH ledger AS (SELECT oid FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_ledger_owner'),
            runtime AS (SELECT oid FROM pg_catalog.pg_roles WHERE rolname IN ('tradecore_paper_test_app','tradecore_paper_test_runner')),
            paper_relations AS (SELECT c.* FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
              WHERE n.nspname='public' AND c.relname LIKE 'Paper%' AND c.relkind IN ('r','p','S','v','m','f')),
            paper_functions AS (SELECT p.* FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
              WHERE n.nspname='public' AND left(p.proname,6)='paper_')
            SELECT 'ledger public USAGE/CREATE', EXISTS (SELECT 1 FROM ledger l WHERE
              pg_catalog.has_schema_privilege(l.oid,'public','USAGE') AND pg_catalog.has_schema_privilege(l.oid,'public','CREATE')), false, false
            UNION ALL SELECT 'Users(Id) REFERENCES', EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_class c ON c.oid=pg_catalog.to_regclass('public."Users"')
              WHERE pg_catalog.has_column_privilege(l.oid,c.oid,'Id','REFERENCES')), pg_catalog.to_regclass('public."Users"') IS NULL, false
            UNION ALL SELECT 'AspNetUsers(Id) REFERENCES', EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_class c ON c.oid=pg_catalog.to_regclass('public."AspNetUsers"')
              WHERE pg_catalog.has_column_privilege(l.oid,c.oid,'Id','REFERENCES')), pg_catalog.to_regclass('public."AspNetUsers"') IS NULL, false
            UNION ALL SELECT 'RiskDecisionRecords(UserId,Id) REFERENCES', EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_class c ON c.oid=pg_catalog.to_regclass('public."RiskDecisionRecords"')
              WHERE pg_catalog.has_column_privilege(l.oid,c.oid,'UserId','REFERENCES') AND pg_catalog.has_column_privilege(l.oid,c.oid,'Id','REFERENCES')),
              pg_catalog.to_regclass('public."RiskDecisionRecords"') IS NULL, false
            UNION ALL SELECT 'history SELECT/INSERT', EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_class c ON c.oid=pg_catalog.to_regclass('public."__EFMigrationsHistory"')
              WHERE pg_catalog.has_table_privilege(l.oid,c.oid,'SELECT') AND pg_catalog.has_table_privilege(l.oid,c.oid,'INSERT')),
              pg_catalog.to_regclass('public."__EFMigrationsHistory"') IS NULL, false
            UNION ALL SELECT 'runtime ownership/membership isolation', NOT EXISTS (
              SELECT 1 FROM runtime r JOIN pg_catalog.pg_roles p ON pg_catalog.pg_has_role(r.oid,p.oid,'MEMBER')
              WHERE p.rolname NOT IN ('tradecore_paper_test_app','tradecore_paper_test_runner')), false, true
            UNION ALL SELECT 'runtime owns no database or application objects',
              NOT EXISTS (SELECT 1 FROM runtime r JOIN pg_catalog.pg_database d ON d.datdba=r.oid)
              AND NOT EXISTS (SELECT 1 FROM runtime r JOIN pg_catalog.pg_namespace n ON n.nspowner=r.oid)
              AND NOT EXISTS (SELECT 1 FROM runtime r JOIN pg_catalog.pg_class c ON c.relowner=r.oid
                JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname<>'information_schema')
              AND NOT EXISTS (SELECT 1 FROM runtime r JOIN pg_catalog.pg_proc p ON p.proowner=r.oid
                JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname<>'information_schema'), false, true
            UNION ALL SELECT 'ledger owner has no parent roles', NOT EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_auth_members a ON a.member=l.oid), false, true
            UNION ALL SELECT 'ledger owner dedicated database boundary', NOT EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_database d ON d.datdba=l.oid)
              AND NOT EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_namespace n ON n.nspowner=l.oid)
              AND NOT EXISTS (SELECT 1 FROM ledger l JOIN pg_catalog.pg_shdepend d ON d.refobjid=l.oid
                WHERE d.refclassid='pg_catalog.pg_authid'::regclass AND d.dbid NOT IN (0,(SELECT oid FROM pg_catalog.pg_database WHERE datname=current_database()))), false, true
            UNION ALL SELECT 'ledger default grants restricted to owner', NOT EXISTS (
              SELECT 1 FROM ledger l JOIN pg_catalog.pg_default_acl d ON d.defaclrole=l.oid
                CROSS JOIN LATERAL pg_catalog.aclexplode(d.defaclacl) a WHERE a.grantee<>l.oid), false, true
            UNION ALL SELECT 'ledger prerequisite data privileges restricted', NOT EXISTS (
              SELECT 1 FROM ledger l CROSS JOIN pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
              WHERE n.nspname='public' AND c.relname NOT LIKE 'Paper%' AND c.relkind IN ('r','p','v','m','f')
                AND (pg_catalog.has_table_privilege(l.oid,c.oid,'UPDATE,DELETE,TRUNCATE,TRIGGER')
                  OR pg_catalog.has_any_column_privilege(l.oid,c.oid,'UPDATE')
                  OR (c.relname<>'__EFMigrationsHistory' AND (pg_catalog.has_table_privilege(l.oid,c.oid,'SELECT,INSERT')
                    OR pg_catalog.has_any_column_privilege(l.oid,c.oid,'SELECT,INSERT')))
                  OR EXISTS (SELECT 1 FROM pg_catalog.pg_attribute a WHERE a.attrelid=c.oid AND a.attnum>0 AND NOT a.attisdropped
                    AND pg_catalog.has_column_privilege(l.oid,c.oid,a.attnum,'REFERENCES')
                    AND NOT ((c.relname IN ('Users','AspNetUsers') AND a.attname='Id')
                      OR (c.relname='RiskDecisionRecords' AND a.attname IN ('Id','UserId'))
                      OR (c.relname='ExchangeAccounts' AND a.attname IN ('Id','UserId')))))), false, true
            UNION ALL SELECT 'ledger memberships restricted', NOT EXISTS (
              SELECT 1 FROM ledger l JOIN pg_catalog.pg_roles p ON p.oid<>l.oid AND pg_catalog.pg_has_role(p.oid,l.oid,'MEMBER')
              WHERE NOT p.rolsuper AND p.rolname<>'tradecore_paper_test_migrator'
                AND NOT (p.rolcanlogin AND p.rolcreaterole AND NOT p.rolsuper AND NOT p.rolcreatedb AND NOT p.rolreplication AND NOT p.rolbypassrls
                  AND EXISTS (SELECT 1 FROM pg_catalog.pg_roles own WHERE own.rolname='tradecore_paper_test_owner' AND pg_catalog.pg_has_role(p.oid,own.oid,'SET')))), false, true
            UNION ALL SELECT 'ledger creator grant options restricted', NOT EXISTS (
              SELECT 1 FROM ledger l JOIN pg_catalog.pg_auth_members a ON a.roleid=l.oid
                JOIN pg_catalog.pg_roles m ON m.oid=a.member WHERE m.rolname<>'tradecore_paper_test_migrator'
                AND (a.inherit_option OR NOT ((a.admin_option AND NOT a.set_option AND a.grantor=10)
                  OR (NOT a.admin_option AND a.set_option AND a.grantor=a.member)))), false, true
            UNION ALL SELECT 'paper object ownership',
              NOT EXISTS (SELECT 1 FROM paper_relations WHERE pg_catalog.pg_get_userbyid(relowner)<>'tradecore_paper_ledger_owner')
              AND NOT EXISTS (SELECT 1 FROM paper_functions WHERE pg_catalog.pg_get_userbyid(proowner)<>'tradecore_paper_ledger_owner'), false, true
            UNION ALL SELECT 'runtime direct paper table/column access denied', NOT EXISTS (
              SELECT 1 FROM paper_relations c CROSS JOIN runtime r WHERE c.relkind<>'S' AND
                (pg_catalog.has_table_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,REFERENCES,TRIGGER')
                  OR pg_catalog.has_any_column_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,REFERENCES'))), false, true
            UNION ALL SELECT 'runtime sequence privileges denied', NOT EXISTS (
              SELECT 1 FROM paper_relations c CROSS JOIN runtime r WHERE c.relkind='S' AND pg_catalog.has_sequence_privilege(r.oid,c.oid,'USAGE,SELECT,UPDATE')), false, true
            UNION ALL SELECT 'runtime paper function execution denied', NOT EXISTS (
              SELECT 1 FROM paper_functions p CROSS JOIN runtime r WHERE pg_catalog.has_function_privilege(r.oid,p.oid,'EXECUTE')), false, true
            UNION ALL SELECT 'PUBLIC paper privileges denied', NOT EXISTS (
              SELECT 1 FROM paper_relations c CROSS JOIN LATERAL pg_catalog.aclexplode(coalesce(c.relacl,
                pg_catalog.acldefault(CASE WHEN c.relkind='S' THEN 'S'::"char" ELSE 'r'::"char" END,c.relowner))) a WHERE a.grantee=0)
              AND NOT EXISTS (SELECT 1 FROM paper_functions p CROSS JOIN LATERAL pg_catalog.aclexplode(coalesce(p.proacl,
                pg_catalog.acldefault('f',p.proowner))) a WHERE a.grantee=0)
              AND NOT EXISTS (SELECT 1 FROM paper_relations c JOIN pg_catalog.pg_attribute attr ON attr.attrelid=c.oid
                CROSS JOIN LATERAL pg_catalog.aclexplode(attr.attacl) a WHERE a.grantee=0), false, true
            UNION ALL SELECT 'ledger default function PUBLIC EXECUTE revoked', EXISTS (
              SELECT 1 FROM ledger l JOIN pg_catalog.pg_default_acl d ON d.defaclrole=l.oid AND d.defaclnamespace=0 AND d.defaclobjtype='f'
              WHERE NOT EXISTS (SELECT 1 FROM pg_catalog.aclexplode(d.defaclacl) a WHERE a.grantee=0 AND a.privilege_type='EXECUTE')), false, false
            UNION ALL SELECT 'expected paper tables present', NOT EXISTS (
              SELECT 1 FROM unnest(ARRAY['PaperAccounts','PaperPositions','PaperOrders','PaperFills','PaperProtections','PaperReceipts',
                'PaperBalanceEntries','PaperJournals','PaperFundingAudits','PaperJournalLines','PaperJournalSeals']) required(name)
              WHERE NOT EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname='public' AND c.relname=required.name AND c.relkind='r')), false, false
            ORDER BY 1
            """;
        await using (var command = new NpgsqlCommand(requirements, db))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            while (await reader.ReadAsync(cancellationToken))
            {
                var satisfied = reader.GetBoolean(1);
                var pending = reader.GetBoolean(2);
                var security = reader.GetBoolean(3);
                complete &= satisfied && !pending;
                if (security) safe &= satisfied;
                await output.WriteLineAsync($"Role requirement [{reader.GetString(0)}]: {(pending ? "pending prerequisite objects" : satisfied ? "verified against current catalogs" : "missing or unsafe")}.");
            }
        stage(PreflightStage.ObjectPrivilegeInventoryQuery);
        await using (var command = new NpgsqlCommand("""
            SELECT pg_catalog.pg_get_userbyid(n.nspowner),
              (SELECT count(*) FROM pg_catalog.pg_class c WHERE c.relnamespace=n.oid AND c.relname LIKE 'Paper%' AND c.relkind IN ('r','p')),
              (SELECT count(*) FROM pg_catalog.pg_class c WHERE c.relnamespace=n.oid AND c.relkind='S'),
              (SELECT count(*) FROM pg_catalog.pg_proc p WHERE p.pronamespace=n.oid AND left(p.proname,6)='paper_')
            FROM pg_catalog.pg_namespace n WHERE n.nspname='public'
            """, db))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException();
            await output.WriteLineAsync($"Object inventory: public owner={reader.GetString(0)}; paper tables={reader.GetInt64(1)}; public sequences={reader.GetInt64(2)}; paper functions={reader.GetInt64(3)}. No sequence grant is planned (GUID/non-generated keys); inspect any future sequence separately.");
            if (reader.GetInt64(1) == 0 || reader.GetInt64(3) == 0)
                await output.WriteLineAsync("Installed ledger privilege/ownership validation is incomplete: catalog absence checks do not verify future objects, triggers or execution denial.");
            complete &= reader.GetInt64(1) > 0 && reader.GetInt64(3) > 0;
        }
        stage(PreflightStage.ProvisioningAuthorityQuery);
        await using (var command = new NpgsqlCommand("""
            SELECT count(*) FROM pg_catalog.pg_roles p
            WHERE p.rolcanlogin AND p.rolcreaterole AND NOT p.rolsuper AND NOT p.rolcreatedb AND NOT p.rolreplication AND NOT p.rolbypassrls
              AND EXISTS (SELECT 1 FROM pg_catalog.pg_roles own WHERE own.rolname='tradecore_paper_test_owner' AND pg_catalog.pg_has_role(p.oid,own.oid,'SET'))
            """, db))
        {
            var candidates = (long)(await command.ExecuteScalarAsync(cancellationToken))!;
            await output.WriteLineAsync($"Non-superuser CREATEROLE login candidates with SET prerequisite owner: {candidates}. Explicit operational approval of the provisioning principal is still required.");
        }
        await output.WriteLineAsync($"Role review: existing configuration safe={safe}; final ledger configuration ready={safe && complete}. No roles or grants changed.");
        return new Result(safe, safe && complete);
    }
}
