# M06 security decision reassessment — original restriction and Path B

10 December 2026, Asia/Dubai. Primary `01a25b8a-5f7c-72b3-a23e-a30183315de9`; published main `1b314bb2b58b53ff92e301d9403429e0be425462`. AUTHOR read-only source/evidence assessment, not an independent verdict or security approval. Only new documentation and external provenance/hash records are written. No source, criteria, historical record or acceptance status is changed.

**Conclusion:** A new, conditional and narrowly bounded Path B decision is justified for consideration because it addresses mandatory missing integrity evidence without deleting the requirement. An executable authorization is **not justified on the present record alone**: the original security-system reason and the authority to change the restriction are unresolved. Recommend the conditional draft in `G02_M06_OWNER_SECURITY_DECISION_DRAFT_20261210.md`; keep A's prohibition effective until explicit approval and every prerequisite is resolved. If those prerequisites cannot be resolved, maintain A. C may record deferral, but cannot supply M06 acceptance under unchanged criteria.

Path B selected for this reassessment is permission to prepare this assessment only. It is not approval of the draft, implementation, experiment, substitute, database operation, migration, build or test. Full M06 remains **NOT ACCEPTED**, M06-EVID-IR-01 **PROHIBITED / EXPERIMENTALLY UNVERIFIED**, Phase 5 incomplete and M07–M11 gated. SEC07-R2, SR02 and SR01-R2 retain their exact bounded PASS results.

## 1. Original restriction provenance report

The following actual records were read, rather than relying on checkpoint summaries. Exact file hashes and inspected current-source identities are in the external `SOURCE_REFERENCE_MANIFEST.json`. Selected actual conversation messages are preserved in `PROVENANCE_CONVERSATION_EXTRACTS.json`, under `E:/Development/TradeCore-security-reassessment/2026-12-10/m06-path-b-01a25b8a/`.

| Record | What it establishes |
|---|---|
| Reviewer conversation `01a23df8-bd13-7ee0-a829-6779d317433c`, preceding turn `01a256c2-6848-7691-9a46-79900a66d8ff`, assistant `msg_0ae41d3ee19e7ec6016b1843838f8487d2a7e5b8b02c29b9ce` | After Release 54 connected results, the reviewer described preparing an external probe of original-seal semantic integrity through unchanged production replay/observation methods. Preparation is not execution. This report supplies no mutation recipe or invocation. |
| Same reviewer, turn `01a256cc-4324-78a1-9b6a-2bb9537ae104`, actual human item `01a256cc-43c3-7c82-a030-2f714e873df5` | Direct human instruction: “The attempted external probe was blocked by the security system.” Also: “Do not attempt to bypass that restriction or reproduce the blocked operation through alternative methods.” It required static/evidence assessment and REQUEST CHANGES if integrity remained unestablished. It supplied no detailed technical reason. |
| Primary conversation `01a24d51-3d5c-7d30-b580-00038cfcc1aa`, turn `01a256dd-f4df-74f1-a821-f2ef291869ff`, question `call_f21ef6d830c04106968896d15cf931ff`, human reply `01a256e4-2af6-7ac0-ae30-b7725f077f58` | Primary explicitly asked for the rejection reason or permitted boundary. Human answered that no rejection details were provided; prohibited reproduction through PostgreSQL, SQL, fixtures, direct invocation, endpoints, processes or any substitute; forbade bypass/weakened controls and experimental-success claims. Source remediation/static review and then-permitted unrelated tests were allowed. |
| `E:/Development/TradeCore-acceptance-evidence/2026-12-10/m06-closure-reconciliation-01a25b8a/ORIGINAL_HUMAN_RESTRICTION.json` | Exact earlier extract matches the recovered actual primary human item. This is a preserved transcript extract, not a second decision or underlying security-system log. |
| `C:/Users/Tarahan/Documents/Codex/2026-12-08/tradecore-m06-application/connected-m06-independent-review-01a23df8/PROBE_NOT_EXECUTED.json` | Human-reported block; no detailed rejection reason. Earlier external preparation restore/build completed. Execution command, result and synthetic fixture directory are recorded absent. No independent counterexample execution was claimed. |
| Same directory, `CONNECTED_M06_INDEPENDENT_REVIEW.md` | Historical P2 M06-CONNECTED-IR-01 was based on source/contract analysis: omitted complete-proof verification on some early returns. The report explicitly disclaims observed exploit, financial release and second invocation. It did not explain why the security system blocked the probe. |
| Primary remediation request, attachment `1d0d8ec2-1877-4fd4-866d-a826ff75e2b8/Pasted text.txt` | Broad remediation originally requested regression reproduction, but also forbade bypassing explicit restrictions. The subsequent specific human answer above fixed the actual permitted boundary. A broad mandate cannot override it. |
| `C:/Users/Tarahan/Documents/Codex/2026-12-10/tc-m06-sr01-r2-01a25b8a/review-package-r2/SECURITY_EVIDENCE_DISPOSITION.txt` and `C:/Users/Tarahan/Documents/Codex/2026-12-09/tc-phase5-01a25b8a/M06_SECURITY_DISPOSITION_REQUEST.txt` | Reiterate the prohibited failed-positive-proof/replay/old-observation family, every substitute, absent legitimate disposition and separate parent-review requirement. They are requests/status records, not authorizations. |
| `docs/G02_OWNER_DECISION_PACKAGE.md` | Local synthetic trusted-service/hold/no-automatic-retry/original identity/work/deadline policy already approved. Separate runtime/admin/recovery roles required. General development authorization excludes production/live work and does not waive this specific restriction. Numerical service/retry/capacity and production custody/freshness policies remain open. |
| Original TC-EX-G02-M06 card and accepted A0-R1 §§2–10 | Original outcome once, durable charged attempts, UNKNOWN no second writer; full current original proof, immutable history, bounded facts and all seven §8 schedules are mandatory. A0-R1 PASS is CONTRACT ONLY. Original draft pending labels remain historical. |

### Facts, inference and unknowns

**Documented facts:** The human reported an external probe blocked by a security system; expressly prohibited circumvention and equivalent reproduction; no detailed reason was supplied to reviewer/primary in these records. The recorded abandoned preparation had no execution command/result/fixture. A real historical source omission was independently identified statically and later received bounded source remediation acceptance. The missing negative runtime evidence was explicitly retained. Existing safe historical results have limited source/scope attribution.

**Technical inference from source, not historical block rationale:** Exercise of evidence-corruption conditions could damage trusted evidence or mislead an acknowledgement if performed with inappropriate authority or confinement. This makes isolation, role separation, unchanged guards and auditable evidence necessary considerations. It does not prove that these concerns triggered the original block.

**Unknown:** Security product/control identity, original rejected request/decision ID, rejection payload, rule/policy category, responsible security authority and exact technical cause. The records do not establish whether the cause was observed danger, missing authorization, insufficient isolation, a generic tool rule or another unresolved concern. They also do not establish that the block was erroneous or can be overridden by the repository owner. No evidence identifies production access, exfiltration, credentials exposure or observed integrity damage from this unexecuted probe. Absence of such evidence is not proof of harmlessness.

The only supported classification is **explicit human-maintained restriction following a reported security-system block, with cause unresolved**. It is not legitimately reclassified as merely a missing-consent problem. This reassessment encountered no new automatic approval rejection; the documented historical block is not a fresh tool result.

## 2. Read-only technical risk assessment

### Current verification and failure architecture

1. `IsolatedRetentionAdminApplication.ApplyAsync` obtains actual application-purpose authority and locked original history in a SERIALIZABLE operational transaction. First application assesses a live receipt and requires the first U→T/O transition. Existing-O replay/conflict instead unconditionally calls `IsolatedRetentionOriginalProof.CaptureAsync` before a response. It uses stored O identity and compares reconstructed full audit bytes, not a request assertion or SQL digest Boolean.
2. `IsolatedRetentionOutcome.ObserveAsync` obtains authority and an admin-aware preflight. With O present it captures full current original proof before processing supplied old/conflicting uncertainty or receipt inspection. `originalEstablished` must be true **and** SQL anchors matching for positive planning; an SQL true alone is insufficient. No-O handling remains the separate original protocol.
3. `CaptureAsync` revalidates the connection/transaction, performs a read under a savepoint and distinguishes missing/provisional from complete prior evidence. `RetentionOriginalReceiptVerifier.Verify` decodes canonical seal/result/state and validates owner/operation/envelope/command, before/after authority/state, retained amounts, work coverage and digest. `RetentionRecordCodec.DecodeWriteSet` requires complete byte consumption and byte-exact canonical re-encoding; `EncodeWriteSet` validates the fixed twelve member identities/order. ADMIN additionally compares canonical audit/O; service compares the complete nested original result. No alternate verifier was introduced.
4. Recoverable parse/format/verifier/SQL failures produce no positive receipt and roll back only the failed read. Existing-O callers then invoke `InvalidateAsync` outside that read savepoint. `retention_original_unestablished_v2` chooses actual service/operator authority, checks scope/start/attempt/policy/O/Held and fresh expiry after locks, and invokes a negative-only invalidator. It cannot certify P, create O, restore T, mint a permit, release resources or modify the original financial seal.
5. Post-decision completion checks require byte-exact original and retained facts, constant ordinary count, Held and sticky U; only a lawful first safety9 addition is possible. SQL completion/freeze/event predicates reserve 9/10, freeze ordinary history, enforce one successful first O, forbid O+U→T and require atomic first status/O/final predicates. The raw SQL anchor predicate remains shallower than canonical host verification; trusted host confinement and direct-route privileges therefore remain material. SQL digest checks are not a second complete verifier.
6. ADMIN/observer publish acknowledged results only after operational COMMIT. Commit uncertainty returns UnknownCommit or unacknowledged output without automatic retry, a new writer or fabricated historical success. `IsolatedRetentionAttempt` retains its consumed one-use permit, lifecycle semaphore, irreversible COMMIT-versus-rollback exclusion and SR01-R2 pre-rollback operational admission. That separately accepted correction is not repeated or changed here.

**Transport/cancellation qualification:** An unusable connection, cancellation, failed savepoint recovery, expired authority or failed operational COMMIT may prevent durable invalidation. Static analysis does not promise a committed U in a transaction that cannot commit. Such failure must never become positive acknowledgement, fabricated rollback, retry, second permit or hold/resource release. Existing hold/history and uncertain outcome remain distinct from a successfully acknowledged UnknownHeld. This distinction must remain explicit in any future security scope and independent assessment; it changes no criterion.

### Risks and controls requiring assessment before authorization

| Risk inferred from architecture | Existing containment visible in source/evidence | Residual question before future activity |
|---|---|---|
| False current CommittedHeld from incomplete original proof | Full host capture/unchanged verifier before existing-O responses; negative-only failure path | Restricted negative runtime composition is not established by static routing or valid-proof cases. |
| Integrity damage or mistaken scope from privileged synthetic evidence handling | Closed owned IDs, separate roles, protected unregistered hosts, no live registration | Exact disposable confinement, permitted fixture authority and exclusions must be independently approved; no reuse of unknown listener/original retained evidence. |
| Confusing stored DATA or historical success with current authority | Separate DATA assessment; actual purpose/login checks; canonical O comparison; distinct historical/current response | Trusted local service is not independently authenticated human intent or compromised-service resistance. No broader threat model is silently selected. |
| Safety rollback or false success around conflict/COMMIT/error | Read-only savepoint recovery, sticky U checks, completion predicates, COMMIT-before-ACK | Error/cancellation/transport branch composition and limits remain unproven in restricted schedules; no guaranteed durable update on unusable transport. |
| Resource/deadline renewal or an extra writer | Immutable original start/work/deadline/token, one charged attempt/permit; bounded 0/1..8/9/10 history; no post-O ordinary append | Exact saturated failed-proof outcomes and absence of economic side effects require evidence. Representation ceilings are not physical capacity certification. |
| Concurrency/authority race or direct routine bypass | SERIALIZABLE transaction, account-before-control authority locking, expiry rechecks, immediate/deferred event/freeze/dispatch guards, role separation | No universal race/linearization or all-route runtime guarantee follows from inspection; original S5–S7 requirements remain. |
| Rejection-control circumvention | Original explicit prohibition and no execution | Identify the responsible security authority/control; obtain a permitted boundary through its legitimate process. Repository-owner consent alone cannot disable platform controls. |

`WriterCodecBudget` atomically reserves a fixed envelope-codec work charge and never refunds it. Original protected-work coverage is checked against the original start; operational verification has its own budget. This is not a measurement of every SQL row/WAL/lock/memory cost and does not select unapproved production numerical limits. Deferred facts retain their original 11-fact/737,575 Evidence-byte ceilings; these are representation bounds only.

No new implementation defect or observed exploit is asserted by this reassessment. Existing bounded source acceptance and missing experimental acceptance are deliberately distinct.

## 3. S1–S7 requirement-to-source/evidence gap matrix

All seven exact original §8 clauses are preserved in the appendix. P means full current original proof; O is immutable applied decision/history; T is Committed; U is UNKNOWN. Every row below inherits TC-EX-G02-M06, TC-MR-L05/L06/Q05/Q07, DB10 and OPS01/OPS03, with original applicable SEC02/SEC07/SEC08/SEC11 controls. All gaps remain M06-EVID-IR-01; no schedule is waived.

| Schedule / A0-R1 rows | Proof, replay and failure routes | UNKNOWN/Held and immutable identity/history | Finance, resources, budgets | Concurrency/atomicity and retained safe evidence | Exact unproven component |
|---|---|---|---|---|---|
| S1; R1-02/03/04/09 | ADMIN replay CaptureAsync; observer preflight/full capture before old returns; negative invalidation | O stays AppliedCommitted history; current U cannot restore T even when proof returns; existing9 unchanged | No new permit/financial invocation, fact replacement, work refund or deadline renewal | Locked operational path and post-decision completion checks; historical valid replay/invalidation and source-flow review | Restricted proof-inability/contradiction composition with preoccupied9 and identical D does not have accepted runtime evidence. |
| S2; R1-05/09/13 | Same full capture even with saturated facts; no early positive acknowledgement from shallow anchors | Existing9/10 and ordinary prefix byte-exact; U/Held sticky | All11 count/Evidence fixed; no extra slot, append or economic resource release | SQL count/shape/freeze predicates and prior safe saturation evidence | Full failed-proof→U plus duplicate D/fresh receipt at saturation, including all original bytes/resources, remains unverified. |
| S3; R1-06/09/13 | New matching receipt is explicitly not stored; later uncertainty/inability is separate | Existing O/prefix retained; only representable canonical first safety9 allowed, otherwise retain U/Held through existing carriers | No ordinary append, fabricated observation/safety payload, refund or renewed attempt | Observer/rules/invalidator and historical valid-proof/trusted-uncertainty branches | Safe uncertainty is not the restricted full-canonical-capture failure under the same frozen-prefix conditions. |
| S4; R1-02/06/12 | Capture/invalidation precedes requested old/conflicting observer processing; ADMIN conflict also verifies P | Independent invalidation must survive content conflict; O/actor/start/result not rebound | Safety response is not a financial rollback witness, new operation or released resource | Savepoint outside previously established safety, completion checks, conflict classification and COMMIT boundary | Failed-proof plus changed decision/observation, safety COMMIT preservation and correct acknowledged outcome remain unverified. |
| S5; R1-01/02/07/09/10 | Locked first application distinct from existing replay; every existing-O host route captures P | Exactly one original O, stable scope/actor/attempt; neither same nor other D re-resolves O+U | One charged original; no replacement permit or economic retry | Actual SERIALIZABLE/account-control checks, historic races/ownership denials and one-use tests | Restricted failed-proof/O+U composition under original exact/changed/cross-scope/actor races is not proved by valid-proof race results. |
| S6; R1-01/07/08/12 | Full proof before positive ACK; missing ACK remains unknown | No historical success from an uncommitted first O; original history survives rollback | Financial transaction is distinct from operational reconciliation; uncertain ACK cannot dispatch again or reset work | Immediate/deferred first U→T/O obligations, transaction marker, COMMIT-before-response; historical rollback/deferred/fault/ACK evidence | Complete current-source proof-inability/error/deferred/COMMIT composition and eligible reuse of older fault evidence remain unresolved. |
| S7; R1-02/07/08/09/10/14 | ADMIN, ordinary observer, direct/status/insertion and dispatch boundaries must compose; SQL anchors alone not P | No O+U→T, terminal-only shortcut, first O ending U, unheld O/U, wrong purpose or stale authority | No direct rewrite of original evidence, operator Abort, second invocation or resource release | Role/purpose/current-permission checks plus freeze/event/dispatch guards; historical runtime/runner/operator denials; bounded SEC07/SR02/SR01 passes | All original inverse/direct routes and affected early returns under restricted proof inability remain unverified; privilege/admission PASS does not close them. |

### What historical safe evidence establishes

| Evidence | Actual scope and attribution | Does not establish |
|---|---|---|
| A0-R1 independent PASS | Contract reviewed, exact seven schedules retained; no runtime execution | Implemented/composed schedule acceptance. |
| Connected original reviewer: 27 offline +54 PostgreSQL each configuration | Historical independent safe runs; original omitted-path finding static; blocked external probe absent | Restricted external-probe execution or current published-source schedule proof. |
| A5/A6/A8-R1 independent PASS: 11 offline +16 permitted PostgreSQL each | Full proof capture/failure-flow source correction accepted in bounded scope; valid-proof/allowed denials executed | Failed-proof/malformed-seal/replay/old-observation family; report explicitly excludes it. |
| SR01-R2 independent PASS | Operational admission correction; independent builds/15 units each; author21 PostgreSQL inspected | Original positive-proof failure, fresh crash/ACK proof, full M06 or all security. |
| SR02 and SEC07-R2 PASS | Exact isolated namespace admission and API runtime/readiness sources respectively | All S7 routes, complete original-proof integrity or integrated M06/SEC acceptance. |
| Sixteen retained fault runs / original sixth and seventh migration/rollback/restore records | Source-attributed historical author operations, inspected by reviewer; original Debug/Release differences retained in reconciliation | Fresh published-R2 fault/restore execution or automatic reuse verdict. No such operation was repeated here. |

The current 87-row reconciliation remains authoritative. Its complete-parent nonauthor assessment is still required even after a legitimate security decision and any later evidence.

## 4. Legitimate owner decision comparison

| Decision | Legitimate effect | Security/evidence consequence | M06 and dependencies |
|---|---|---|---|
| A — maintain prohibition | Keep all current restrictions and honest evidence status | No new execution risk from this evidence work; mandatory gap remains | NOT ACCEPTED; M07 blocked. Existing safe independent work can resume only if genuinely authorized/unblocked. |
| B — new explicit narrow conditional authorization | Authorize only a precisely identified missing-evidence scope after legitimate security authority and all prerequisites agree; no automatic execution from this assessment | Offers a route to obtain missing evidence without weakening P, Held, history or resource criteria; confinement/control feasibility must be reviewed first; results may still fail | Does not itself resolve M06-EVID-IR-01 or accept M06; eligible review and separate full mission verdict still mandatory. |
| C — maintain prohibition and formally defer requirement | Record owner-attributed deferred unresolved evidence, responsible authority, reason and reconsideration trigger | Honest deferral preserves prohibition; not PASS, not experimental proof and not deletion/waiver | Under unchanged mandatory criteria M06 remains NOT ACCEPTED and dependent gates stay closed. A proposed criteria change is outside this reassessment. |

### Minimum conditions BEFORE implementation or experiment under B

All conditions are conjunctive; missing information is not approval. These are decision prerequisites and controls, not an experimental procedure.

- **B1 — restriction authority:** Identify who may alter the human restriction and any separate security-system constraint. Recover the rejection reason/decision if available through the legitimate human/security process. If unavailable, the responsible authorized security authority must explicitly document that absence, the applicable control boundary and an affirmative risk-based disposition; missing rationale alone is insufficient. If a binding platform/tool denial remains, stop rather than work around it.
- **B2 — exact approved scope:** Name M06-EVID-IR-01 and the specific S1–S7 sub-obligations/evidence classes allowed, exact source revision and exclusions. Approve a bounded security case for those classes before any fixture/harness/test implementation. No broad suite/discovery, uncontrolled source revision, acceptance-criteria change, general corruption authority or re-review of already accepted scopes.
- **B3 — isolated target and assets:** Approve verifiable target ownership/system/database/role identity, disposable synthetic-only scope, separate physical/role/credential boundary, retention and recovery obligations, and exclusion of production/live/unknown targets, original retained database and frozen evidence. Historic target verification is not current certification. This task performs no target inspection through SQL or credentials access.
- **B4 — privilege and integrity controls:** Establish minimum role capabilities and exact exception boundaries without disabling canonical validation, immutable production guards, hold, authorization or platform controls. If the proposed evidence requires a capability these controls legitimately forbid, redesign requires fresh security approval; no alternate method is automatically allowed. No service/login gains positive proof or new financial authority from fixture data.
- **B5 — immutable safety and boundedness:** Require original identity/O/history/start/work/deadline/attempt/resource conservation; no new writer/permit/retry, operator Abort, protected release, resumption, exposure or promotion. Set scoped finite workload/time/storage/connection limits and abort/hold behavior as test controls, without selecting production guarantees. Define response/transport/cancellation distinctions honestly; no guaranteed durable update when COMMIT is impossible.
- **B6 — evidence and eligibility:** Pin actual source/artifact/inputs, precise expected invariants, before/after evidence and execution-versus-inspection attribution; preserve all failures and historical packages. Confirm eligible nonauthor scope and exclusive slot through the existing human-manual route. Independent security approval of the bounded scope precedes implementation/experiment; later result acceptance is a separate verdict. No automatic dispatch/new reviewer/subagent.
- **B7 — accountable approval and stop conditions:** Record decision ID/version, owner/security approver names/authority/date, allowed operator/reviewer and validity/revocation. Both scope approval and explicit activation after documented prerequisite readback must exist before implementation/experiment. Rejection, ambiguous target, source drift, unavailable control, unexpected capability, cross-scope effect or lost safe containment stops dependent work and requires new human disposition. No staged/committed/pushed change is authorized.

No condition above is claimed satisfied by this report. Resolving a condition must itself use permitted activity; a forbidden database call, build or test cannot be performed to satisfy it in this reassessment.

## 5. Recommendation and technical justification

Recommend **conditional B for approval**, with A continuing until B1–B7 and explicit activation are recorded. The property is mandatory and concerns truthful current terminal acknowledgement. Safe historical tests and static inspection cannot establish its missing negative/concurrent composition. Deleting the evidence obligation or calling bounded child PASS full acceptance would weaken the original integrity contract. Retaining A forever leaves the mission blocked; C honestly defers but cannot close it.

Source inspection makes a bounded assessment plausible: verification is centralized, capture is distinct from DATA, negative invalidation has no positive authority, current success is gated on COMMIT, and identity/history/work/hold controls remain explicit. Those are reasons to develop an approved security case, **not proof that an experiment is safe** or that the old block was mistaken. The draft therefore cannot activate activity until the responsible security authority addresses the unknown original cause/control and independently accepts exact confinement, capability and evidence boundaries. If that cannot be done without bypassing a control, adopt A (or record C with no acceptance).

An approved/activated B could legitimately resolve the impasse only by enabling evidence later found sufficient under unchanged requirements. It cannot manufacture a passing result, authorize arbitrary methods, infer experimental proof from this document or eliminate the full-M06 review. Any confirmed later defect requires a separately source-attributed correction and appropriate new acceptance; earlier bounded PASS never automatically covers changed bytes.

## 6. Draft formal owner decision and next action

The companion `G02_M06_OWNER_SECURITY_DECISION_DRAFT_20261210.md` is **UNAPPROVED / INACTIVE**. It contains attribution fields, exact restriction treatment, B1–B7 prerequisite register, allowed evidence boundary, exclusions, activation requirements, stop/revocation conditions and separate acceptance obligations. Blank fields, Path B selection for reassessment and this recommendation are not consent.

Next legitimate action is owner/responsible security-authority review of that draft and recorded approval, rejection or requested revision. No reviewer was messaged or commissioned by this assessment. Until approval and prerequisite satisfaction, no source modification, build, test, database/migration operation, experiment/substitute, criteria change or Git publication is authorized. M07 still needs full accepted M06 plus applicable O08/D12/S03–S04; M08–M11 retain their original dependencies.

## Appendix — exact seven original A0-R1 section 8 clauses

The clauses below are copied verbatim from the retained accepted contract. They are requirement text only, not a new execution procedure or authorization. Their source wording “future / planned” records the contract-era evidence boundary; historical partial evidence is attributed above.

1. **Reviewer counterexample:** valid U history with safety9 already present → apply D/O+T → later genuine contradiction → O+U → identical D. Last response must contain historical AppliedCommitted and current UnknownHeld, never restore T, append or replace a fact, or create a permit.
2. **Full history:** start0, eight ordinary facts, safety9 → first D at10 → contradiction with all11 facts occupied → duplicate D → fresh matching receipt. Count and bytes remain unchanged; current disposition remains U/Held after the contradiction;9/10 remain exact.
3. **No safety9:** first D/O+T with shorter ordinary prefix → new matching receipt (explicitly not stored) → new trusted uncertainty. No ordinary append. Insert first bounded safety9 only when its required canonical form exists; otherwise persist U/Held using the already immutable O and ordinary history. Never create an invented observation ID or safety payload to fill space.
4. **Conflict plus safety:** changed bytes for an existing observation/decision while current independent receipt checks establish a contradiction. Commit U/Held and return separate safety/conflict semantics; do not undo invalidation merely to throw. Without independently established contradiction, reject the changed bytes without mutation.
5. **Application race/replay:** two exact D calls serialize; only the first absent-O/U transition inserts O. Changed D conflicts. After O+U, neither the original nor a different D can resolve again. Same-ID cross-scope or different actor never rebinds the record.
6. **Atomicity:** first status update, O insert and final completion succeed together or roll back together. Force failure between them, failed deferred predicate, same-transaction invalidation and lost operational ACK; no false AppliedCommitted escapes. No automatic financial re-execution follows.
7. **Inverse/direct paths:** try U→T with O already present, terminal-only update without new O, new O ending U, unheld O/U, wrong target/purpose and stale/revoked current permission; all prohibited combinations fail without original record alteration. Test every ordinary/runtime/admin observer and insertion route.

These are author-specified future acceptance cases, not tests authored, executed or independently verified in A0-R1.

## Source identities and preservation

See external `SOURCE_REFERENCE_MANIFEST.json` for complete absolute paths/SHA256/byte lengths of provenance, requirements, existing independent reports, reconciliation and inspected production files. `INTAKE.json` freezes all incoming repository file hashes and index. Final readback must preserve every incoming file exactly; only this assessment and the unapproved decision draft are new repository documentation. No prior status prefix or frozen package is edited. `FINALIZATION.json` records actual completion and new document hashes after readback. Hashing/document generation is not application validation or a build/test.


---

## Owner clarification addendum — possible ChatGPT/OpenAI origin (UNCONFIRMED)

**Owner clarification received 10 December 2026.** The owner considers ChatGPT/OpenAI a possible source of the original block, but does not remember the exact product surface, message, warning, refusal text, request ID, model, date/time or whether the event was a model refusal, an additional safety check, a Codex block, or an account-level action.

The recovered historical records still establish only that a security-system block was reported and that the human instruction prohibited bypass or equivalent reproduction. They contain no detailed rejection reason or execution record. The current owner recollection is additional provenance context, **not confirmation** that OpenAI was the source. No exact original block artifact has been recovered. Accordingly:

- Confirmed source: **UNKNOWN**.
- Owner recollection: **ChatGPT/OpenAI is possible; unverified**.
- Exact control, policy category, rejection reason and request identifier: **UNKNOWN**.
- Account warning, suspension or account-level restriction: **NOT ESTABLISHED**.
- The historical prohibition against bypass, alternate reproduction and substitutes: **REMAINS IN FORCE**.

### OpenAI platform boundary — current public guidance

OpenAI's current Help Center explains that ChatGPT and Codex may block or decline prompts for safety or security reasons; a refusal alone does not mean the account is restricted; and Support cannot override a refusal. The stated feedback routes are the thumbs-down control in ChatGPT and `/feedback` in Codex. If the user instead received an account warning or restriction notice, the notice's review/appeal instructions apply. An additional safety check does not, by itself, establish a policy violation, and it does not guarantee that the requested content will be returned.

Sources:
- OpenAI Help Center, “Why was my prompt blocked in ChatGPT or Codex?” https://help.openai.com/en/articles/9824988-why-was-my-prompt-blocked-in-chatgpt-or-codex
- OpenAI Help Center, “Additional safety checks for biological and cybersecurity requests in ChatGPT, Codex, and the API” https://help.openai.com/en/articles/20001326-additional-safety-checks-for-biological-and-cybersecurity-requests
- OpenAI Help Center, “Why did I get an account notice about cybersecurity?” https://help.openai.com/en/articles/20001740-why-did-i-get-an-account-notice-about-cybersecurity

This public guidance does **not** identify what happened in this particular historical event. It does establish that a project-owner decision cannot override an applicable OpenAI refusal or platform safeguard. No alternate product, model, endpoint, process, fixture, SQL route or rewording may be used to evade a refusal or the original human prohibition.

### Corrected interpretation of Path B and B1

The earlier phrase “responsible security authority” must not be read as proof that a separate OpenAI security reviewer or appealable account action exists. B1 is now interpreted as follows:

1. First classify the historical event only from evidence actually available. The present record supports “possible ChatGPT/OpenAI origin, unconfirmed,” not “confirmed OpenAI security block.”
2. If the original event can be recovered as an ordinary ChatGPT refusal, the documented route is user feedback on that refusal; OpenAI states Support cannot override it. Feedback is not authorization and does not guarantee a different result.
3. If an actual account warning/restriction notice exists, follow only the review/appeal route contained in that notice. No such notice is currently established.
4. If the event was a Codex refusal, use its documented feedback route if the relevant interaction is recoverable. Do not retry through a different route to evade it.
5. If the original event cannot be recovered, record the source and reason as unknown. Do not invent a control owner, decision ID, policy category or technical rationale.
6. Any future project-owner decision may amend only the owner's own project-level restriction. It cannot authorize bypass of OpenAI safeguards or any other external control.

**B1 remains UNRESOLVED. B remains UNAPPROVED / INACTIVE.** The owner’s recollection does not activate Path B, authorize implementation or experimentation, change acceptance criteria, or close M06-EVID-IR-01. The original prohibition remains effective unless the owner explicitly changes the owner-imposed portion through a separate attributable decision; even then, all applicable platform and security restrictions remain binding.

### Progress and dependency consequence

This provenance correction removes an unsupported assumption that a separately identifiable security authority or rejection decision is necessarily available. It does **not** remove the mandatory M06 evidence requirement or its acceptance gate. M06 remains NOT ACCEPTED and M07 remains blocked under the unchanged dependency rules. Documentation may proceed; restricted execution may not.

No source, test, database, migration, build, acceptance criterion, historical evidence or frozen package was changed by this addendum.
