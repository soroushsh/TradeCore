# G02-M03/M04 R2 — focused independent specification review — 2026-12-04

**ACCEPTED — BOUNDED G02-M03/M04 PREDECESSOR SET**

G02-DB-IR-02 is independently resolved for writer contract **revision 2**, SHA-256 **AF1D0D861B679B2505384BD554FCDDD142CBAC596BD09D98367976519541ED37**. G02-DB-IR-01's independent R1 acceptance for the installed forward migration/fourteen deferred guards remains unchanged. Both original P2 findings are now closed within the selected local/synthetic M03/M04 prerequisite scope. The historical REQUEST CHANGES reviews, counterexamples and exact earlier dispositions remain verbatim below.

This is specification acceptance plus preservation of the already independently validated database foundation. It does not claim that StageRetain, prospective companion tables/codecs, runtime grants, durable replay or any M05 financial workflow is implemented or tested. G02 remains incomplete. The parent may now continue dependency-ready M05 under the existing owner-authorized phase assignment; this reviewer does not start it.

## Eligibility and exact review scope

Reviewer `01a23df8-bd13-7ee0-a829-6779d317433c` is a same-team nonauthor; implementation/specification author remains `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`. The reviewer's actual complete FileChange history was rechecked: zero source/test/generator changes and zero changes to the normative writer contract. Prior contributions were independent review findings, counterexample probes and review/status documentation. Identifying a required correction in review did not implement the author's R2 specification. `reviewer-eligibility.json` records session path, inspected extent, contribution counts and the earlier detailed provenance. No self-acceptance, other team or subagent is involved.

The author explicitly released the shared modifier/validator slot before this focused review. All 371 entry project files remained unchanged until additive review documentation. The repository remains `main / 96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, zero staged files. New evidence is separate: `bin/G02Schema-R2-Independent-01a23df8-20261204/`. No other chat was messaged and no automation was created or changed.

Read AGENTS, current status/roadmap, R2 implementation report, the complete normative contract and exact revision-1 preservation copy, the R1 finding and retained Debug/Release command-binding counterexamples. Reviewed the nonblank-line semantic diff independently rather than relying on the author's summary. All **225** current source/artifact/specification fingerprints match. Compared every path in the preceding independently frozen **224**: only `docs/G02_RESTRICTED_WRITER_CONTRACT.md` changed; the other **223**, including all code/tests/projects/applied SQL/helpers/migrations and the R1 implementation report, remain byte-identical. Revision 1 is preserved with exact hash **43326CDA17309C530570A6FA19E73DA0EC6FD9DA8142EBC2D2C45F1A14C2C167**.

## IR-02 resolution: complete command input, row mapping and replay

The exact prospective SQL signature now explicitly includes `original_command bytea` alongside original operation and TCWE envelope (contract line 59). The new normative mapping at lines 95–115 closes the previously missing route:

| Source / carrier | Declared immutable destination / responsibility |
|---|---|
| Complete C# originalCommand | Direct canonical TLCMD1 serialization, including OperationId, ConsumeOperationId, ReleaseOperationId, original order/receipt/epoch, expected lifecycle tuple, EvaluationUtc and nullable facts |
| `original_command` | RetainOperationEvidence.OriginalCommand, exact full input bytes |
| Locked lifecycle CanonicalState | BeforeState read by the controlled routine within the caller's transaction |
| `prepared_state` | TCLS1 plan.Next; AfterState and new lifecycle CanonicalState |
| `prepared_result` | TRR1; original receipt result, success audit evidence and outbox payload |
| `continued_work` | Explicit TWRK1 FinalWork carrier, preserving all ten original PDR-W1 components/floors |
| Declared inputs plus locked before state/authority, validated after state/result/work and ordered member identities | TRW1 seal constructed by the controlled routine; no unspecified or out-of-band payload |

For new work the specification binds TLCMD1.OperationId to the SQL operation and trusted context; all three command IDs stay nonempty/distinct and distinct from admission's original operation. Original owned order/source/generation/target/epoch/profile and expected version/head/evaluation are explicitly bound to TCWE and the locked snapshot. Structural canonical/identity/output equalities are enforced by the prospective SQL decoders; accepted PDR semantic evaluation remains the approved trusted host's responsibility. The routine supplies the prior projection itself and rejects contradictory carriers. A digest, result, default or mutable state cannot reconstruct an omitted command identity.

For replay the function retrieves the original owned receipt **and** its one immutable original-command evidence member after current authorization/ownership/writer gates and **before** current business-state/CAS validation. It must compare both complete original TCWE bytes and complete original command bytes. Changing ConsumeOperationId or ReleaseOperationId conflicts even when every prepared output and TCWE match. A different prospective operation argument is ignored only for otherwise exact replay; a changed command identity is changed command bytes. Missing/contradictory original evidence is integrity/UNKNOWN, not permission to insert or reconstruct evidence after sealing.

These requirements directly address the retained counterexample: both pure preparations could produce identical state/work while the accepted evaluator required payload-conflict for the changed command. R2 transports the distinction independently of those identical outputs and explicitly requires the corresponding M05 commit/exact-replay/changed-Consume/changed-Release regression with zero additional CAS/evidence/audit/outbox writes. That regression and the SQL endpoint remain **prospective**, not reported as executed.

The new TWRK1 header plus ten Int64 components is correctly specified as **86 bytes**; nonnegative components, cumulative Units <=100000 and original floors remain. TLCMD1 has explicit header/size/canonical round-trip/trailing-byte rules plus the original profile/command/evidence limits. These are new companion carriers, not modifications to accepted TCWE/PDR codecs. The single caller-owned SERIALIZABLE transaction, no independent participant commit/connection/SaveChanges, zero financial deltas, no runtime generic DML and no automatic retry remain. The previously reviewed selected service binding, CAS/fence, lock paths and failure/hold boundaries are preserved. No remaining blocker was identified in this narrow correction.

## Verification, retained execution evidence and limitations

This R2 review ran a filesystem-only independent audit of exact fingerprints, the signature/mapping/replay clauses, the retained counterexamples and evidence hashes. `audit.py`, `audit.log` and `review-audit.json` retain the checks and relevant exact line references; `contract-semantic-diff.patch` records the meaningful text changes. The audit exited **0**. It is documentation verification, not a financial runtime test.

No build, unit/integration suite, SQL generation, migration/rehearsal, application startup or database operation was rerun for this prose-only correction. Unchanged R1 independently executed evidence remains the checkpoint: Debug/Release solution builds each exited 0 with zero warnings/errors; unit suites each **2005/0/0**; focused real PostgreSQL each **38/0/0**; complete unfiltered integration each **346 passed / 1 historical optional citext qualification failure / 5 historical skips**. Historical unit/integration identity preservation, actual installed three-migration state, full SQL generation and rollback/apply proofs remain separately attributed to R1. The optional citext branch remains **UNVERIFIED**; full integration is not all green.

Independently checked every one of the author's **401** retained evidence hashes and the original **225** author-evidence hashes against their saved manifests. All match. Entry snapshots also cover **407** preexisting evidence files including the author's six R2 files; all remain unchanged through review. No original probe, fixture, result, report or applied artifact was overwritten. Production custody/calibration/freshness/RPO/RTO decisions and historical allocation cause **99,528 > 16,384, UNRESOLVED** remain open.

## Documentation and handoff

Only this existing review report and PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md receive additive acceptance prefixes. Complete incoming bytes remain suffixes, including historical REQUEST CHANGES, R1 partial acceptance and all author checkpoints. `preservation.json` retains the exact final project/evidence/fingerprint inventory, unchanged Git checkpoint and empty staging. Source/tests, normative R2 contract/report, installed migration artifacts and every other incoming project file remain unchanged.

The bounded M03/M04 predecessor set is **independently accepted**: IR-01 remains resolved under R1; IR-02 is resolved under this exact R2 contract. Next is M05 implementation and its required prospective companion migrations/codecs/controlled writer/security/whole-write-set/replay tests, followed by its own eligible nonauthor acceptance. No later implementation, runtime grant, financial posting, recovery promotion, ledger, settlement, paper-exchange completion or G02 phase closure is implied. Existing owner-authorized local/test scope governs the parent's continuation; no new approval cycle or duplicate schedule is introduced. **Stop this review here; shared modifier/validator slot released. M05 was not started by this reviewer.**

---

Historical independent reviews and findings (preserved verbatim):

# G02-M03/M04 R1 — independent remediation review — 2026-12-04

**REQUEST CHANGES**

| Original finding | Independent R1 disposition |
|---|---|
| G02-DB-IR-01 (P2), concurrent seal membership | **RESOLVED / ACCEPTED** for the exact applied forward migration and fourteen declared guards |
| G02-DB-IR-02 (P2), incomplete selected writer specification | **REMAINS OPEN / REQUEST CHANGES** for the original-command input/binding gap identified below |

G02-M03/M04 as a prerequisite set is not accepted while IR-02 remains open. M05 was not started. The complete original REQUEST CHANGES review and both findings are preserved verbatim beneath this additive disposition. Positive acceptance of IR-01 is not self-acceptance by its author and does not accept a durable financial participant, any new runtime grant or the whole G02 phase.

Reviewer: `01a23df8-bd13-7ee0-a829-6779d317433c`; R1 author: `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`. Checkpoint: `main / 96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, zero staged files. New evidence only: `bin/G02Schema-R1-Independent-01a23df8-20261204/`.

## Eligibility, authorization and preservation

The reviewer previously authored independent review findings, probes and documentation, not the remediation implementation/specification/tests/original validation. Actual complete local contribution histories were inspected again: zero reviewer source/test/generator FileChange records; 29 author code FileChange records cumulatively. Structured action IDs, file paths, line numbers and timestamps are retained in `contribution-history.json`. The reviewed R1 source was already frozen before this assignment. All **224** author-supplied source/artifact/specification fingerprints independently match; `reviewed-source-fingerprints.json` retains the exact paths and hashes. The report's recommendations do not implement or independently accept the author's code.

The owner's existing direct PostgreSQL/test-scope and bounded-policy approvals continue to apply. The actual user directive at author-session JSONL line 1050 specifically requires build-exit verification, complete generated SQL inspection, explicit transactional behavior, rollback/recovery proof, and stopping on any failed preflight before apply. It and the original authorizations are retained in `owner-directives.json`. The separately recorded author build/rehearsal/apply exits and timestamps were inspected. Calling an author evidence file “independent-build-exit” does not turn it into nonauthor execution: this reviewer separately ran fresh independent builds after the already committed migration.

The author explicitly released the shared modifier/validator slot before this review and promised no conflicting operations. No other Codex or subagent was dispatched. All **370** entry project files remained unchanged until additive review documentation; all **336** snapshotted preexisting author/previous-review evidence files remain hash-identical. This includes all **225** original author evidence files, independently rechecked against the original review's saved manifest. No source/test/project/generator/SQL/applied migration/role/function/trigger was edited or reapplied. Authorized integration tests and two fresh original-race probes created only synthetic test fixtures; no existing financial records were rewritten or deleted. No installation, cleanup, staging, commit or production operation.

## IR-01 closure: real deferred original-transaction enforcement

Inspected the complete `G02MemberTransactionSql.Install`, migration `20261204004832_G02OriginalMemberTransaction`, its designer, the pinned standalone SQL and guarded transactional executor. The new AFTER INSERT, DEFERRABLE INITIALLY DEFERRED function obtains the exact owned operation, then requires a visible seal with `CreatingTransaction == pg_current_xact_id()`. A missing/invisible seal now rejects, rather than being interpreted as permission. A visible seal from another transaction also rejects.

Receipt/seal/effect/event/amount/outbox/financial-audit/snapshot/member/edge/bucket/observation/attribution/source-use inserts all receive the appropriate guard. Amounts derive operation from their exact owned event; dependency children derive it from their exact immutable owned snapshot. Observations correctly bind their own new operation even when referencing an older snapshot. Null-operation operational audit rows retain their explicitly separate semantics. The function has invoker authority, a fixed `pg_catalog,pg_temp` path, fully qualified persistent relations and revoked PUBLIC execution. It allocates no new financial authority or runtime grant.

The fresh independent original two-connection probe repeats the prior defect schedule against both rebuilt configurations, preserving the existing fixture code: commit a new zero-cash binding/profile; A stages receipt/seal/audit/outbox; B inserts the source-use member before A's seal is visible; commit A; then commit B. **B now fails with SQLSTATE 23514 and a subsequent transaction observes zero source-use rows.** A's original receipt remains committed. Debug transaction IDs were 7936/7937 and Release 7939/7940. `concurrent-seal-probe-Debug.json` / `concurrent-seal-probe-Release.json` and original-seal-probe logs retain exact synthetic OperationIds and results. The old unsafe committed fixtures/evidence remain intact and are not promoted to financial authority.

The twenty new regression cases were inspected and independently executed, alongside the prior eighteen focused cases. They cover source insertions before/after an uncommitted seal, valid same-transaction source-before-receipt/seal construction, uncommitted dependency parents and observations referencing an older snapshot under a new invisible seal, across all four isolation names. Fixed-snapshot absence fails closed; PostgreSQL ReadUncommitted has its ReadCommitted semantics. Independent sessions check rejected members remain absent and valid original receipts remain durable. The retained corrected pre-migration control reports 14 passed / 6 failed; final independent focused suites each pass **38/0/0**. No assertion was weakened to accept a durable late member.

## Transactional migration, full SQL and rollback evidence

The migration was already applied when this review began; it was **not rerun**. The first two applied migrations, their frozen helper SQL/artifacts, embedded catalog, EF mapping and original model snapshot retain the preceding independently reviewed hashes. Five previously reviewed supporting files changed as disclosed: DbMigrator preflight/program/readiness/older executor and the synthetic fixture's key support; their current exact values are in the 224-file manifest.

Independently regenerated the complete EF script offline, with default transaction generation and `--no-build`, into the new evidence directory. It matches the author's default-generated script **byte for byte**, SHA-256 `9A446506D4690B9BF3BB49C39E8CC41D0CAD5758430645F6B1C7D328341CB20C`. The complete inner body equals the retained no-transaction body. The standalone guarded artifact is separately pinned at **81F574EA8D3608002F96F537F2BDDAF7C707616A0CE322BF98F3009AD9DC84D9** and contains that entire generated body plus target/history/role/transaction controls.

Full inspection confirms START TRANSACTION/COMMIT, one function creation, one PUBLIC revoke, fourteen constraint-trigger creations and one history insert; no transaction-suppressed EF operation, concurrent-index build, extension installation, role/database creation or external action occurs. `G02TransactionalMigration` verifies captured full bytes before execution, requires exact prior-two-state preflight exit zero, strips only the known pinned outer delimiters and executes the captured body in one Npgsql transaction. The target/role/history checks and advisory lock run inside it. Any nonzero prerequisite or post-rollback preflight stops execution; an uncertain commit is never automatically retried or destructively rolled back.

`transaction-audit.json` independently compares both retained real rehearsals: the explicit verification-only run and mandatory apply rehearsal each executed the full DDL/history body, deliberately raised SQLSTATE 22012, explicitly rolled back, and captured a new-connection snapshot. Each before/after-rollback file is exactly equal, covering catalog/constraints/indexes/triggers/functions/schema/role/membership ACLs and all **43** table row fingerprints including history. Both before-snapshot hashes are `7D0A3CAEB61C038E706C28242447817814A9273D3F57D35EED328FC2A4ADA6F3`. Comparing the author's before/apply-after snapshots independently confirms **42 financial-table row fingerprints unchanged** and only migration-history rows changing from two to three. These are independently inspected author-executed rollback/apply proofs, not a claim that this reviewer witnessed or reran the pre-apply mutation.

Fresh read-only installed-state inspection corroborates the exact eleven public and three G02 histories, 42 tables/455 columns, seven invoker functions, 62 enabled user triggers (460 including internal triggers), all fourteen exact new table/trigger targets enabled and initially deferred, and the installed new function body matching the full generated SQL. Runtime table/column access and financial function execution remain denied. All 104 selected FK endpoints/timing and 431 selected named checks remain consistent with the exact catalog; its generator reproduces the original bytes without executing its source writer. This corroborates the successful installed remediation; it is not acceptance of an unimplemented writer or physical resource guarantees.

## IR-02 remains open — P2 — bind the complete original command to the exact SQL signature

Location: `docs/G02_RESTRICTED_WRITER_CONTRACT.md:40`, together with the required OriginalCommand column at line 55 and exact replay rule at line 83.

The new contract substantially supplies the former missing prerequisites: concrete C#/SQL signatures, service/account binding, caller-owned SERIALIZABLE transaction, provisional/result/error contracts, prospective companions, zero-delta retention template, typed authority tuples and one-row CAS, replay ordering, privilege boundaries and indirect FK/unique/trigger lock paths. Those additions are recognized. It remains incomplete at one concrete data boundary:

- The C# entry point receives `EntryLifecycleCommand originalCommand`.
- The SQL signature receives the TCWE envelope, authority tuples, `prepared_state`, `prepared_result`, `continued_work` and outcome, **but no explicitly identified complete original-command input**.
- The contract itself states that all three command operation UUIDs and expected head/version are not all fields of TCWE. It requires a TLCMD1 OriginalCommand row and a full-command comparison on replay.
- It defines TRW1 as containing command plus before/after state and authority, but does **not** bind TRW1 or TLCMD1 to a declared SQL argument. It does not specify whether `prepared_state` is TCLS1 or TRW1, or how the SQL function receives that command for persistence/comparison.

This missing mapping cannot safely be filled by reconstructing command identity from the plan's result. The independent **offline** `command-binding-probe.ps1` loads the unchanged accepted pure evaluator and fixture in each rebuilt configuration. It creates two otherwise identical valid retention commands differing only in `ConsumeOperationId`. Both prepare as Staged, with identical next lifecycle state, outcome, zero financial effects, dependency facts and work. A receipt carrying the first command yields Replay for that command, but **Rejected / payload-conflict** for the second. Thus the original command distinction matters even when TCLS1/TRR1/work outputs are identical. PDR-S1 snapshot bytes and the unchanged TCWE envelope cannot supply the changed command UUID. `command-binding-probe-Debug.json` / Release and replay logs retain the demonstration. No SQL financial writer exists or was executed; this is a specification/data-flow counterexample, not a claim of a runtime exploit.

Required narrow correction: add a canonical complete original-command argument, or explicitly define an existing input as a versioned TRW1 payload carrying it, with its exact mapping to OriginalCommand/BeforeState/AfterState/FinalWork, caller authority and envelope/result binding. Specify that exact replay compares those complete original command bytes before current business-state validation, and changed command identities conflict even when prepared state/result/work match. Do not recover omitted UUIDs from hashes, current mutable state, a newly invented default or an unspecified out-of-band write. Keep runtime generic DML denied and the caller-owned one-transaction boundary. Update the exact signature/specification/fingerprints additively and obtain nonauthor review. No further database migration is required merely to correct this **prospective specification** unless the author separately changes installed behavior.

## Independent execution and historical identities

| Independently executed family | Debug | Release |
|---|---|---|
| Whole-solution build, --no-restore | exit 0; 0 warnings/errors | same |
| Guarded DbMigrator read-only preflight | exit 0 | exit 0 |
| Complete unit project, --no-build --no-restore | **2,005 passed / 0 failed / 0 skipped**, exit 0 | same |
| Focused real PostgreSQL, FullyQualifiedName~G02 | **38 passed / 0 failed / 0 skipped**, exit 0 | same |
| Complete **unfiltered** integration project | **346 passed / 1 failed / 5 skipped**, exit 1 | same |
| Original concurrent seal scenario | 23514; zero committed late members | same |
| Offline command-binding/replay counterexample | reproduced | reproduced |

The sole integration failure is the unchanged optional citext native-I/O qualification; it remains **UNVERIFIED**. The five historical disabled ledger privilege cases retain their exact skips. No all-green integration claim is made. The 351-case applicable subset is 346 passed/0 failed/5 skipped within each full run; no separate filtered applicable-suite run is represented as executed here.

`commands.json` retains exact main argument arrays, UTC start/end times and exits. SQL generation has a separate command/exit record. Scripts/logs retain supplementary probes, catalog/transaction/identity audits. `test-identity-audit.json` / `test-identities.csv` independently preserve all **2,005** previous unit IDs/names/outcomes (including the earlier **1,996**), all **332** prior full-integration IDs/names/outcomes and exactly twenty new integration cases. All 38 focused cases occur in the full results; final R1 author and independent results match; Debug/Release identity/outcome sets match. No unexpected failure or changed skip exists. No source was changed while validation ran.

Selected exact R1 fingerprints, with full paths/all 224 values retained in the independent manifest:

| Artifact | SHA-256 |
|---|---|
| G02MemberTransactionSql.cs | `3952B511DD2E75284EF16E7833AF71117AE11EB189753BCD05994C74A2B7FBAE` |
| 20261204004832_G02OriginalMemberTransaction.cs | `65CED60C31AA07C0B99951D0A91178069023D14589230B28A1CA98967BD5F0F3` |
| G02TransactionalMigration.cs | `4B20EAD81AF5C5B3E185071EF06EBB4BF857C15CD3E94AAEB32B13FD84E82D55` |
| G02ConcurrentSealPostgresTests.cs | `08B2A65280E1E5C0C8458C4C974B86E34663B8C417D79DDE21C092BDF4E85CDC` |
| G02_RESTRICTED_WRITER_CONTRACT.md | `43326CDA17309C530570A6FA19E73DA0EC6FD9DA8142EBC2D2C45F1A14C2C167` |

## Documentation and exact next action

This review prepends only this existing review report and PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md. Complete incoming bytes remain suffixes, preserving all historical acceptance/rejection/author checkpoints. Source/tests, author specification, implementation report, artifacts and all other incoming project files remain unchanged. `preservation.json` records exact final file/evidence/hash checks, unchanged HEAD/branch and empty staging. New evidence is confined to this review's unique ignored directory plus ordinary generated build/test outputs.

IR-01 is closed for the installed R1 enforcement. IR-02 remains P2 until the exact command input/binding is pinned and independently reviewed; do not lower M03 scope or start dependent M05. No M05 participant/companion migration/runtime grant, M06 attempts/UNKNOWN controller, recovery promotion, cash ledger, settlement writer, completed paper exchange or G02 phase closure is accepted here. Owner-approved local/test policy and production-specific gates remain unchanged; allocation cause **99,528 > 16,384 remains UNRESOLVED**. The parent owns the already scheduled continuation; this review did not alter/create an automation or send a message to another chat. **Stop after this review and additive synchronization; shared modifier/validator slot released.**

---

Original independent review and findings (preserved verbatim):

# G02-M03/M04 — independent schema/database review

2026-12-04, Asia/Dubai. **REQUEST CHANGES**

Reviewer: `01a23df8-bd13-7ee0-a829-6779d317433c`. Author of this database contribution: `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`. Repository: `E:/Development/TradeCore`, `main`, HEAD `96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, zero staged files. This is a new review of the database contribution, separate from this reviewer's previously completed G02-M01-A/R1 review. G02-M02's accepted codec was not changed or reaccepted here. G02-M03/M04 acceptance is withheld; G02 remains incomplete.

New evidence: `bin/G02Schema-Independent-01a23df8-20261204/`. Original author and historical evidence were not overwritten. No source, test, project, generator, SQL artifact, applied migration, function, trigger or role was modified by this review. Two additional zero-cash synthetic schema fixtures were committed solely to reproduce the reported race, using the existing separately guarded setup identity; no existing financial records were modified or deleted. No real financial operation, production access, installation, cleanup, staging or commit occurred.

## Eligibility, authorization and sequential access

Actual contribution history was inspected using sharing-compatible read handles on the local session JSONL files, not inferred from different instance labels. The reviewer's history contains zero source/test/generator FileChange records: its prior contribution was independent R1 review evidence and documentation. The database author's history contains 23 code FileChange records for this increment, including the prerequisite migration/bootstrap changes, catalog/model, enforcement and tests. Structured paths, line numbers, timestamps, thread/turn/action IDs are retained in `contribution-history.json`. The reviewed source was already authored and validated before the present delegated review. This reviewer has not materially authored the reviewed design, implementation, tests, remediation or original validation.

The original owner's phase directive was read from attachment `b9f19c6d-b60b-48b8-a619-c95dfc4a0dce/Pasted text.txt`, corroborated through the coordinating chat's user messages. It explicitly requires an eligible existing-team nonauthor and sequential access to the shared worktree. The user's PostgreSQL and full-development-database addenda, and explicit bounded-policy approval, were independently read from that chat's actual user records, at JSONL lines 86, 121 and 158. `author-and-authorization-records.json` retains their text and provenance. Those direct owner instructions authorize local test connectivity and synthetic PostgreSQL verification, superseding historical blanket no-database restrictions for this scope. They do not authorize production operations or production guarantees. Credentials were consumed only by existing guarded configuration APIs and never displayed or copied into evidence.

The coordinating author explicitly released the writer/validator slot before this assignment and undertook no repository writes, builds, tests or DB operations during the review. No other Codex or subagent was dispatched. All 360 entry project files remained unchanged through validation and probes before documentation synchronization; final preservation evidence checks every original path again. The author evidence directory is separately hash-preserved. The review releases the slot upon completion and does not message another chat or start M05.

## G02-DB-IR-01 — P2 — concurrent source-use membership escapes the seal transaction

Location: `src/TradeCore.Infrastructure/Persistence/G02/G02SealedMembershipSql.cs:29–35`, with the affected `sealed_source_use` trigger at line 91. The same SQL is frozen in applied migration `20261203235806_G02SealedMembershipClosure` and `docs/G02_SEALED_MEMBERSHIP_CLOSURE.sql`.

`reject_late_member` checks the seal using an ordinary MVCC SELECT in the member's BEFORE INSERT trigger. If the sealing transaction has not committed, SELECT sees no seal and returns NEW. The deferred receipt FK can subsequently succeed after that other transaction commits. There is no deferred creating-transaction correspondence check on `OperationSourceUses`, so a new source-use member can become durable in another transaction after the original receipt/seal/audit/outbox transaction has finished. The server-derived stamp on the seal does not itself close this visibility gap.

Fresh deterministic reproduction against the installed target, using the unchanged existing fixture builder and guarded migrator setup connection:

1. Seed and commit a new zero-cash owned binding/profile fixture, as the existing concurrency test does.
2. Begin independent connections/transactions A and B at their existing default READ COMMITTED isolation, each using its explicitly separate privileged fixture role.
3. In A insert the otherwise-valid zero-effect receipt, seal, one success audit and one outbox; leave A uncommitted.
4. In B insert an `OperationSourceUses` row for A's same owned OperationId. B's BEFORE trigger sees no visible seal; the INSERT returns one row. Its receipt FK is deferred.
5. Commit A. Commit B. Both commits succeed.
6. Query from A's subsequent independent transaction: the source-use row is committed although its transaction ID differs from `OperationSeals.CreatingTransaction`.

| Reproduction | Debug | Release |
|---|---|---|
| Seal creating transaction | 7193 | 7196 |
| Source-use transaction | 7194 | 7197 |
| Source-use INSERT before seal visible | 1 row | 1 row |
| A seal commit | succeeds | succeeds |
| B different-transaction member commit | **succeeds; expected rejection** | **succeeds; expected rejection** |
| Subsequently committed source-use rows | 1 | 1 |

Raw script and results: `concurrent-seal-probe.ps1`, `concurrent-seal-probe-Debug.json`, `concurrent-seal-probe-Release.json` and corresponding successful logs. Synthetic OperationIds are included in those JSON files. No schema/role changes or production financial writes were used. This is a concrete database enforcement defect, not an assertion that the currently ungranted runtime can exploit a financial workflow. It contradicts the selected same-transaction seal closure and the all-effects source-use/receipt/seal atomicity contract.

The existing sequential late-outbox test passes because it starts the insert after the seal is visible. The same-key receipt race tests a different unique constraint and does not cover this schedule. Both remain useful but do not establish complete seal membership closure.

Required remediation: keep applied migrations frozen; add a reviewed forward migration that enforces original creating-transaction correspondence for every declared member, including concurrent rows inserted before seal visibility. A BEFORE-trigger lookup alone is insufficient. Supply deterministic two-connection regression cases that force this exact schedule and verify no different-transaction source-use/dependency member becomes durable. Explicitly cover all supported isolation levels and deferred insertion order. Do not repair by granting runtime generic DML, weakening the closure contract, disabling deferred membership, or claiming the existing same-key race proves this invariant. The implementation and tests must be authored and then independently reviewed under the sequential team rule.

## G02-DB-IR-02 — P2 — M03's operation-specific writer specification is still deferred

Location: `docs/G02_SCHEMA_AND_DATABASE_IMPLEMENTATION.md:47` and its whole-writer lock audit at lines 53–55.

The report explicitly places the exact caller-transaction signature, one-account binding, CAS/head/fence predicates, child membership, original-byte replay and immutable result in G02-M05. Current SQL supplies representation predicates and enforcement triggers, but no concrete selected financial writer contract. The lock discussion supplies a global rank order and says every later operation must audit its own complete read/write/FK/unique/trigger path. It does not supply that operation-specific audit or exact failure/result contract.

M03 is the executable **specification** prerequisite. The direct owner's Stage B requires controlled-write routine specifications, caller boundaries, CAS/version rules and a whole-writer lock audit. The original Stage3B.2 database-design deliverable table likewise requires operation-specific names/signatures/results/errors, authority, exact read/write/effect templates, lock discovery/CAS, replay and indirect writer paths before implementation. Merely moving those design decisions into the dependent M05 implementation would lower the accepted M03 scope. The absence of M05 runtime bodies is expected at this checkpoint; the absence of their selected prerequisite contracts is the acceptance gap.

Required remediation: finish the bounded retention-only writer specification before declaring M03 complete. Pin the operation-specific entry point(s), typed input/output/error contract, caller connection/transaction requirement and supported isolation; approved service/owned account binding; exact read/lock/write/effect/source/audit/outbox sets; expected Version/Head/Generation/Grant/Fence predicates and one-row CAS outcomes; receipt-first full-byte replay and changed-payload conflict behavior; ConfirmedFlat/zero-release retention checks; finalization/rollback/UNKNOWN classification and function ownership/search-path/EXECUTE/default-ACL requirements. Audit the actual selected FK/unique/trigger lock paths against the rank order, including the membership race above. This is a design prerequisite, not a request to implement M05 or invent production policy in this review. Unsupported later workflows may remain explicitly excluded.

## Independent validation and installed-state assessment

Read AGENTS, current status/roadmap, phase/implementation/owner-decision reports, original Stage3B.2 schema/security/routine/lock requirements, mission cards, accepted codec contract and existing exact representation/retention boundaries. Inspected the producer, embedded dictionary, EF mapping and frozen migrations/SQL, guarded migration/preflight/bootstrap code, role review, new tests and test scheduling. Independently matched all **214** author-supplied source/project/artifact fingerprints; exact values are retained in `reviewed-source-fingerprints.json` rather than inferred from the implementation report.

The read-only installed inspection used only the existing dedicated migrator configuration and independently checked actual database/session/effective role, non-elevation and server-enforced `transaction_read_only=on`. Target: **localhost:5432 / tradecore_paper_test / PostgreSQL 18.7**. `installed-catalog.json` retains constraints, indexes, trigger definitions/enabled states, function definitions/settings, effective runtime table/column access and both migration histories. No administrative bootstrap/migration command was executed by this review.

Independent catalog reconstruction executed only the deterministic dictionary-construction portion of the unchanged generator in memory; its writer was not executed. The separately written evidence copy matches the existing catalog bytes exactly, including its Windows newlines. `catalog-audit.json` verifies 42 tables / 455 columns, all **104** FK endpoints and deferral timing against live catalog definitions, the presence of all **431** selected named CHECK constraints and all catalog PK/unique/access-index names, and **27** enabled immutable-table statement triggers. The installed inventory has 1,049 catalog constraints including not-null and relational constraints, 129 indexes, 48 enabled user triggers and six invoker functions with fixed `pg_catalog,pg_temp` search paths. Runtime app/runner have no effective financial table or column access; no financial function execution is granted. There are eleven public EF history entries and both exact G02 migration identities. These are positive foundation results; enabled triggers do not prove their semantics correct.

The unchanged historical model/installed-column test verifies the 46 original decimal mappings. The read-only exact provider and financial algorithms remain unchanged. Generic SaveChanges remains refused, and the two G02 Down paths refuse destructive rollback. Exact financial NUMERIC components are finite/integral and representation-bounded without rounding typmods; canonical bytea preserves NUL and normalization distinctions. Original profile-specific admission/resource validation and inner financial semantics still require the accepted evaluator and selected writer contract, not a hash or structural row alone.

| Independently executed command family | Debug | Release |
|---|---|---|
| `dotnet build TradeCore.sln -c CONFIG --no-restore` | exit 0; 0 warnings/errors | exit 0; 0 warnings/errors |
| `dotnet run --project src/TradeCore.DbMigrator -c CONFIG --no-build --no-restore -- preflight` | exit 0, restricted readiness true | exit 0, restricted readiness true |
| `dotnet test tests/TradeCore.UnitTests -c CONFIG --no-build --no-restore` | **2,005 passed / 0 failed / 0 skipped**, exit 0 | same, exit 0 |
| Complete **unfiltered** integration project, same flags | **326 passed / 1 failed / 5 skipped**, exit 1 | same, exit 1 |
| Integration project with `--filter FullyQualifiedName~G02` | **18 passed / 0 failed / 0 skipped**, exit 0 | same, exit 0 |
| Concurrent seal probe | confirmed IR-01 | confirmed IR-01 |

All tests use separate configuration-specific TRX/log files in this review's evidence directory. `validate.ps1` and `commands.json` retain the main command argument arrays, UTC start/end times and exits. Supplementary scripts/logs record focused tests, probes, read-only catalog inspection and audits. No filtered integration run is presented as an unfiltered pass. The 331-case applicable subset has 326 passing cases and five historical skips within each full run; a separate filtered applicable-suite run was **not** performed in this review.

The sole integration failure is the existing optional `ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport`: installed public.citext does not meet its required native-I/O signatures. The assertion, type and extension were not modified; this conditional branch remains **UNVERIFIED**. Five existing disabled ledger privilege scenarios remain skipped with their exact identities. This optional failure is separate from IR-01 and is not concealed or used to manufacture a schema acceptance. The initial prior-author process-wide activity contamination does not recur in these final independent runs; explicit multi-session concurrency still executes despite collection isolation.

`test-identity-audit.json` / `test-identities.csv` independently compare stable TRX IDs, case-sensitive display names and outcomes. Every **1,996** historical codec-checkpoint unit case is preserved per configuration, exactly nine unit cases were added, all 2,005 match final author results, all 332 full integration IDs/names/outcomes match final author results, every focused PostgreSQL case is included, and Debug/Release identity/outcome sets match. No unexpected failure or changed skip was observed.

The probe's first two host attempts failed before opening a database because PowerShell did not load ASP.NET shared-framework configuration assemblies; retained logs document the harness limitation. The final script loads the already-installed shared-framework dependencies and succeeds. The first independent generator comparison failed because the evidence harness initially assumed LF instead of the generator's Windows newline translation; the corrected harness reconstructs exact original CRLF bytes without editing the generator or catalog. These harness diagnostics remain separate from product tests and successful reproduction.

## Reviewed fingerprints and scope limits

| Artifact | Independently matched SHA-256 |
|---|---|
| G02SchemaCatalog.json | `3C05761B9CB6BDC29E258B0AA12757AE3D3A301ACDF9459732796EA46B640D15` |
| G02FinancialDbContext.cs | `8A449D8C89DBA78F1865C8EAA8EEEE33E0EDD8D63B8E2BDEC991DA02C8950FD5` |
| G02FoundationSql.cs | `FD542E56D62382B55E2C3EE76258A3C3237360D165F7592272DFC23CA76BE991` |
| G02SealedMembershipSql.cs | `B290E34121D65B9DBEBB508BDB7AC0E092AEAEB604EB60CC543F41F064FF04B0` |
| G02SchemaReadiness.cs | `B544B58DAE6344856F19B9C51630E3FD07C4E481F37E5B3FE46CC7B60828F66F` |
| G02_FINANCIAL_FOUNDATION.sql | `BEAF1253E8C5DE65877B4D816F5FF54CE441C20CD5AA634EBB7EDBA301477BEB` |
| G02_SEALED_MEMBERSHIP_CLOSURE.sql | `1653705FB7504705C7939AEFEBBAB1F22C83DA8DF17E5CFBC7450EB391CA3B3B` |
| G02SchemaFixture.cs | `9BE3336E8ED91F846CC6C2D28270579908180198060EB460EB9678920F150C47` |
| G02SealedMembershipPostgresTests.cs | `FA3B864CC0C8BDB1A35E470B5F6F24F12A505FE3214CD3FBD769F9C1A08D9C39` |

Full repository-relative paths and all 214 exact hashes, including migrations/designers/snapshot, preflight/admin code and project files, are in the independently checked manifest. The six financial recovery helper fingerprints and codec fingerprints remain unchanged. Readiness reports current structural/role checks; it does not certify complete function semantics, authenticate original financial evidence, prove physical capacity, or substitute for M03's operation-specific specification.

This review recognizes actual installed schema/ACL/representation progress without accepting an incomplete predecessor or granting M05–M11 acceptance. No durable financial participant, original-attempt/UNKNOWN controller, recovery promotion, exact cash ledger, settlement writer or completed paper exchange is implemented/accepted by these fixtures. No production trust/custody/freshness/RPO/RTO guarantee is established. The owner-approved bounded hold/no-auto-retry policy is preserved. Historical allocation cause **99,528 > 16,384 remains UNRESOLVED**.

## Documentation, preservation and next step

Created this report and separate ignored evidence; prepended only PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md with the review disposition. Complete incoming document bytes, historical acceptances and the author's progress/evidence remain intact. `entry-files.json`, `entry-author-evidence.json`, `pre-document-preservation.json` and `preservation.json` provide the exact inventory and final checks. Source/tests/configuration/applied artifacts remain unchanged. No branch switch, reset, stash, deletion, staging or commit.

Next: the implementation author must address IR-01 with a new additive migration and deterministic regressions, and finish the selected M03 routine/lock/CAS specification for IR-02. Preserve current applied artifacts and failed evidence. An eligible nonauthor then reviews the exact remediation before M03/M04 acceptance and dependent M05 work. The optional citext branch remains separately unverified. **Stop this review here; writer/validator slot released. No M05 or later mission was started by this reviewer.**
