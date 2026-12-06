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

# TC-EX-G02-M01-A — owned recovery contract proposal

2026-12-03, Asia/Dubai. **PROPOSED — NOT IMPLEMENTED — INDEPENDENT ARCHITECTURE/SECURITY DISPOSITION REQUIRED.**

## Authority and prerequisite

The owner's implementation assignment is attachment `430ccb97-52fd-4375-9601-8f25ecb779a2/Pasted text.txt`. It authorizes a pure deterministic owned reservation recovery verifier, conditional on its mandatory preflight. The account foundation has now received [independent static acceptance](READ_ONLY_ACCOUNT_FOUNDATION_01_INDEPENDENT_REVIEW.md) from reviewer `01a23d37-ae91-7201-aebb-ca5e8721d7e9`. That acceptance does not approve this proposed contract. This proposal supplies a concrete next review artifact, not invented owner approval or an executable implementation.

Owner disposition already supplied: offline supplied-fact verification only; exact ownership/origin/history/head correspondence; immutable complete success or no reconstructed output; no new financial authority. Missing trusted expectation holds. A mismatching newer trusted head rejects the older image. A supplied expectation is not authenticated by this verifier. All prohibitions in the assignment remain binding. No O06–O10, detailed D06/D12, S01–S04 or production policy is selected here.

## Proposed owned image

One image contains an original `ReservationAccountState` checkpoint, original `ReservationAccountingDomain`, explicit original capacity-profile string ID, a versioned owned-image grammar identifier, ordered original reservation changes with their original coherent `ReservationTransactionSnapshot` facts, and separately supplied ordered original `ReservationStageReceipt` and typed effect arrays. All collections are `ImmutableArray`; no arbitrary enumerable is accepted by verification. Immutable record constituents are reused. Canonical evidence uses immutable strings or defensively copied bytes, never caller-owned mutable buffers.

The trusted caller separately supplies the exact original owned checkpoint/domain/profile binding and an expected final owned state, event count and canonical chain head. An image cannot supply its own trusted expectation. Every identity component, including user/account/venue account, parent/stage/reservation/instrument/signal/direction/mode/leg, must match the trusted original. The epoch is unchanged. The capacity profile's original version/hash must match the epoch and domain; its string ID is explicit, never guessed from a GUID or resolved to latest.

The original checkpoint is an existing supplied grant, not an instruction to admit or recreate a grant. Validate nonnegative four-dimensional `Granted = Remaining + Consumed + Released`, positive version/nonempty head and complete original identity. Its exact full content must match the separately supplied trusted original. Missing checkpoint/origin holds without an output.

Each appended event is an original `Consume` or `ReleaseUnused` change. `Admit`, `Grow`, `ReplaceEpoch` and unknown variants reject. Both supported changes must have zero ProtectedClose amount. A release must have original `ConfirmedEntryRemainder` authority; `ConfirmedFlat` is never generated or accepted by this wrapper. Every original snapshot state must equal the preceding reconstructed state, its domain must match the original, and its original writer fence/direction facts must be explicit. Original snapshots contain no preexisting receipt for these append-only events: retransmission/replay does not append another event.

Recompute transitions using existing `PreparedReservationChange.Prepare` in detached local memory. This does not call `IReservationParticipant`, `ICallerOwnedReservationTransaction.Stage`, a journal writer, provider, or any commit interface. Compare the original receipt request and complete next state to the recomputed result. A typed effect binds operation ID, original owner/domain/epoch, previous/next version/head, before/after four-vectors and derived availability delta. Compare every component to the recomputed transition. Exactly one receipt and one effect per event, in the same order, are required; duplicates, omissions, extras or contradictory membership reject.

Pending/UNKNOWN/filled/protective facts remain trusted original obligations: this contract cannot infer their termination from absence of an event. In particular ProtectedClose remains unchanged. This wrapper cannot establish economic disjointness, source authenticity, current fences or current transaction authority from the supplied snapshots. Successful output is an immutable observation with `AuthorizesNewExposure = false` and zero newly released/consumed resources; historical consumed/released totals remain historical facts. It has no conversion to a prepared change or grant. Existing receipt-first transaction replay and caller-owned atomicity are unchanged.

## Canonical and historical resolution proposal

Use the existing strict length-prefixed UTF-8 `BoundedCanonical` codec, with an explicit domain/version tag for this new owned-image grammar. Freeze exact field order before implementation: header (grammar, original profile ID/version/hash, accounting domain, complete original state); then each event (ordinal, previous canonical digest, complete original request, complete original snapshot, original receipt, typed effect). All state/identity/vector fields are included. GUIDs use `D`; nullable LegId has explicit presence and value fields; enums use integer values; financial values remain exact integral units. No culture formatting, Unicode normalization, JSON reinterpretation or rounded financial reconstruction.

Compare supplied original canonical content with recomputed content and chain SHA-256 digests, including final event count and final state. A chain matching a local supplied image establishes consistency only. The independently supplied expected head must match before output publication.

Inspection found `ICapacityProfileRegistry` and pinned capacity grammar constants, but no standalone historical owned-image grammar registry. Proposed v1 supports only its exact retained grammar tag and the explicitly resolved original capacity profile; unsupported/missing tags reject. It must not pretend a new registry already exists. The new outer grammar does not reinterpret existing capacity bytes.

## Resource derivation proposal — decision requiring review

Do not reuse PDR retention quotas as recovery quotas. Use the explicitly supplied original `CapacityProfile.Limits`: `RecoveryOperations` bounds appended events, each event has exactly one receipt/effect, `IdentifierBytes` bounds strings, original integer/numerator/denominator/product limits bound values, and `InputBytes`/`OutputBytes` bound cumulative original/recomputed canonical bytes. Checked count arithmetic rejects overflow. No numerical production default is added. Reuse existing `CapacityTestData.Profile` only as the already documented synthetic fixture profile.

One monotonic `CapacityOperationBudget` covers the whole invocation. All collection traversal, duplicate/membership comparison, magnitude checks, transition recomputation, encoding, hashing and publication must be charged before their modeled work. Existing `BoundedArithmetic`, `BoundedCanonical.Cost` and `ResourceProof` supply numeric/codec bounds. The unresolved point requiring a specific architecture/resource disposition is **the complete conservative cost/floor for the new owned wrapper's structural checks, duplicate/membership processing, detached existing preparation and defensive-copy/publication work**. `RecoveryOperations` alone bounds count; it does not establish those costs. `ResourceProof.Complete` proves the capacity journal grammar, and PDR-W1 proves a different retention grammar. Neither may silently be relabeled as proof of this new wrapper. Do not select arbitrary constants or claim an approved cumulative wrapper proof exists.

If the reviewer cannot derive and approve that full wrapper floor from the existing contracts, this exact prerequisite blocks source implementation under the owner's stop rule. Required disposition: approve an explicitly derived total-cost model and its fixture application, or separately authorize a new bounded wrapper resource contract. This is not a request for production D12 values, RPO/RTO, custody, physical allocation certification or storage investigation.

## Oracle composition and evidence

Offline fixtures compose owned verification with the existing `ReservationRecovery.Recover` oracle over its original `ReservationJournalImage`, `AdmissionEnvelope` and `RecoveryExpectation`. The journal is a separate exact financial/capacity history; do not claim that generic four-vector conservation establishes its settlement economics or invent a margin/risk-to-capacity conversion. Each result must match its own trusted original facts and expected head; a failed side publishes no combined result. Existing journal replay is reused, not replaced. This proposal does not add a production wrapper joining two independently timed stores.

Required focused cases are the assignment's twenty categories, including all identity substitutions, missing/duplicate/reordered membership, original profile/grammar absence, canonical tampering, stale/absent expectation, budgets, atomic rejection, determinism and invariant preservation. Add exact-boundary/one-over tests once a full resource floor is reviewed. Debug/Release affected builds, focused and complete unit suites, and installed applicable static/format checks remain **NOT RUN** because implementation has not passed preflight. No integration/DB execution is authorized.

## Requested disposition and stop boundary

Reviewer must assess the exact scope, origin/head trust, canonical coverage, historical resolution, membership, unsupported authority and cumulative processing floor. Record blocking findings precisely. No acceptance or owner decision is implied by this draft. If any required prerequisite remains unresolved after review, stop the implementation assignment, preserve this proposal and report the exact missing decision. No G02-M02 or later mission follows.


---

## Resource-budget closure addendum — 2026-12-03

**DESIGN ANALYSIS COMPLETE; IMPLEMENTATION BLOCKED — OWNER DECISION REQUIRED.** This addendum is authorized by the owner's “Recovery Contract Resource-Budget Closure” request. It preserves the preceding proposal as historical text. It supersedes any reading of proposal line 35 that silently converts peak byte limits into approved cumulative recovery limits. No wrapper constants, D06/D12 decisions, or independent approval are invented.

### Source anchors and approval vocabulary

Paths below are relative to `src/TradeCore.Application/FinancialArithmetic/`, unless prefixed with `tests/` or `docs/`. They refer to HEAD `96cc321425c24d903e2dc243f636849eddf62b84` and the preserved incoming source bytes.

| Anchor | Actual contract / algorithm |
|---|---|
| RP: `Reservations/ReservationParticipation.cs:13–61,96–177` | Immutable record shapes, four-dimensional vectors, raw detached preparation and record comparisons |
| U: `Units.cs:39–49` | MoneyUnits addition/subtraction delegate to raw BigInteger operators |
| BP: `Capacity/CapacityOperationBudget.cs:12–49` | Fit-only preflight; additive operations/GCD/allocation/work, maximum bits/bytes internally; additive provider bridge |
| BC: `Capacity/BoundedCanonical.cs:14–94` | 256 fields/call; strict UTF-8 length-prefix encoder, per-call cost, SHA and Text conversion; no decoder |
| RF: `Capacity/ResourceProof.cs:16–68` | Numeric-node model, fixed capacity-grammar proof, actual Fits dimensions |
| CP: `Capacity/CapacityProfile.cs:10–31,38–83,103–121` | Caller-selected explicit limits, pinned grammar/cost model, dictionary-backed registry |
| BA: `Capacity/BoundedArithmetic.cs:39–142` | Precharged primitives, negative magnitude handling, Euclid loop |
| RJ: `Capacity/ReservationJournal.cs:31–44,146–235,242–286` | Capacity-journal preparation, evidence encoding and recovery with separate root/per-entry budgets |
| CC: `Capacity/CapacityCertificate.cs:49–59,90–164,175–194`; `Capacity/CloseReservation.cs:42–56,117–145` | Re-derived certificate bounds, finite component loops, rebase verification and registry dependencies |
| FX: `tests/TradeCore.UnitTests/CapacityTestData.cs:10–16` | Existing generous synthetic profile, explicitly no production calibration |
| PDR: `docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md`, operative checkpoint and PDR-W1 section | Accepted O01–O05 TEST-ONLY retention work grammar; no recovery-policy transfer |

“SOURCE-DERIVED” means an algorithm/count or existing limit is established by these bytes; it does not approve the new wrapper's mapping. “CONDITIONAL” is an explicit algebraic design subject to unresolved terms. “OWNER DECISION REQUIRED” means no approved exact wrapper bound/mapping exists. Existing primitive approvals remain scoped to their original grammars.

### Separate quantities; never substitute one for another

Let `p` be the original pinned capacity profile, `L=p.Limits`, `N` the owned event count, `J` the separate oracle event count, `F_j` the flattened canonical field count of codec call j, `b_j` its declared numeric bound, `B_j` its reserved buffer capacity, and `e_j <= B_j` its actual encoded length. Let `a_j` denote supplied original canonical UTF-8 bytes and `u_j` supplied UTF-16 code units. All sums below include repeated passes; all arithmetic is checked before work.

- **Peak input/output**: `P_in=max(a_j)`, `P_out=max(B_j)`. Input DTOs already exist, but reading/validating them still consumes work. UTF-16 input storage is `2*u_j`, not `a_j`. Strict Unicode validation is required before calling lengths equal.
- **Distinct evidence**: `E_in=sum(a_j)` for the distinct supplied header/event evidence items. `E_out=sum(e_j)` only if all recomputed evidence is actually retained. A digest/state-only observation has different retained evidence. Repeated reads do not increase distinct evidence.
- **Cumulative processing**: `R=sum over processing passes of bytes/code-units visited`, with explicit units per pass. It includes validation, encoding, hashing, comparisons and conversions even when the same evidence is visited repeatedly. UTF-16 character visits are recorded separately from UTF-8 byte visits.
- **Cumulative copies/materialization**: `C=sum bytes written/copied by explicit materializations`, including defensive byte copies, full-capacity codec buffers and any output arrays/strings. Allocation estimate `A` also covers object/boxing/trace/tree metadata. `C` and `A` are related but are not equal.
- **Logical processing work**: `W=sum precharged WorkUnits`; this is neither R nor elapsed time. Numeric magnitude, GCD and comparison costs matter even when no canonical bytes are retained.
- **Historical capacity reservations**: `EvidenceBytes`, `EvidenceBytesPerOperation`, `LifetimeWorkUnits` and certificate evidence/work reservations belong to the capacity-journal lifetime grammar. They are not spare recovery fuel. No debit mutates a historical certificate or financial fact.

BP internal Sum uses maximum for both byte fields. BC.Cost returns InputBytes=0 and OutputBytes=B_j. Thus repeated `Encode(sharedBudget,...)` accumulates allocation/work/operations but records `max(B_j)`, not `sum(B_j)`. BP.ChargeResources instead transforms each byte contribution to `Usage.bytes+additional.bytes` under the lock, then uses Sum; it also checks Operations against AllocationSteps. Preflight uses Sum and is not a debit. PrepareWholeOperation fits a standalone proof and is not a reservation. Neither checks lifetime evidence/work budgets. These are source facts, not interchangeable accounting modes.

### Exact resource-accounting matrix

For counts, “maximum” means a necessary ceiling; simultaneous attainability is not implied. Other dimensions may reject an image before its event limit. No “N=RecoveryOperations always succeeds” promise is made.

| Dimension / phase | Authoritative existing limit and grammar | Derived count / formula | Wrapper approval status |
|---|---|---|---|
| Event shape | L.RecoveryOperations, capacity recovery; CP validates <= Int32.MaxValue | Candidate owned constraint `0<=N<=L.RecoveryOperations`; lengths events=receipts=effects=N; three collection lengths checked without traversal; `3N` input slots when each stream visited once | Count source exists; applying its recovery ceiling to owned grammar remains explicit proposed mapping |
| Identifier | L.IdentifierBytes, ASCII IDs in BC/CP | For ASCII identifier length d, `UTF8bytes=d<=L.IdentifierBytes`; scan at most d chars/pass. GUID D representation has 36 ASCII chars; SHA-256 hexadecimal has 64, independently derived from representation; these are not arbitrary policy defaults | SOURCE-DERIVED representation/ID rules; do not impose IdentifierBytes on every hash/string without a schema rule |
| Magnitudes | L.IntegerBits/ProductBits and L.NumeratorBits/DenominatorBits, RF/BA rational grammar | Let b bound all validated raw scalar inputs. Raw append intermediates need at most b+2 bits (three nonnegative summands); version increment at most b+1. A supplied positive scalar is checked by Sign/GetBitLength before equality/formatting. Negative power-of-two handling must follow BA if negatives permitted | OWNER DECISION REQUIRED: typed owned scalar-to-StateBits/IntermediateBits mapping; rational numerator/denominator limits are not automatically four-vector policy |
| Structural leaf visits | No approved owned-grammar fixed-check weight | `V_struct=H_leaf+sum_i Event_leaf_i`, where counts include every optional presence tag and rejection-path check. RP record component counts below establish only the existing subshapes | OWNER DECISION REQUIRED: complete typed effect/output schemas and fixed-check cost model |
| Ordered receipt/effect reconciliation | RP records; no unordered join required | N event/receipt pairs plus N event/effect pairs; compare flattened fields once in lockstep; `V_compare=H_compare+sum_i(RequestLeaves+NextStateLeaves+EffectLeaves+SnapshotStateLeaves+other explicit checks)` | SOURCE-DERIVED linear pair count; complete leaf cost requires schema/comparer enumeration |
| Uniqueness, proposed deterministic algorithm | OperationId is Guid in RP, hence 128 key bits; no approved owned index-node model | A single insert-and-detect binary radix trie visits <=128N key bits and creates <=1+128N nodes including root. No hash collision, sort or second Contains traversal. Fixed key width gives bounded linear time | CONDITIONAL design, not existing implementation; OWNER DECISION REQUIRED for per-node allocation/work model or approved alternative |
| Uniqueness fallback | No pairwise-search implementation selected | Pairwise checks would be `sum(i=0..N-1)i=N(N-1)/2`; with two independent receipt/effect searches, add their full N-squared lookup terms. Compute checked/factored before loops | Not selected; never charge it as N |
| Detached append arithmetic | RP.Valid(state), append branch, U; RF.NodeBytes/NodeWork numeric primitives | Per successful Consume/ReleaseUnused: conservation 8 additions; version 1 addition; Remaining 4 subtractions; Consumed OR Released 4 additions =17 raw integer operations. At most `17N` for one preparation/event. Extra wrapper conservation checks each add 8 more. Arithmetic-only candidate: `A_num=17N*NodeBytes(b+2,fA)`, `W_num=17N*NodeWork(b+2,fW)`; add initial/final wrapper checks separately | SOURCE-DERIVED arithmetic count; candidate transfer of node costs requires explicit model acceptance, comparisons/objects excluded |
| Detached preparation objects | RP:135–158; excludes shared Zero, immutable reused fields and BigInteger internals | Successful append allocates four ReservationAmounts records (two conservation intermediates, Remaining, one history vector), one next-state clone, one prepared object, one stage-result object: seven source-level reference constructions/event. Primitive bytes and runtime metadata are additional | OWNER DECISION REQUIRED: metadata/copy charge; no sizeof/reference-size guess is approved |
| Canonical per-call bytes | BC.FieldBytes and DecimalDigitsUpperBound; BC.MaximumFields=256 | `d(b)=max(1,ceil(30103*b/100000))`; `q(x)=x+digits10(x)+1`, including q(0)=2. `B_j=sum_{f=1..F_j} q(t_f)`, checked; numeric payload upper d(b)+1 includes sign, GUID payload <=36, SHA hex<=64, ASCII ID<=L.IdentifierBytes. Unknown literal/string slots require explicit bounded t_f | SOURCE-DERIVED codec formula; complete B_header/B_event needs frozen complete owned grammar. F_j<=256 and B_j<=Array.MaxLength,L.OutputBytes |
| Codec operation/allocation/work | BC.Cost, supported flat capacity codec | Per call `K_j=(0,0,1,0,(65536+16B_j+32b_j*256)fA,(65536+32B_j+b_j²*256)fW,0,B_j)`; `sum K_j` for all calls, not max. Existing coefficients cover codec/hash/formatting metadata only | SOURCE-DERIVED; coefficients do not price new wrapper traversal/preparation/index |
| Codec pass count | No outer encoder exists | Streaming design with one header call and one event call gives M=1+N, provided every event fits 256 fields. Extra partitions, a second encoding for digest, or retained string conversions add explicit passes. Existing BC hash=true computes digest during the same call, not a second Encode | CONDITIONAL; no universal “16 outer passes” allowance from RF.Complete |
| Canonical decoding | BC exposes Encode, ValidateUnicode, Text; no parser | Recompute-and-compare design needs zero input parsing/decoding loops. Text, if used, is one UTF-8-to-UTF-16 conversion per call; <=e_j output code units, <=2e_j payload bytes. If a wire parser is introduced, all byte-prefix/digit/nesting loops are a new cost graph | No decoder assumed; OWNER DECISION REQUIRED for any new parser bound |
| Explicit byte materialization | BC allocates byte[B_j]; Text; original proposal permits defensive copies | Buffers allocate `sum B_j`, payload/framing writes `sum e_j`; chosen defensive byte copies add their exact lengths; Text payload upper `2*sum e_j`; immutable-array copy adds its element-slot count times a model-specific slot cost. Buffer initialization/internal runtime scratch is covered by conservative codec model, not claimed physically exact | Source lengths derived; wrapper copying coefficients/output shape OWNER DECISION REQUIRED |
| Codec byte processing | BC:64–86; explicit loops plus runtime codec/SHA calls | Per call, field GetByteCount and GetBytes each visit the field text; prefix digits are written once; SHA reads e_j bytes when enabled. Thus source-level inventory is two field-text scans, e_j encoded writes, h_j*e_j hash-input bytes, plus optional Text reading e_j. Do not equate these visits to one distinct evidence byte | SOURCE-DERIVED call/pass inventory; runtime internals use K_j logical bound, not a fabricated exact physical byte count |
| Supplied-vs-recomputed comparison | Original canonical strings or defensive bytes | Length check first; byte comparison reads <=2*min(a_j,e_j) operand bytes; ordinal string comparison visits <=min(u_j,v_j) character pairs, i.e. <=2*min(u_j,v_j) character visits. Precharge full equal-length worst case even for late mismatch | Conditional wrapper comparison model; conversion/validation visits charged separately |
| Cumulative input/output | BP additive bridge supports cumulative usage; historical internal bytes are peaks | New candidate sums `I=sum I_phase`, `O=sum O_phase`; retain independent P_in/P_out peak tests. Every repeated processing/copy pass has a named attribution. No source rule derives C_in or C_out for this owned grammar from the peak codec ceilings | OWNER DECISION REQUIRED: adopt explicit cumulative caps/mapping and units; never silently set them equal to peaks |
| Operations/GCD/work/allocation | L.Operations,GcdSteps,WorkUnits,EstimatedBytes in RF.Fits; AllocationSteps additionally in BP.ChargeResources | Total vector is sum of every phase's O,G,A,W and maximum of bit bounds. BP bridge implies `O<=min(L.Operations,L.AllocationSteps)`. Owned raw append has no GCD; capacity oracle rational steps do. `W_total=W_header+sum(W_membership+W_prepare+W_codec+W_compare)+W_publish+W_oracle` | Existing ceilings source-derived; total undefined until all wrapper terms accepted |
| Evidence/lifetime work | L.EvidenceBytes, EvidenceBytesPerOperation,LifetimeWorkUnits, CC admission reservations/RJ checkpoint | Existing capacity grammar derives Certificate/Checkpoint/Operation/BaseBytes and reserves lifetime work; RJ increments historical charges by those exact costs. Owned `E_in/E_out` above cannot consume that reservation | OWNER DECISION REQUIRED if owned retained-evidence cap is required; no budget replenishment from financial history |
| Final detached observation | No output type exists; nonauthority flags fixed by proposal | `C_publish=copyBytes(output)+slotCopies(output)`; `A_publish/W_publish` include record construction and every retained array/string. Reuse validated immutable constituents where possible. If result contains no event history, do not charge N array copies that are never made; conversely charge all history copies if retained | OWNER DECISION REQUIRED: output schema/cost; no approved numeric floor follows from “immutable” |
| Registry calls | CP registry Find dictionary; interface allows arbitrary implementation | Concrete dictionary hash/compare cost depends on identifier lengths and registry cardinality R; adversarial collisions can cause O(R) probes/call. No R limit or external-provider execution budget exists in interface | OWNER DECISION REQUIRED: bounded concrete lookup or explicitly approved pre-resolved trusted-profile boundary; no assumed O(1) guarantee |
| Oracle composition | RJ.Recover; RF.Complete per certificate grammar | Existing implementation uses root plus J per-event budgets and an ImmutableSortedSet; it does not expose a shared outer budget. Full bound must include root validation, all proof/codec/preparation steps, profile lookups, set operations and final comparison | OWNER DECISION REQUIRED for included outer oracle scope and complete conservative bound; otherwise specify separately budgeted fixture oracle outside invocation explicitly |

### Existing record leaf counts and preparation proof

For auditability, flatten RP records without omitting duplicate occurrences: owner=3 GUID leaves; signal=2; identity=13 slots (nine GUIDs, direction, mode, nullable-Leg presence and value); epoch=4; accounting domain=3; amounts=4; account state=35 (identity13+epoch4+version/head2+four vectors16); change=25 (operation1+identity13+epoch4+expected version/head2+kind1+amount4); receipt=60 (change25+state35). A supported snapshot with present state and absent receipt has 49 slots (state-presence1+state35+receipt-presence1+available4+domain3+aggregate version1+current fence1+dependent-exposure1+release authority1+parent risk1). Absent optional values use explicit presence, and a frozen schema must define their value slots consistently.

Those counts do not finish the outer grammar: the typed effect and detached output do not exist; the placement of original writer-fence/directions, canonical originals and header tags must be fixed. Thus no falsely exact F_event or successful fixture maximum is printed. RP.Prepare's append path also scans up to three 64-character profile hashes (Valid(change.Epoch), Valid(state.Epoch), IsCompatible), performs record equality, vector Fits and sign tests. The 17-operation arithmetic derivation excludes these scans/checks and wrapper-owned reconciliation. It excludes Admit, Grow, ReplaceEpoch and receipt-replay branches because the wrapper must reject them before Prepare. Invalid append paths cannot do more append arithmetic than the successful path; resource charging must still cover the complete chosen worst-case stage before entering it.

For b-bit nonnegative inputs, two conservation sums can reach b+2 bits even for an inconsistent supplied state; therefore do not use conservation success to justify an intermediate bound before checking it. Raw Prepare provides no metering. Do not call IsValidFor as a free validation: it calls Prepare again (RP:86–94), so any such additional call adds the full preparation cost.

### Loop, lookup and comparison inventory

- **Owned wrapper proposed traversal:** inspect ImmutableArray lengths/default state in constant shape work; no arbitrary IEnumerable materialization. Visit each event with matching receipt/effect once. Validate lengths/magnitudes before record equality, Unicode scans, hashing or indexes. Do not LINQ-sort, group, repeatedly search arrays, or recursively compare an unbounded graph. Each fixed record graph is acyclic by the existing types.
- **Uniqueness:** bounded GUID radix insertion above is the preferred deterministic linear proposal; it is not represented as an existing approved implementation. A HashSet alone supplies no worst-case linear guarantee. If the eventual implementation instead retains pairwise searches, charge N(N-1)/2 GUID comparisons, plus all nested receipt/effect searches, before loops.
- **Codec:** FieldBytes' decimal-length loop has digits10(x)-1 divisions for x>0; zero executes none. Encode loops over F_j<=256 fields, plus each length-prefix digit. UTF-8 counting/encoding, decimal formatting, SHA, and Text are separate traversals covered only by the actual codec model. DecimalDigitsUpperBound is constant checked arithmetic. No decoder or sorting operation is present.
- **Numeric:** owned append has straight-line operations as derived above. BA.Gcd loops with <=2b+1 remainder steps per normalization under RF's proof; ForBits allows 24 normalizations, hence G=24(2b+1), O=512+G+72. These constants belong to that complete numeric grammar; multiplying an unexamined wrapper by ForBits is not a derivation.
- **ResourceProof:** Complete scans exactly five history magnitudes, then prices that grammar's numeric allowance, 16 codec passes, and one IndexCost. “16” and the <=64 AVL-level index allowance cannot be imported as owned traversal/field/output costs.
- **Registry/profile:** existing profile construction validates metadata, scans assumptions for control characters and hashes once; registry construction enumerates and copies all configured profiles. Neither should occur per event under a claim that only recovery was charged. Find uses dictionary behavior described in the matrix; arbitrary interface implementations have no algorithmic bound.
- **Separate oracle:** RJ has one loop over J entries and two ordered-set operations per successful event (Contains then Add). Conservative structural ceiling without borrowing a runtime balancing constant is <=i visited search nodes per operation at entry i with i existing keys, hence <=J(J-1) search-node visits over both searches; charge comparisons with worst-case equal prefixes of bounded ASCII IDs. Tree copying/rebalancing and runtime node metadata are additional costs, not proved by that search bound. Balanced O(J log J) behavior is not a substitute for an accepted debit model.
- **Oracle nested work:** each entry resolves a profile, derives proof, hashes a request, validates checkpoint, reduces or rebases, encodes evidence, compares full expected entry, adds the ID and constructs a state. Root restore verifies a certificate by recomputation. CC has finite component scans (21 envelope components, four anchor components), and RF's five-value scan; rebase invokes admission and restore. BA's GCD is the variable inner loop. Full record equality includes canonical strings; a malformed oversized supplied entry must not be allowed to trigger an uncharged scan. Existing recovery provides no outer cost hook and uses a new step budget each iteration. No total wrapper proof is claimed for a direct call to it.

### Monotonic debit protocol — specified mechanics, pending cost/policy acceptance

This protocol resolves the API ambiguity as a design; it does not supply missing coefficients or approve caps.

1. Establish one outer invocation accounting state, original pinned profile, immutable bounded input shapes and immutable approved cap vector. No event, codec, preparation, result or rejection phase creates a replacement outer budget. Configuration/profile creation is an explicitly defined prerequisite boundary, not an implicit free phase.
2. Before expensive work, compute a conservative stage delta from bounded lengths/counts and bit sizes only. A delta names operations, GCD, logical allocation/work, cumulative input/output/materialization/processing attribution, and peak bit/buffer requirements. Check cheap scalar bounds before dereferencing malformed fields; no magnitude negation or string/array scan to discover the bound before charging its worst case.
3. Compute every candidate sum/product with checked arithmetic before mutation or allocation. Enforce each dimension's cap, and BC's Array.MaxLength and 256-field bounds, before its fields factory. Counts that exceed Int64/Int32 representation reject; never saturate, wrap or convert to floating point. No result or usage update is published on a failed reservation. Successful earlier charges remain consumed on later rejection; there is no refund/retry fuel.
4. Use BP.ChargeResources for the fully derived phase vector when mapping to its existing dimensions. All outer charges go through this additive path. Preserve independent peak tests. Additional logical byte counters/caps require an explicit accepted model; they cannot be hidden in WorkUnits or estimated bytes with no conversion.
5. For a codec stage, reserve K_j plus wrapper input-validation/comparison/copy costs once on the outer budget, then invoke the existing internal `Encode(L,null,...)` overload as a **prepaid computation**. Its Fits check is retained but its null budget does not debit again, create a new budget, reset usage or grant additional fuel. Fields factories contain only the frozen bounded projection; unknown factory work is forbidden. This avoids counting K_j twice and avoids mixing internal peak byte aggregation into the cumulative ledger. If shared-budget Encode is chosen instead, a separately proved split-debit schedule is required; never charge full K_j externally and internally and call that an exact boundary.
6. Raw Prepare is another prepaid computation: precharge all 17 numeric nodes plus every structural/comparison/object cost; validate all operands first. No additional unpriced IsValidFor, result cloning or late canonical conversion is allowed.
7. For optional oracle work, either derive and reserve its **entire** outer cost before entering the existing API (whose local checks never replenish the outer reservation), or formally define the fixture oracle as a separate operation outside the verifier's invocation contract. A direct unpriced oracle call is forbidden. This scope decision must be explicit, not an after-the-fact escape from accounting.
8. Reserve final result construction/copies before constructing the detached observation. Publish exactly one immutable nonauthority result only after all validations and reservations succeed. On any failure publish no reconstructed state, history, prepared change or partially populated output. Budget diagnostics contain counts/reasons, no financial state.

The debit schedule is monotonic by induction: initial usage zero; each successful phase adds a nonnegative checked delta; failed phases change neither usage nor outputs; no transition subtracts usage. Maximum bit/peak fields only increase. With a precharge that dominates a phase's complete graph, cumulative usage dominates actual modeled work. The induction is conditional on the still-missing full graph/coefficient proof. It must not be reported as a completed numerical guarantee.

### Boundary-test design — NOT EXECUTED

All cases are design requirements only. “Maximum” below is the final accepted bound for the named dimension, not an invented number. Where other constraints make that exact bound unattainable by a whole image, test the reservation/guard boundary directly and separately test the maximum realizable complete fixture derived from all constraints.

| Case | Required observations |
|---|---|
| Counts/default arrays | N=0; exactly accepted N ceiling; N+1; receipt/effect lengths N-1,N+1; default arrays; reject before traversal when shape fails |
| Scalars | Largest permitted nonnegative magnitude and one bit over; version increment at boundary; conservation intermediate requiring b+2; negative values and negative power-of-two if a signed field is supported |
| Identifiers/Unicode | Exactly ID ceiling and +1; common-prefix IDs; malformed surrogate at start/end; canonical UTF-16 and UTF-8 sizes differ; no precharge bypass through hash/profile strings |
| Fields/buffers | F=256 and 257 at codec boundary; exact derived B_j and one byte short; per-buffer array maximum and one over without allocating enormous fixtures; all prefix digit-length transitions |
| Each cumulative dimension | Exact cap success for a valid reservation, +1 rejection for operations, GCD, A,W,I,O and any approved R/C/E limits; every failure leaves usage/output unchanged for that attempted debit |
| Repeated codec calls | Each B_j fits peak; sum exceeds cumulative cap; header fits, subsequent event exhausts; later comparison or Text copy exhausts; hash=true is one encoding call; no reset by a null-budget prepaid codec |
| Cross-phase exhaustion | Shape, uniqueness, preparation, codec and publication independently fit but aggregate exceeds; exhaust at each phase and at final-result construction; previous charges remain consumed |
| Overflow | Checked N products, 3N, trie nodes, N(N-1)/2 if used, sums B_j, b², safety factors, prefix bounds, and Int64 usage+delta; reject before fields factory, index allocation or Prepare |
| Membership adversaries | Last duplicate GUID, all GUIDs share 127-bit prefix, reversed/missing/extra receipt/effect, identical payload with substituted operation ID, late leaf mismatch; full worst-case comparison/index charge |
| Registry/oracle | Missing version/hash, colliding IDs in bounded approved registry, unsupported custom registry boundary; J max/+1; root/event failures; aggregate oracle exhaustion; separate local budgets cannot replenish outer allowance |
| Result copying | Every defensive-copy path and retained output array; caller mutable bytes cannot affect successful result; immutable string/record reuse is accounted consistently |
| Atomic rejection/determinism | Fault each precharge/validation stage including final expected-head check and final result reservation; no partial output; same bounded facts yield same digest/state and deterministic modeled usage |

Existing FX values may be quoted only as synthetic profile configuration. Its 2,000,000 RecoveryOperations, 1,000,000 AllocationSteps, and other generous limits are not a proved owned fixture capacity. For example, even codecs alone require at least N+1 operation debits for the one-header/one-event scheme, and preparation/index/copies consume additional dimensions. Do not pick a convenient event count, widen a limit, or claim exact boundaries passed. The fixture's realizable maximum is `max n such that every accepted total-cost inequality holds`; that expression cannot be numerically evaluated until the missing terms below are accepted.

### Remaining exact decisions and closure disposition

| ID | Exact missing decision / deliverable | Status |
|---|---|---|
| RB-OD-01 | Adopt an explicit owned-recovery resource grammar and scalar mapping: magnitude/peak limits, cumulative I/O processing/copy/evidence units and caps; decide whether the existing pinned limits/additive bridge apply with additional conservative restrictions or a separately versioned wrapper contract is required. No number follows automatically from peak fields | OWNER DECISION REQUIRED |
| RB-OD-02 | Accept a conservative source-derived cost model for fixed checks, comparisons, GUID index nodes, raw preparation object metadata, immutable materialization and final observation. Choose approved primitive/model conversions or authorize a new calibrated bounded contract; no fixed-check/node weights are supplied by the existing approved owned contracts | OWNER DECISION REQUIRED |
| RB-OD-03 | Define bounded historical-profile resolution and whether oracle composition belongs to the same invocation; if included, accept the entire registry/root/per-event/set/copy cost proof or explicitly authorize a separately budgeted fixture-only oracle boundary | OWNER DECISION REQUIRED |
| RB-SPEC-01 | Freeze the typed effect, canonical field order/presence slots, all wrapper checks, result shape and retained evidence policy; substitute their actual counts into the formulas and prove each call <=256 fields | Required design specification before numerical closure; not a request for D06/D12 policy |
| RB-SPEC-02 | Apply accepted costs/caps to FX, derive all simultaneous inequalities, publish exact realizable fixture maxima and per-dimension guard boundaries, then obtain independent disposition of the resulting exact design | Blocked by RB-OD-01–03 and RB-SPEC-01; no tests run |

**ORCV-AR-01 remains OPEN:** exact source-derived subcounts and codec formulas are now recorded, but the complete accepted invocation cost graph/floor is unavailable. **ORCV-AR-02 remains OPEN:** peak/cumulative semantics and an unambiguous prepaid additive protocol are specified, but its cumulative units/caps and full cost coverage are not approved.

The same session that previously reviewed the proposal now authors this resource-design addendum; that fact cannot be used as independent nonauthor approval of the new design. The preceding independent disposition remains historical and unaltered. Required additional review must follow actual scoped contribution eligibility.

Design-only stop: no source/test edits, builds/tests, DB/exchange/credential access, staging/commits, cleanup or deletion. Account-foundation acceptance and existing Phase 5/O06–O10/D06/D12/S01–S04/MR-AT-29 gates remain unchanged. **Stop after recording these remaining owner decisions; implementation remains blocked.**


### Capacity-grammar equations retained without scope transfer

The following close the source-formula inventory; they do not fill the missing owned-wrapper terms. All operations shown are checked in the source where derived.

With q and d defined above, BC.EvidenceRequirements.Derive gives, for capacity state bits s:
`num=q(d(s)+2)`, `id=q(L.IdentifierBytes)`,
`Cert=4096+128*num+q(e.ScopeId.Length)+q(p.Id.Length)`,
`Checkpoint=2048+24*num+2*id`,
`Operation=4096+48*num+4*id+Checkpoint+Cert`,
`Base=Cert+Checkpoint+Operation+256`.
These spare-slot constants are authoritative for that checkpoint/receipt grammar only.

RF.Complete derives `h=2*p.AdmissionAnchorBits+857`;
`s=max(h,256,bitlen(e.HistoricalFeeUnits)+3,bitlen(e.HistoricalCreditUnits)+3,bitlen(e.HistoricalDebitUnits)+3,bitlen(e.RetainedEvidenceBytes)+3,bitlen(e.RetainedWorkUnits)+3)`;
`w=2*s+2`.
Let `G=24*(2*w+1)`, `O_num=512+G+72`,
`NB(w)=(256+32*ceil(w/8))*L.AllocationSafetyFactor`,
`NW(w)=(1+w*w)*L.WorkSafetyFactor`.
Then `A_num=O_num*NB(w)`, `W_num=O_num*NW(w)`.
Let `K=BC.Cost(max(Operation,Cert),s+1,L)` and
`IX_A=(65536+128*L.IdentifierBytes)*L.AllocationSafetyFactor`,
`IX_W=(65536+512*L.IdentifierBytes)*L.WorkSafetyFactor`.
Complete returns:
`StateBits=s`, `IntermediateBits=w`, `Operations=O_num+32`, `GcdSteps=G`,
`EstimatedBytes=A_num+16*K.EstimatedBytes+IX_A`,
`WorkUnits=W_num+16*K.WorkUnits+IX_W`,
`InputBytes=4096+64*(w+2)+e.ScopeId.Length+L.IdentifierBytes`,
`OutputBytes=max(Operation,Cert)`.
These last two are size allowances, not sums of sixteen codec passes. IndexCost itself has Operations=1 and zero byte fields. The fixed graph allowance is not a count of the new wrapper's comparisons.

CC admission sets `steps=e.Anchor.Quantity/ e.QuantityStepUnits` after exact divisibility checks and `reservedOperations=steps+1`. Its historical reservations are
`reservedWork=e.RetainedWorkUnits+(reservedOperations+1)*proof.WorkUnits`,
`reservedEvidence=e.RetainedEvidenceBytes+Base+reservedOperations*Operation`.
It tests steps<=L.AllocationSteps, steps+e.RetainedOperations+1<=L.RecoveryOperations, Operation<=L.EvidenceBytesPerOperation, reservedWork<=L.LifetimeWorkUnits, and reservedEvidence<=L.EvidenceBytes. For a reduction RJ adds the current Operation and proof.WorkUnits to historical charges; for rebase it adds the new Base and new proof.WorkUnits. None of these formulas grants the owned verifier lifetime recovery work or releases any protected allowance.

Full conditional owned accounting must instead use
`T = T_shape + T_original + T_index + sum_i(T_eventChecks_i + T_prepare_i + T_codec_i + T_compare_i) + T_finalChecks + T_publish + T_oracle`,
with additive counters for O/G/A/W and separately defined cumulative byte visits/copies/evidence, plus maximum bits/peak buffers. Each T term must identify its complete bounded algorithm and every rejection path. No term may be set to zero solely because an existing primitive does not charge it.

For a fixed fully specified cost vector, the exact attainable event ceiling is the largest integer n satisfying all of: cardinality/schema constraints; all individual bit/peak/field checks; total O<=Operations and (when using ChargeResources) O<=AllocationSteps; total G<=GcdSteps; total A<=EstimatedBytes; total W<=WorkUnits; all approved cumulative I/O/R/C/E inequalities; and safe representability of every intermediate. This is an intersection of constraints, not just RecoveryOperations. A maximum-plus-one case may exercise a guard without being a valid financial image.




### Explicit comparison ceiling and evidence-preservation result

For a frozen lockstep comparison schedule that performs each of the following once, the existing subshapes yield: receipt.Request versus original change <=25N leaf comparisons; receipt.Next versus recomputed state <=35N; original snapshot.State versus preceding state <=35N; trusted original and final state comparisons <=70 more. The subtotal is **95N+70 leaf comparisons**, not including typed effects or other explicitly required domain/profile/fence/head checks. Full comparison count is therefore `95N+70 + N*F_effect_compare + V_other` for that schedule. F_effect_compare and V_other must be enumerated from the frozen schema/validation order before calling this a complete maximum. Early mismatch only reduces actual visits; reserve the full maximum. A BigInteger leaf may require comparison across its bounded limbs, and a string leaf across its entire bounded equal prefix; a leaf is not automatically one approved WorkUnit.

Verification for this design-only mission: all 313 baseline Git-enumerated files outside the six authorized documents have unchanged SHA-256 hashes. All six authorized documents retain their complete incoming bytes as prefixes. There are still 319 enumerated files, no additions/deletions, empty staging and unchanged HEAD. No source/test/build/evidence-generation command was executed. These inventory checks are documentation preservation checks, not executable financial validation.
