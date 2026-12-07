# Independent M06-A3-APP-EVIDENCE code review

**PASS — M06-A3-APP-EVIDENCE CODE ONLY**

7 December 2026, Asia/Dubai. Reviewer `01a23df8-bd13-7ee0-a829-6779d317433c`; author/primary `01a24d51-3d5c-7d30-b580-00038cfcc1aa`. No blocking code finding was identified in the selected C#/prospective-definition scope. One nonblocking P3 evidence-label issue is recorded below. This verdict does not accept live ADMIN/protected human intent, SQL syntax/runtime permissions, actual prior commit, durable application/ACK/restart/concurrency/Abort, full M06/G02 or Phase5. OP/A0/A1/A2 decisions remain unchanged within their original scopes.

## Exact reviewed package and Git identity

Repository `E:/Development/TradeCore`, branch `main`, **current full HEAD `14a5722f98fff6704a503d17bae7fe9cc413046f`**, plus the uncommitted package. The historical c503 review base is not current HEAD. Twenty-eight pending paths, zero staged; A3 source remains uncommitted.

Package root: `C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-m06-a3-app-evidence/a3-app-evidence-review-package/`.

| Item | SHA-256 |
|---|---|
| repository-manifest.json,494 files | `c83515c7578981b957c3c1e53fb5a497e0f89a63b9789a8d7993b160e52ba91f` |
| package-artifact-manifest.json,548 artifacts | `a578ad25ff09fe01576cbe47ff0a4a06656f01a3bbeb967a0658ad30b56987ac` |
| src/TradeCore.Infrastructure/Persistence/G02/G02RetentionAdminApplicationAuthoritySql.cs | `76dad2ece9ede08ee68fc1b47cd89fee5d21e5bbca1630ede7680519630ddb18` |
| src/TradeCore.Infrastructure/Persistence/G02/RetentionAdminApplicationEvidence.cs | `197a5e5101d645cb53901f27343a172a7ba41426983866b0a92fcd17f130b528` |
| tests/TradeCore.UnitTests/RetentionAdminApplicationEvidenceTests.cs | `54cada591697bed002fc457b7e6b9cb869d1b8dd9630c734122fa362f35fecde` |

FINALIZATION.json was COMPLETE/RELEASED, named this reviewer/primary and recorded all author operations finished. Both manifest identities, every listed artifact and every actual repository file matched before acquisition; all were rechecked at final preservation. The marker is separately pinned in acquisition/preservation records rather than given a circular self-hash.

The three accepted-only commits were independently inspected locally:

1. `650e66d7e79fb8159a41e20905c7ccd03d175ba6`, parent c503: five original OP/A0 documents.
2. `902c43e01c8ffc08af51634dcb05fea90b335de6`, parent650e66d7: accepted A1 three source/test paths and two assignment/acceptance documents.
3. `14a5722f98fff6704a503d17bae7fe9cc413046f`, parent902c43e0: accepted A2 three source/test paths and two assignment/acceptance documents.

Their actual parent chain, exact15-path allowlists, blob identities, normalized blob contents and raw accepted file hashes match the package. Old index snapshot has SHA-256 `b76e42991008d045c152b1d9c38e72c8386d1dd9454a945dd2360d04c5c5cbbd`; current snapshot and actual index match `50f1887f85beeb7b83d6dc770dac30932c69669f50316d8e4f35a71f830011a5`. Source/worktree preservation establishes no content change from committing these already accepted files. This is Git provenance inspection, not new engineering acceptance or authorization to mutate Git. No reviewer fetch/push/commit/staging/reset/stash/cleanup occurred. Remote c503 readback is inspected AUTHOR evidence, not a fresh independent network assertion.

## Eligibility, authorization and ownership

The human manually submitted this new review. I did not author either new production file, tests or correction. My earlier work was independent findings/probes/reviews. Fresh read_thread inspection of author turn `01a250dc-267f-79b2-b4da-fff6e818a414` records the human's master assignment attachment and the primary creating/updating the three exact A3 paths. The current archived `PHASE5_MASTER_EXECUTION_A2_PASS_20261207.md` authorizes bounded implementation/prospective definition text while retaining separate DB/security authority. Actual contribution records establish scope-specific nonauthor eligibility; a chat label or the original findings alone does not. `eligibility-and-authorization.json` retains those records.

Primary was idle; the relevant peer was notLoaded; no dotnet/testhost/MSBuild process or conflicting operation/ownership claim was found. I explicitly acquired after the marker/hash/activity reconciliation. No database activity query, other-chat message, alternate reviewer or subagent occurred. Current checkpoints/permanent rules, A3 assignment/implementation, accepted A0 application-purpose/ADMIN/proof contract and retained A2 report were inspected without restarting their accepted reviews.

## Prospective SQL source assessment

The factory derives two dedicated functions from unchanged ADMIN/receipt helpers. Each expected replacement is required exactly once, so unexpected template drift fails instead of silently producing a partly renamed definition. Application authority has a distinct name and fixed `g02.retention.operator-application.v1` purpose, while retaining fixed session login, ADMIN membership, unsafe/elevated/runtime/recovery/owner/migrator and direct-DML/column/schema denial checks, enabled owned binding, current permission, recovery/global/user gates, writer/grant/generation and account locks. No caller actor/purpose parameter is introduced. Existing inspection definitions are unchanged.

The rendered receipt source parses the original command and envelope identity, uses the dedicated authority helper, then locks the same owned original control. Authority locks account before control. It requires a nonempty decision/attempt and bounded exact start, selected control status2/4, one charged attempt, exact canonical envelope/key/policy, and matching immutable start0/attempt token. Held is checked under the retained account boundary; expiry is rechecked with clock_timestamp after control acquisition. Receipt/evidence/seal projection remains owned and exact-command/envelope-bound, with no snapshot/staging fallback. Missing returns replay=false; same-transaction seal is explicitly provisional. The nine-argument signature and PUBLIC revoke are consistent with the C# call.

The source contains no grant, status/hold/Cause/fact/O insertion or financial write, no new migration and no runtime registration. SECURITY DEFINER ownership, composed helper ACLs, installation, actual syntax and live locking/authorization behavior still require their separately authorized database/security verification. Offline textual inheritance checks are not a PostgreSQL parser or privilege certificate. These functions are prospective and uninstalled.

## C# evidence boundary assessment

`CaptureAsync` first requires the accepted intent to match the complete original bytes and the expected owner/current nonempty principal/deployment/writer. The boundary requires an already-open localhost:5432/tradecore_paper_test operator-configured connection, the same SERIALIZABLE NpgsqlTransaction, no ambient transaction, no multiplexing and no connection Options. It uses one fixed qualified parameterized query with original command/envelope/start/attempt/decision; no caller actor, purpose, approval flag or arbitrary SQL is accepted. Query failure/invalid projection returns no live capture.

Only after that actual query and assessment, with a second boundary check, can the private constructor produce RetentionAdminApplicationEvidence. Pure `AssessProjectionData` returns accepted A1 **candidate DATA**, never the private live type. Synthetic JSON cannot create the capability through that method. Tests checking constructor/return types supplement, rather than replace, source inspection of this construction path. Arbitrary unsafe reflection/compromised trusted-service resistance is not claimed.

Projection validation checks fixed server actor/application purpose and expected current triple, decision, full original start/attempt, T/U and Held, and the original control deadline/start/codec projections through the unchanged microsecond projection validator. Missing/provisional data is rejected. The unchanged complete original receipt verifier validates owned operation, full command/envelope, sealed before/after/result/dependency/work and digest relationships; the additional work-floor check covers the original TACT1 work. The nested observation identity equals the explicit decision identity, yielding stable canonical candidate bytes across equal reads. Actor is derived from the returned server authority, while pure projection assessment still treats a fabricated server response as DATA only.

`RequireSameBoundary` checks connection/transaction object identity and validity, exact current record, full original bytes and intent decision/original binding. It is not a lease of current authorization or P. A future writer must freshly revalidate at the relevant lock boundary. The class does not begin/commit/roll back a financial or operational transaction, stage finance, create a permit, persist O or return AppliedCommitted. Operational query budget debit is separate from unchanged original financial work/deadline/attempts.

This child is **positive-evidence capture only**. It does not compose A2 plans with existing-O safety handling. A future handler must inspect O and retain anchor invalidation before duplicate/conflict/early denial, including missing/provisional capture failure; O+U exact historical replay may proceed without new positive proof and must never restore T. Calling this positive-only method first as a universal gate would be an integration error. The assignment/report expressly retain this downstream requirement; no full observer or mutating application acceptance is granted here.

## Independent execution and inspected evidence

I independently ran the new class in Debug and Release, serially from E:/Development/TradeCore:

```text
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c CONFIG --no-restore --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false --filter FullyQualifiedName~RetentionAdminApplicationEvidenceTests --logger trx;LogFileName=focused-CONFIG.trx --results-directory <new-review-output>/focused-CONFIG
```

The logger value is one structured argument. Exact arrays/cwd/UTC/native exits, logs/TRX and494-file pre/post source-drift checks are retained. Both affected graphs built successfully through these commands, with **26 passed/0failed/0skipped, native exit0**, no source drift or observed compiler/analyzer warning. This is not a clean whole-solution build. The unopened Npgsql fixture does not open a connection; no database/integration/preflight/discovery command ran.

All new tests were inspected: the synthetic fully sealed positive projection produces detached/stable candidate DATA;21 changed identity/purpose/intent/control/prior-result/seal/work/state cases deny; malformed/missing/oversized/wrong-typed projection denies; foreign expected scope/null transaction fail before connection opening; private construction and inherited exact SQL composition are checked. Synthetic sealing and sameTransaction=false fields are representation fixtures, not authenticated production evidence. The open connection/real query/transaction/permission/expiry/revocation/prior-commit branches remain unexecuted.

| Attribution | Debug | Release |
|---|---|---|
| Independently executed current-head focused build/units |26/0/0,exit0|26/0/0,exit0|
| Inspected AUTHOR full units, not independently rerun |2248/0/0,exit0|2248/0/0,exit0|
| Independently inspected historical identity comparison |All2222 prior IDs/exactnames/outcomes preserved,+26|Same|

The exact author command UTC/exits/TRX/log/source manifests and verification.json were parsed, not inferred from summary counts. Every290-path author source manifest matches current actual source, including all287 incoming paths. Independent26 identities exactly equal the26 additions to author2248; Debug/Release maps match. Historical2222 baseline is retained A2 AUTHOR full execution previously independently inspected, not falsely described as independently executed full tests.

Author commands ran on c503 before accepted-only commits. Their exact source equality after commits establishes the same tested code; no post-commit author rerun is invented. The new independent runs occurred on current14a5722f. No completed A1/A2/OP/A0 focused review command was repeated.

Both independent configurations emitted the same two prospective SQL texts. They match the frozen author definitions under explicit LF normalization. No text was executed against PostgreSQL. Exact normalized texts and hash mapping are saved separately.

## Nonblocking finding — P3 A3-EV-01

`docs/G02_M06_A3_APP_EVIDENCE_IMPLEMENTATION.md`, Author verification and limitations, calls the frozen rendered SQL hashes “LF-normalized.” Those reported digests actually identify the raw **CRLF** files:

| Definition | Frozen raw CRLF SHA-256 | Explicit LF SHA-256 |
|---|---|---|
| Authority | `df25d7b19e053da2d9179e993d8b7da467ecfc2bc4ef2972110ba12f0a9dce7c` | `310f582c3bca6251610bbccdb3b502b5fa37b19ec34be04e83a26b00f95c230c` |
| Receipt | `8cb7486f301405b3a005ea5ff750a867ff27f1f51a976eece9f6f8d847d05ffa` | `33770a8cf5bb5e4b386092e494f7a130f60f70995d05906e2aa66bbffb810098` |

Manifest/raw hashes are correct and no definition content drift exists. This is a label/attribution issue, not a blocking code or integrity finding. A later additive report notice should distinguish raw file and normalized text identities. Do not rewrite the frozen evidence. `SQL-text-hash-attribution.json` supplies the exact mapping.

The first strict inspection exited1 comparing LF independent text to CRLF author raw bytes. The script, initial render and failure record remain preserved. A separate v2 inspection explicitly normalizes line endings and exits0; no original artifact was repaired, no application test failed, and no tests were repeated to resolve this inspection issue. This avoids silently treating different byte encodings as identical hashes.

## Complete diff, traceability and preservation

Independent audit reconstructs all13 current-HEAD tracked,15 untracked,26 incremental and15 accepted-commit patch blocks against complete actual/Git/frozen normalized text. Raw byte/EOL identity is checked separately. No existing source/test/SQL/migration/project/config file changed; only the three allowlisted A3 code/test paths were introduced. Prior six accepted A1/A2 files remain exact. Current-head and historical accepted diffs are distinct, not confused with an unreviewed delivery.

All486 incoming files are preserved:468 exact,17 additive documentation suffixes and one versioned traceability JSON. The original878 records and accepted A1 row remain unchanged semantically. A2's genuine PASS version is linked to its exact report, with the old A2 record retained in revision history. Current JSON has881 rows. The generated Markdown pins that JSON hash and independently matches all881 records/19,025 fields under its documented escaping, without implying full-phase completeness/acceptance.

All557 previous A2 package artifacts and17 prior review outputs rehash exact. The A2 report copy retains SHA-256 `c981ffe37ebdf85fab4f1d55b606fc4f43afc30388c06b8abf54c7061c179f0a` and its42 independent versus2222 inspected-author attribution. Original OP/A0/A1 findings/reports/raw evidence and the historical concatenated-patch P3 remain untouched. Current494 repository files/548 package artifacts match; all28 pending paths and zero staging are preserved. `independent-inspection-v2.json` contains exact source/diff/Git/blob/identity/SQL/field inspection results.

## Limits, next action and safe release

No database connection/query/preflight, SQL execution/install, migration, role/privilege/credential/service/financial operation, integration/discovery or app/network startup occurred. Selected offline compilation/unit execution and rendering were explicitly authorized. No source/test/docs/contract correction, original evidence rewrite, Git or scheduler mutation, other-reviewer dispatch or parallel modifier occurred. Existing/A3 guards still pin5432; the proposed isolated55435 adapter is absent. DATABASE_APPROVAL_REQUEST.md remains a non-executable prerequisite inventory, not permission for unknown composed M06 SQL or infrastructure operations. Live DB/catalog/roles/transactions and scheduler state were not certified.

This PASS does not supply protected explicit human intent, current authenticated ADMIN execution, actual prior committed receipt, state/fact/O mutation, composed safety processing, transition/new-insertion deferred obligations, operational ACK/durability, financial permit/dispatch proof, genuine charge/ACK-loss/restart/concurrency/revocation or accepted Abort disposition. Disabled Abort is not proof. M06/G02/Phase5 remain INCOMPLETE; M07–M11 remain dependency-gated.

Exact next action: primary reconciles this code-only verdict and the P3 hash-label clarification additively after reacquiring. Dependent composed application/observer/SQL/target children require their separately bounded security-reviewed assignment and exact isolated execution plan/owner authorization before DB operations. No resource/hold/Cause release, automatic retry, work/deadline renewal or runtime activation follows from this review.

**All independent operations are finished. Reviewer RELEASES the sole modifier/validator slot to primary `01a24d51-3d5c-7d30-b580-00038cfcc1aa`, who must check actual activity before reacquisition.** Repository checkpoints were left unchanged during the frozen review. Stop after the bounded A3 source review and safe release.
