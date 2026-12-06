## Owned recovery R1 remediation — 2026-12-04 (current)

**TC-EX-G02-M01-A-R1 — IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REMEDIATION REVIEW.**

[Complete additive R1 report](OWNED_RESERVATION_RECOVERY_IMPLEMENTATION.md) records the current owner's explicit narrow-remediation authority, root cause, correction, regression matrix, commands/results, six source fingerprints, exact eleven-file inventory, preservation and next handoff. Original ORCV-IR-01 (P2) and the independent REQUEST CHANGES verdict remain preserved below and in the review report; this author response is not an independent closure or acceptance.

Root cause: Verify validated ReleaseAuthority only for ReleaseUnused; general detached preparation deliberately ignored it for Consume. One unconditional per-event `Require(e.Snapshot.ReleaseAuthority != UnusedReleaseAuthority.ConfirmedFlat)` now enforces the existing global recovery prohibition before preparing that event, oracle invocation and publication. Existing release/ownership/ordering/membership/resource/canonical/financial checks remain. No contract relaxation, general-participant change, financial mutation/release or new authority.

Six appended regression cases cover the original valid-owner/order/membership Consume scenario, late-prefix/max-history atomic rejection, null detached output/zero final records, both valid Consume authorities, repeated verification, append-replay rejection and exact four-vector/protected retention. Pre-fix three-case failure evidence is retained. The original probe now returns invalid-evidence with null output in both configurations.

Final Debug/Release affected builds and integration project builds each pass with zero warnings/errors; focused recovery suites each pass **87**, complete unit suites each pass **1,912**, zero failures/skips. All **1,906** previous test IDs/names/outcomes (including the earlier **1,825**) are preserved; six cases are new and focused cases are included. Scoped whitespace/analyzer verification passes. Database-dependent integration tests are NOT EXECUTED. Separate new evidence: bin/OwnedReservationRecovery-R1-20261204/. All 97 original author/independent-review evidence files are preserved.

Current SHA-256: OwnedReservationRecovery.cs **4D54D5EFFC560739C3CA3411D8D46CA1C19FB5CCA8D5C35AA21C4C4ABE1CDFEF**; OwnedReservationRecoveryTests.cs **DB82A872DAC29416B7162A425A668CD3C1CE49A4AD5499663FA93FDD98FD39D9**. The four other scoped helper fingerprints are unchanged. Historical fingerprint tables retain their original scope.

Remediation author **01a23de4-535f-7c60-9918-ac977e955405**, formerly the original reviewer, now materially authors R1 and cannot independently accept it. Next gate: another eligible same-team nonauthor establishes actual R1 contribution independence and separately reviews the guard, tests, final fingerprints and evidence. No external/third team requirement or automatic reviewer dispatch. Account-foundation acceptance, broader O06–O10/D06/D12/S01–S04, MR-AT-29, historical allocation cause, Phase 5 and production/live gates are unchanged. No DB/exchange/credentials/trading/deployment, disk diagnostics/repair, installation, cleanup/deletion, reset/stash, staging/commit or unrelated refactoring. **STOP. Do not start G02-M02.**

---

## Owned recovery implementation — 2026-12-04 (current)

**TC-EX-G02-M01-A — IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW.**

[Implementation report, accounting matrix, validation and exact inventory](OWNED_RESERVATION_RECOVERY_IMPLEMENTATION.md) records the owner's explicit delegated resource-budget authority in attachment 04eb06d4-13a8-4e8e-8a2a-5245c4fe80d7/Pasted text.txt. The former OWNER DECISION REQUIRED stop is superseded for this bounded engineering implementation only. Source/tests and original validation are authored by session 01a23d37-ae91-7201-aebb-ca5e8721d7e9; it cannot independently accept this increment. Historical verdicts below remain intact.

One invocation budget now covers validation/projection, deterministic bounded profile scans, ordered membership, preparation, canonical/hash work, immutable materialization, same-profile Reduce-only accepted journal oracle and final detached result. Independent cumulative work/input/comparison/copy and temporary-arena peak counters use checked transitions; the native bridge debits before computation, with no child/reset budget. Limits: 64 events/receipts/effects and oracle records, 8 profile candidates, 1 oracle call/result, 128-byte ASCII IDs, 4,096-bit supplied scalars, 1 MiB canonical items, work/input 2^50, comparisons 2^44, copied/temporary logical bytes 2^34. Caller limits may only tighten. These are mission-specific logical ceilings, not production D06/D12 or physical memory/time certification. Canonical grammar is frozen at 42 header / 234 event fields; pairwise uniqueness is explicitly bounded and charged.

Final exact-source Debug and Release each build with zero warnings/errors; each passes **81 focused / 1,906 complete unit cases, zero failures/skips**. All 1,825 historical unit identities/outcomes remain; focused cases are included in totals and configuration identities match. Integration projects build in both configurations but are NOT EXECUTED. Scoped SDK whitespace/analyzer verification passes. Raw commands/TRX/logs/identity and fingerprint evidence: bin/OwnedReservationRecovery-20261204/.

Recovery returns complete detached supplied-fact consistency or null-output rejection. No new exposure, grants, resource consumption/release, ConfirmedFlat, Grow/ReplaceEpoch, custody or writer promotion is authorized. Trusted roots/heads are not authenticated by this verifier; the owned and capacity histories retain separate exact trusted expectations. Account-foundation acceptance remains intact. Phase 5, broader O06–O10/D06/D12/S01–S04, MR-AT-29, historical allocation cause and production/live gates are unchanged.

Seven requested documents are updated additively and one implementation report created; incoming work/evidence preserved. No DB/SQL, exchange/credential access, provider registration, installation, storage investigation, cleanup/deletion, staging/commit or later mission. **STOP after delivery; eligible nonauthor review of the exact implementation is required next.**

---

# TC-EX-G02-M01-A — independent recovery-contract disposition

2026-12-03, Asia/Dubai. **BLOCKED AT MANDATORY PREFLIGHT — CONTRACT NOT ACCEPTED — IMPLEMENTATION MUST STOP.**

## Scope, authority and attribution

This is a static architecture/security review of `docs/OWNED_RESERVATION_RECOVERY_CONTRACT.md`, SHA-256 `451B179AC31EF15ECC72BDE095BF4BEA2BC1E90375DA5CD33CFE63B9845BBC09`, at main / `96cc321425c24d903e2dc243f636849eddf62b84`. No source implementation is reviewed or authorized by this disposition.

The direct owner assignment retained at `C:/Users/Tarahan/.codex/attachments/430ccb97-52fd-4375-9601-8f25ecb779a2/Pasted text.txt`, mandatory preflight section 1, says: “If the reviewer identity cannot be verified, the independent review finds blocking defects, or a required prerequisite is unresolved, STOP and report the precise blocker. Never fabricate approval.” Its resource prerequisite prohibits inventing fixture bounds or production D12 policy. The proposed contract itself identifies the unresolved wrapper floor at lines 35–39.

Reviewer: session `01a23d37-ae91-7201-aebb-ca5e8721d7e9`. Proposal creation is recorded in author session `01a23d4c-5f33-7152-8a84-8a627a41f324`, turn `01a23d4c-6408-7ab3-a639-27f086e3a1f2`, FileChange `exec-f351f261-d268-44f5-9f69-b0aa4ed940fd`, at `2026-12-03T19:29:26.536Z`, JSONL line 421 (zero-based record 420). Record source: `C:/Users/Tarahan/.codex/sessions/2026/12/03/rollout-2026-12-03T23-05-45-01a23d4c-5f33-7152-8a84-8a627a41f324.jsonl`. That record changes only the proposal. This reviewer did not author the proposal or recovery implementation/tests and contributes only this disposition and additive status documentation. Independence follows scoped action history, not instance identity. Account-foundation attribution remains in the separate provenance report.

## Architecture/security assessment

The proposed trust boundary is appropriate for supplied-fact offline consistency: a separately supplied original checkpoint and expected head; full original ownership/domain/profile/epoch binding; ordered one-to-one event/receipt/effect membership; rejection of missing historical resolution; and immutable complete output only after final correspondence checks. A locally matching chain does not authenticate facts or establish independent freshness. The explicit denial of Admit/Grow/ReplaceEpoch, ConfirmedFlat and ProtectedClose changes, with no new exposure or newly released/consumed authority, preserves the intended restricted objective.

These are reviewed design intentions, not verified executable behavior. Exact canonical leaf ordering and field cardinalities remain to be frozen under proposal line 27 before implementation. The retained v1 tag plus explicit original profile resolution is an honest restricted historical-resolution proposal; no absent registry is assumed. The separate financial journal oracle must retain its own original facts and expected head; four-vector conservation supplies no settlement conversion.

## Blocking findings

### ORCV-AR-01 — High / mandatory prerequisite: complete invocation resource floor is absent

- **Location:** proposal lines 35–39 and 43; `Capacity/ResourceProof.cs:19,33`; `Reservations/ReservationParticipation.cs:96,174`; `Capacity/ReservationJournal.cs:242,256,272`, all under `src/TradeCore.Application/FinancialArithmetic/`.
- **Trigger:** an image within individual count, identifier and magnitude limits reaches structural checks, duplicate/membership comparisons, detached transition preparation, copies/publication, or composed oracle execution.
- **Observed evidence:** primitive ceilings and codec/numeric cost formulas exist. No accepted derivation covers the new wrapper's entire traversal, comparisons, preparation and publication. `PreparedReservationChange.Prepare` takes no budget and performs validation and exact vector operations. `ReservationRecovery.Recover` creates a root budget and new per-entry budgets; those are not an outer invocation budget.
- **Expected contract:** a conservative explicit cost model covering every success and rejection path, checked aggregation, and reservation before modeled work, including any composed oracle within the claimed invocation scope.
- **Impact:** the proposed whole-invocation boundedness and exact fixture boundary cannot be established. This is a pre-implementation proof gap, not an observed exploit or a defect finding against the already accepted primitives.
- **Derivation attempted:** for N events, existing limits give N <= RecoveryOperations and exactly N receipts and N effects. They do not price processing those collections. A total must account for header/structural/membership/magnitude checks, each detached preparation, each canonical/hash pass, any oracle composition, and final copies/publication. Summing existing codec/numeric costs leaves those wrapper terms undefined.
- **Why existing approval is insufficient:** `ResourceProof.Complete` covers the capacity-journal grammar and its fixed numeric/codec/index work. PDR-W1 weights cover retention. Neither supplies the missing wrapper derivation; physical allocation and production D12 remain outside this decision.
- **Required resolution:** supply and review a complete derived wrapper resource contract and its application to the existing synthetic fixture, or obtain separate owner authorization for a new bounded contract. Do not select arbitrary constants or silently widen existing limits.
- **Validation:** static source/contract inspection only. No builds, tests or boundary measurements were run.
- **Disposition:** BLOCKING / UNRESOLVED. No full wrapper floor or exact-boundary fixture is approved.

### ORCV-AR-02 — Medium / mandatory prerequisite: cumulative debit integration is unspecified

- **Location:** proposal lines 35–37; `Capacity/CapacityOperationBudget.cs:13,25,40,47`; `Capacity/BoundedCanonical.cs:27,58,61`.
- **Trigger:** multiple canonical items or preparation stages each fit their individual ceilings while aggregate bytes/work must be bounded by the proposed single invocation budget.
- **Observed evidence:** internal `Charge/Sum` adds operations/allocation/work but takes the maximum of input/output byte fields. `BoundedCanonical.Encode` uses that internal charge. `PrepareWholeOperation` checks a proof against limits without debiting usage. Public `ChargeResources` provides additive byte accounting, but the proposal does not specify an exact debit protocol around codec charges and detached preparation.
- **Expected contract:** explicit cumulative input/output accounting, precharged preparation and publication, no reset, and a defined treatment of existing internal charges so accounting is conservative and intentional.
- **Impact:** merely passing one budget to existing codecs or calling the proof-fit method would not establish the proposed cumulative-byte guarantee. Reserving capacity twice without a defined model would also prevent an exact fixture boundary from being justified.
- **Reproduction:** static inspection of `Sum` shows `Math.Max` for bytes; inspect `Encode` to see its call to `budget.Charge(cost)`; inspect `PrepareWholeOperation` to see a fit check only.
- **Required resolution:** specify and review how the existing additive bridge accounts for all bytes, how preparation is bounded before invocation, and how codec/preflight debits compose. Include this protocol in the complete floor from ORCV-AR-01.
- **Validation:** source inspection only; no implementation, test failure or production resource overrun is alleged.
- **Scope:** this finding concerns the new contract's cumulative guarantee; it does not retroactively change the historical peak-size primitive contract.
- **Disposition:** BLOCKING / UNRESOLVED.

## Owner-decision record

| Decision | Evidence / disposition |
|---|---|
| Pure deterministic offline supplied-fact recovery; no financial authority | Explicit owner assignment; scope retained |
| Account-foundation prerequisite | Independently accepted within its static offline slice; separate report unchanged |
| Exact proposed recovery architecture/security acceptance | WITHHELD: ORCV-AR-01/02 unresolved |
| Full wrapper cost and synthetic fixture floor | NOT ESTABLISHED; no invented numeric approval |
| New bounded resource contract authorization | No such additional owner decision established by this review |
| Production D12, custody, storage, RPO/RTO, protected-resource release | No decision made; existing gates unchanged |
| Implementation / later mission | STOP under owner's mandatory prerequisite rule |

The precise missing prerequisite is an accepted conservative total resource derivation and debit protocol for this exact owned wrapper, applied to the synthetic fixture. Existing count and primitive bounds alone cannot discharge it. Resolving this requires a concrete reviewed derivation or a separately authorized bounded contract, not production-policy values.

## Evidence limits and preservation

Review entry contained 318 Git-enumerated tracked/nonignored untracked files, six modified shared documents and two untracked reports/proposals; staging was empty. Existing edits were preserved. The proposal is retained byte-for-byte, as are the account technical/provenance reports, source, tests, configuration and existing evidence. Only this report and additive prefixes to PROJECT_STATUS, ROADMAP, DECISIONS and DEVELOPER_HANDOFF belong to this disposition. Earlier shared-document claims are historical; this new checkpoint supersedes their statement that the recovery contract had not yet been presented.

Final integrity verification: all 314 baseline files outside the four authorized shared documents retain their SHA-256 hashes. The four shared documents retain their complete original byte sequences as suffixes. The only added file in this disposition is this report: 319 enumerated files total, six modified shared documents and three untracked artifacts, with empty staging and unchanged HEAD. The two other modified shared documents and two other untracked artifacts were incoming work. No build/test execution, DB/exchange/credential access, provider registration, installation, staging/commit, cleanup or deletion was performed. Phase 5, O06–O10, detailed D06/D12, S01–S04, historical allocation cause, Cross N and MR-AT-29 are unchanged. **STOP after this disposition; no recovery implementation or later mission begins.**


---

## Resource-budget closure disposition — 2026-12-04, Asia/Dubai

**DESIGN ANALYSIS RECORDED; ORCV-AR-01 AND ORCV-AR-02 REMAIN OPEN. IMPLEMENTATION BLOCKED — OWNER DECISION REQUIRED.**

The owner's new design-only resource-budget closure request authorizes additive analysis, formulas and test design, not implementation or fabricated approval. See the [resource-accounting matrix and derivations](OWNED_RESERVATION_RECOVERY_CONTRACT.md#resource-budget-closure-addendum--2026-12-03). The original reviewed proposal SHA-256 above identifies the historical pre-addendum artifact; the current contract intentionally has appended material and a different hash. Its entire incoming byte sequence is preserved.

The addendum distinguishes peak buffers, distinct evidence, cumulative byte/character visits, cumulative copies/materialization, conservative allocation estimates and logical work. It records actual BP/BC semantics, all CapacityLimits dimensions and their original scopes, exact existing capacity proof/evidence/lifetime formulas, owned record leaf counts, the successful append's 17 integer operations and seven source-level reference constructions, and the extra costs those counts do not cover. It proposes lockstep event/receipt/effect comparison and a fixed-128-bit GUID radix uniqueness structure; that is a design proposal requiring a cost model, not an already implemented or independently accepted algorithm. It also accounts explicitly for registry worst-case lookup and the separate oracle's local budgets and ordered-set work.

The proposed debit protocol precharges complete phase deltas on one monotonic outer accounting state, uses checked nonnegative sums, separates peaks from cumulative caps, and avoids double codec debit through the existing prepaid `Encode(limits,null,...)` path. That path creates no replacement budget. Raw detached preparation and optional oracle work must also be fully prepaid. The protocol is a conditional design proof; its missing costs and cap mappings are not silently supplied by peak fields or PDR-W1.

| Prior finding | Progress established | Remaining blocking evidence |
|---|---|---|
| ORCV-AR-01, full invocation floor | Source algorithms, component counts, explicit formulas, loop/lookup/comparison inventory and full conditional total T are documented | No approved cost/mapping for wrapper fixed checks, comparisons, index nodes, object/copy/result construction; complete effect/output grammar and fixture maximum still unavailable |
| ORCV-AR-02, cumulative debit integration | Internal peak bytes vs additive bridge, fit-only checks, prepaid codec protocol and monotonic induction are specified | Explicit cumulative units/caps and complete phase costs are not approved; a numerical whole-invocation guarantee cannot yet be asserted |

### Exact remaining owner decisions

- **RB-OD-01:** approve the owned-recovery resource grammar, scalar/bit mapping, separate cumulative processing/copy/evidence units and caps, and how the pinned CapacityProfile/additive bridge apply. No peak-to-cumulative substitution is implied.
- **RB-OD-02:** accept a complete conservative source-derived cost model for fixed checks, comparisons, deterministic GUID-index nodes, raw preparation object metadata, copying and final detached output, or authorize a separately bounded/calibrated contract. Existing numeric/codec formulas do not price these new algorithms.
- **RB-OD-03:** define a bounded historical-profile resolution boundary and whether the financial journal oracle is included in the same invocation; if included, require its entire root/event/lookup/set/copy proof, otherwise explicitly approve a separate fixture-only oracle scope.

RB-SPEC-01 (freeze effect/canonical/output grammar) and RB-SPEC-02 (substitute accepted costs, derive simultaneous fixture inequalities and obtain independent disposition) are required design follow-through. They do not authorize selecting arbitrary policy values. The user required OWNER DECISION REQUIRED whenever a necessary numeric bound could not be derived; these items are that stop, not an assertion that new production D06/D12 values are needed.

### Review authorship and validation limits

Session `01a23d37-ae91-7201-aebb-ca5e8721d7e9` authored this new resource-design analysis. Its prior nonauthor review of the historical proposal does not constitute independent nonauthor approval of its own new protocol or cost-model proposals. No independent acceptance is newly recorded. Account-foundation review/provenance remain unchanged.

Boundary-test **design only** covers each accepted maximum/+1, per-buffer versus aggregate exhaustion, repeated codec calls, cross-phase exhaustion including final construction, overflow, Unicode/magnitude adversaries, membership worst cases, registry/oracle scope and rejection with no partial output. No tests, builds, measurements or static/format execution were run. Existing synthetic FX values are configuration evidence only; no exact successful owned fixture size is established.

### Source fingerprints for this analysis

| File | SHA-256 at mission entry |
|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs` | `F3B9DDA751672E2725A191396A650B744842199718C1CADAC352451C34681494` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedCanonical.cs` | `32D0E9EF5DDAA67FE27983BD9EC893725CE8768884FD0CD281855D05083A471F` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/ResourceProof.cs` | `3C3ECE8965D10AFC69230396CBA4024C75569E359D087968906D5B366FE7C876` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityProfile.cs` | `2B9981A14E30475AD7D0F99C5F8AA9A1A04792259D8E16EF818EB4964A4FE705` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs` | `2D8C0B134F72E0CC1C2BE989E8622BA1BE11C1021440FFE5BAC7FE7952E62C94` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs` | `F5545D55791B138C6D1C27E98AD332CFEA65E82D8E0B37E746E6E0772CD3E84E` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityCertificate.cs` | `793B13A0B10B042F1DB449C5B1500596851828A5A10BEC529FE41D11468E1D16` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/CloseReservation.cs` | `7380876C7FA76EFD73F7A2C27BDC0C55145662989BA35756F6D28857DCB988B9` |
| `src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs` | `222A20D4B6261DDD4D1E8E70B632A25CA364235B286393F5671279025684EC70` |
| `src/TradeCore.Application/FinancialArithmetic/Units.cs` | `F51CD5F4E6BFB4C0A3DFC2911483411BA4F3E3804F66CCC63FCF916D81512425` |
| `tests/TradeCore.UnitTests/CapacityTestData.cs` | `F3FA43DDA540B42C43A24F183BADBDAE7D52D1976EB38AD54A04A2D2E51EAC6B` |

Mission entry: 319 Git-enumerated tracked/nonignored untracked files; six modified shared docs, three untracked artifacts, empty staging, HEAD `96cc321425c24d903e2dc243f636849eddf62b84`. This mission changes only the six requested Markdown files by appending material, preserving their complete incoming byte prefixes. It adds no files. The inventory excludes ignored files and is not a storage-integrity claim. No source/test changes, DB/exchange/credential access, staging/commit, cleanup or deletion. Other incoming work, source/configuration, prior reports and evidence are preserved.

**STOP after design analysis. Implementation remains blocked by RB-OD-01–03 and the dependent exact-specification/fixture prerequisites. No later mission starts.**



### Final design-only preservation verification — 2026-12-04

All 313 baseline Git-enumerated files outside the six authorized Markdown documents retain their SHA-256 hashes. Each authorized document retains its complete original bytes as a prefix. File count remains 319; no added/deleted files; staging is empty; HEAD is unchanged. The six status modifications and three untracked artifacts shown by Git include incoming work and are not all newly created by this mission. No build/test execution or evidence generation occurred. The exact unresolved owner decisions above remain the operative stop.
