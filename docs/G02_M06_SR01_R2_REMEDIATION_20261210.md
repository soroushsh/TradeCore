# TC-EX-G02-M06 — M06-SR-01 R2 remediation — 10 December 2026 Asia/Dubai

**AUTHOR VERIFIED; independent new-source disposition PENDING. Full M06 NOT ACCEPTED.** Primary01a25b8a-5f7c-72b3-a23e-a30183315de9. This continues the original M06 mission, not a new phase. Evidence: C:/Users/Tarahan/Documents/Codex/2026-12-10/tc-m06-sr01-r2-01a25b8a; immutable candidate review-package-r2. Release is effective only on its actual COMPLETE/RELEASED marker.

## Independent result and bounded preservation

The complete G02_M06_CURRENT_INDEPENDENT_REVIEW_20261210.md and requirement mapping were read. Genuine verdicts: M06-SR-01 REQUEST CHANGES/P2 M06-SR01-IR-01; M06-SR-02 PASS ONLY; COMPLETE ORIGINAL M06 REQUEST CHANGES/NOT ACCEPTED. Report SHA2562c00b74b9438e5565af7d65dd4ef52dc02c6e1a8556dbd67e756a16e57c78da9. Actual reviewer FINALIZATION COMPLETE/RELEASED to this primary and reviewer idle/completed were verified. All669 released repository records and37 reviewer records matched; the current uncommitted source and reviewer documentation were preserved before this correction. No repeated broad repository recovery or SEC07 work was performed.

HEAD remains505d0d008ca210bdcd9b9a76d962bdb7783cfa13; indexSHA2568ae9bbb5d4ccbbf1aca123be263d738855a62c5f6fbd4b75b717977a1aa261ce, zero staged. Owner fourteen-document history and all incoming bytes are in the separate INCOMING.zip/manifest/index. Original frozen author/reviewer packages are unchanged. SR02's three reviewed paths and SEC07-R2's four reviewed source paths remain byte-exact. Their bounded PASS is retained; neither review/test matrix was repeated. Whole-solution compilation is required for the changed source graph, not new independent security acceptance. No stage/commit/push/reset/stash/clean/amend, new reviewer/subagent/message dispatch or schedule occurred.

## Exact root cause and ordering

The prior host matched immutable owner/principal/deployment/writer DATA, then called boundary.VerifyAsync(null). IsolatedPaperTestTargetData deliberately admits runner, service and operator safe connection profiles. This proves target/transport/caller safety, not ordinary operational observer authority. The host then called AcknowledgeWholeRollbackAsync: it reserved completionAttempt=2 and rolled back the original financial transaction. Only afterward did ObserveAsync begin its operational transaction and invoke retention_attempt_authority_v1 and observe_retention_admin_aware_v1. The authority is derived from the service-only retention_authority_v1; the observer's EXECUTE grant is runtime-only. Runner/operator rejection, active operational transaction rejection, and current permission expiry could therefore occur after financial completion was irreversibly consumed.

Old order: expected identity DATA → generic connection verification → reserve financial completion/whole ROLLBACK → operational transaction/current role, EXECUTE and owned SQL authority → observer fact/COMMIT ACK.

Corrected order:

1. Validate inputs, observation ID and exact invocation owner/principal/deployment/writer DATA; begin and verify the actual SERIALIZABLE operational transaction. An already occupied/disposed/null boundary fails here.
2. Under the original invocation's lifecycle semaphore, validate its original one-use state. Verify the same operational transaction and actual session's exact service login/current_user, runtime membership, schema USAGE, and exact authority/observer EXECUTE signatures. Catalog OID lookup avoids name resolution through a schema the runner cannot use. No caller-supplied role Boolean is accepted.
3. Verify the actual private financial connection/transaction. The dispatch already obtained current authority/account locks on this same original transaction. Reinvoke the unchanged retention_attempt_authority_v1 there; check exact original principal/deployment/writer/generation/grant/fence. This rechecks current owned binding, permission/expiry, recovery/global/user gates and writer authority without another connection waiting on the original's account lock.
4. Protect that authorization read with a savepoint. A known SQL authorization denial is rolled back to the read-only savepoint and rethrown, leaving the original staged transaction and completionAttempt=0 available. Restoring a read-only savepoint is not whole-financial rollback evidence. No financial retry or new permit is created.
5. Only after admission succeeds, retain the original atomic completion reservation and actual whole ROLLBACK acknowledgement. Hand the SAME admitted operational transaction to the existing observer; it performs full locking/current SQL authorization after financial locks are released, then records the genuine rollback fact and acknowledges only after operational COMMIT.

The precheck does not lease future authority. Permission/transport can change later; the unchanged post-rollback current checks can still deny or produce UNKNOWN commit acknowledgement, and no success is fabricated. A disconnected/unrecoverable financial transport cannot promise a usable transaction; the regression claim concerns actual known authorization/boundary rejection, not an infrastructure recovery guarantee. No alternate verifier, direct SQL provisioning authority or operator Abort capability is introduced.

## Source-level self-review and original contracts

The complete current diff, old and new host/permit paths, every isolated rollback caller, lifecycle semaphore/Interlocked completion checks, transaction ownership and disposal, cancellation, genuine rollback/COMMIT contention, and observer authority/fact/COMMIT error handling were inspected. Nulls cannot switch the new authorized entry to the ordinary low-level helper. Financial SQL errors restore the savepoint before rejection; completion state is untouched until after that read. A failure before observer handoff disposes its operational transaction; after handoff ObserveAsync owns disposal and preserves uncertain COMMIT handling. Repeated genuine rollback acknowledgement still cannot restore completion or stage another attempt.

The original A7/common-I contract permits the private financial owner to roll back its own transaction without conferring operational authority. The existing low-level AcknowledgeWholeRollbackAsync remains for genuine private rollback/cleanup and existing durability tests; it does not persist an operational observation and is neither transport-registered nor available to an operator. The operational host exclusively uses the newly admission-bound entry. The separate RetentionAttemptRepository/RetentionOutcomeEvidence caller-transaction path, immutable codecs, original proof/canonical verifier, SQL definitions, dispatch guards and migrations were inspected at the affected contracts and remain unchanged. No general shared-connection runtime was activated.

| Original obligation | Examined implementation / current evidence |
|---|---|
| M06 fields3/8/11, common I; A7 same original/one completion | IsolatedRetentionAttempt ChargeNew/Stage/Commit/Acknowledge/Dispose and RetentionAttemptRepository; exact original scope, protected transaction and semaphore retained; known denied admission leaves first COMMIT available |
| T1/T2 effective actual role versus DATA | IsolatedPaperTestConnection/TargetData, G02RetentionWriterSql/AttemptSql and Administration grants; SR02 unchanged; new actual observer session gate rejects runner/operator before financial consumption |
| A6 observer operational context / genuine ordinary rollback | IsolatedRetentionOutcome and all ObserveWholeRollbackAsync callers; same admitted operational transaction reused; full post-rollback SQL authority/fact/COMMIT handling retained |
| Current owner/principal/deployment/writer/generation/grant/fence/expiry | Existing service authority function on original financial transaction under its locks; savepoint preserves transaction after known denial; expired-permission regression exercises actual PostgreSQL denial |
| No second writer/permit, retained work/deadline/resources | Existing dispatch, staging, receipt verifier and guards unchanged; first original COMMIT after denial yields one exact receipt, immutable original bytes; duplicate COMMIT/stage denied and re-charge returns no permit |
| Original proof, migrations, ACK/restart and complete mission duties | Historical artifacts retain their exact source attribution. No new-source restricted/fault/migration execution asserted. Seven schedules and all original requirements remain binding; current correction is not full M06 acceptance |

## Genuine regression results

Runner/operator have valid safe connection profiles, but the original contract grants neither ordinary-observer authority. A positive runner/operator rollback observation would violate runtime/admin separation. Accordingly the tests prove genuine transport/profile admission and denied observer EXECUTE, then assert rejection even when the supplied original identity is exact. Valid authorized whole rollback uses the service path. No privilege grant or operator Abort was manufactured to invent a positive role case.

| New real PostgreSQL case | Required result |
|---|---|
| Runner + exact valid original identity | Reject before financial consumption; original first COMMIT and subsequent legitimate receipt observation succeed |
| Operator + exact valid original identity | Same; actual operator ADMIN profile is not ordinary observer authority |
| Runner + substituted principal | Reject; original first completion intact |
| Operator + substituted deployment | Reject; original first completion intact |
| Service with an already active operational transaction | Reject before financial rollback; disposal of the unrelated request transaction does not corrupt original completion |
| Service permission naturally expires after valid staging | Actual TC004 authority denial; savepoint restored, first original COMMIT succeeds, synthetic permission restored to its exact original expiry, legitimate resolution succeeds |

All six verify exact original evidence, one matching result receipt, no WholeRollback history fact, denied duplicate COMMIT/stage and no second permit. Existing eleven cases retain wrong user/account/venue, empty and substituted principal/deployment/writer, missing/disposed boundary. Existing genuine whole rollback, atomic COMMIT-versus-rollback and cancelled invocation plus foreign/disposed-boundary tests remain in the exact safe allowlist.

The SAME final regression source against actual previous production:6 executed/2passed/4failed/native1/sourceDrift0. Four failures occur at the first original COMMIT after late rejection: runner-original, operator-original, occupied operational transaction and expired permission. Two existing early identity mismatches pass. This is the clean red baseline, not an assertion that all cases previously failed.

An earlier fixture revision ran6/1pass/5fail: three genuine completion failures and two runner probe failures resolving the function's text signature through a denied schema. The probe now looks up the catalog OID. Those two pre-try fixture failures left staged IO disposed without a positive acknowledgement; a separately source-bound one-time cleanup tested1pass and recorded only those two exact synthetic originals as InfrastructureFailure UNKNOWN/Held, never asserted Aborted. Its source is retained externally; the temporary helper is absent from the final source. Both raw runs, all fixture identities, the cleanup and intermediate build remain preserved, not relabelled final.

| Final current-source AUTHOR execution | Debug | Release |
|---|---:|---:|
| Normal solution build | native0/warnings0/errors0 | native0/warnings0/errors0 |
| Exact three focused unit classes | 15passed | 15passed |
| Exact six-method PostgreSQL allowlist | 21passed | 21passed |
| Failures / skips / source drift | 0/0/0 | 0/0/0 |

Exact test ID/name/outcome maps match configurations. All fifteen common prior PostgreSQL identities and all fifteen selected prior unit identities remain equal. No full/broad suite, schema-privilege/SR02 test, SEC07 test, installation/migration, fault worker, replay/old-observation or original-proof counterexample was run. Raw argv/cwd/UTC/native exits, TRX/logs and before/after source manifests are in verified-*/command.json and AUTHOR_VERIFICATION.json. Flags: --no-restore --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false; tests also --no-build. Three unit classes are IsolatedRetentionAttemptTests, IsolatedRetentionOutcomeTests, IsolatedRetentionAdminApplicationTests. Exact PostgreSQL methods are recorded in the command; never substitute a class/full-suite filter.

## PostgreSQL and TLS evidence

Freshly checked exact owned system7716663408440891312/localhost55435/tradecore_paper_test/OID16392/PG18.7/180007/fixed original private directory, clean shutdown, no PID/listener, binary/configuration identities. Captured current1,802-file cold manifest and a new byte-exact private physical recovery copy without overwriting any earlier image. These are current incoming cold bytes, not a false claim of equality with the old pre-fixture cold database. Start native0/PID15568; strict TLS audit failed native2 before SQL because the original dedicated CA and six endpoint certificates expired on9DecemberUTC. Normal stop native0 preceded certificate maintenance.

Renewed only those seven expired dedicated public certificates, using identical existing private/public keys, subjects/issuers and all extensions/SAN/EKU. All key hashes, original certificate bytes/private directory and renewal metadata are retained privately; no key/password/connection secret is exported. New validity is two days; no TLS mode, HBA, role, identity pin, server setting or production certificate changed. The first renewal collector compared Extensions containers rather than items and stopped before the first certificate write; its diagnostic and script remain retained. Corrected collector compares lists. Normal restart native0/PID12560; strict VerifyFull/SCRAM/actual pin audits and every permitted connected case passed. This is explicit certificate maintenance, not a byte-equality claim for the certificates or a new security acceptance.

Before SQL audit: all89 table identities/row hashes and full selected catalog equal the preceding author final exactly. After runs: all original row hashes/multiplicities across89tables preserved; selected complete catalogs/roles/memberships/function bodies/ACL/migrations exact.61 finance functions (62 including pin helper),7G02/11public migrations unchanged. Exactly3,484 additional synthetic rows from this revision's preserved runs remain retained; previous4,078 additions are now part of the incoming baseline. No whole-database/physical-byte equality claim after these fixtures. Natural expiry/restoration only affected new uniquely owned synthetic permission rows; no role/schema/grant/migration or existing financial record changed.

Final guarded audit activeOther0/Charged0/unheldUNKNOWN0/unsafeSchemaAuthority0/tempSchemas0/runtimeFinancialDML0/PUBLICfinanceEXECUTE0/serviceADMINfalse/operatorObserverfalse/legacyObserverfalse. Owned PID12560 smart-stop/native0. Unknown5432/other clusters and foreign processes untouched. Private data, recovery images, credentials and keys excluded from the review package.

## Final changed source identities

| Path | SHA256 |
|---|---|
| src/TradeCore.Infrastructure/Persistence/G02/IsolatedRetentionAttempt.cs | `4e2428cc463a35a54847273e143cb261ba05073f745f26f7b942a224657e48f4` |
| src/TradeCore.Infrastructure/Persistence/G02/IsolatedRetentionOutcome.cs | `4452aa04226fc315d8fd6a3bf73c9819509bc2bd035446be8fe89f518bae0990` |
| tests/TradeCore.IntegrationTests/IsolatedRetentionOperationalAdmissionPostgresTests.cs | `71cc13c7a8c8fc5cd87447bbc81da67d796604523c8a9e2ba570774a65535c05` |

## Review handoff and unchanged acceptance gates

New immutable review-package-r2 carries the before/current snapshots and native exact reconstruction, both actual source files/new regression file, complete final diff, hashes/commands/TRX, red history/cleanup, DB/TLS preservation and original full-mission requirement references. Only its actual FINALIZATION COMPLETE/RELEASED after final readback releases this primary. Then HUMAN MANUAL submission of MANUAL_REVIEW_REQUEST.txt to SAME eligible reviewer01a23df8-bd13-7ee0-a829-6779d317433c; no automatic dispatch/new reviewer/parallel slot. Primary stays hands-off until explicit reviewer safe release. AUTHOR verification does not close P2 independently.

Mandatory remaining full-M06 conditions: genuine independent disposition of SR01-R2; preserved bounded SR02 PASS; legitimate explicit human security/evidence disposition for M06-EVID-IR-01; reconciliation/disposition of every original M06 requirement, selected policy and all seven A0-R1 schedules; separate explicit complete-M06 nonauthor verdict. Malformed-seal/FaultAnchor/structurallyBadSeal/replay/old-observation/failed-proof and every SQL/fixture/direct/process/endpoint/broad-filter substitute remain prohibited, unexecuted and experimentally UNVERIFIED. Safe admission denials are not failed-original-proof experiments, and static analysis supplies no waiver. Full M06/G02/Phase5 remain NOT ACCEPTED; M07 cannot start. M07 additionally retains O08/D12/S03–S04; later predecessor/security/owner recognition gates and unexplained allocation99,528>16,384 remain unchanged. No G03/Phase6/live finance.

Next permitted engineering: after independent safe release, remediate demonstrated findings; separately pursue the legitimate human restricted-evidence disposition and complete original mission acceptance. No additional confirmed source defect was established in the current corrected admission audit. Exact current publication inventory and three-path bounded delta are in OWNER_DELIVERY.txt; nothing is staged, committed or pushed.
