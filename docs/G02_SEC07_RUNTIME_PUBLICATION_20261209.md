# SEC07-RUNTIME-IR-01 remediation and publication

9 December 2026, Asia/Dubai. AUTHOR verification only. Independent PASS pending.

The original reviewer reported P2 SEC07-RUNTIME-IR-01 against R1, a static schema-privilege blind spot. The exact unchanged report is retained in [evidence](evidence/sec07-runtime-20261209/ORIGINAL_INDEPENDENT_REVIEW.md), SHA25638af81ce9119f0cef914f79cec0873dd4f336dde047cf829c15d58a1a0055053. Its genuine18unit/9integration per configuration are historical independent results. They are not this publication's independent review.

## Correction and source scope

R1 excluded information_schema and pg_* from effective CREATE evaluation while separately rejecting namespace owners. An otherwise admissible nonowner with a direct grant could pass. The already authored R2 correction retains ownership denial and uses pg_catalog.has_schema_privilege(actual_role_oid,namespace_oid,'CREATE') across every pg_namespace row. No namespace name is trusted. PostgreSQL handles effective direct/PUBLIC/inherited grants; unchanged membership denial also rejects SET-only authority. Ownership denial covers an owner who revoked CREATE but retains regrant rights. Configuration, TLS, identity, database/object/financial checks and sync/async cleanup remain unchanged. The production guard matches the prior frozen R2 bytes exactly; this author added test coverage and prepared publication.

Published code files:

- src/TradeCore.Infrastructure/Persistence/ApiRuntimeConnectionGuard.cs — includes original guard plus R2 predicate because the entire file was previously untracked.
- src/TradeCore.Api/Program.cs — existing SEC07-only interceptor registration, necessary to enforce the published guard; no new edit by this author.
- tests/TradeCore.UnitTests/ApiRuntimeConnectionGuardTests.cs — original18 focused configuration cases, previously untracked.
- tests/TradeCore.IntegrationTests/ApiRuntimeSchemaPrivilegePostgresTests.cs — original22 plus4 new privilege cases; two strictly enumerated synthetic target profiles.

No accepted M06, M05, migration, financial execution, Slot10, holds, UNKNOWN handling or unrelated guard was changed or staged. Earlier five unpublished accepted commits remain in history and are necessarily included by a fast-forward push. All unrelated incoming modifications/untracked files remain preserved. Three shared status files receive only this mission's new prefix in the index; their large prior unstaged changes remain unstaged.

## Regression evidence

Every PostgreSQL variant exercises actual EF sync/async opens and DatabaseHealthCheck readiness, including closed generic-denial behavior and safe readmission after cleanup. Direct CREATE on information_schema/pg_catalog/pg_toast, ordinary no-DDL login, database owner, service membership, inherited/SET-only authority, namespace owner with/without self-revoked CREATE, PUBLIC grant are retained. New cases cover ordinary-schema direct CREATE without ownership, and mixed USAGE-only/ordinary/system schemas. The mixed case stays denied after one CREATE is revoked while information_schema CREATE remains, and admits only after every CREATE grant is revoked. No object is created within a system schema. Conservative pg_toast capability denial does not prove that every possible system-schema DDL statement is executable.

| Actual new author execution | Debug | Release |
|---|---:|---:|
| Whole working solution build | native0,0warnings,0errors | native0,0warnings,0errors |
| Focused configuration tests |18pass,0fail,0skip|18pass,0fail,0skip|
| Privilege/API integration |28pass(26actualPG+2API),0fail,0skip|28pass(26actualPG+2API),0fail,0skip|
| Source drift |0|0|
| Clean HEAD+four-file candidate build |native0,0warnings,0errors|native0,0warnings,0errors|
| Clean candidate configuration/API |18unit+2API pass|18unit+2API pass|

Per-configuration ID/name/outcome maps match for the working-tree runs. Clean candidate verification establishes that this scoped commit builds without unrelated uncommitted M06 sources; it repeats no PostgreSQL cases. Exact command arrays, UTC/native exits, source manifests, logs and TRX are in evidence/sec07-runtime-20261209. Builds use --no-restore --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false; tests also use --no-build. No full unit suite, broad integration or WITHHELD test was run.

## Isolation, preservation and diagnostics

Fresh independent synthetic system7717328244798917380/database tc_sec07_r2/OID16388/private-tc-sec07-publish-01a25b6e/data/localhost55436/PostgreSQL180007 was provisioned only after offline ownership/binary/port checks. TLS VerifyFull/SCRAM, exact session/system/OID/directory/version and full durability are verified before privileged test operations. Only freshly created synthetic roles and permissions were changed. Original dedicated project certificates and private credentials were reused without modification or export. No database outside this new cluster was connected to, started or stopped. All original M06 and frozen R2 cold files match their incoming manifests. New PID9212 was normally stopped native0; private cluster retained outside Git/package.

All temporary grants, memberships, owners and test schemas were removed/restored. Six build/test commands each exited0. The enclosing matrix wrapper exited1 at the strict raw catalog comparison: pg_toast's NULL ACL became an explicit default-owner ACL after GRANT/REVOKE. A separate guarded READ ONLY native0 probe confirms equality to pg_catalog.acldefault('n',nspowner); all other catalog fields match exactly. No catalog update or fabricated raw equality is used. See ACL_REPRESENTATION_RECONCILIATION.json and the original audit-after command.json. First provisioning attempt stopped before cluster creation because the preservation manifest already existed; the existing manifest was compared instead of overwritten. No tests were rerun for either collector diagnostic.

Historical first-fixture six OID failures, genuine old-R1 six admission failures, and wider fixed-source6pass/16 CONNECT-cleanup failures remain raw historical evidence. Original old-source readiness was not reached, so it is not claimed reproduced. Historical frozen R2 package2484 records are rehashed exact. Original reports, source snapshots, failures and packages remain unchanged.

## Review, limits and publication identity

Critical review checked the exact R1-to-R2 predicate delta, actual session binding, effective ACL evaluation, ownership and SET-only denial, parameterization/catalog-qualified operators, safe error/close semantics, no caching, sync/async/readiness coverage, cleanup and absence of financial registration. No new in-scope production defect was established. This is connection admission, not protection against a later privileged administrator change or full production provisioning/capacity certification.

Source commit SHA: `6efc1cca41966557441abfb57a22cd1bcf53297e`. Normal fast-forward push completed with native0 after fresh fetch/ancestry checks. Direct GitHub git ls-remote and fetched origin/main both returned that exact SHA. PUBLICATION.json preserves the command arrays, UTC/native exits and remote readback. A following documentation-only commit records this receipt; its final remote SHA is captured in the frozen package FINALIZATION.json. No source/test changes or test rerun occurs for that receipt.

Independent review remains PENDING. New package for the published R2 source plus test supplement must be submitted HUMAN MANUALLY to the same reviewer01a23df8-bd13-7ee0-a829-6779d317433c; AGENTS.md requires human-manual submission and prohibits automatic dispatch/new reviewers. No independent PASS is supplied by this author. SEC07-R1 stays open until that genuine disposition.

Full M06 still needs restricted-evidence disposition and a complete mission-wide independent verdict. M07 requires full accepted M06+O08/D12/S03–S04; M08 requires M07; M09 requires M08; M10 requires M09+selected paper policy; M11 requires all predecessors+integrated security+owner recognition. Full M06/SEC07/SEC08/M11/G02/Phase5 remain unaccepted. Restricted malformed-seal/replay/old-observation/failed-proof experiments remain unexecuted. No Phase6/G03/live finance or schedule change.

PostgreSQL references: [privileges](https://www.postgresql.org/docs/18/ddl-priv.html), [privilege inquiry functions](https://www.postgresql.org/docs/18/functions-info.html#FUNCTIONS-INFO-ACCESS-TABLE). Source hashes: SOURCE_MANIFEST.json.

Source staging normalizes CRLF/LF according to the existing repository configuration. PUBLISHED_SOURCE_MANIFEST.json records the exact staged-blob and tested-working-byte SHA256 values and asserts that their only difference is line endings. No repository/global Git configuration was changed.

Raw evidence is staged as exact byte blobs, preserving original reviewer reports, TRX and user text including their original whitespace. This is separate from the source line-ending identities above.
