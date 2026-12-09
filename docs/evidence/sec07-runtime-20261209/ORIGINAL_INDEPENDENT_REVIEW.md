# Independent G02-SEC07-RUNTIME-R1 review

**REQUEST CHANGES — G02-SEC07-RUNTIME-R1 ONLY**

9 December 2026, Asia/Dubai. Reviewer: `01a23df8-bd13-7ee0-a829-6779d317433c`. One unresolved P2 finding. No source, test, repository documentation, Git state or frozen author evidence was modified. This new runtime-gate review does not reopen or expand the accepted M06 children.

## Finding SEC07-RUNTIME-IR-01 — P2 — effective schema CREATE is skipped for excluded namespaces

Location: `E:/Development/TradeCore/src/TradeCore.Infrastructure/Persistence/ApiRuntimeConnectionGuard.cs:106–108`.

The namespace predicate rejects ownership of any namespace, but checks effective CREATE only where the namespace does not start with `pg_` and is not `information_schema`. An otherwise admissible nonowner login with a pre-existing direct CREATE grant on `information_schema` is therefore not rejected by this predicate. Before that login has created any object, the separate relation/function/type ownership checks do not reject it either. The other identity, TLS, membership, database CREATE/TEMP and financial-grant checks can all remain satisfied. The first EF open can consequently pass this gate and readiness can report Healthy while the session retains schema DDL authority.

This violates assignment sections7/10/11 and the accepted security role matrix's prohibition on effective runtime DDL. It does not require an actively malicious DBA, a compromised service, a financial function grant, ownership or role membership: the unsafe pre-existing privilege configuration is what the gate is intended to reject. No claim is made that the currently installed runner has this grant, that a production API was launched, or that financial mutation occurred.

This is a **static conclusion**, not an executed privilege experiment. PostgreSQL documents schema CREATE as allowing creation of new objects in that schema; `pg_namespace.nspacl` represents schema access privileges. The exclusion at line107 suppresses inspection of precisely that capability for these namespaces. Sources inspected: [PostgreSQL18 privileges](https://www.postgresql.org/docs/18/ddl-priv.html), [pg_namespace](https://www.postgresql.org/docs/18/catalog-pg-namespace.html). No quoted source passage or external probe was needed.

Required correction: reject effective schema CREATE wherever it confers runtime DDL authority, including `information_schema`; do not infer safety from a namespace name. Add relevant regression coverage and document any justified exception precisely. The existing eighteen configuration tests and seven actual PostgreSQL cases do not isolate this privilege variant. No grants, revokes, role alterations, schema changes or substitute fixture were performed during this review. No fix is implemented by the reviewer.

## Scope, ownership and independent eligibility

Human request: attachment `b56b984c-19cf-45d9-9411-6ccbe13550a6/Pasted text.txt`, exact frozen package `C:/Users/Tarahan/Documents/Codex/2026-12-08/tradecore-m06-full-reconciliation/review-package-r2`. Its FINALIZATION was COMPLETE/RELEASED at `2026-12-09T05:16:06.813969+00:00`, all_operations_finished=true. Primary actual status was idle/completed; the three historical peer authors were notLoaded/completed. No concurrent TradeCore author, validator or owned55435 listener was present at acquisition. A pre-existing unrelated PostgreSQL process tree was observed only through OS metadata and left untouched; no connection, query, preflight or stop targeted it.

Actual primary turn `01a2573b-2fc7-7d03-822c-a0f9e0891b9f` records creation of the guard and two test files and the new Program registration change (fileChange `exec-bb78fcb0-d131-40fb-b658-c2b1718c5732`). Turn `01a25928-533c-71e0-b6f6-62fc423ecbe9` records the later guard corrections. Actual contribution records establish primary authorship of this new delta. The reviewer's own retained session call inputs were inspected for contribution history: earlier Program references were reads or evidence inventory operations; the reviewer did not author this guard, registration delta or these tests. Historical review findings do not establish authorship. Self read_thread is unsupported, so the reviewer's own local session log was used only for this contribution audit, with no credential/log export. Eligibility is established for these four new-scope files. Details: OWNERSHIP_ELIGIBILITY.json.

Permanent AGENTS continuity/one-slot rules, current assignment/self-review, latest checkpoints/status/roadmap/team coordination, Stage3B.2 security role matrix/readiness paragraph, owner decision package, full-M06 reconciliation and traceability records were inspected. The explicit human frozen-review instruction takes precedence over the generic requirement to edit shared milestone documents. This report is the separate additive handoff record; repository documentation remains frozen for the primary to reconcile after release.

## Exact reviewed identities

Branch `main`; full HEAD `161e7599e6c579c9bf0e09535d218d11934c8e88`; index SHA256 `05081a9a5cf5c67de7686c17208ed8f0ebf6cfda11c35da5fd178582e1f3f556`; zero staged. HEAD, index, complete modified/untracked status and all579 current repository files are unchanged at final preservation.

| Manifest | Records | SHA256 |
|---|---:|---|
| repository-manifest.json | 579 | `2d75006dfa2f494c6b56660ff7cf029b849c375982dc543dca1f97d5b446c29c` |
| external-artifact-manifest.json | 6597 | `d3d404a0705e5ec74e82f8b15d60bc09aac992927ca97c7288bd02c34bc93dc7` |
| package-manifest.json | 2507 | `62a9ea19b5b9187c857e571ab37a080e16d16ce18bf74667dc55ad805fe53e23` |

All records were independently rehashed against their original paths; every external logical record also matched its content-addressed package_path. Current repository, repository-snapshot, entry-reconstruction and HEAD-reconstruction each matched every579 repository byte. FINALIZATION itself stayed exact. No frozen file was overwritten.

| Complete reviewed file | SHA256 |
|---|---|
| src/TradeCore.Infrastructure/Persistence/ApiRuntimeConnectionGuard.cs | `ed7bb4ea36efd54803b346df365558da455b0dcffe00243a3b7a58d5ee2189a3` |
| src/TradeCore.Api/Program.cs | `21758fc449adff108c0aed3b7f97dde38327f21d2334a537665656f0d252a357` |
| tests/TradeCore.UnitTests/ApiRuntimeConnectionGuardTests.cs | `cb230b12edb2cd3d23da621e9c28b6eb5e5a61589c34dc0b1ec4146d914a9892` |
| tests/TradeCore.IntegrationTests/IsolatedApiRuntimeGuardPostgresTests.cs | `aabfcf1af8efd9d09dd58d68cc551846f2be62511ca33bdf0e3b355ee19d334a` |

The complete incremental patch's source/test sections contain exactly these four paths. Entry patch SHA256 `702d0985bf38273c343f5c1a64ee988e699e706f12447b2d9e3381177cc1ac7f`; HEAD patch SHA256 `88b2adc9905bac3d74730d0d053502419935d20128999b09976d9221df245c3e`. Both native check/apply pairs, command arrays, UTC/native0 results and reconstruction records were inspected; the reviewer independently rehashed both already reconstructed trees, and did not execute Git apply. Per-process core.autocrlf=false in author records is not a repository/global setting change. Full historical tracked/untracked content is represented; HEAD alone is not the review identity.

## Code and test assessment

The complete four files and unchanged immediate dependencies were inspected. Program attaches the immutable guard instance to the API's string-based Npgsql DbContext registration; no financial operation, migration or worker is registered by this delta. DatabaseHealthCheck reaches this options registration through EF CanConnectAsync, returns generic Unhealthy on failure, and liveness stays separate. Existing IdentityFlow replaces both provider options registrations with SQLite in TestServer; its successful run is not PostgreSQL API startup or proof of a provisioned production runtime role.

Configuration pins are separate from credentials, ordinally compared to connection settings, strict UTF8/NUL/63-byte bounded and reject invalid surrogate encoding. VerifyFull, disabled GSS substitution/multiplexing and nonpersistent security information are required. The actual probe runs on the opened connection, checks actual TLS/current/session identity and nonowner/nonsuperuser attributes, denies other role memberships (including noninherited/SET paths), database CREATE/TEMP and object ownership, and checks effective direct table/column grants plus function/procedure EXECUTE in tc_finance. All probe functions, relations and comparison/regex operators are catalog-qualified; parameters carry the expected names. Namespace CREATE coverage has the concrete defect above.

Sync/async opened hooks perform fresh probes without shared mutable connection state or cached approval. Denial/probe errors close and return a generic exception without an inner SQL exception; async cancellation closes and propagates cancellation. Command disposal and best-effort close paths were inspected. Configuration rejection runs before Npgsql IO. Pooling is not an approval cache: a subsequent EF open reaches the hooks again. These cleanup/cancellation/pooling statements are static conclusions; no cancellation fault, pool poisoning, close failure, role alteration or extra endpoint experiment was executed. Only the exact permitted filters were run.

The18 unit cases inspect missing/mismatched pins, NUL, transport settings, excessive multibyte names, invalid UTF16, disabled GSS substitution and configuration-only non-attestation. The7PG cases exercise actual EF sync/async runner admission, sync/async service-membership denial/closure, direct owner catalog denial and safe/unsafe-role readiness. The owner case calls VerifySessionAsync directly and does not prove EF owner-open cleanup. No current test supplies CREATE on an excluded namespace or experimentally isolates every effective-permission predicate. Full schema/grammar/ACL certification, public Identity DML provisioning, capacity and malicious DBA resistance are outside this bounded scope.

## Independent execution versus inspected author evidence

All commands ran sequentially under this reviewer's sole slot, with new review-owned output paths. Exact arrays, UTC, native exits, before/after hashes for all579 repository files, logs and TRX are retained per run and indexed in INDEPENDENT_VERIFICATION.json.

| Independently executed | Debug | Release |
|---|---:|---:|
| Whole solution normal build, warnings/errors | native0;0/0 | native0;0/0 |
| ApiRuntimeConnectionGuardTests | 18 passed | 18 passed |
| Narrow integration filter,7PG+2API | 9 passed | 9 passed |
| Failed / skipped / source drift | 0/0/0 | 0/0/0 |

Build: `dotnet build TradeCore.sln -c <configuration> --no-restore --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false`.

Tests use the respective tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj or tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj, `--no-build`, those same common switches, `--logger trx;LogFileName=independent.trx` and separate results directories. Exact filters:

- `FullyQualifiedName~ApiRuntimeConnectionGuardTests`
- `FullyQualifiedName~IsolatedApiRuntimeGuardPostgresTests|FullyQualifiedName~IdentityFlowTests|FullyQualifiedName~HealthCheckTests`

Debug/Release IDs, exact names and outcomes match each other and the final author's corresponding narrow maps. These are normal builds; no clean, rebuild, full-unit, broad integration or accepted M06 test repetition is claimed. No source/test correction was made after these runs.

**Inspected, not independently rerun:** final author r7 six raw command records, all321 source hashes per command against current source, exact original logs/TRX and RUNTIME_GUARD_VERIFICATION_r7; author18/9 per configuration/native0/zero fail/skip/drift/equal maps. The original author3pass/2fixture-name failures and the original source with nonexistent tradecore_financial_test_runner were inspected and remain preserved. The raw failure is KeyNotFoundException in target-pin lookup before connecting in those two cases. Earlier intermediate variants and the incomplete path-length-failed first package were not relabelled final. Prior author2389 and independent11/16 are historical M06 results only; they are not new full-suite evidence for the guard.

Reviewer evidence-collector diagnostics are retained in HARNESS_DIAGNOSTICS.md. They do not affect build/test outcomes or indicate repository drift; no completed test was rerun to repair a collector.

## Database identity, preservation and release

Only the already authorized owned target was started after fixed-path/binary/config/clean-shutdown/offline system checks. System `7716663408440891312`, database `tradecore_paper_test`, OID16392, localhost55435, PostgreSQL180007/18.7, original fixed data directory, VerifyFull TLS/full durability, actual bootstrap identity and two loopback listeners were verified. Raw pg_controldata output/authentication nonce was kept in memory solely for identity/state extraction and never exported. Credentials stayed in original private UserSecrets/passfile/certificate locations and were not printed/copied.

New READ ONLY guarded SERIALIZABLE audits before/after the tests match the previous independent retained fixture baseline and the author's final baseline: all89 table fingerprints and the complete project catalog snapshot (roles, memberships, schemas, columns, constraints, triggers, functions and migration histories) are exact. No financial operation, DDL, role/grant change, migration, seed, row cleanup or data mutation occurred. Final read-only privileges:61financial functions,7G02/11public histories, runtimeDML0, PUBLICfinanceEXECUTE0, serviceADMINfalse, operatorObservefalse, legacyObserverfalse, runnerSafetyfalse, service/operatorSafetytrue, Charged0, unheldUNKNOWN0, activeOther0. These are privilege/catalog checks, not calls to failed-proof or other financial operations.

Reviewer-started server PID10284 was normally stopped with native0 after active-operation and established-connection checks; its exact postmaster.pid was verified before stopping. The pre-existing unrelated process tree was untouched. Final OS metadata shows no owned55435 listener/connection or dotnet/testhost/MSBuild validator; the primary remained idle/completed. No pending reviewer operation remains.

Incoming573 preservation:554 exact,16 additive suffix documents,2 separately versioned canonical JSON files and1 separately unaccepted Program correction. Original accepted source/test/project/configuration bytes remain exact apart from that explicitly new Program delta. All893 old requirement texts/source references and all878 original records remain preserved; only three prior child disposition/status fields reflect the genuine earlier A5/A6/A8 PASS, with one new guard record (894requirements/40nodes). Previous903 author external,2654 author-package,150 independent-output and11 reviewed-source records were independently rehashed exact. All earlier bounded acceptances and historical REQUEST CHANGES reports remain unchanged.

The security-blocked malformed-seal/replay/old-observation/failed-proof experiments remain experimentally UNVERIFIED. No substitute SQL, fixture, direct invocation, external process or endpoint was used, and no waiver/PASS for that experimental requirement is inferred. Full M06 remains NOT ACCEPTED. Full SEC07/SEC08/M11, production runtime provisioning, financial activation, G02/Phase5 acceptance and M07–M11 predecessor gates are not accepted here. No scheduling action occurred; the previously recorded one-time wakeup is untouched.

**All review operations are finished. Sole execution slot RELEASED to primary `01a24d51-3d5c-7d30-b580-00038cfcc1aa`.** Exact next: primary reconciles this new P2 finding and shared checkpoint after verifying safe release; this reviewer stops without implementing fixes or dispatching another review.
