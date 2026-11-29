# Stage 3A.2.1 — post-AUD-01 native PostgreSQL revalidation

2026-11-29, Asia/Dubai. **NATIVE REVALIDATION PASSED. Complete provider independent acceptance remains PENDING.**

## Authority and repository

Project Owner authorization attachment `bdeab1dd-f63a-4f0c-b3b3-ec766dacf08c/Pasted text.txt` explicitly permits the scoped native validation/build/test writes on E: despite undocumented independent backup assurance. This supersedes the earlier wait for backup assurance for this task only. It does not certify a backup or waive new storage failures. The prior conversation's **ACCEPT — AUD-01 OFFLINE REMEDIATION** is preserved.

The sole active repository is permanently **E:\Development\TradeCore**, main, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**, one registered worktree. Entry inventory: nine modified tracked files and sixteen untracked files, exactly matching the checkpoint. E:\Projects\TradeCore and C:\Projects\TradeCore are obsolete development locations, never build/test/fallback targets. Only a subsequent retirement inventory may read those two exact directories. F: remains forbidden.

## Safety and execution environment

Unchanged `PaperTestConnection` infrastructure loads only the approved `ConnectionStrings:PaperTradingTest` User Secrets configuration and verifies localhost:5432 / tradecore_paper_test / tradecore_paper_test_runner. No credential values were inspected or exported. The identity test passed before provider selections. Each connection uses pooling/multiplexing/enlistment disabled, public,pg_temp, and server startup default_transaction_read_only=on. Existing elevation, CREATE/TEMP, ownership, privileged membership, evidence deletion and migration-table privilege guards remain unchanged and passed.

Fresh sanitized metadata, including an explicit read-only transaction, confirms database tradecore_paper_test; session/effective user tradecore_paper_test_runner; schema public; search path public,pg_temp; default/transaction read-only on/on; server/client UTF8; PostgreSQL **18.7**. Actual executing assemblies: EF Core **10.0.15.0**, Npgsql ADO and EF **10.0.4.0**. SDK **10.0.404**, installed pinned packages, --no-restore, no installation/download.

New outputs/TEMP/TMP/CLI home/evidence remain on E:. APPDATA/HOME stay unchanged for the approved guard; no offline unit rerun or unfiltered integration execution occurred. No API process was started. Entry C: free 6,342,914,048 bytes; E: 875,535,290,368 bytes after preserving existing artifacts. The wrapper requires C: >=5 GiB +256 MiB and E: >=2 GiB before/after each invocation and checks relevant new System storage errors since entry. Existing project bin/obj files (765) were preserved inside the new evidence directory before rebuilding. Previous AUD-01 evidence (83 files) and all 251 incoming source/document/config files matched their entry hashes before documentation updates. No cleanup, repair or encountered new storage error.

## Test authorship and production boundary

Only new integration file `tests/TradeCore.IntegrationTests/ExactProviderAud01NativeTests.cs` was authored by this Codex /root assistant for this assignment. No production source, existing test, safety fixture, dependency or project file changed. This assistant does not independently accept its newly authored tests.

The 57 new cases comprise:

- 36 supported binding cases: explicit/generic/inferred BigInteger; numeric arrays, nullable arrays, lists, generic lists, nullable lists, inferred and empty arrays; UTF8 strings/text families/empty text; bounded primitives; DbType and pg_catalog metadata; typed/generic NULL and unspecified DBNull.
- 17 rejected families/shapes: generic/non-generic/inferred Bytea, unsupported arrays, JSON/JSONB, custom composite metadata, ranges/multiranges, unread stream, explicit Unknown, carrier mismatches, all three non-input directions, conflicting type metadata. Byte payloads are only 32 bytes; no excluded oversized payload is intentionally transmitted.
- Three repeated-text cumulative quota cases (one byte short, exact, one spare) with repeated SQL references but two physical parameters.
- One guarded environment/version/citext qualification case.

Tests use real guarded PostgreSQL connections and actual ExactProbeContext EF queries. A test-only EF observer captures the execution parameter objects and reader callback counts. A Npgsql ActivitySource listener observes native execution; successful SELECTs establish that this instrumentation is active. Rejected paths enter EF reader execution, retain legitimate production command/SQL charges, produce no native activity/reader completion and do not consume the excluded stream. The short quota case likewise produces no native activity; exact/spare cases execute successfully. This is positive/negative instrumentation plus source ordering, not an exception-only inference or a universal network-capture claim.

EF clones some caller-owned raw parameters. Type pinning is verified on the parameters captured from the actual EF command, including explicit private enum storage rather than only an inferred getter. All successful cases also verify the server result. No replacement production validator is used.

## Results and preserved intermediate evidence

| Selection | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Dedicated runner identity | 1 | 0 | 0 |
| Initial new boundary tests | 49 | 7 | 0 |
| Final new native tests | 57 | 0 | 0 |
| Complete existing native provider core | 217 | 0 | 0 |
| Nine older read-only controls | 9 | 0 | 0 |

**Final unique native cases: 283 passed / 0 failed / 0 skipped.** The runner identity overlaps the older nine; initial/final selections overlap and are not additive. Final test IDs/names/outcomes/durations are retained. Original 217 core covers numeric transport/division/signed operands, rational materialization, nullable/array mapping, codecs/accounting, text/Unicode/padding/typmod and reader lifecycle. The older nine are unchanged catalog/cast/session/identity controls, not financial installation acceptance.

The seven intermediate failures were test-observation errors: SQL execution succeeded, but the test inspected the original caller parameter instead of EF's clone. Source, DLL/PDB and failed TRX were preserved before correcting the observer target; pinning assertions were retained. The final set adds the environment test and passes all 57 cases. No production correction was made and no reproducible production defect was demonstrated.

Three required integration-project Release builds succeeded. Initial build: one EF1003 warning / zero errors for closed test SQL concatenation; the same fixed-switch pattern is now explicitly documented with the scoped analyzer suppression used by the existing native suites. Both subsequent builds: zero warnings/errors. The final eight-project dependency build is not a full-solution build. Previously accepted 94/1,322/1,322 offline results are historical, not rerun.

Discovery: **314 integration cases**. Final selection executes 283 unique cases. **31 excluded/not run**: five installed-ledger privilege/write/function cases; one unavailable optional citext case; 25 unrelated API/SQLite/configuration/offline cases. No excluded case is counted as a fresh skip. Catalog qualification found zero citext extensions and zero citext types; optional transport remains unqualified. Existing unknown-literal test resolves to text; actual unknown-OID delivery remains unverified. No extensions/config/schema changes were attempted.

## Source and executable identity

Evidence: **bin/PostAud01Native-20261129-8a43**. Includes original/final inventories and hashes, exact command argument arrays, execution durations, storage observations, build/discovery/test logs, five TRXs, initial failing source/DLL/PDB, complete final runtime copies, and symbol/source verification.

All **eight final TradeCore DLL/PDB pairs** have matching CodeView GUID/stamp identities. **133 repository-owned PDB source documents match current files**. Three external/virtual documents are explicitly excluded from file-hash verification, not silently accepted. The retained final runtime includes dependencies/deps/runtimeconfig artifacts; PDB verification reads metadata without executing application code. No historical C: artifacts were used as executable authority. Old native ID comparison is deferred to the separately authorized retirement inventory because original evidence is absent from active E:.

## Remaining gates and continuation

No database mutations, migrations, privilege/role/database changes, secrets export, real exchange requests, API startup, commits/pushes or later-stage work. SELECT tests do not establish committed financial persistence, SaveChanges, durable reservations, physical/account-wide close capacity or production readiness. Optional citext/unknown-OID, runtime API identity, browser, permission/durability/recovery and independent backup limitations remain.

Next within this assignment: read-only retirement inventory of exactly E:\Projects\TradeCore and C:\Projects\TradeCore; do not merge, delete or copy their contents into the active source. Then independent review of the newly authored native tests/evidence and complete provider acceptance assessment. **No complete Stage 3A.2.1 acceptance is issued; Phase 5 remains incomplete; Stage 3B/Stage 4/Phase 6/execution/trading remain unauthorized.**
