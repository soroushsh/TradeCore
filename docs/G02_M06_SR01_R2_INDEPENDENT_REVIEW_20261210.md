# TC-EX-G02-M06 — M06-SR-01 R2 independent remediation review ONLY

10 December 2026, Asia/Dubai. Designated reviewer `01a23df8-bd13-7ee0-a829-6779d317433c`.

**PASS — M06-SR-01 R2 ONLY.** P2 **M06-SR01-IR-01 is resolved for the exact source identities below**. No new blocking in-scope finding was established. This accepts the operational-admission correction; it does not accept complete M06 or repeat any accepted child/security review.

SR02 ONLY and SEC07-R2 ONLY retain their existing bounded PASS and exact source identities. The earlier original-complete-M06 REQUEST CHANGES report remains unchanged, SHA256 `2c00b74b9438e5565af7d65dd4ef52dc02c6e1a8556dbd67e756a16e57c78da9`. Full original M06 remains **NOT ACCEPTED**: M06-EVID-IR-01, legitimate human security/evidence disposition, complete original requirement/policy/evidence reconciliation and a separate explicit complete-M06 nonauthor verdict remain required. No M07–M11, G03, Phase6 or live-finance progression follows.

## Baseline and actual independence

Human-manual request: attachment `8f0e9700-bf37-43f0-92f7-e627ec73b491/Pasted text.txt`. Package and primary root actual FINALIZATION both COMPLETE/RELEASED, UTC `2026-12-09T22:06:08.765316+00:00`, all operations finished. Fresh snapshots of current primary and five actual prior peers showed completed/inactive. Actual primary turn `01a25cc3-9bd6-7703-92fe-c383410dc671` contains source/test file-change records for both production files and the new regression file, plus its direct human author assignment. Reviewer made no author contribution. OWNERSHIP_ELIGIBILITY.json retains those checks; prior reviewer findings were not mistaken for child authorship. No new reviewer/subagent/message dispatch or scheduler operation occurred.

Branch `main`; full HEAD `505d0d008ca210bdcd9b9a76d962bdb7783cfa13`. Index SHA256 `8ae9bbb5d4ccbbf1aca123be263d738855a62c5f6fbd4b75b717977a1aa261ce`; zero staged. HEAD alone omits the author revision. The source review is bound to the entire current 671-file manifest and the exact three source/test changes from the released 669-file predecessor working snapshot.

Frozen author package: `C:/Users/Tarahan/Documents/Codex/2026-12-10/tc-m06-sr01-r2-01a25b8a/review-package-r2`.

| Identity | SHA256 |
|---|---|
| Current 671-file repository manifest | `3a7ba8fb0341e8797b18b4ff93cc41aab5d24ead22224d5f4ba1734c92d56b19` |
| Package manifest, 29 records | `119af8ce11ceafeb439cfe79def51b4fde181df3f0e693ea67754c10b93aa190` |
| SOURCE_MANIFEST.json | `501283dda574fcccadd1e32c5f6be22eb1cd754e745e3beed7a50f82f6a68913` |
| AUTHOR_EVIDENCE_MANIFEST.json, 290 records | `97077870dfe27f2ae20cb44450c3497bd7424c62100f6898a06dc2c327be1147` |
| Native BEFORE_TO_CURRENT.patch | `534052d4c77e1028abfdd53319aba1d73f4dc3aa5942a936b61be78581569d6d` |
| Manual request | `45f46d39fc868c5982e8ddcf69c5753915c653bb9c3ff57e3439ac646877f025` |

Independently rehashed all package entries, 671 repository/source-ZIP entries, 669 incoming archive records, 290 author evidence archive entries and their external originals, all 671 native reconstructed file bytes, all 37 prior reviewer outputs and 5,247 historical references. Native check/apply exits0 are inspected author executions, with resulting bytes independently compared. No reviewer patch application to the repository occurred. The complete bounded source diff, full tracked/untracked publication inventory, prior report, current author report and each regression body were inspected. The first reviewer derivative diff shows EOL noise; the separate logical diff normalizes only its displayed derivative. Native/working-byte identities and repository Git configuration remain unchanged.

## Finding-specific source assessment

The original defect was an actual-role admission failure: exact identity DATA plus a safe isolated runner/operator connection passed generic VerifyAsync, then consumed/rolled back the staged financial transaction before service-only SQL observer authorization rejected it. The revised path now has these ordered boundaries:

1. `IsolatedRetentionOutcome.cs:24–38` validates nonnull inputs, stable observation and exact original identity; begins/verifies the actual SERIALIZABLE operational transaction before invoking private completion. An occupied request connection fails at this point. It passes that same transaction through the new observation-bound permit method.
2. `IsolatedRetentionAttempt.cs:105–125` rejects null operational inputs and validates private state and full expected owner/principal/deployment/writer under the existing lifecycle semaphore. `RequireRollbackObserverAsync` revalidates the actual connection/transaction, exact service session/current user, runtime membership, schema USAGE and EXECUTE on both exact authority and observer signatures. Runner/operator profiles remain genuine safe profiles, but fail ordinary-observer admission. No new grant or operator Abort is introduced.
3. `IsolatedRetentionAttempt.cs:127–154` verifies the original private financial connection/transaction and calls the unchanged retention_attempt_authority_v1 there, under the authority/account locks already acquired by original dispatch. It compares returned principal/deployment/writer/generation/grant/fence with the original context. The unchanged function checks live original ownership, service binding, current permission/status/server-clock expiry, recovery/global/user gates, writer/grant/fence and account identity. No second connection tries to lock the financial transaction's account before rollback.
4. The authorization read is protected by `m06_rollback_authorization`. Known denial rolls back/releases that read-only savepoint with CancellationToken.None and rethrows, leaving completionAttempt=0 and the original staged financial writes intact. This is not a whole-rollback witness. Infrastructure failure that prevents savepoint recovery cannot guarantee a usable connection; the acceptance does not claim that guarantee.
5. Only after admission does line156 reserve completionAttempt=2 and perform actual full RollbackAsync; acknowledgement is published only on success. Commit, rollback and disposal remain lifecycle-serialized. Any prior COMMIT attempt still excludes rollback proof; no completion reset, retry or restored permit exists.
6. The SAME admitted operational transaction is handed to ObserveAsync. It still performs actual current locking SQL authority, original-evidence/fact validation, connection revalidation and operational COMMIT acknowledgement after financial locks are released. Before handoff, the host disposes its operational transaction on failure; after handoff ObserveAsync owns disposal and preserves uncertain-COMMIT handling. No transaction switch or skipped post-rollback authority check was added.

The early checks do not lease future authority. Permission/transport may change later; the retained post-rollback checks can still reject or return an unacknowledged result. Such later failures never fabricate Aborted/success. Same-transaction SERIALIZABLE locking and the server-clock checks remain material limitations, not a promise of immunity to arbitrary external connection misuse or outage.

The original no-argument private financial-owner rollback method remains an internal caller-owned completion/cleanup path. It does not record an operational fact, authenticate an operator or confer observation authority. Every operational ObserveWholeRollbackAsync caller uses the new observation-bound path; null arguments cannot select the low-level bypass. The separate legacy RetentionAttemptRepository/RetentionOutcomeEvidence permit type is unchanged and unregistered. Original charge, dispatch/no-prior, stage/materialization/verifier, work/deadline/resource invariants and caller ownership remain intact. SQL definitions, installed grants, sixth/seventh migrations and project/runtime registration are unchanged.

## Regression relevance and retained historical failures

The full six-case OperationalDenialPreservesOriginalFinancialCompletion theory exercises actual charge, real provisional staging and the operational host. It is not a helper-only or unrelated validation test. Runner/operator exact-identity cases prove safe pinned profile admission and actual lack of observer EXECUTE before invoking the host. Other cases cover changed principal/deployment, occupied operational transaction and natural permission expiry. Each successful case requires the original FIRST financial COMMIT after denial, exactly one matching receipt, no WholeRollback fact, unchanged original bytes, duplicate completion/staging denial and no second permit. Valid service whole rollback is the legitimate positive route; runner/operator ordinary rollback success would violate the accepted role separation.

The clean old-production run uses the SAME final regression file: **6 total, 4 failed, 2 passed, native1**. Production hashes match the released incoming snapshot; regression hash equals the final new test hash. All four failed stacks reach CommitFinancialAsync after late rejection: exact runner, exact operator, occupied transaction and expired permission. Two existing identity denials pass. This reproduces the original defect in retained AUTHOR evidence; it was not independently rerun.

The earlier mixed first fixture is kept separately: 6 total/5 failed/1 passed. Two failures were unauthorized schema-based signature lookup in the fixture; the final catalog-OID probe fixes that fixture issue. A separate one-time cleanup has 1 passed and resolves only two exact stranded synthetic originals conservatively to UNKNOWN/Held, not Aborted. Its temporary helper is absent from current source, and its retained source/raw results remain historical. None of these failures is relabelled final or independent.

The final exact six-method author allowlist totals21: six new admission cases, eleven prior scope/boundary denials, genuine whole rollback, atomic COMMIT-versus-rollback, cancelled invocation and foreign/disposed-boundary validation. These bodies and the original A7/common-I/ordinary rollback contracts, original SQL authority/dispatch/role grants and unchanged migrations were inspected. No new blocking finding was established.

## Executed versus inspected evidence

| Check | Debug | Release | Attribution |
|---|---:|---:|---|
| Normal solution build | native0, warnings0/errors0 | replacement native0, warnings0/errors0 | INDEPENDENT |
| Exact three permitted unit classes | 15 passed | 15 passed | INDEPENDENT |
| Final author build | native0, warnings0/errors0 | native0, warnings0/errors0 | INSPECTED raw author command/log/source |
| Final author focused units | 15 passed | 15 passed | INSPECTED author TRX |
| Final author actual PostgreSQL | 21 passed | 21 passed | INSPECTED author TRX; zero reviewer PostgreSQL executions |

Final successful checks have failures0/skips0/sourceDrift0. Independent unit ID/name/outcome maps equal both configurations and both author finals. Author21 maps equal Debug/Release, preserve all fifteen earlier selected PostgreSQL identities/names/outcomes and add exactly the six new cases; all fifteen selected prior unit identities remain exact. No full/broad suite, accepted SR02/SEC07 regression matrix, database setup/migration/fault/restore or restricted experiment was executed by reviewer.

Commands retain exact permitted argv/cwd/native exit/UTC/raw logs/TRX and complete before/after source hashes. Build flags: `--no-restore --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false`; tests also `--no-build`. Unit filter is exactly IsolatedRetentionAttemptTests, IsolatedRetentionOutcomeTests and IsolatedRetentionAdminApplicationTests. Exact command and result hashes/maps are in EVIDENCE_COMPARISON.json; direct original raw command records are retained alongside it.

Independent10DecemberUTC: Debug build00:23:15.735342–00:23:20.674895; units00:23:30.471699–00:23:36.355947. Release replacement build00:24:54.122105–00:24:57.290100; units00:25:07.375805–00:25:10.434726.

**Collector limitation preserved:** the first Release attempt reported OSError28/ENOSPC while writing its C: command record. Its log is643 bytes and command file0 bytes; native build success/source evidence cannot be certified from that attempt, so it remains INCONCLUSIVE. Reviewer initially described it as completed, then explicitly corrected that statement on inspecting the incomplete record. No underlying build exit is invented. Every C: reviewer file remains retained and was byte-exact copied to the new E: evidence directory; no cleanup/deletion/moving occurred. Only the exact permitted Release build was rerun, with new logs and child TEMP/TMP on E:. CAPACITY_DIAGNOSTIC.json records the limitation and copies; the precise cause of ENOSPC is not established by a later free-space sample.

PostgreSQL reexecution was optional and not necessary for this bounded disposition: the retained exact old/current regression runs directly exercise the original defect, complete static ordering/denial recovery is inspected and independent permitted build/unit evidence is complete. These author PostgreSQL results are never called independent execution. Reviewer performed no database connection/query/preflight/start/stop/role/grant/schema/financial operation, credential/private-key read or application/network startup.

## Database/TLS evidence and preservation

Independently compared retained author before/final audits offline. Current incoming89-table rows and selected catalogs equal the preceding author final exactly. Every original row-hash multiplicity and table identity is preserved after this revision; **3,484 additional synthetic rows** remain. The preceding4,078 additions belong to this incoming baseline. Selected catalogs/roles/memberships/function bodies/ACL and seven G02/eleven public migration histories remain exact. Final author audit records Charged0/unheldUNKNOWN0/activeOther0/unsafeSchemaAuthority0/temporarySchemas0/runtimeFinancialDml0/PUBLICfinanceEXECUTE0/serviceADMINfalse/operatorObserverfalse/legacyObserverfalse. This is inspected author-time database state, not a fresh reviewer transaction-state certification. Author-owned PID12560 smart-stop/native0 is inspected; no reviewer server was started or stopped.

Certificate maintenance is explicit, not hidden under byte equality. Independently compared the seven current and retained old PUBLIC certificates against recorded SHA256, subjects/issuers/public keys and extension lists; all selected fields match except intended certificate renewal bytes/validity. New recorded expiry11December2026UTC. Private-key unchanged claims remain inspected author metadata; reviewer did not read private keys. Initial strict TLS failure and renewal-collector diagnostic remain historical, not successful connections. No VerifyFull/HBA/identity downgrade or new security-scope acceptance is inferred. Existing private recovery images and foreign clusters are untouched.

All671 reviewed files are pinned before additive documentation synchronization. Source delta is exactly two production files and one new test; no original source/test/SQL/migration/project file outside that delta changed. Earlier REQUEST CHANGES report and all predecessor frozen evidence remain exact. Canonical894 records/all878 original texts/40 nodes/87 M06 rows and all seven A0-R1 schedules remain binding. The canonical files are left byte-exact during this review; current scoped disposition is recorded additively in the separate report/checkpoints.

## Remaining full-M06 boundary and release

P2 M06-SR01-IR-01 is closed ONLY for this R2 source. M06-EVID-IR-01 remains open: mandatory malformed-seal/failed-original-proof/replay/old-observation evidence remains prohibited, unexecuted and experimentally unverified, without legitimate explicit human disposition. No SQL/fixture/direct method/endpoint/process/broad-filter substitute or blocked-probe workaround was attempted. Operational permission-denial regressions do not establish original positive-proof integrity. Earlier ACK/crash/restart/migration/restore results remain tied to their historical sources.

All original M06 requirements, approved local synthetic policy/limits, complete mission reconciliation and separate full-M06 nonauthor verdict remain required. Bounded PASS is not a new complete-parent verdict. M07 still requires full accepted M06 plus applicable O08/D12/S03–S04; M08–M11 retain original predecessor/security/owner-recognition gates. Allocation99,528>16,384 remains unexplained. No full M06/G02/Phase5 acceptance, G03/Phase6/live finance.

After the final readback recorded in FINALIZATION.json, review operations are **COMPLETE** and the sole modifier/validator slot is explicitly **RELEASED** to primary `01a25b8a-5f7c-72b3-a23e-a30183315de9`. No automatic message/dispatch. Successor must verify actual release/activity before acquisition. No owned build/test/database operation remains; pre-existing foreign processes are left alone. No source fixes, Git mutation, staging/commit/push, scheduler operation, cleanup or deletion occurred. Required continuity documentation is synchronized additively with every prior body retained; final inventory/preservation hashes are separate from the reviewed source manifest.

## Three reviewed source/test hashes

| Repository-relative path | SHA256 |
|---|---|
| src/TradeCore.Infrastructure/Persistence/G02/IsolatedRetentionAttempt.cs | `4e2428cc463a35a54847273e143cb261ba05073f745f26f7b942a224657e48f4` |
| src/TradeCore.Infrastructure/Persistence/G02/IsolatedRetentionOutcome.cs | `4452aa04226fc315d8fd6a3bf73c9819509bc2bd035446be8fe89f518bae0990` |
| tests/TradeCore.IntegrationTests/IsolatedRetentionOperationalAdmissionPostgresTests.cs | `71cc13c7a8c8fc5cd87447bbc81da67d796604523c8a9e2ba570774a65535c05` |
