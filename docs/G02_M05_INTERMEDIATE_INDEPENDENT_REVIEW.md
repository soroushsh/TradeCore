## M05 R1 independent lock-wait review completed — 4 December 2026

**ACCEPTED — INTERMEDIATE M05 R1 FINDINGS ONLY.** Both intermediate P2 corrections are independently resolved for the frozen helper/prospective-contract scope. The required authorization-row and later account-row expiry waits now pass in both Debug and Release. This replaces the immediately preceding pending/blocked checkpoint. Historical REQUEST CHANGES findings, unsuccessful probe attempts, intermediate verdicts and all original evidence remain preserved. The prior M01-A chat final was a scope error; M01-A's historical acceptance is unchanged. Full M05 and G02 remain incomplete.

IR-01 binds stored result dependency version/head to the explicit original immutable dependency anchor and present command Facts. The previously completed independent Debug/Release six-argument Entry probes supply valid anchors, reject the original result-only contradictions and coordinated result/anchor tampering, preserve valid missing-Facts Hold and final-state identity. Provenance authentication remains the unfinished materializer's responsibility; the carrier record alone does not authenticate it.

IR-02 now has successful independent real PostgreSQL wait evidence in `bin/G02M05-ReviewR1-Wait-Independent-01a23df8-20261204/attempt4/`. Commands: `pwsh -NoProfile -File bin/G02M05-ReviewR1-Wait-Independent-01a23df8-20261204/attempt4/wait-probe.ps1 -config Debug` and the same command with `-config Release`; both exit 0. Each configuration runs a valid exact-helper positive control, an authorization row held FOR UPDATE by an independent connection, and then a separate account authority row held FOR UPDATE. The serializable caller uses the actual unchanged compiled prospective helper, installed/granted only in its caller transaction, under SET LOCAL SESSION AUTHORIZATION. This is explicitly privileged synthetic setup, not claimed actual runtime authentication; separate fresh actual runtime privilege verification passes.

For all four schedules, PostgreSQL reports the caller waiting on `Lock/transactionid`, the expected blocker PID in `pg_blocking_pids`, and an ungranted lock, both before and after the stored permission expiry. No blocker changes a tuple while the caller waits, so rejection is not a serialization/update conflict. Only after the server clock is beyond expiry is the blocker rolled back. Authorization waits then reject TC004 / `retention current permission denied`; account waits reject TC004 / `retention permission expired during authority lock acquisition`. Successful positive controls establish the fixture reaches the intended authority path.

| Configuration / wait | Observed waiting before expiry (UTC) | Permission expiry (UTC) | Still waiting after expiry (UTC) | Result |
|---|---|---|---|---|
| Debug / authorization | 13:50:56.235907 | 13:51:04.057197 | 13:51:04.064607 | TC004, first fresh-clock check |
| Debug / account | 13:51:04.378444 | 13:51:12.250429 | 13:51:12.281124 | TC004, final authority fresh-clock check |
| Release / authorization | 13:51:27.873389 | 13:51:35.689881 | 13:51:35.692908 | TC004, first fresh-clock check |
| Release / account | 13:51:35.944254 | 13:51:43.856793 | 13:51:43.862179 | TC004, final authority fresh-clock check |

The previously completed after-BEGIN probe also rejects TC004. Prospective contract revision 3 explicitly requires fresh current-time authority after waits and a further final check after future business locks/pure evaluation. That future financial writer remains unimplemented/unverified: this review does not accept a final pre-write guarantee, materialization, financial plan, runtime writer or complete M05.

Owner authorization is explicit and bounded. The actual user in this reviewer chat selected "Authorize isolated fixture commit and exact-row cleanup". After an intervening stop relay, the root relayed a further explicit human authorization: "OWNER AUTHORIZATION CONFIRMED. I explicitly authorize the isolated committed synthetic PostgreSQL fixture procedure for the independent G02-M05 R1 lock-wait review." The fixture gate was cleared for this exact review operation; no broader authorization follows. The stop was honored until that renewed authorization. The current successful attempt followed it.

Every attempt retained generated exact primary-key IDs before committing its 14 minimal synthetic rows. All caller/helper/grant and blocker transactions rolled back. Cleanup deleted exactly those 14 newly created rows in dependency order, one from each recorded table. Only four necessary immutable statement triggers were transactionally disabled for the authorized exact-row cleanup and re-enabled before commit. No incoming row was deleted. `all-attempt-cleanup-audit.json` independently compares all 89 public/tc_finance table counts/content digests before/after each of five fixture uses (three failed Debug harness attempts, successful Debug, successful Release): all match; 70 exact synthetic rows were removed in total. Migration history contents therefore also match. All immutable triggers are restored, no prospective helper/grant or fixture remains, and fresh actual runtime privilege verification passes for the successful configurations. There is no unfinished database operation.

Failed harness attempts remain separate: first used reserved PowerShell PID, next two rejected their own timestamp comparison because string-to-DateTime conversion used local time. Their finally blocks restored the same database contents. Attempt3's diagnostic already showed the real authorization wait across expiry; only attempt4, using explicit UTC comparison, supplies complete wait/rejection results. No failed attempt is represented as passing and no raw log was overwritten. `command-and-authorization-ledger.json` retains the earlier stop checkpoint; this disposition supersedes its pending outcome without editing it.

Completed independent R1 checks were preserved, not repeated: Debug/Release builds exit 0 with zero warnings/errors; unit suites each 2040 passed/0 failed/0 skipped; focused PostgreSQL each 84/0/0. All preceding 2035 unit and 83 focused identities/names/outcomes are preserved, with five and one additions. Full unfiltered integration was not independently rerun for R1; inspected author TRX records each 392 passed/1 historical optional citext failure/5 historical skips, preserving all preceding 397 identities/outcomes. Optional citext remains UNVERIFIED. Fresh post-probe preflight commands `dotnet run --project src/TradeCore.DbMigrator -c Debug --no-build --no-restore -- preflight` and Release each exit 0: exact localhost:5432/tradecore_paper_test target, four committed G02 migration identities, 45 financial tables/484 columns, restricted readiness true, no fifth migration or runtime financial enablement. No migration or provisioning was rerun.

Frozen source/test/generator/prospective/applied fingerprints remain unchanged. Review source manifest contains 395 project paths; only the seven additive review/checkpoint documents changed in this recheck. Complete incoming documentation bytes and preexisting author/reviewer evidence are preserved; the earlier historical three-file author collision remains an explicit limitation. Branch main, HEAD `96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, zero staging/commits; full modified/untracked inventory is saved. No implementation/test edits, financial writer, production operation, installation or later mission.

Schedule update from the owner/root: exact one-time continuation `tradecore-g02-one-time-continuation-19-50`, 4 December 2026 19:50 UTC+04:00, is **PAUSED/cancelled**, scheduler-confirmed by root at owner request. This replaces previous ACTIVE statements. No other automation changed; review sessions continued. Production-specific policies and historical allocation cause remain open.

Next: author resumes unfinished M05 original synthetic bootstrap, authenticated locked materializer, financial-plan validation, fixed financial writer with final pre-write expiry revalidation, caller-owned participant, and whole-set atomicity/durability/replay/ownership/CAS/work/concurrency evidence, then eligible nonauthor full M05 review. No completed M05 or G02 closure follows from this bounded R1 acceptance. **Reviewer 01a23df8-bd13-7ee0-a829-6779d317433c releases the sole modifier/validator slot to author/root 01a23e2c-e0eb-7872-a1f6-c88504dd3dd9 and stops.** Other instances remain inactive until explicit handoff. Root should add the owner-requested permanent continuity rule to AGENTS.md after release; reviewer leaves AGENTS.md unchanged under the source/instruction review-only freeze.

---

## M05 R1 wait recheck checkpoint — 4 December 2026

**REVIEW BLOCKED — EVIDENCE INSUFFICIENT. M05 R1 is pending final lock-wait verification; full M05 and G02 remain incomplete.** This supersedes the earlier bounded R1 closure only as to the required wait proof. Original REQUEST CHANGES findings, author response, prior independent checks and earlier acceptance wording remain preserved below. M01-A remains historically accepted; the latest M01-A chat final was a scope error and is not an M05 verdict.

IR-01's original dependency identity/command Facts correction remains independently verified: valid explicit anchors reject result-only version/head contradictions and coordinated result/anchor tampering; valid missing-Facts Hold and final-state identity remain. IR-02's after-BEGIN expiration rejection is verified as TC004. Its two fresh-clock checks are correctly placed by inspection, but no successful independent authorization-row or subsequent account-row wait schedule has yet been completed. The future writer's final pre-write revalidation, locked authenticated materializer and financial-plan validation remain unimplemented/unaccepted. This checkpoint reports an evidence gap, not a newly reproduced implementation defect.

New guarded evidence: `bin/G02M05-ReviewR1-Wait-Independent-01a23df8-20261204/`. All 395 frozen project fingerprints were compared before probing: only the five previously recorded review/shared documents differed; no feature source/test/script or prospective/applied artifact differed. Branch main, HEAD `96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, zero staging/commits. Full modified/untracked inventory is saved separately. No feature source/test change, migration application, provisioning, financial writer, runtime financial activation or later mission was performed.

The initial read-only inspection found zero committed AuthorizationAuthorityHeads, AccountAuthorityHeads and ServiceAccountBindings rows, and no prospective authority helper. A real two-session row-lock schedule requires mutually visible committed rows. The reviewer asked for a narrow exception, and the actual user reply in this review chat explicitly selected **"Authorize isolated fixture commit and exact-row cleanup"**. On that direct authorization, one uniquely identified 14-row synthetic Debug fixture was committed. The intended positive helper control succeeded. The subsequent schedule stopped at a PowerShell read-only `$PID` variable assignment before the contended helper call. This is a reviewer harness failure; no wait result is claimed. Release wait probing did not run. The failed script/log and exact generated IDs remain retained; no retry or log replacement occurred.

Before a later relayed stop instruction arrived, the script's finally block rolled back caller/helper/grants and blocker and deleted exactly its own 14 fixture rows, one from each recorded table. Four immutable statement triggers required for that authorized exact-row cleanup were transactionally disabled and re-enabled before cleanup commit. No incoming row was deleted. Server-side table-content digests/counts match before/after for all 89 public/tc_finance tables, including migration history; immutable triggers are restored and helper absent. Fresh actual runtime privilege verification passed after cleanup. Subsequent read-only inspection again shows zero authority/binding rows and no helper. Thus no committed fixture, prospective helper or grant remains. There is no unfinished database operation.

The later parent relay ordered stop and release and described an owner fixture gate still pending. That relay conflicts with the direct affirmative answer already received in this chat; both events are recorded explicitly. No further committed-fixture work occurred after the stop. Root must reconcile that later directive against the actual owner answer before another attempt. The reviewer does not infer renewed authorization or resume on its own. The remaining probe should rename the harness PID variable, retain this failed attempt, and execute independently observed authorization/account waits with current server timestamps, blocking PID and ungranted-lock evidence, followed by exact fixture restoration and privilege/migration checks.

Completed independent R1 results remain unchanged and were not unnecessarily rerun: Debug/Release builds exit 0 with zero warnings/errors; unit suites each 2040 passed/0 failed/0 skipped; focused PostgreSQL each 84/0/0. All preceding 2035 unit and 83 focused identities/names/outcomes are preserved, with five and one additions. Full unfiltered integration was not independently rerun for R1; inspected author TRX records each 392 passed/1 historical optional citext failure/5 historical skips, preserving all preceding 397 identities/outcomes. Optional citext remains UNVERIFIED. Fresh Debug preflight on this recheck passed: localhost:5432/tradecore_paper_test, exactly four G02 migration identities, 45 financial tables/484 columns, restricted readiness true, no fifth migration or runtime financial enablement. Existing evidence is preserved separately, including the historical three-file author collision limitation.

The recorded one-time continuation is `tradecore-g02-one-time-continuation-19-50`, 4 December 2026 at 19:50 Arabian Standard Time (UTC+04:00), author chat `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`; its previous ACTIVE state is recorded, not freshly queried or changed here. Production gates and historical allocation cause remain open. Next action is reconcile the direct owner authorization/later stop, then complete only the missing bounded wait verification before an eligible nonauthor R1 disposition; no full M05 acceptance or later mission follows.

**Reviewer 01a23df8-bd13-7ee0-a829-6779d317433c releases the sole modifier/validator slot to author/root 01a23e2c-e0eb-7872-a1f6-c88504dd3dd9 and stops.** Root should record any permanent continuity rule in AGENTS.md after this release; the reviewer leaves AGENTS.md unchanged to preserve the review-only scope. Author remains responsible for authorization reconciliation and unfinished M05 work. Other instances remain inactive until explicit handoff.

---

# G02-M05 intermediate review R1 — independent remediation disposition

4 December 2026, Asia/Dubai. **ACCEPTED — INTERMEDIATE M05 R1 FINDINGS ONLY.**

Both original intermediate P2 findings are resolved for the exact frozen R1 scope:

| Finding | Independent disposition |
|---|---|
| G02-M05-IR-01, discarded result dependency identity | **RESOLVED / ACCEPTED**: explicit original dependency anchor and present command Facts bind both stored-result identity fields before receipts escape |
| G02-M05-IR-02, expiry after BEGIN | **RESOLVED / ACCEPTED** for the prospective authority helper and explicit contract revision 3 current-expiry rule |

The original REQUEST CHANGES report, findings and old reproductions remain verbatim below. This closes those findings in the intermediate helpers/specification; **M05 and G02 remain incomplete**. It does not accept authenticated positive snapshot materialization, the unimplemented fixed writer/caller-owned financial participant, its final pre-write expiry check, or whole-set financial atomicity/replay/concurrency.

Reviewer `01a23df8-bd13-7ee0-a829-6779d317433c`; remediation author `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`. Repository `E:/Development/TradeCore`, `main / 96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, zero staged files. New evidence only: `bin/G02M05-ReviewR1-Independent-01a23df8-20261204/`.

## Eligibility, exact change and preservation

Rechecked actual complete reviewer FileChange history: zero feature source/test/generator or normative writer-contract contributions. The reviewer previously authored independent findings/probes/review documentation, not the remediation or original validation. `reviewer-eligibility.json` records actual session provenance and inspected extent. The author explicitly released the sole modifier/validator slot and waited; no other Codex or subagent was dispatched.

All **395** frozen current project fingerprints independently match. Comparing the preceding independently frozen 393 paths confirms exactly four feature source/test changes: RetentionHistoryCodec.cs, G02RetentionWriterSql.cs, RetentionHistoryCodecTests.cs and G02FinancialServicePostgresTests.cs. Applied migration bodies/designers/snapshots/SQL artifacts, other feature sources, projects and producers remain unchanged. The two retained pre-fix source copies exactly match this reviewer's original hashes. The accepted revision-2 contract is archived byte-identically at the author's ReviewR1 directory, SHA-256 **AF1D0D861B679B2505384BD554FCDDD142CBAC596BD09D98367976519541ED37**. Prospective revision 3 explicitly corrects, rather than silently rewrites, its timepoint clause.

All 395 entry files remained unchanged until additive review documentation; all **508** snapshotted preexisting author/previous-review evidence files retain their entry hashes. This includes the original standalone counterexamples, which were not edited to accommodate the new API. The earlier author three-file naming-collision loss remains an explicit historical limitation; entry preservation does not reconstruct or erase that loss.

## IR-01: meaningful original-dependency recheck

The current Entry requires an immutable DependencyIdentity with positive Version and nonempty Head. Decode compares both result dependency fields to this anchor and also compares present command Facts to the same anchor. Missing-Facts dependency requests can produce only Hold and still require an original anchor. Checks occur before constructing the EntryLifecycleReceipt that discards result metadata. Original command identities, canonical before/after chaining, final-reference binding, retained vector, outcome and work checks remain.

The source explicitly requires the future locked host materializer to establish this anchor from the corresponding original immutable provenance. The public carrier is not authentication. Static review of the prospective SQL history projection confirms full owned original observation/snapshot joins and per-operation version/head metadata; missing original snapshot provenance fails the bounded history check. A valid positive database materializer is still unfinished and was not claimed independently executed here.

The **new** independent probe constructs the current six-argument Entry with a valid original anchor before changing any result. It therefore tests the original defect rather than merely obtaining constructor rejection. Each configuration exercises eight cases:

- Valid anchored history accepts; unchanged original ValidateCallerHistory returns Retain and the final supplied state reference is preserved.
- Original result-version-only and result-head-only contradictions reject with ArgumentException while the valid original anchor and command Facts remain present.
- Coordinated result-plus-anchor version/head changes reject against unchanged original command Facts.
- Missing-Facts Hold with a separately supplied original anchor accepts, both receipts remain Held and final-reference compatibility is preserved.
- Missing-Facts Hold without an anchor rejects as a separate precondition test; missing-Facts Retained output also rejects.

Both Debug and Release pass all eight probe expectations. `history-binding-recheck.ps1` / configuration JSON and successful attempt2 logs retain the explicit anchor/Facts presence, outcomes and original verifier results. The five new unit cases independently pass within the full suites; positive fixtures now use the command's actual original dependency identity. No financial operation or database was involved in this independent history probe.

## IR-02: current server expiry and explicit prospective semantics

The authority helper now uses clock_timestamp() after acquiring the authorization lock and checks it again after subsequent authority/account lock acquisition, before returning authority. It exports the locked expiry as metadata. Inspection confirms the second fresh comparison follows the account FOR UPDATE read, so transaction/statement start time is no longer treated as a lease through those waits.

The independent original expiry schedule was reproduced on actual PostgreSQL using unchanged guarded synthetic setup and transaction-local helper/grant installation. Server-observed BEGIN was **13:15:24.100997 UTC**, expiry **13:15:24.128424 UTC**, and actual clock **before invocation 13:15:24.172470 UTC** on 4 December. The call now rejects **TC004**, instead of returning authority. No long sleep or client-time inference was used. All fixtures/functions/grants rolled back; a fresh genuinely authenticated runtime connection passed effective-privilege verification, and the authority helper was absent. The setup itself used privileged synthetic session authorization and is not mislabelled runtime authentication. No writer ran.

`expiry-recheck.ps1`, `authority-expiry-probe.json` and expiry-recheck-attempt2.log retain the exact proof. It used the Debug-built helpers; the new deterministic server-time regression also independently passes within both configurations' focused PostgreSQL suites. The second post-wait comparison was independently inspected in source; this review did not run a separate forced account-lock-wait expiry schedule.

Contract **revision 3** is accepted only as the bounded prospective correction: current expiry is checked from a fresh server clock after authority waits, replay still needs current permission, and the future writer must repeat a fresh check against the same locked row immediately before its first financial write after business waits and pure revalidation. That final writer check and applicable wait schedules remain unimplemented/unverified M05 gates. No production clock/duration/commit-time/recovery guarantee, new financial deadline, work reset or automatic retry is selected. All other accepted input/ownership/replay/arithmetic/transaction requirements remain.

## Actual independent validation and limits

| Independently executed R1 check | Debug | Release |
|---|---|---|
| Whole-solution build --no-restore | exit 0; 0 warnings/errors | same |
| Guarded DbMigrator preflight | exit 0; four G02 IDs, 45 tables/484 columns | same |
| Complete unit project --no-build --no-restore | **2040 passed / 0 failed / 0 skipped** | same |
| Focused real PostgreSQL, FullyQualifiedName~G02 | **84 passed / 0 failed / 0 skipped** | same |
| Adapted original history contradictions/controls | eight expected outcomes | eight expected outcomes |
| Original expired-after-BEGIN schedule | TC004; rolled back | new regression included in focused run; no separate standalone Release expiry probe claimed |

No complete unfiltered integration suite was rerun independently for this focused four-file correction. The author's preserved R1 full TRX was independently inspected: each configuration records **392 passed / 1 unchanged optional citext qualification failure / 5 historical skips**. Full suites are not all green; citext remains UNVERIFIED. `review-audit.json` distinguishes these author-inspected results from actual independent execution. All **2035** prior unit IDs/names/outcomes are independently preserved with five additions; all **83** prior focused identities are preserved with one addition. The author's full R1 preserves every **397** earlier independently executed full-integration identity/outcome, adds one case, and includes every independently rerun focused identity. Debug/Release and author/independent unit/focused identity sets match.

`commands.json` retains exact independent argument arrays, UTC timestamps and exits; `review-audit.py/json`, `test-identities.csv`, probe sources and separate logs retain supplementary checks. Existing raw log/TRX targets cause refusal before invocation. Initial standalone probe attempts hit a PowerShell reserved `$Error` variable conflict while recording expected rejections. Those harness diagnostics were retained; the corrected harness uses a distinct variable and new attempt2 logs. No failed product assertion is hidden, and the first expiry fixture was disposed/rolled back before the successful repeat. Old independent/author evidence was never overwritten.

Exact accepted hashes, with all 395 paths/values in `reviewed-fingerprints.json`:

| Artifact | SHA-256 |
|---|---|
| RetentionHistoryCodec.cs | `6EE0BA8658407260B4214913DFCAC5849705217F0BE431B03825BAA968BFB7D9` |
| G02RetentionWriterSql.cs | `9557F5592EBB08ED128438C358F31629EA0A9464A73F498A7BAE9EEF0F509D28` |
| G02_RESTRICTED_WRITER_CONTRACT.md, revision 3 | `4F53B2AD0C3401A76843A1EB5C1BBA2429C50C1F1BDB7F9A951B2A14736394DE` |

## Documentation and release

Prepended this R1 disposition to the existing intermediate report and review/release checkpoints to PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md and G02_TEAM_COORDINATION.md. Complete incoming document bytes, original REQUEST CHANGES findings and counterexamples remain intact. Source/tests, normative revision 3, applied artifacts, author implementation report and all other incoming project files are unchanged by this review. `preservation.json` retains the exact final inventory/evidence/HEAD/staging checks.

Both intermediate findings are closed for this exact helper/specification correction. No complete M05 financial participant, original-provenance materializer, fifth migration, persistent helper/runtime grant, final pre-write check, financial whole-set/replay/concurrency acceptance, M06–M11 completion or G02 phase closure is implied. No applied migration/provisioning rerun, installation, cleanup/deletion, staging/commit, production operation or automation change. Existing test suites may commit their already-authorized synthetic fixtures; the standalone expiry DDL/grant/setup was rolled back. Production-specific policies and historical allocation cause remain open.

**Author may resume the known unfinished M05 work under existing owner authority, then obtain eligible nonauthor final M05 review. Shared modifier/validator slot is explicitly released to author 01a23e2c-e0eb-7872-a1f6-c88504dd3dd9; this reviewer stops here.**

---

Original intermediate review and findings (preserved verbatim):

# G02-M05 intermediate security/persistence independent review

4 December 2026, Asia/Dubai. **REQUEST CHANGES — INTERMEDIATE SCOPE ONLY.**

Two P2 findings require correction before the reviewed helpers are enabled or treated as complete persistence/security controls. This is not a request to accept an unfinished financial participant. M05 and G02 remain incomplete. The author may resume the shared worktree after this disposition, address these findings and continue the already authorized unfinished M05 work; no later mission acceptance follows.

Reviewer `01a23df8-bd13-7ee0-a829-6779d317433c`; feature author `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`. Repository `E:/Development/TradeCore`, `main / 96cc321425c24d903e2dc243f636849eddf62b84`, one worktree, zero staged files. Separate new evidence: `bin/G02M05-Intermediate-Independent-01a23df8-20261204/`.

## Eligibility, scope and sequential access

Read AGENTS, current status/roadmap, G02_TEAM_COORDINATION, the runtime/seal/history checkpoint report, accepted M03/M04 contract, frozen manifest, current codecs/SQL/provisioning and relevant tests. Rechecked the reviewer's actual complete FileChange history: zero feature source/test/generator contributions. Prior contributions were independent reviews, probes and review/status documentation; the reviewer authored none of the reviewed M05 feature or original validation. `reviewer-eligibility.json` records actual session provenance and prior scope. The author raised the expiry question after freezing source and reported no reproduction or edits; its proof and disposition below were independently produced by this reviewer.

The coordination record explicitly assigned the sole modifier/validator slot to this reviewer. The author waited without shared-worktree writes or validation; no other Codex or subagent was dispatched. All **393 frozen project fingerprints** matched at entry and remained unchanged through validation/probes before documentation. The slot is explicitly released at this report's completion.

Reviewed scope: provisioned dedicated synthetic runtime/effective privileges; installed companion schema boundary; companion/PDR/TRW1/history encoding; and prospective rollback-only SQL authority/scope/binary/snapshot helpers. Known unfinished work is not relabelled as a new implementation defect: valid original financial bootstrap, complete locked snapshot materializer, fixed financial writer, caller-owned participant, marker/whole-set atomicity, durable replay/conflict/concurrency and final M05 acceptance remain to be delivered. Four G02 migrations are committed; no fifth migration or financial endpoint is installed. No feature source/test/applied artifact was edited by this review.

## G02-M05-IR-01 — P2 — reject contradictory result dependency identity before discarding it

Location: `src/TradeCore.Infrastructure/Persistence/G02/RetentionHistoryCodec.cs:39–40`, with the result metadata discarded when constructing the receipt at line 49. The positive fixture in `tests/TradeCore.UnitTests/RetentionHistoryCodecTests.cs` currently supplies unrelated random result dependency heads, so it does not establish this binding.

Decode validates result operation, lifecycle version/head, retained vector, work and outcome, but never binds `StoredResult.DependencyVersion` or `DependencyHead` to the corresponding original dependency evidence. It then returns an EntryLifecycleReceipt that has no stored-result dependency fields. The original ValidateCallerHistory consequently cannot validate those discarded fields. This is a representation-consistency gap in the current helper, separate from its correctly documented absence of database authentication and financial-plan validation.

Independent **offline** Debug and Release proof uses the unchanged compiled codecs and original caller-history verifier. Construct a valid two-entry baseline from the pinned companion records, first correcting result dependency identifiers to the command's actual Facts version/head. Baseline Decode succeeds and ValidateCallerHistory returns Retain. In separate cases, change only the final canonical result's dependency version from 1 to 2, or only its dependency head to another nonempty UUID, leaving complete command, before/after state, work, retained vector and current state unchanged. Re-encode the changed result using the existing canonical encoder. Both contradictions are still accepted by Decode; the unchanged original verifier still returns **Retain**, with the original final-state reference preserved.

`history-dependency-probe.ps1` and `history-dependency-probe-Debug.json` / Release retain exact values and logs. No database or financial writer was involved. This does not claim that a currently ungranted runtime can commit forged finance or bypass a correctly verified seal.

Required correction: bind stored result dependency version/head to the **original** corresponding dependency provenance before returning receipts/discarding result metadata. When Facts are present, explicitly compare their exact original version/head. For permitted missing-Facts/Hold variants, define and require the separately verified original snapshot/receipt anchor, or retain the result metadata until an enforced caller check completes. Do not infer identity from a later current snapshot or blanket-reject legitimate conservative Hold variants. Correct positive fixtures and add independent version-only/head-only contradictions that reject before a usable history escapes. Preserve final-reference binding, complete canonical equality, work floors and original verifier behavior.

## G02-M05-IR-02 — P2 — transaction-start time does not enforce current permission expiry

Location: `src/TradeCore.Infrastructure/Persistence/G02/G02RetentionWriterSql.cs:91`, `retention_authority_v1`. Related specification: `docs/G02_RESTRICTED_WRITER_CONTRACT.md`, rank-one gate explicitly uses `ExpiresUtc > transaction_timestamp()`.

The helper compares expiry with the fixed SERIALIZABLE transaction's start time. A permission can expire after BEGIN yet pass a later authority invocation. Holding the authorization row's shared lock prevents a concurrent row update, but does not stop time passing. The helper's denial tests only cover an expiry already in the past at transaction start; they miss this window.

A bounded independent actual PostgreSQL fixture proves the behavior without a long sleep. Use the existing guarded administrative **synthetic setup** and existing transaction-local helper installation, seed otherwise valid owned/service/writer/generation/authorization gates, and set ExpiresUtc between transaction_timestamp() and the already later clock_timestamp(). Then observe the actual row and call the authority function under SET LOCAL SESSION AUTHORIZATION for the dedicated service, as the existing positive authority tests do.

| Actual server observation (UTC) | Value |
|---|---|
| Transaction start | 2026-12-04T12:51:28.6358560Z |
| Permission expiry | 2026-12-04T12:51:28.8843760Z |
| Observed clock **before** authority invocation | 2026-12-04T12:51:29.1997670Z |
| Authority result | **Accepted**, although permission had expired |

`authority-expiry-probe.ps1`, JSON and log retain the exact schedule. All seeded rows, temporary functions and the EXECUTE grant were explicitly rolled back. A fresh separately authenticated runtime connection then passed effective-privilege verification, and the authority helper was absent. The setup connection was privileged and impersonated the session user for the test; it is **not** misreported as runtime authentication. No financial endpoint or writer ran. The author supplied the static question; this reviewer executed the independent reproduction on frozen source.

The implementation follows the literal existing transaction_timestamp predicate. The defect therefore includes a **contract timepoint inconsistency**, rather than a claim that code diverged from that literal clause: the clause does not implement its surrounding stated current/unexpired authorization requirement. Earlier specification acceptance did not identify this issue; it does not authorize enabling the predicate unchanged now that the window is demonstrated.

Required correction: make the prospective contract and helper unambiguously enforce expiry at the current authority-check time, using an authoritative fresh server clock after potential lock waits, and specify necessary final pre-write revalidation. Merely switching to another timestamp fixed before a wait does not close the window. Keep original financial deadlines/work distinct, preserve no-auto-retry/hold policy and current revocation locks, and add deterministic valid/expired-after-BEGIN boundary regressions. Do not silently reinterpret expired permission as a transaction-long lease. No production timing guarantee or new policy threshold is selected by this review.

## Positive intermediate results and practical limits

The dedicated synthetic service authenticates separately from migrator/admin identities. Provisioning uses pinned local test configuration, a non-superuser LOGIN plus NOLOGIN group, restricted inheritance/SET paths and separate User Secrets; credential values are not in source, shell arguments or review evidence. Static inspection covered rollback rehearsals, in-memory credential handling, suppressed subprocess output and the temporary parameterized administrative password helper. This reviewer did not rerun provisioning, rotate credentials or execute a migration.

Fresh independent live catalog inspection and authenticated verification found: runtime table/column access **0**, financial function EXECUTE **0**, eight installed financial functions, all prospective retention/load/capture/write helpers **absent**, and exactly four G02 migration IDs ending in `20261204015950_G02RetentionCompanions`. Actual preflights independently report **45 tables / 484 columns**. `live-boundary-audit.json` retains role attributes/membership flags, effective access, installed function inventory and migration identities. Rollback-only probe grants/functions did not persist. No API finance path is enabled.

The closed record codec explicitly enumerates supported fields and preserves original inner PDR bytes rather than discovering arbitrary CLR metadata. The only existing pure PDR source addition is an internal read-only canonical span; original producer/evaluator logic remains. Fixed TRW1 member ordering, operation-derived UUIDs, actual UUID PermissionRevision, exact integer/Unicode/null handling and weighted PDR work are covered by inspection and independently executed tests. The Python producer's in-memory construction was independently executed **without its repository writer**: all **eight** pinned companion vectors, including TRW1, reproduce exactly. This is cross-producer representation evidence, not proof of a valid financial admission or SQL participant.

Prospective SQL has fixed pg_catalog/pg_temp paths, qualified persistent relations, revoked PUBLIC execution, explicit scope binding and current ownership/writer gates. Tests distinguish separately authenticated runtime denial cases from privileged rollback-only session-authorization probes. Negative scope/binary/role tests and successful function installation do not prove the unexecuted positive snapshot materializer or complete writer. Final-reference history binding is useful but does not cure IR-01's discarded provenance.

## Actual independent execution and evidence preservation

The following runs completed **before** the account-usage interruption. They were resumed by inspecting existing command records/TRX/logs, not rerun after the owner's Continue. Every raw target was new and the runner checks for existing log/TRX targets before invocation.

| Independent check | Debug | Release |
|---|---|---|
| Whole-solution build --no-restore | exit 0; 0 warnings/errors | same |
| Guarded DbMigrator preflight | exit 0 | exit 0 |
| Complete unit project --no-build --no-restore | **2035 passed / 0 failed / 0 skipped** | same |
| Focused real PostgreSQL, FullyQualifiedName~G02 | **83 passed / 0 failed / 0 skipped** | same |
| Complete **unfiltered** integration project | **391 passed / 1 failed / 5 skipped**, exit 1 | same |
| Result dependency contradiction probe | both contradictions accepted; IR-01 reproduced | same |

The expiry fixture and subsequent live privilege audit ran against the Debug-built helpers on actual PostgreSQL; no separate Release expiry fixture is claimed. The SQL string is part of the frozen source used by both builds. Full integration's sole failure remains the historical optional citext native-I/O qualification; it is **UNVERIFIED**. Five historical disabled ledger scenarios retain their skips. No all-green integration or complete M05 acceptance is claimed. The 396-case applicable subset has 391 passing/5 skipped within each full run; no separate filtered applicable-suite run is represented as executed.

`commands.json` and `validate.ps1` retain exact argument arrays, UTC times/exits and separate configuration logs/TRX. `identity-and-vectors-audit.json` / `test-identities.csv` independently preserve all **2005** prior unit IDs/names/outcomes plus **30** new cases, and all **352** prior full-integration IDs/names/outcomes plus **45** new cases. All 83 focused cases are included in each full run; Debug/Release and final author/independent identity/outcome sets match. Apart from the two separately reproduced findings, there was no unexpected suite failure or changed skip.

The author's `history-scope-evidence-collision.md` documents that three immediately preceding smaller-run files were overwritten **before review entry**: history-scope-build-Debug.log, history-scope-unit-Debug.log and history-scope-unit-Debug.trx. That exact original small-run evidence is lost and is not represented as preserved or reconstructed. An earlier six-case run survives, and later full suites retain the six identities; these facts do not recover the overwritten raw originals. The limitation remains explicit. This review overwrote none of those author files or any existing raw review evidence target.

Selected exact frozen hashes (all 393 paths/values in `reviewed-fingerprints.json`): RetentionHistoryCodec.cs **CF68E9B5C986CBF37633BD2CCA8427FFB93B5F6637E2C67D01149AF43A092A62**; G02RetentionWriterSql.cs **E9E28202075E807E031F2C778A0381131DBBF0615098AE1DB4FB1637909169CB**; FinancialServiceProvisioning.cs **0CF57FF113372B8C3116C31D2DA00F2866A355986FF7C67D4FA21CDCE27B65D0**. Accepted predecessor contract remains **AF1D0D861B679B2505384BD554FCDDD142CBAC596BD09D98367976519541ED37**; this review did not edit it.

## Documentation and exact handoff

Created this report; added only review checkpoints to PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md and an explicit release prefix to G02_TEAM_COORDINATION.md. Complete incoming bytes remain suffixes. The M03/M04 acceptance report and normative contract are unchanged. `preservation.json` verifies all other incoming project paths, the 393-file entry inventory, all **432** existing author evidence files, source/test/applied-artifact hashes and unchanged Git checkpoint. This preservation statement starts at review entry and does not erase the earlier naming-collision loss.

No feature remediation, fifth migration, repeated applied migration, persistent helper grant, real trade, production operation, software installation, cleanup/deletion, staging or commit. Existing test suites may commit their already-authorized synthetic schema fixtures; the expiry setup and prospective helper/grant changes were rolled back. Historical allocation cause and production-specific trust/custody/calibration/freshness/RPO/RTO gates remain open.

**Next:** author addresses both P2 findings, then completes the known unfinished original bootstrap/materializer/fixed writer/caller-owned participant and whole-set PostgreSQL evidence. An eligible nonauthor must review the exact corrections and final M05 result before any M05 financial acceptance. This intermediate report grants no later mission acceptance. **Shared modifier/validator slot is released to the author; this reviewer stops here.**
