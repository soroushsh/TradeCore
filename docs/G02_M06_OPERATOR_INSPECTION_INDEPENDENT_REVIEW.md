# G02-M06 — TAOD1 data / operator inspection independent review — 6 December 2026

**REQUEST CHANGES — TAOD1 DATA / OPERATOR INSPECTION COMPONENTS ONLY.** One P2 finding remains in the TAOD1 creation path. No additional actionable defect was found in the reviewed operator authority/receipt inspection paths. Full selected-retention M05 acceptance and independently closed G02-M06-IR-01 R1 are unchanged. This review does not accept full M06/G02, operator decisions or any deployment.

## G02-M06-OP-IR-01 — P2 — validate creation inputs before caller-sized allocations

`src/TradeCore.Infrastructure/Persistence/G02/RetentionOperatorDecisionRecord.cs`, lines 34–38: CreateData calls `Utf8.GetBytes(actor)` before enforcing the 63-byte actor maximum and clones the entire `originalObservation` before its decoder enforces the 65,536-byte proof maximum. Thus already invalid inputs cause allocations proportional to their caller-supplied size before throwing. The finite output grammar does not bound this rejection path. This contradicts the selected TAOD1 contract's claim that lengths are checked before allocation and is absent from the new regressions: the huge-blob/truncated-prefix case exercises DecodeData, not these CreateData paths.

Independent Debug and Release probes allocate their incoming buffer/string **before** measurement, then call the real compiled CreateData by reflection and measure `GC.GetAllocatedBytesForCurrentThread`. A valid original start, nonempty decision, supported Aborted target and ordinary actor/proof controls isolate the oversize field. A same-size DecodeData control confirms that this is not merely the memory already occupied by the caller's input. Reflection/PowerShell/exception overhead is included; these are observed managed allocations, not calibrated resident-memory or production-throughput claims.

| Rejection path; 8,388,608-byte input | Debug new managed allocation | Release new managed allocation |
|---|---:|---:|
| CreateData, oversized proof byte array | 8,433,296 | 8,433,328 |
| CreateData, oversized ASCII actor (8,388,608 UTF-8 bytes) | 8,420,064 | 8,420,080 |
| DecodeData, same-size byte array | 35,552 | 35,568 |

The 1 MiB cases show the corresponding smaller allocations; all inputs ultimately reject with ArgumentException. The issue is **allocation before rejection**, not acceptance of an oversized canonical record. Source inspection independently corroborates the exact clone/encoding sites. The codec is currently internal and no exposed production/network exploit was demonstrated; the defect is in the implemented bounded-data contract before it is used by the future operator boundary.

Correction requested: enforce proof length before cloning, and determine/reject the strict UTF-8 actor size before allocating its encoded array. A cheap actor character-length bound may precede UTF-8 byte counting; preserve strict surrogate rejection, NUL rejection, exact non-normalized bytes and multibyte boundary behavior. Bound checks should precede scans/copies where the input's known length already makes it invalid. Add meaningful CreateData oversize regressions; preserve existing positive and malformed-data coverage. The author must implement the correction; the reviewer changed no feature source/test. No administrative role, migration or broader policy change is required to resolve this finding.

## Independence, source scope and inspection

Reviewer session `01a23df8-bd13-7ee0-a829-6779d317433c` made no TAOD1/operator implementation, design correction or feature-test contribution. Root author `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9` explicitly finished operations and released the sole modifier/validator slot; root waited. Earlier author `01a2419f-415e-7491-aa5e-7a49676bf248` remained idle. Before validation the actual read-only audit found zero peer active transactions, the prospective operator role absent and no partial operation. No subagent/other chat was dispatched.

All 279 current source/project fingerprints and the actual `NormativeFiles` entries of review-source.json match the frozen handoff. Independent comparison to the accepted R1's 275 paths confirms exactly four added files and one changed wrapper, no removals: TAOD1 source/tests, operator SQL/tests, and RetentionAttemptReceiptReader.cs. Installed SQL/five migrations, M05 participant/pure receipt verifier, R1 outcome correction, attempt guards and remaining original sources are unchanged. Separate evidence retains the delta, exact hashes and eligibility.

| Reviewed path | SHA-256 |
|---|---|
| RetentionOperatorDecisionRecord.cs | D43F9BB5259263A670430A742F080AD60070E3286F8A2B65B80135F5AF892043 |
| G02RetentionOperatorAuthoritySql.cs | 32146803CD87325CB1A3CC7A0663F71FB017CB939105CFD9E121B6E467CAD8E4 |
| RetentionAttemptReceiptReader.cs | A923656F188D5C4DD762ACF5892C0E821B4D6C2F71C45B18B1F8CE4AEB49B064 |
| RetentionOperatorDecisionRecordTests.cs | 376606C6B944B9A95B8F1760FC4D31422E5948FEDE85D1FD455467EED82F18F6 |
| G02RetentionOperatorAuthorityPostgresTests.cs | 328C805A9E76C4E418EDFBA8AE81B96D8722174F65FC784545F584E685F8ED27 |
| G02_M06_ATTEMPT_CONTRACT.md | 2DDBEFF5D83492A5FB79022E4A953975C55E07EAE331463940B0FD65A5182A3C |

TAOD1's accepted *representation behavior under inspection* remains distinct from authority: complete original owner/operation/attempt/start-hash binding, nonempty decision ID, target Committed/Aborted, canonical matching positive TAOB1 kind, strict actor UTF-8/NUL/byte rules, detached buffers, exact re-encoding and EOF checks. DecodeData enforces its 297–65,745-byte carrier bound before cloning. A changed valid actor/decision is different data, not a signature failure. Neither CreateData nor DecodeData calls PostgreSQL, constructs live RetentionOutcomeEvidence/OneUsePermit, applies a status or opens slot 10. The creation allocation finding above prevents accepting the entire stated bound contract as implemented.

The SQL uses guarded exact-once projection from the existing authority implementation. It substitutes the required exact operator session_user and admin capability, prohibits runtime/recovery/migrator/owner/elevated/direct-financial privileges, and supplies the actor/purpose from PostgreSQL. Current owned binding/permission, recovery/global/user gates, writer/grant/generation/account locks remain. Both fresh `clock_timestamp()` checks remain; inspection is a current read-time result, not a lease for later application. The selected held account can be inspected without clearing its hold.

The separate operator receipt endpoint retains command/envelope/owned scope checks and replaces the missing-receipt staging/snapshot fallback with a missing result. The host reader checks current operator principal/deployment/writer and server actor/purpose, then uses the unchanged original pure verifier for command/result/seal/dependency/work validation. A different currently authorized admin principal is not confused with the original service principal. The default runtime wrapper still calls its original endpoint. Same-transaction receipts remain Provisional; Missing never becomes Aborted; separate query codec work does not replenish original TACT1/deadline/financial CodecWork/ten components. No new permit, retry, decision or hold-release path exists in these components.

## Independent execution and novel probes

All new evidence is guarded and separate: `bin/G02M06-Operator-Independent-01a23df8-20261206/`. `validate.ps1` / `commands.json` retain exact dotnet argument arrays, actual UTC start/end times, native exits, raw logs and TRX. `probe-commands.json` does the same for the independent probes. No original author/reviewer evidence was overwritten. Initial setup encountered the manifest's renamed metadata property before any validation or database operation; it was read correctly as NormativeFiles and no failed check was represented as passing.

| Independently executed current-source check | Debug | Release |
|---|---|---|
| `dotnet build TradeCore.sln -c CONFIG --no-restore` | exit 0, zero warnings/errors | exit 0, zero warnings/errors |
| Read-only migrator preflight, --no-build --no-restore | exit 0 | exit 0 |
| Complete unit suite, --no-build --no-restore | 2133 passed, 0 failed/skipped | 2133 passed, 0 failed/skipped |
| PostgreSQL filter `FullyQualifiedName~G02RetentionAttemptPostgresTests\|FullyQualifiedName~G02RetentionOperatorAuthorityPostgresTests` | 53 passed, 0 failed/skipped | 53 passed, 0 failed/skipped |
| Four additional authority privilege-denial probes | all expected TC004 | all expected TC004 |
| TAOD1 creation/decoder allocation characterization | finding reproduced | finding reproduced |

The scoped PostgreSQL suite contains all 36 preceding M06 attempt/reader/guard/rollback cases and all 17 new operator cases (13 authority plus four receipt cases). The new authority cases cover held-owned positive inspection, wrong scope/disabled binding/expired-after-BEGIN/revoked permission/wrong writer, runtime/privileged/missing-admin/mixed-runtime callers and recovery/global/user holds. Receipt cases cover missing without staging, provisional original receipt, wrong current principal and runtime rejection despite a fixture EXECUTE grant. Unit coverage includes all 14 new TAOD1 cases; existing decoder malformed/huge-length checks pass, as expected, and do not close the CreateData allocation finding.

The independent `operator-boundary-probe.ps1` adds four cases in each configuration. Each first establishes a valid exact current owned operator result, then introduces one transaction-local privilege fault: SELECT on a single financial Evidence column; inherited recovery capability; CREATEROLE; CREATE on public schema. Each rejects TC004. Inspection preserves all 89 data fingerprints; rollback restores role definitions/memberships, schema ACLs and function catalogs. Fresh actual runtime privilege verification passes afterward. This exercises the internal boundary after an explicit fixture EXECUTE grant, not an outer permission denial.

These operator fixtures use privileged SET LOCAL SESSION AUTHORIZATION and a transient synthetic role, not a fresh authenticated operator network connection or real human decision. The provisional receipt case is genuinely same-transaction; no genuine prior committed M06 receipt is claimed. No forced after-relevant-lock-wait schedule is claimed for the operator projection; preserved fresh-clock placement is inspected and expiration after BEGIN is executed. Authenticated operator/actual human decision/audit application, current revalidation after future locks and genuine committed/restart/ACK-loss/concurrency proofs remain separate unfinished work.

`audit.json`, `test-identities.csv` and `historical-independent-preservation.json` preserve all previous independently run 2119 unit and 36 M06 IDs/exact names/outcomes, adding 14 unit and 17 operator identities. Current 2133/53 IDs/names/outcomes match author's current 2133/189 suites and Debug/Release sets match. All 189 G02 tests remain author-attributed; independent execution is the scoped 53 only. Full unfiltered integration was not rerun: historical AUTHOR440 passed/1 optional citext failure/5 skips, 446 total each configuration, stays not green; native I/O unverified/no install. Novel allocation-script exit 0 means the observed defect reproduced as expected, not a passing product fix.

## Actual database, preservation and release

Fresh independent before/after read-only audits use guarded original User Secrets APIs and verify localhost:5432 / tradecore_paper_test / PostgreSQL18.7. Five applied/none pending: 20261203233133_G02FinancialFoundation; 20261203235806_G02SealedMembershipClosure; 20261204004832_G02OriginalMemberTransaction; 20261204015950_G02RetentionCompanions; 20261204195500_G02RetentionWriter. No migration/provisioning was run. Financial schema is 45 tables/484 columns, public migration history 11 rows, 89 table inventories, 27 installed M05 writer functions and runtime EXECUTE0. Explicit ten-prospective-helper catalog inventory is empty, the synthetic operator role is absent, all service bindings remain disabled and there is no peer active transaction/partial operation.

All 89 data counts/digests, installed function definitions/owners/config/ACLs, full trigger/constraint inventories, relevant roles/bindings and migration histories match entry. New cases also hash full roles/memberships/schema ACL/function catalogs and restore them after rollback. All prospective DDL/grants/role/fixtures roll back; there was no persistent grant/role, fixture commit/deletion, successful truncation or financial activation. No actual operator decision or production operation. No secrets printed/stored, real trades/exchange credentials, install, Docker, Redis or RabbitMQ.

Git stays main / `96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, zero staged files. Full modified/untracked inventory is saved. All 279 source/project fingerprints remain unchanged by the reviewer; 594 snapshotted current author/historical reviewer evidence files are hash-preserved. The earlier IR-01 REQUEST CHANGES and accepted R1 findings/probes remain untouched. Existing docs receive only additive prefixes with byte backups/suffix checks. This review adds its requested report and synchronizes seven shared continuity docs, AGENTS, relevant mission reports and Persian whole-project transfer brief. No reset/stash/delete/stage/commit/cleanup.

Recorded scheduler state at handoff: new one-time continuation on 6 December 2026 at 14:25 Arabian Standard Time UTC+04:00 in root chat, ACTIVE and conditional on unfinished work/allowance/safe handoff; consumed 06:32 one-shot DELETED by root with confirmation, old 19:50 PAUSED. Reviewer does not query/change automations. Actual operator choices, production custody/calibration/freshness/former-writer isolation/RPO/RTO and historical allocation cause remain owner-only/open.

**Reviewer FINISHES all operations and RELEASES the sole modifier/validator slot to root `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9` after additive synchronization.** Root should correct OP-IR-01 and obtain eligible nonauthor remediation review, then continue unfinished scoped authenticated human-decision/immutable audit, inverse-state/dispatch/slot10/aggregate guard invariants, reviewed additive M06 migration and real committed charge/ACK-loss/restart/concurrency/privilege/fresh-receipt proofs. Full M06/G02 remain incomplete, M07–M11 pending; no G03. Root cannot self-accept its correction.
