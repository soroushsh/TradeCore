# G02-M06-A0-R1 — revised local ADMIN decision/application contract

Status: **AUTHOR DOCUMENTATION REVISION — PENDING INDEPENDENT REVIEW.** Written 7 December 2026 by commissioner `01a24c6a-f6bc-7111-9b45-9cd4d8a4adfc`. Nothing in this document implements, enables or accepts operator application. OP-IR-01 R1 remains independently PASS within its original codec scope. M06/G02 remain INCOMPLETE; Phase 5 independent acceptance remains PENDING.

## 1. Baseline, precedence and traceability

The original `docs/G02_M06_ADMIN_DECISION_BOUNDARY_CONTRACT.md` remains byte-for-byte unchanged, SHA-256 `33185f410541a206023854b0d2b9c674713455e29b66ff1d060d7ac9c2c73967`. Its original pending-review label is historical. The actual disposition is REQUEST CHANGES in reviewer `01a23df8-bd13-7ee0-a829-6779d317433c`'s complete `M06_A0_INDEPENDENT_REVIEW.md`, SHA-256 `d6922fc1928eb1de86c2def01792383f8573ec6e72e52c04e49f6e0052574a1c`, under `C:/Users/Tarahan/Documents/Codex/2026-12-06/tradecore-independent-engineering-acceptance-readiness-audit/outputs/m06-a0-independent-review-01a23df8/`. The original 468-path commission freeze, review, raw outputs and release are preserved.

This separate revision replaces the original draft's ambiguous duplicate-result, slot10, inverse-state and audit-mapping proposals for the selected future boundary only. It also narrows application to Committed. Unchanged invariants, required authentic ADMIN boundary, exact original ownership/command/envelope/work/permit bindings, account hold preservation and isolated-database gates remain mandatory. Existing implementation remains authoritative evidence of what is implemented; this proposal is not evidence that these future predicates exist.

| Original finding | Required correction | R1 normative sections | Future evidence rows |
|---|---|---|---|
| P2 A0-01 | Distinguish original application from current disposition; irreversible invalidation; saturated-history and completion predicates | 4–8 | R1-01–R1-09 |
| P2 A0-02 | Exact immutable carrier for purpose and original result; closed semantics, bounds, uniqueness and atomicity | 3, 5, 9 | R1-10–R1-13 |
| Dependent rollback question | Select an implementable boundary or leave Abort disabled | 2 | R1-14 |
| Narrower next child | Freeze data/authority boundaries and exact proposed files | 11 | R1-15 |

## 2. Selected local boundary and explicit exclusions

The approved local trusted-service policy in `docs/G02_OWNER_DECISION_PACKAGE.md` (approved bounded local/synthetic policy and remaining owner-only selections) and `docs/G02_M06_ATTEMPT_CONTRACT.md` (Required durable and host boundaries, especially 5–7) supports a trusted unregistered administrative host, separately authenticated operator connection, current owned ADMIN permission and explicit scoped intent. It supplies no production biological-person identity proof or resistance to a compromised trusted credential. No additional human/session companion is selected for this local revision. The host must still obtain explicit intent through its protected administrative invocation; fixture identity, an inspection call, shared GUID, client actor or Boolean approval cannot substitute for it.

**Committed-only application is selected. Aborted operator application is disabled throughout this revision and its proposed child.** Existing TAOD1 can encode Aborted data, and existing ordinary original whole-rollback handling is not removed; neither enables the new operator path. A future host/helper must reject Aborted operator intent before mutation. No SQL parameter, persisted TAOB1/TAOD1, absence, timeout, cancellation, replay rollback or restart reconstructs live WholeRollback provenance. Selecting and independently reviewing a genuine live-capability bridge or stronger witness is separate future work. This deliberately leaves an M06 dependency open rather than inventing proof.

For prospective Committed application, a fresh separately authenticated current operator inspection must use `RetentionAttemptReceiptReader.ReadForOperatorAsync` and the unchanged original receipt verifier. Require a genuinely prior original sealed receipt, complete owned canonical command/envelope/result/dependency/work validation and exact original TACT1 binding. Missing, Provisional, conflicting original evidence or inability to complete current checks cannot authorize application. Already persisted byte records alone cannot issue authority. Current operator authority, ownership, enabled binding, permission expiry/revocation, deployment/writer/generation and user/global/account/recovery conditions must be checked at the relevant lock boundary, including the permitted held-account inspection boundary. Inspection purpose is not application purpose.

No endpoint/worker/Program registration, host startup, DefaultConnection financial use, resumption, Held/Cause clearing, recovery promotion, financial writer, permit creation, retry, deadline/work renewal, migration or database execution is authorized by A0-R1. A separately reviewed exact isolated database/identity/privilege plan and explicit owner approval remain prerequisites to all database verification, including rollback-only fixtures. A second database sharing the same cluster roles does not itself isolate privileges.

## 3. Closed vocabulary and stored carriers

All terms below refer to the same exact owned user/account/venue, original operation and sole attempt token from TACT1, `AttemptNumber=1`, unchanged original control metadata and `ChargedAttempts=1`.

- `D` is the canonical TAOD1 data for one explicit decision: stable nonempty decision ID, exact server-derived actor login, target Committed, original start hash and complete canonical VerifiedReceipt TAOB1. Its nested receipt result must match fresh positive original verification. Decode is data validation only.
- `O` means a persisted immutable `OperationAttemptFacts` row for this scope, attempt1, ordinal10, kind8, canonical `D`. At most one O exists for an original attempt; no rejected request, inspection, duplicate or invalidation creates one.
- `T` is control status Committed (2). `U` is UNKNOWN (4). Original Charged (1) and Aborted (3) retain their pre-operator meanings and cannot receive O in this selection.
- `AppliedCommitted` is the immutable **original application result**, implied exclusively by a successfully committed O under the closed protocol in section 5. It is not inferred from a TAOD1 target or current mutable status alone.
- `CurrentDisposition` is `CommittedHeld` when O exists and current status is T with currently valid original anchors, or `UnknownHeld` when O exists and current status is U. The latter is the persistent, irreversible invalidation state of this sole decision. A malformed or unvalidated fact is not classified as O.

There is no new persisted flag, second operator slot, frontier, audit companion or TAOD1 field. The protocol is a proposed interpretation of previously CLOSED ordinal10/kind8 in this selected namespace. `ObservedUtc` is server-generated audit time; neither wall-clock ordering nor ordinal10's numerical position proves chronology.

## 4. A0-01 — state transitions and duplicate results

All mutating decisions serialize under the current owned authority/account/control boundary. The future application must use a separate operational SERIALIZABLE transaction, account before control, with complete authority/evidence lock order reviewed before SQL implementation. It does not own or commit the original financial transaction. Failure to acquire/revalidate authority denies the request without treating caller data as an invalidation event.

| Persisted entry state | Event after current authorization and locked evidence checks | Permitted committed exit | Stored changes and response |
|---|---|---|---|
| No O, U, Held, valid original history | First valid explicit Committed D; fresh prior receipt; no unresolved positive original contradiction | O + T + Held | Exactly one O and U→T in the same operational commit; historical result AppliedCommitted; new application |
| No O, U | Invalid/missing/provisional proof, wrong purpose/actor/scope, Aborted intent, or incomplete history | No application | No O or success audit; preserve U/Held and original bytes; deny/defer as appropriate |
| No O, Charged or ordinary terminal | Any operator D | Same pre-existing state | Deny as not an UNKNOWN resolution; no O and no synthetic historical application result |
| O + T | Identical canonical D, current anchors still valid | O + T + Held | No new fact or status write; return original AppliedCommitted AND current CommittedHeld, replay=true |
| O + T | Genuine current contradiction or new trusted uncertainty, including on an otherwise identical replay | O + U + Held | Irreversible invalidation; retain AppliedCommitted as history, return current UnknownHeld; no application replay |
| O + U | Identical D, even if the original receipt is now valid again | O + U + Held | Return historical AppliedCommitted AND current UnknownHeld, replay=true, transitionEligible=false; never U→T |
| O + T or U | Different D ID, changed bytes under same ID, changed target, actor or original scope | No replacement/application | Conflict; O remains immutable. Any independently detected current contradiction is handled first by the authorized safety path and must not be rolled back merely to throw a content-conflict error |
| O present | Any attempt to restore T from U through any helper, direct UPDATE, replay, decoding or restart | Forbidden | Fail the attempted restoration; no second decision slot or new permit |

The response must separate `HistoricalApplicationResult`, `CurrentDisposition`, `Replay` and `TransitionEligible`. Example: `(AppliedCommitted, UnknownHeld, true, false)` is an invalidated historical success, not present resolution. Responses are provisional until operational commit is acknowledged. Lost acknowledgement means outcome unknown to that caller; only a subsequent explicitly authorized inspection/replay of the same original identity may discover the persisted result. No automatic decision or financial retry is introduced. If no O committed, do not report AppliedCommitted.

Decision identity uniqueness is local to the complete owned original operation/attempt; every request also binds the canonical original scope and bytes. A duplicate application requires exact canonical D equality, including the original actor login, plus fresh current authorization. A different currently authorized principal does not replace the original actor in D or silently acquire its identity. Cross-scope requests never read or mutate foreign records; any separately authorized historical inspection must keep original and current actor meanings distinct.

## 5. Atomic first application and irreversible invalidation

The selected design uses an immutable O plus monotonic control transitions; it does not rely on a caller assertion that this is a first application. Future SQL/privileges must implement and independently prove all the following together:

1. The dedicated ADMIN application boundary takes the account/control/evidence locks and revalidates current authority. Read the locked pre-state: U, Held and **no O**. Check exact original history, D, purpose and prior positive original receipt. Original positive observations that contradict the proposed receipt or a genuine original WholeRollback prevent first application; historic missing/provisional/uncertainty/capacity records alone are not new positive evidence.
2. While O is still absent, perform the narrow U→T transition. The immediate control guard must reject U→T whenever O already exists. It must not be relaxed to “matching O exists.” The actual U→T transition must also queue a deferred transition-specific obligation requiring a matching committed O and T/Held/positive original anchors at transaction end. Without this obligation, a generic no-O terminal completion rule could wrongly permit a standalone U→T update using an ordinary receipt witness. Then insert the one matching O in the same transaction. An immediate insertion guard requires the matching T state and controlled authenticated application boundary. A separately enforced deferred **new-O insertion** predicate requires that this transaction finally commits T, Held, O and valid matching prior original anchors together. A failed insert, audit or either final obligation rolls back the entire application. Deferred OLD/NEW transition and insertion events are transaction-local integrity checks, not caller flags, durable virtual-XID authority or new persisted carriers.
3. This ordering deliberately distinguishes first application from replay: after O is inserted, no U→T transition is allowed, even in the same transaction. A transaction that inserts O and then invalidates to U before its first commit fails the new-O deferred predicate; it cannot persist O as a successful application. The original U/Held remains after rollback. This is separate from later transactions invalidating an already committed O.
4. No ordinary public/runtime/recovery path receives the new U→T exception or insertion privilege. All other transition helpers retain U stickiness; direct table/column writes, inherited ADMIN/runtime/recovery/owner/migrator escalations and spoofable session GUC overrides are denied. Exact function/trigger/privilege composition must be reviewed before database execution; these requirements are not supplied SQL or deployed guarantees.
5. In a later authorized observation, replay or inspection transaction, genuine contradictory original evidence or inability to establish a previously applied terminal claim sets T→U and ensures Held atomically. If9 is absent, insert the first bounded contradiction safety9 using the existing canonical safety grammar when a canonical observation is available; if9 is occupied, do not change it. If10 is present, invalidation never depends on allocating another ordinary slot or audit record. Never return an unauthenticated caller's changed bytes as accepted evidence.
6. Once committed as O+U, every path can only leave it O+U. Positive evidence returning later does not restore eligibility. Original O remains historical AppliedCommitted. Original hold Cause and all financial/protective resources, work, starts, deadlines, heads and identities remain unchanged. No account release or permit follows either application or invalidation.

An existing safety9 may predate O; after O+U it cannot be used to date the later invalidation. The persisted state is nevertheless unambiguous because a first O can commit only with T, and an existing O prevents every subsequent U→T. At saturation, this design records irreversible invalidation in the existing control U, not a second immutable cause payload. It does not claim a complete immutable log of every subsequent contradiction or a new invalidation witness. Such an additional audit requirement would need its own reviewed bounded carrier. The original application audit remains immutable.

## 6. Observation handling after O, including saturation

Before a duplicate or safety9 early return, the future observer must inspect O and revalidate the currently claimed terminal anchors. Ordinary max ordinal must be calculated within1..8, never as max over9/10. After O exists, the ordinary prefix is frozen at its existing length; this avoids consuming capacity or inventing chronological significance for facts appended below10.

| Authorized event with O present | Required behavior with9 empty or occupied; any k≤8 |
|---|---|
| Exact old observation ID and bytes, no current contradiction | No append; return historical observation and separate current disposition. Old uncertainty already superseded by D does not by itself invalidate D again |
| Exact old observation, but current anchors contradict T | Commit T→U/Held before returning; do not allow duplicate handling to hide the contradiction |
| Same old observation ID, changed bytes | Reject the conflicting observation. If a separate current contradiction has already been established, commit the safety result and report the conflict without throwing away that invalidation |
| New genuine matching VerifiedReceipt, current anchors valid | No append and no budget refund. Report `notStoredAfterDecision` and current disposition; do not claim that a new immutable observation was recorded |
| New trusted uncertainty or genuine contradictory positive evidence | T→U/Held, or remain U/Held; optional first safety9 only if empty and representable, no ordinary append, no change to9/10 if occupied |
| Malformed/unowned/untrusted byte input | Reject without elevating it to proof or a recorded observation; current authorized server-side contradictions are separate |
| Any event while O+U, including a fresh matching receipt | Remain U/Held; no new application, ordinary append, refund, retry, deadline extension or dispatch permission |

At `k=8, safety9 present, O present`, all11 permitted facts are occupied. Invalidation updates only current control status (and ensures the existing hold); no append, overwrite, deletion, replacement of9/10 or increase to the bound is required. Repeated invalidation is an idempotent safety result. A new matching observation is explicitly not persisted. This is a bounded stop rule, not evidence that all observations have been retained.

Before O, retain the original ordinary/safety protocol, including stable observation IDs and no blind financial retry. The future composed observer must not retain its current safety9 early-return or max-all-facts behavior for post-O processing. Changing that composition is downstream reviewed implementation work, not an edit made here.

## 7. Forward/inverse completion truth table

Shape predicate `H`: one immutable canonical start0; dense ordinary prefix1..k (0≤k≤8), each existing canonical owned TAOB1; optional single canonical safety9; optional single canonical O at10. No other ordinals/kinds, duplicate keys/observation IDs, ownership/attempt mismatches, updated/deleted/truncated facts or changed original metadata are permitted. With O, `1≤k≤8`, because the selected path resolves an UNKNOWN history containing an ordinary observation. Reserved gaps are not ordinary gaps. Counts are `1+k+s+d`, where s,d are0 or1; Evidence sum is bounded as in section9. Safety9 semantics and pre-O history still require the existing original checks; a shape-valid record alone does not establish a genuine outcome.

`P` means fresh current positive original committed evidence matching the exact original command/envelope/work, prior seal/result and the relevant immutable ordinary VerifiedReceipt (without O) or complete nested VerifiedReceipt in O (with O), using the unchanged pure verifier plus the relevant live boundary. A missing/provisional/contradictory original is not P. The nested proof in O is a new explicit alternative to the existing guard's ordinary-only terminal witness; it is not permission to accept any target field or decoded data as P.

| Final fact/control state | Completion rule and inverse implication |
|---|---|
| No O, Charged | Existing original charge/completion rules continue; no new operator exception. A start-only history does not prove a terminal outcome |
| No O, Committed | Existing original terminal witness and prior-receipt checks remain mandatory; uncertainty/contradiction/exhaustion requiring UNKNOWN cannot be bypassed by setting status. No operator success is inferred |
| No O, Aborted | Existing genuine original whole-rollback and no-original-financial-evidence prerequisites remain; operator Abort is unavailable |
| No O, UNKNOWN | H, immutable observation/safety support and Held required; original U remains sticky except the one first-application protocol in section5. Ordinary uncertainty or safety cannot justify a cleared hold |
| New O inserted in this transaction, Committed | H, exact canonical D, current ADMIN application checks, P, Held and atomic first U→T/O insertion required. Historical uncertain/safety facts can be superseded only by this first validated application |
| New O inserted in this transaction, UNKNOWN/Charged/Aborted or unheld | Reject the whole application transaction, even if the final pair would look like a later invalidation |
| Previously committed O, Committed | H, P, Held and unchanged O required. Old uncertain/safety facts do not override the successfully applied decision merely by existing. New genuine uncertainty/contradiction must invalidate; no new observation is appended |
| Previously committed O, UNKNOWN | H, Held, unchanged O required. P may now be true or false; it never restores T. This state is the irreversible current disposition, not a failed/removed historical application |
| O + Charged/Aborted, malformed O, wrong target, missing start, gapped ordinary prefix, extra fact, bound exceeded, unheld O/U | Reject completion; no state-label shortcut supplies missing evidence or authority |

The forward transition checks and these inverse/final predicates are both required. A deferred checker that merely sees O+T cannot authorize a forbidden U→T replay; an immediate checker alone cannot permit a first transition with no matching committed O. Every actual U→T event carries its own deferred O obligation, even when a standalone no-O terminal history would otherwise satisfy the ordinary receipt predicate. A distinct new-O insertion completion check prevents same-transaction success/invalidation ambiguity. Future review must inspect every insertion/status/observer/privilege path, not only an application helper.

## 8. Required schedules for future verification — PLANNED, NOT RUN

1. **Reviewer counterexample:** valid U history with safety9 already present → apply D/O+T → later genuine contradiction → O+U → identical D. Last response must contain historical AppliedCommitted and current UnknownHeld, never restore T, append or replace a fact, or create a permit.
2. **Full history:** start0, eight ordinary facts, safety9 → first D at10 → contradiction with all11 facts occupied → duplicate D → fresh matching receipt. Count and bytes remain unchanged; current disposition remains U/Held after the contradiction;9/10 remain exact.
3. **No safety9:** first D/O+T with shorter ordinary prefix → new matching receipt (explicitly not stored) → new trusted uncertainty. No ordinary append. Insert first bounded safety9 only when its required canonical form exists; otherwise persist U/Held using the already immutable O and ordinary history. Never create an invented observation ID or safety payload to fill space.
4. **Conflict plus safety:** changed bytes for an existing observation/decision while current independent receipt checks establish a contradiction. Commit U/Held and return separate safety/conflict semantics; do not undo invalidation merely to throw. Without independently established contradiction, reject the changed bytes without mutation.
5. **Application race/replay:** two exact D calls serialize; only the first absent-O/U transition inserts O. Changed D conflicts. After O+U, neither the original nor a different D can resolve again. Same-ID cross-scope or different actor never rebinds the record.
6. **Atomicity:** first status update, O insert and final completion succeed together or roll back together. Force failure between them, failed deferred predicate, same-transaction invalidation and lost operational ACK; no false AppliedCommitted escapes. No automatic financial re-execution follows.
7. **Inverse/direct paths:** try U→T with O already present, terminal-only update without new O, new O ending U, unheld O/U, wrong target/purpose and stale/revoked current permission; all prohibited combinations fail without original record alteration. Test every ordinary/runtime/admin observer and insertion route.

These are author-specified future acceptance cases, not tests authored, executed or independently verified in A0-R1.

## 9. A0-02 — immutable audit mapping, fixed semantics and bounds

Selected purpose is exactly `g02.retention.operator-application.v1` (ASCII). It denotes this dedicated Committed-only successful application contract. Existing `g02.retention.operator-inspection.v1` remains inspection-only and is unchanged. The future authenticated application boundary must derive/validate its application purpose from its closed server-side operation, not accept a client purpose or reuse the inspection projection as application authorization.

| Mandatory audit field | Immutable storage/meaning in this selection |
|---|---|
| Owned user/account/venue, original operation and attempt | O's existing owned row key, AttemptNumber1/AttemptToken and identical TAOD1 owned IDs; bind to original start0 and unchanged OperationControls identity |
| Original start/command/envelope | TAOD1 original-start SHA-256 plus complete retained immutable TACT1 start0; verify exact original command/envelope, not hash equality alone |
| Decision ID | TAOD1 DecisionId; scoped equality and one O per original attempt; changed content conflicts |
| Original actor database login | TAOD1 ActorDatabaseLogin, exact strict UTF-8 bytes derived from authenticated live operator session; never replaced on replay or accepted from client assertion |
| Target | TAOD1 target Committed; request intent alone supplies neither result nor permission |
| Complete positive original evidence | Canonical nested TAOB1 VerifiedReceipt plus its complete original result, bound to start0 and freshly verified prior receipt/seal/evidence |
| Authority purpose | **Fixed immutable semantics** of the successfully committed selected-namespace ordinal10/kind8 TAOD1 fact under this v1 contract: `g02.retention.operator-application.v1`. No extra encoded field and no derivation from mutable status or inspection-purpose response |
| Original application result | **Fixed immutable semantics** of the same successfully committed O: `AppliedCommitted`. Only successful first atomic U→T transactions may create O; rejected, inspection, replay, rollback, later invalidation and Abort requests never create success facts |
| Recorded time | Existing O.ObservedUtc generated by the server during the application transaction; informational audit time, not ordering/authorization proof |
| Current disposition | Existing mutable control Status interpreted with O as in sections3–7; returned separately and explicitly excluded from the immutable original result |

The purpose/result mapping is unambiguous only because ordinal10/kind8 was closed before this protocol, the selected namespace/contract version and allowed target are fixed, all insertions are controlled and success-only, and the new-O deferred predicate forces a successful Committed first commit. A standalone decoded TAOD1, existing target2, arbitrary kind8 insert or caller-declared result does not satisfy this definition. SQL implementation must enforce this closed interpretation and prevent conflicting reuse of the same slot semantics. A future different purpose, result type, rejection audit or human/session companion requires a separately versioned and reviewed bounded contract; it cannot silently reinterpret existing O records.

All mappings bind to one immutable O and retained original history. No additional carrier or payload is proposed. Unconditional purpose/result do not consume unaccounted external bytes. Original TAOD1 grammar, actor strict UTF-8/NUL/surrogate/multibyte rules and exact non-normalized canonical bytes remain unchanged, as do the accepted allocation correction and authority/reader fingerprints in the current repository.

Representation ceilings: start0≤147,456 Evidence bytes; ordinary≤8×65,536; safety9≤86; O≤146 fixed TAOD1 bytes +63 actor bytes +65,536 original observation bytes =65,745. Without O, at most10 facts/671,830 bytes; with O, at most11 facts/**737,575 aggregate OperationAttemptFacts.Evidence bytes**. Reserved gaps use `1+k+s+d`, not `maxOrdinal+1`. No extra ordinary facts are allocated after O. These are engineering representation ceilings, not calibrated capacity, physical row/index/WAL/audit/memory bounds or guaranteed realizable maxima for every target. No new companion, unlimited audit string, freeform reason, data copy or collection is allowed under these bounds. Original financial work and all ten components remain charged; operational verification work is separate and not free.

## 10. A0-R1 review acceptance criteria and evidence matrix

The original A0 card's criterion11 remains: an eligible nonauthor must identify no unresolved blocking contract/security finding for the selected implementable boundary, confirm data/authority/proof prerequisites and issue an explicit bounded disposition. R1 adds the following finding-specific review obligations. PASS means contract review only; future execution evidence below remains missing.

| Row | Independent documentation review must establish | Future implementation/execution prerequisite |
|---|---|---|
| R1-01 | First absent-O/U application differs durably from replay | Locked helper/guard/privilege implementation and atomicity evidence |
| R1-02 | O+U is irreversible across every path | Post-invalidation duplicate and direct-update denial evidence |
| R1-03 | Historical result is separate from current disposition | Exact response/ACK-loss/restart identity tests |
| R1-04 | Safety9-first reviewer schedule cannot reapply D | Explicit schedule1, with before/after fingerprints |
| R1-05 | Saturated11-fact history needs no extra slot | Schedule2; aggregate/count/9/10 equality |
| R1-06 | New/duplicate/conflicting observation semantics and nonstorage are explicit | Schedule3/4, all observer early-return and ordinal paths |
| R1-07 | Forward, inverse and new-insertion final predicates agree | Complete composed SQL/direct-path/hold denial review and evidence |
| R1-08 | New O cannot first commit in U | Same-transaction invalidate/final-predicate rollback evidence |
| R1-09 | No retry, permit, hold/resource/work/deadline release | Original fingerprints, concurrency, dispatch/charge/ACK/restart evidence |
| R1-10 | Exact purpose and success-result mapping is immutable and closed | Server-side application purpose, no uncontrolled insert, success-only O |
| R1-11 | No TAOD1 extension or inspection-purpose substitution | Canonical-byte/authority/data denial checks; accepted codec regression retained |
| R1-12 | One audit fact and state commit atomically | Failure between update/insert/commit; no rejected-success audit |
| R1-13 | Count/Evidence bound and no companion are exact | Future composed boundary and saturated-history verification |
| R1-14 | Operator Abort is excluded, not falsely proven | Explicit disabled-path denial; later proof selection is still open |
| R1-15 | Next child is data-only, unregistered and separately bounded | Independent A0-R1 PASS then exact owner-authorized child assignment |

A0-R1 performs no build, test, SQL generation/execution, database connection, preflight or migration. The existing independent OP results are retained historical codec evidence, not application tests. All future database evidence remains WITHHELD under `docs/POSTGRESQL_TEST_APPROVAL_REPORT.md`. Full M06 still needs original mission and current assignment Part3 evidence, independent acceptance and an eventual implementable Abort disposition; G02/Phase5 require their full downstream acceptance.

## 11. Proposed next bounded child card — NOT AUTHORIZED FOR EXECUTION HERE

1. **Mission ID:** G02-M06-A1-DATA (proposal only; does not open slot10).
2. **Objective:** Offline canonical explicit Committed-intent and audit-data assessment, whose output is labelled data pending live authorization/application.
3. **Exact requirements:** TC-EX-G02-M06; TC-MR-L05/L06, M04/M05, Q05/Q07; DB10, OPS01/03, SEC02/07/08/11; current owner assignment Part3A/C; R1-03/10/11/13/14/15. This child cannot satisfy every row or full M06.
4. **Reuse:** Original TACT1/TAOB1/TAOD1 codecs, unchanged pure original receipt verifier, owned identity and original work structures. Reuse accepted bounds; do not create an alternate codec/approval/permit.
5. **Exact proposed implementation files:** new `src/TradeCore.Infrastructure/Persistence/G02/RetentionAdminCommittedIntentData.cs`; new `src/TradeCore.Infrastructure/Persistence/G02/RetentionAdminCommittedAuditAssessment.cs`; new `tests/TradeCore.UnitTests/RetentionAdminCommittedIntentDataTests.cs`; additive child report/coverage/checkpoints. Freeze these paths and their absence/current state at assignment before editing. Existing source/SQL/reader/authority/guard/repository/migration files remain outside this child.
6. **Dependencies:** Explicit eligible A0-R1-only PASS; reacquired sole slot; a separate bounded implementation assignment and validation authorization. No database privilege or target selection is needed merely for offline data work. No implementation is authorized by the current documentation-only request.
7. **Approved proposed scope:** Immutable bounded explicit-intent data for exact owned original IDs/start binding, decision ID and fixed Committed target; bounded deterministic audit-data assessment using original canonical inputs. No field called approved/authenticated/committed-success can be set from caller data. Deriving/returning TAOD1 or a purpose constant is labelled candidate data, never a successful O, server identity or application result.
8. **Exclusions:** Live authentication/session adapter, SQL or database calls, slot opening/application, complete transition engine, migration/EF model changes, network/API/worker/Program registration, proof constructor, permit, new audit persistence, production identity, operator Abort and later missions.
9. **Required future verification:** Meaningful offline cases for owned/original/decision rebinding, fake approval/data-vs-authority, bounded strict canonical bytes, changed payload, actor assertion limitations, candidate-vs-original-result distinction and explicit Abort denial. Build/focused/full scope must be set by that next assignment; no existing completed OP matrix is automatically rerun here.
10. **Safety invariants:** Output remains data; only future live authenticated evidence boundary may apply. No mutable external buffers escaping; no financial write, status/hold/work/deadline/permit changes; no fixture portrayed as a human decision.
11. **Acceptance:** Eligible nonauthor verifies the exact data-only implementation and necessary authorized evidence, rejects any authority/success claim from data, and explicitly accepts only A1-DATA. This supplies no current-authorization, SQL atomicity, privilege, concurrency, durability or M06 evidence.
12. **Documentation:** New child report, exact file/command/evidence/identity manifest and additive continuity. Preserve R1 review evidence and original A0/OP records.
13. **Independent review:** Existing designated nonauthor subject to fresh contribution/eligibility and slot checks; manual commission only unless the human later changes dispatch instructions. No author acceptance.
14. **Definition of Done:** Scoped independently reviewed data child with preserved evidence and next blocked application prerequisite. Subsequent application/guard/SQL child and isolated execution approval remain separate; no automatic M06 advancement.

## 12. Source and acceptance references

Repository-relative references below resolve from `E:/Development/TradeCore/`; sections identify the normative evidence without relying on shifting prefixed line numbers.

- `docs/TRADECORE_EXECUTION_PHASES.md`, TC-EX-G02-M06 14-field mission card: original outcome resolved once, attempts charged, UNKNOWN no second writer; independent review and required crash/ACK/exhaustion/changed-payload evidence.
- `docs/PHASE5_COMPLETION_ASSIGNMENT_20261207.md`, Parts3,9–11: ADMIN boundary, durable attempts/guards/full acceptance; database restrictions and review/checkpoint discipline. This revision narrows a child; it does not waive the complete assignment.
- `docs/TRADECORE_MASTER_REQUIREMENTS.md`, TC-MR-L05/L06,M04/M05,Q05/Q07; `docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md`, DB10,SEC02/07/08/11,OPS01/03: inherited requirements, not newly invented acceptance.
- `docs/G02_M06_ATTEMPT_CONTRACT.md`, Required durable and host boundaries and Schema and remaining verification; `docs/G02_OWNER_DECISION_PACKAGE.md`, approved bounded local/synthetic policy and remaining owner-only selections.
- `src/TradeCore.Infrastructure/Persistence/G02/RetentionOperatorDecisionRecord.cs`, CreateData/DecodeData: existing canonical fields and DATA-only status. No purpose/application-result field is claimed to exist.
- `src/TradeCore.Infrastructure/Persistence/G02/G02RetentionAttemptGuardSql.cs`, retention_control_identity_guard_v1, retention_fact_shape_guard_v1 and retention_attempt_completion_guard_v1: current sticky U, CLOSED10, ordinary terminal witness and pre-O count/shape checks. All proposed extensions remain unimplemented.
- `src/TradeCore.Infrastructure/Persistence/G02/G02RetentionOutcomeSql.cs`, observe_retention_attempt_v1: current terminal contradiction checks before duplicate, safety9 early return and max-all-facts ordinal calculation; future post-O composition must implement sections5–7.
- `src/TradeCore.Infrastructure/Persistence/G02/G02RetentionOperatorAuthoritySql.cs`, Install and ReceiptReader; `RetentionAttemptReceiptReader.cs`, ReadForOperatorAsync/ReadCoreAsync: current strict operator inspection and inspection-purpose validation only, hardcoded target restrictions unchanged.
- `src/TradeCore.Infrastructure/Persistence/G02/RetentionOutcomeEvidence.cs`, private live constructor, AcknowledgeRollbackAsync and RetentionOutcomeRecordCodec; `RetentionAttemptRepository.cs`, one-use permit and original rollback acknowledgment: live capability versus stored data and unchanged finance boundary.
- `docs/POSTGRESQL_TEST_APPROVAL_REPORT.md`, Status/Decision required and Commit, rollback and cleanup: current suites withheld; exact isolated role/target/impact plan and explicit owner approval still missing.

Author considers both P2 findings addressed in this proposal. Only an eligible independent reviewer can close them. No PASS, implementation completion, executed test or mission acceptance is asserted.
