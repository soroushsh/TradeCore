# OP-IR-01 R1 — independent offline remediation review

6 December 2026, Asia/Dubai.

**PASS — OP-IR-01 R1 ONLY.** The original P2 finding, G02-M06-OP-IR-01, is resolved for the reviewed CreateData allocation correction. No remaining actionable finding was identified in this commissioned scope. This is a genuine finding-specific nonauthor disposition; it is not acceptance of operator decisions, deployment, full M06, G02 or Phase 5.

**Full M06: INCOMPLETE. G02: INCOMPLETE. Phase 5 independent acceptance: PENDING.** The earlier M06 IR-01 R1 acceptance concerns a different finding and is unchanged.

## Exact reviewed package

- Repository: `E:/Development/TradeCore`, branch `main`, commit **`c503358525ec5ae009518988a5646168a1431bae`**. Working tree was clean at acquisition and remains clean after verification.
- Commission directory: `C:/Users/Tarahan/Documents/Codex/2026-12-06/tradecore-independent-engineering-acceptance-readiness-audit/outputs/op-ir-01-r1-commission/`.
- HANDOFF.md SHA-256: `dab15de4f878c120929755a577aa7802cc9a52d225e86b143702d17674532427`.
- **package-manifest.json SHA-256: `ab1902669fc2aed75dbc0e357b494c84722188895b582228218de0c31ebd6c8e`**.
- **commissioned-source-union-281.json SHA-256: `347832be9e206e5e0f333f7ef5554bb9ca643f5c50d355fb74024299e503b354`**.
- Reviewed production file: [RetentionOperatorDecisionRecord.cs](E:/Development/TradeCore/src/TradeCore.Infrastructure/Persistence/G02/RetentionOperatorDecisionRecord.cs:30), SHA-256 `62dcdd16ec81391b4ec1580b674f8aead1ac19c0f9d3f22ab07be6b24cc5c7d1`.

All 19 package-manifest entries, all 1,088 source/normative/original-evidence preservation entries and all 281 commissioned union paths were independently hashed before execution and rechecked at completion. Package copies were not treated as substitutes for actual repository source. The validation archive remains 6,664,925 bytes/178 members, SHA-256 `d18345a0c53a36ae2e4bfd7d06fd1e23b74d02521bb8dcc87d8a309e0e57ddea`.

## Authorization, independence and execution slot

The latest human commission in chat `01a24c6a-f6bc-7111-9b45-9cd4d8a4adfc` was read using read_thread and explicitly authorizes this bounded nonauthor offline review. Its current restrictions override historical PostgreSQL/preflight recipes. No database or integration verification was executed, including no database activity query, DbMigrator command or preflight. There was no application startup, role/grant/provisioning/migration operation, restore/network/install, source/test/config edit, Git mutation or schedule operation.

Reviewer: existing designated session **`01a23df8-bd13-7ee0-a829-6779d317433c`**. Correction/remediation author: **`01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`**. Independence is contribution-based: I authored the original independent finding, probes and review/status documentation, not the correction, remediation or feature tests. I reconfirmed all 1,870 historical lines/46 FileChange path records inspected by the commissioner: zero feature source/test changes. The three candidate shell writes at lines 1458/1758/1818 target separate review records, not feature source/tests. The new external probe is verification code only, outside the repository. This assessment is limited to accessible local history and actual contributions, not inferred from different names/accounts.

The commissioner explicitly finished preparation and released the sole modifier/validator slot. No dotnet/testhost/MSBuild process was present at entry; clean Git/hash checks matched the commission. I explicitly acquired the offline slot at the UTC time in `entry-and-acquisition.json`. No other chat was messaged and no subagent was spawned. No database activity was queried to establish this handoff. All launched commands are finished; the slot is explicitly released at the end of this report.

## Inventory reconciliation and protected boundaries

Independent reconciliation confirms:

1. Original 279-path review freeze to corrected author 279-path freeze: exactly two changes, `RetentionOperatorDecisionRecord.cs` and `RetentionOperatorDecisionRecordTests.cs`; no additions/removals.
2. Corrected freeze to delivered 280-path inventory: six other existing changes—ExactProviderEncoding.cs, ExactProviderAcceptanceSupport.cs, ExactProviderAud01NativeTests.cs, ExactProviderNativeTextAcceptanceTests.cs, IdentityFlowTests.cs and ExactProviderTypmodTests.cs—plus the new RetentionOperatorDecisionBoundaryTests.cs. These provider/logging changes are not independently accepted by this verdict.
3. Inventory scope differs: delivered 280 includes global.json but omits TradeCore.sln from the older inventory. The solution physically exists and its hash `69df8581033d9f36b0b286e964c0097f7a3ec381d3c4ae7aa512f9591d035061` matches both older freezes. The complete union is 281, not a simple strict 279-to-280 superset.
4. global.json's committed blob is unchanged from audited base `40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`: both Git blob IDs are `346339258ddfe782aaf2e54b9dd3076f619e5b24`. Its working bytes match the commissioned archive hash; normal checkout line endings do not imply a feature change.

G02RetentionOperatorAuthoritySql.cs, RetentionAttemptReceiptReader.cs, RetentionOriginalReceiptVerifier.cs, G02RetentionAttemptGuardSql.cs, G02RetentionOutcomeSql.cs and G02RetentionOperatorAuthorityPostgresTests.cs independently match all three freezes and actual source. Their exact hashes are retained in `independent-package-reconciliation.json`. No authority/reader/guard/outcome/pure-verifier scope was silently changed. The six other delivered changes do not modify CreateData's pure dependencies; full-unit success does not certify their database/native behavior.

## Correction assessment

The original finding was caller-sized allocation before rejecting already oversized inputs. Previously CreateData UTF-8 encoded the actor before checking 63 bytes and cloned the full proof before the 65,536-byte proof check.

The current implementation now checks proof length 150–65,536 and actor UTF-16 length 1–63 before Contains(NUL), encoding or cloning. The known-length checks short-circuit before caller-sized scans/copies. Rejecting more than 63 UTF-16 code units cannot exclude a valid actor of at most 63 strict UTF-8 bytes: each valid code unit needs at least one UTF-8 byte; a surrogate pair needs four bytes for two code units.

For the remaining bounded actor, strict UTF8Encoding.GetByteCount validates surrogate structure and rejects a byte count above 63 before GetBytes allocates its encoded array. Thus astral and multibyte boundary behavior is preserved. Only then is the now-bounded proof cloned and canonically decoded. NUL, malformed surrogates, missing/uncertain/opposite proof kinds and malformed proof data still reject. Exact non-normalized actor bytes and detached buffers remain intact. No grammar, approval, permit, account hold, UNKNOWN or slot-10 policy is changed. TAOD1 remains audit DATA, not live positive evidence or human authorization.

The six author regression additions exercise four direct CreateData allocation cases and two exact multibyte boundaries; they are not merely decoder/helper tests. The later boundary file adds an independent fixed-offset wire oracle, length/malformed-Unicode checks and direct synchronous allocation measurement. A padded malformed 65,536-byte proof is not treated as valid positive evidence merely because it meets the transport ceiling.

## Independently executed offline verification

All new outputs reside in this review directory. `commands.json` and individual `*-command.json` files record exact arrays, actual UTC start/end and native exits; raw logs and TRX remain separate. Installed SDK 10.0.404/reference pack 10.0.15 were used without restore or network access.

| Check, current commissioned source | Debug | Release |
|---|---|---|
| Whole solution build | exit 0; 0 warnings/errors | exit 0; 0 warnings/errors |
| Full TradeCore.UnitTests | 2,159 passed; 0 failed/skipped | 2,159 passed; 0 failed/skipped |
| Focused RetentionOperatorDecision unit cases | 32 passed; 0 failed/skipped | 32 passed; 0 failed/skipped |
| Independent direct compiled allocation/Unicode/wire probe | pass | pass |

Exact primary commands are:

```text
dotnet build TradeCore.sln -c CONFIG --no-restore --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false
dotnet test tests/TradeCore.UnitTests -c CONFIG --no-build --no-restore --logger trx;LogFileName=unit-CONFIG.trx --results-directory OUT
dotnet test tests/TradeCore.UnitTests -c CONFIG --no-build --no-restore --filter FullyQualifiedName~RetentionOperatorDecision --logger trx;LogFileName=focused-CONFIG.trx --results-directory OUT
```

CONFIG is Debug/Release and OUT is this external review directory; JSON command records preserve the actual argument boundaries. Whole-solution compilation includes projects but does not execute integration tests or DbMigrator/application entry points.

### Direct independent probe

`DirectTAOD1Probe.cs` is an external verification harness, compiled with the installed SDK compiler into an external assembly using the existing friend assembly name TradeCore.IntegrationTests solely for internal direct calls. **No original integration assembly/suite was loaded or run.** The existing offline unit Start fixture supplies a valid original; measured CreateData calls are compiled direct calls, without reflection/closures/assertions between the allocation counters. Incoming strings/arrays and warmup are outside measurement.

| Input, both configurations | Proof rejection allocation | Actor rejection allocation |
|---|---:|---:|
| 1,048,576 bytes/ASCII characters | 304 bytes | 304 bytes |
| 8,388,608 bytes/ASCII characters | 304 bytes | 304 bytes |

These observations resolve the original input-size-proportional allocation counterexample. The 64 KiB detector and observed 304-byte results are local regression evidence, not production capacity, resident-memory, throughput or calibration guarantees.

The probe independently constructed full fixed-offset TAOD1 expected bytes for five exact 63-byte actors: ASCII; 31 accented characters plus ASCII; 59 ASCII plus an astral scalar; 21 euro scalars; and 15 astral scalars plus three ASCII characters. Each matched production bytes, decoded exactly, and rejected one further byte. Six malformed/empty/NUL/surrogate cases reject. Composed/decomposed strings remain distinct, mutation of caller proof/encoded buffers does not affect retained records, and original TACT1 stays unchanged. `direct-probe-{Debug,Release}.json`, logs, source and response files retain these checks.

`direct-commands.json` records exact compiler/probe commands and response-file hashes. The auxiliary harness compiler emitted CS2023 because noconfig was specified inside its response file; that ignored option did not affect compilation or probe results. It is retained, not represented as a clean compiler run. The whole-solution builds themselves have zero warnings/errors. The offline audit's CSV command also emitted an obsolete-NoTypeInformation notice, retained in its log; neither is a product finding.

## Historical evidence and identity preservation

I inspected, without rerunning/rewriting, the original independent allocation results and author red/green TRX:

- Original author red: 16 passed/4 failed, specifically both sizes of oversized proof and actor creation.
- Corrected author targeted green: 20 passed.
- Later author complete R1 unit suites: 2,139 passed each.
- Delivered author/audit archive: 2,159 unit and 32 focused passes each.

The independent new TRX preserve every earlier independently run 2,133 unit identity/exact name/outcome and every author R1 2,139 identity/exact name/outcome, with 20 additions over 2,139. All current 2,159 and focused 32 identities/names/outcomes match delivered archive results; Debug/Release sets match. See `offline-audit.json`, `historical-inspection.json` and `test-identities.csv`. Historical author runs are inspected evidence, not relabeled independent execution.

The corrupt `op-r1-green1/data-Debug-command.json` remains **629 bytes, all zero-valued bytes**—not zero-length. No timestamps/native exit were reconstructed from it. Its readable TRX/log and later complete matrix records remain separately attributed. Original failed parallel build/manifest/red evidence and earlier reports are preserved. No old-source binary rerun or temporary source rollback was needed or authorized.

## Preservation, limits and follow-up

Final `preservation.json` rechecks package identities, all 1,088 preservation files and all 281 union paths. Original REQUEST CHANGES/report/probes/archive/corrupt record remain unchanged. The repository is still clean on the exact commissioned commit; only authorized build-generated ignored bin/obj artifacts may update. All new scripts, assembly, logs, results and this report are external. No repository checkpoint/source/test/config/history was edited, no install/restore/network/commit/push/reset/stash/cleanup was performed, and no active validation command remains.

Current database state was **not queried or independently certified**. No PostgreSQL, integration, preflight, migration, role/grant, application-startup or database-fault command ran. Historical database evidence is not promoted into present authorization or fresh validation. No broader M06/G02/Phase5, operator/human approval, deployment, durability, financial retry/resumption or production-memory acceptance follows.

Separate follow-up: the authorized owner/commissioner should additively synchronize this finding-specific PASS into current project/continuation/team/decision/handoff/English status records, preserving the original REQUEST CHANGES and historical author evidence. That synchronization was deliberately not performed during the frozen review. Remaining M06 human-decision/admin/audit/guard/dispatch/migration/durability gates require their own authorized implementation/evidence/review; **full M06/G02 remain INCOMPLETE and Phase5 independent acceptance remains PENDING**. Schedule state/cancellation was not queried or changed and is not certified by this review.

**All review commands are finished. Reviewer `01a23df8-bd13-7ee0-a829-6779d317433c` RELEASES the sole modifier/validator slot to commissioning chat `01a24c6a-f6bc-7111-9b45-9cd4d8a4adfc`. Stop after this OP-IR-01 R1-only disposition.**
