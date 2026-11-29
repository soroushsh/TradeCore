# Stage 3B Decision and Architecture Preparation — original report archive

Archived 2026-11-29 (Asia/Dubai) during documentation synchronization. Source: Codex chat `01a228a8-d265-70e1-85ec-739812968412`, assistant message `msg_05ddde051ea8d6e7016b0c7729897487d2a0f3f5d35e0e5a58`, retrieved through read_thread. The complete available final report below is preserved verbatim as text; its claims, line anchors, historical paths, qualifications and verdict belong to that assignment. No original report text was reconstructed. Historical line anchors may move after additive documentation updates.

Current authority: **F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW**. Historical REQUEST CHANGES verdicts are preserved; neither remediation nor this archive supplies new acceptance. Newly proposed policies in the design report are **PROPOSED — PENDING OWNER APPROVAL**; recorded approved portions remain approved. See [current pending register](PHASE5_STAGE3B_PENDING_DECISIONS.md) and [synchronization record](DOCUMENTATION_SYNCHRONIZATION_20261129.md). The older report's no-file-change statement describes its original assignment, not this archival task.

<!-- BEGIN VERBATIM ORIGINAL REPORT -->

Design preparation is complete. Everything below is a **proposal**, not approval, implementation, or independent acceptance.

The checkpoint remains `main` at `e4a52f8c3658d695412f7fb11c3c91764a51df6e`, with nine modified tracked files, 30 untracked paths, zero staged files, one worktree, and 265 project files. **F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW** remains the acceptance checkpoint. The 1,448 Debug and Release passes are retained results; nothing was built or tested here.

The shared agreement remains unchanged: one authoritative repository, sequential work, interchangeable development-team members, preservation of incoming work, and no self-acceptance. Stage 3A.2.1’s recorded acceptance remains intact.

**1. Stage 3B.1 remaining conformance matrix**

The draft distinguishes **3B.1 pure conformance** from **3B.2 schema/security preparation**, subsequent PostgreSQL implementation, and later complete financial integration. Consequently, a missing scheduler or database writer is not automatically an unfinished requirement of the original small offline slice.

Source identifiers below resolve to exact files and line anchors in section 11.

| Requirement and authority | Delivered implementation | Remaining behavior or evidence | Invariant and proposed boundary | Dependencies and deterministic acceptance |
|---|---|---|---|---|
| **Expiration — R2 §12; R4 D01; R3 C6** | Generic `ReleaseUnused`; no receipt timestamp, deadline, expiry state, or clock facts in C1. | Pure deadline eligibility and expiry/cancel/fill transition contract; evidence that retries, edits, stage activation, restart, and Play cannot extend the original deadline. | Expiration blocks further local entry eligibility. It does not prove external cancellation or release filled exposure. Add trusted deadline facts and a pure transition evaluator; scheduling remains later work. | D01 boundary choices; authenticated receipt facts; D02 release proof. A01–A03 must cover equality, delay, restart, both race orders, and unchanged protection. |
| **Cancellation — R4 D02; R5 conservation** | Release requires caller-provided `ConfirmedEntryRemainder` or `ConfirmedFlat`. UNKNOWN has no release authority. | The owned facts and exact entitlement that justify those authorities are not derived by this slice. No cancel-request/confirmed/UNKNOWN lifecycle or fee-buffer attribution exists. | Release only the confirmed unused obligation, once. Never refund executed fees or infer flatness from cancellation. Introduce typed cancellation evidence and exact release preparation, separate from transport. | Final order/fill facts; fee/buffer policy; caller transaction. A03–A05 must reject requests, acknowledgements, and UNKNOWN as release proof. |
| **Partial fills — R3 §§4.3, 5; R8** | `Consume` conserves four amounts. Accepted older arithmetic handles partial reductions and exact settlement. | No owned bridge from actual fill quantity to pending/open allocations, fee attribution, dependent protection, or stage state. Generic amount consumption alone does not establish correct financial attribution. | Actual fills determine quantity and economic changes. Pending-to-open transfer must not charge the same margin/risk twice. Add a pure adapter around accepted arithmetic, not another settlement formula. | Trusted fill identity, pinned metadata, approved allocation model. A04–A06 compare partitions and both directions against the existing exact oracle. |
| **Protected releases — R4 D03; C1:143–149** | Protected amount release rejects dependent exposure and requires confirmed flatness. | No explicit obligation-to-position/protection binding, certificate verification, or proof that all pending/UNKNOWN dependent exposure is resolved. | Entry expiry, lease expiry, Stop, or process failure cannot reclaim resources needed by dependent exposure. Model dependencies explicitly; derive release eligibility from authoritative facts. | D03 provisioning; D02 reconciliation; D12 recovery. A05/A07 require retained obligations through partial fills, uncertainty, and restart. |
| **Failed growth/replacement/rebase — R2 §§4,12; R4 D03/D09** | `Grow` and `ReplaceEpoch` deliberately reject. Old `CloseReservation.TryRebase` and journal tests provide separate offline rebase behavior. | No owned transaction-participant bridge to successor certification. Current rejection tests do not establish rollback after a future successor has been provisionally prepared. | Failed successor preparation must leave old epoch, consumption, fees, history, and close resources intact. Keep success unsupported initially; add failure-conformance cases using the accepted oracle. | Certified successor contract and separately authorized scope before enabling replacement. A08 covers preparation failure, participant failure, and close/rebase competition. Successful replacement is **not** required for a restricted slice that explicitly rejects it. |
| **Profile compatibility — R6 §P2-02; C1:24–28** | Exact profile ID/version/hash equality across all four dimensions; distinct epoch IDs may share that triple. Domain remains bound when balances become empty. | Durable provenance, unit definitions, profile retention, and a bridge between the new UUID profile identity and the older textual capacity-profile identity. | No compatibility by similar names, hash syntax, equal balances, or equal limits. Use immutable explicit identity mapping and separate domain balances. | Archived canonical profile bytes and approved capacity model. A09 tests every changed triple component, restored empty pools, missing history, and original receipt replay. Cross-profile conversion remains deliberately unsupported. |
| **Replay — R2 §7; R8 replay amendment** | Complete request-record equality; receipt-before-version/domain checks within the trusted offline boundary. | Bounded persistent canonical encoding, authenticated committed provenance, operation/fill uniqueness across facades, and owned historical replay integration. | Replay returns the original committed result and creates no new capacity, posting, fee, or outbox intent. Preserve existing hash grammars. | D06 outcome resolution; D12 authority; immutable profiles. A10–A12 cover changed payload, stale current state, closed positions, historical profiles, and lost acknowledgement. |
| **Recovery — R2 §7; R4 D12** | Older capacity recovery verifies a supplied trusted root/head. New owned participant has no persistent recovery model. | Owned checkpoint completeness, receipt/event correspondence, restore generation, independent expected head, and bounded restart reconstruction. | Restart cannot mint new grants, reset consumption, discard UNKNOWN, or treat a self-consistent old image as current authority. Add a pure owned recovery-verification contract first. | D12 trust choice and retained original profiles. A13–A16 distinguish corruption, truncation, old valid restore, and unavailable independent authority. |
| **Resource and aggregate conformance — R2 §§3,9; R5 scope** | Four exact scalar dimensions, account ceiling, parent lifetime grants, and an aggregate extension declaration. | No full resource-vector integration or implementation of all user/venue/instrument/channel/strategy/direction/period aggregates. Host input bounding is assumed. | Preserve separate financial, logical, protected, and operational units. Include filled/pending/UNKNOWN commitments; no automatic lifetime-grant recycling. | Certified scope and supplied trusted aggregate facts. A17/A18 prove conservation and rejection without pretending the extension declaration implements all product gates. |
| **Whole-caller lifecycle — R7; C2** | Gate-serialized lifecycle, private validated preparation, staging revalidation, detached publication, rollback-only failures, CAS and fencing. | Independent acceptance remains pending; no PostgreSQL evidence exists. | Participants cannot begin or commit independently. Prepared receipts are provisional. | Nonauthor F1/F2 review first. Preserve existing lifecycle regressions; A19/A20 later establish database behavior using independent connections. |

The current reservation accounting equation is:

`Granted = Remaining + Consumed + Released`

Its fixture availability equation is entitlement accounting. It must not be substituted for a real cash ledger: consuming a pending margin reservation may transfer encumbrance to an open position, while economic cash, fees, liabilities, and subsequent margin release require their own exact postings.

**2. D06 retry and UNKNOWN-outcome proposal**

Recommend an explicit outcome state machine:

`NotStarted → Attempting → Committed / KnownAborted / UNKNOWN`

An operational incident or pending state is not a financial success receipt.

| Failure category | Proposed treatment |
|---|---|
| PostgreSQL `40001` serialization failure | Retry the complete transaction after rollback, within the operation’s retained budget. |
| PostgreSQL `40P01` deadlock | Same whole-transaction treatment; retain diagnostic lock categories and investigate recurring paths. |
| Known lock timeout | Retry only after the transaction is definitively aborted and the failure is classified as contention. |
| Connection failure before any transaction or mutation | May retry when absence of effects is established. |
| Connection loss during commit, commit timeout, ambiguous cancellation | **UNKNOWN**. Resolve the original operation before further mutation. |
| Receipt/fill unique violation | Abort, then resolve that exact identity. Return replay or payload conflict. Do not classify all uniqueness failures as transient. |
| Stale business version/head | Re-resolve the receipt, then return conflict if the original request is stale. Do not silently replace its expected versions. |
| Ownership, authorization, invalid input, unsupported domain, insufficient admission capacity, precision/canonical failure | No automatic retry. |
| Corrupt history, incompatible profile, stale generation/fence, conservation failure | Fail closed and escalate. |
| Unknown external exchange submit/cancel | Reconcile through the verified adapter. Never blindly resubmit. |

PostgreSQL identifies `40001` and `40P01` as retry candidates and requires retrying all transaction logic, including decisions about statements and values. Its documentation cautions against blanket retries of other errors. [PostgreSQL serialization failure handling](https://www.postgresql.org/docs/18/mvcc-serialization-failure-handling.html)

**Recommended numerical defaults — all require owner approval and calibration:**

| Setting | Proposed initial restricted-slice default |
|---|---|
| Financial attempts | **3 total**, including the initial attempt |
| Overall elapsed budget | **5 seconds**, including queueing, locks, evaluation, receipt resolution, and backoff |
| Attempt ceiling | **1.5 seconds**, bounded further by remaining overall time |
| Lock timeout | **250 milliseconds** |
| Statement timeout | **1 second**, bounded by remaining attempt time |
| Backoff | Full jitter in `[0, min(200 ms, 50 ms × 2^(retry ordinal−1))]` |
| Automatic budget renewal after restart | **None** |

These are initial operational recommendations, not evidence that the exact financial path completes within them. CPU work also needs the pinned arithmetic/resource budget; cancellation alone does not make an arbitrary computation bounded.

Each retry must:

1. Use a fresh caller-owned transaction and snapshot.
2. Preserve operation ID, original canonical payload, source-fill identity, expected business versions, and pinned command facts.
3. Resolve the receipt before rejecting stale present state.
4. Re-read and revalidate all applicable financial facts.
5. Roll back the entire write-set on failure.
6. Release locks before backoff.

An internal CAS expectation may come from the fresh snapshot. An expected version that is part of the original command remains part of that command; changing it is a revised request, not a transparent retry.

**UNKNOWN resolution:** use a fresh authoritative connection to the current verified generation. Resolve under the same financial authority locks, allowing the earlier writer to finish. A missing receipt in an old snapshot, replica, restored database, or while the original transaction remains unresolved is insufficient proof of rollback. Under SERIALIZABLE, a waiter may need another fresh transaction after an abort rather than continuing with its original snapshot.

Once the earlier attempt has definitively ended:

- Matching receipt: return its original result.
- Different payload: conflict.
- No receipt, verified authority, and proven aborted attempt: retry only within the remaining budget.
- Authority or outcome still uncertain: remain UNKNOWN.

Persist attempt charges and the original deadline **before** starting financial attempts through separately bounded operational records. Those records grant no financial authority. Restart must not replenish attempts or extend deadlines. An unresolved started attempt is resolved before another begins. Clock uncertainty across restart cannot create a fresh time allowance.

For growth, exhaustion or UNKNOWN blocks affected admission, including dependent shared aggregates where necessary. For protected closes, retain the obligation, preserve effective protection, prioritize resolution, and escalate to the designated operator. Do not consume committed protected-close allowance merely because an attempt failed. A conflicting close on the same uncertain position must wait for resolution; independently verified reductions elsewhere need not be stopped indiscriminately. Any emergency alternative remains subject to the separately certified D05 workflow.

**3. D12 recovery and restore-trust proposal**

Recommend **committed PostgreSQL authority for ordinary crash recovery**, combined with **independent backup/evidence and a controlled disaster-restore gate** for the first restricted persistent slice.

| Option | What it establishes | Limitation | Recommendation |
|---|---|---|---|
| Database-only crash recovery | Recovery of committed database state under stated durability assumptions | Cannot independently detect restoration of an entirely older valid database | Necessary foundation; insufficient disaster-restore trust |
| Independent base backup/WAL plus committed evidence exports | Restore capability, independently retained history, and comparison against expected committed heads | Asynchronous export/archive tail can be missing; requires controlled reconciliation | Recommended initial architecture |
| Independent attestation before acknowledgement | Can support a stronger acknowledged-operation retention contract | Adds availability coupling, custody/key requirements, and a carefully designed acknowledgement protocol | Separate design if zero acknowledged-loss is required |

PostgreSQL PITR requires a base backup and a continuous usable WAL archive extending from that backup. A local hash manifest is not a replacement for either. [PostgreSQL continuous archiving and PITR](https://www.postgresql.org/docs/18/continuous-archiving.html)

The recovery architecture should provide:

- **Committed authority:** immutable operation receipts, reservation events, profile/certificate history, operation seals, and their committed heads. Projections are rebuildable.
- **Complete checkpoints:** canonical exact state, ownership, units, profile/grammar, counters, event version/head, and all dependent parent/pool/protection references. A checkpoint must correspond to an actual committed prefix.
- **Bounded replay:** indexed pages, explicit byte/work/count limits, retained original profiles, and separate verification resources. Compaction must not remove receipt lookup or necessary history.
- **Independent high-water evidence:** a vector of scoped heads and complete operation membership, not merely the largest database sequence. It must distinguish database lineage, restore generation, event counts, and digests.
- **Independent custody:** an owner-approved healthy destination and access/retention policy that a restored database cannot rewrite. Same-disk copies and signatures stored only with the restored state do not establish independent freshness.
- **Writer fencing:** current restore generation plus account authority grant/fence checked by every mutation.
- **Controlled promotion:** verification and authorization before a restored generation can admit new exposure.

A restore-generation UUID must be newly authorized outside the restored database’s old state and retained independently. Increasing an old local counter is insufficient. Moreover, an in-database generation cannot fence another live copy of that database. Restore promotion therefore requires proof that the former primary and its writers cannot continue operating. No automatic failover is proposed.

**Recommended objectives — owner approval required:**

- Initial restricted paper environment: disaster-recovery **RPO objective of at most 60 seconds**.
- Verified recovery and reconciliation **RTO objective of at most 60 minutes**.
- Halt growth when independent evidence freshness exceeds the approved window.

These are targets for backup design and restore drills, not achieved guarantees. A 60-second export cadence alone does not prove a 60-second RPO. Protected reductions may continue under an approved verified path while growth is halted; they must not be concealed to make an export-lag metric appear compliant.

The restore runbook should:

1. Fence/isolate the former deployment and hold growth.
2. Restore only an approved backup/WAL lineage.
3. Retrieve independent expected heads and verify custody/freshness.
4. Check profile availability, event continuity, receipts, seals, and checkpoint integrity.
5. Rebuild and reconcile pools, lifetime grants, pending/UNKNOWN commitments, quantities, protection, and applicable financial projections.
6. Resolve lost acknowledgements using original identities.
7. Record a new generation and controlled resumption authorization.

An independent head of 950 compared with restored head 900 proves a missing tail, even when 1–900 is internally valid. An independent head of 940 does **not** prove that acknowledged operations 941–950 never existed. Missing tail authority must be resolved from independently retained committed evidence; a venue report alone does not reconstruct every local financial decision.

If recovery cannot be verified, remain fail-closed for growth and conflicting mutations. Preserve evidence and protection; do not declare flatness, recreate grants, reset budgets, or fabricate missing receipts.

**4. Draft exact persistent schema**

This is a relational proposal, not DDL or a migration.

Use these common rules:

- `O = (UserId, AccountId, VenueAccountId)`. Every owned key and reference carries the appropriate ownership components.
- For the first restricted slice, an account has one custody/venue binding. Multi-venue reporting must not imply transferable collateral.
- All columns are `NOT NULL` unless an exception is stated below.
- UUIDs identify entities; timestamps use UTC `timestamptz`.
- Financial integers use integral, finite, bounded unconstrained `NUMERIC`; ratios use separate normalized integer numerator/denominator components.
- Mutable financial heads carry `Version`, opaque lineage `Head`, producing operation, restore generation, and writer-grant reference. Updates use explicit expected-value predicates.
- Immutable rows permit controlled insertion only. No history UPDATE/DELETE/TRUNCATE or cascading history deletion.
- Every PK/unique constraint supplies its corresponding index. Additional indexes are listed below.
- Large financial values and canonical payloads are not index keys. Identifier and ordinal sizes must fit tested index-key limits.
- New durable ordinals must have explicit representability and remaining-close increment budgets. Existing checked arithmetic/recovery counters retain their accepted limits.

Transaction/recovery notation:

- **F:** affected rows join the caller’s single financial transaction.
- **A:** controlled immutable reference publication; financial operations reference retained revisions.
- **R:** controlled writer/recovery-authority transaction.
- **S:** consistent checkpoint/export transaction, with no independent financial-head advancement.
- **O:** operational transaction only; cannot authorize financial mutations.
- **I:** immutable history retained for replay.
- **H:** versioned projection/head, rebuildable from retained history.

| Proposed table | Purpose, keys, foreign keys and uniqueness | Values, nullability, mutation, indexes and recovery |
|---|---|---|
| **OwnedVenueBindings** | PK `O`; FKs to owned account `(UserId,AccountId)` and owned venue account `(UserId,VenueAccountId)`; initial unique `(UserId,AccountId)`. | Immutable custody binding; no financial amount. **I/A**. Index owned venue account. Retain historical binding; no implicit account reassignment. |
| **UnitDefinitions** | PK `(UnitId,UnitVersion)`; unique canonical unit identity. | Asset, quantity/price/resource meaning, exact scale or quantum, grammar and bounds. Asset is absent only for explicitly nonmonetary units. **I/A**. Retain every referenced revision. |
| **CapacityProfileHistory** | PK `(ProfileId,ProfileVersion)`; unique native textual capacity-profile identity/revision; composite alternate key including hash. | Canonical bytes, original textual ID, hash, grammar, cost model, calibration and all limits. Explicit immutable mapping to the offline UUID identity. **I/A**. Never derive identity by guessing or replacing original hashes. |
| **AccountingDomains** | PK `DomainId`; FK to exact profile ID/version/hash. | Immutable monetary-unit and resource-domain definition. **I/A**. Same-profile compatibility follows the current exact triple rule; currency/unit distinctions can further restrict use. No automatic rebinding when empty. |
| **DomainDimensions** | PK `(DomainId,DimensionCode)`; FK domain and unit revision. | Defines Margin, Risk, Logical, ProtectedClose and any separately reviewed detailed-vector grammar. **I/A**. Opaque offline amounts cannot silently become certified vector quantities. |
| **GlobalAuthorityHeads** | PK `(AuthorityKind,AuthorityId)`; referenced policy/pool identities must be explicit. | Global Stop/publication/shared-resource authority version/head. **H/F or R**, according to operation. No untyped financial balances. Index active authority kind. |
| **UserAuthorityHeads** | PK `(UserId,AuthorityKind,AuthorityId)`; FK user and owned policy scope. | User-wide gate/period authority version/head. **H/F**. Index user/kind. Retain cause history; rebuilding cannot clear active causes. |
| **AccountAuthorityHeads** | PK `O`; FK binding. | Account aggregate version/head and recovery references. **H/F**. Root lock for absent children and account-wide predicates. Reconcile against all operation effects. |
| **ReservationPools** | PK `(O,PoolId)`; FK account authority and domain; unique owned pool-purpose/domain binding. | Immutable owner/domain/purpose; mutable version/head. **H/F**. Index `(O,DomainId,Purpose)`. Multiple domains cannot each receive a fresh copy of the same underlying resource ceiling. |
| **PoolBalances** | PK `(O,PoolId,DimensionCode)`; composite FKs pool and domain dimension. | Exact available/encumbered/consumed-or-retained counters in that dimension’s unit. **H/F**. Nonnegative where semantically required. Rebuild from events; never equate financial consumption with permanent cash expenditure. |
| **ParentTradeIntents** | PK `(O,ParentId)`; FKs owned source/signal binding, instrument, domain and configuration revision; unique owned signal-to-parent identity. | Immutable initial monetary ceiling, budget unit, mode/direction and policy facts; versioned lifetime-granted projection/head. **H/F**. Leg nullable only for ONE-WAY; Hedge rejected initially. Index source/signal and instrument/status. Released grants remain in lifetime totals. |
| **EntryStages** | PK `(O,ParentId,StageId)`; unique `(O,StageId)` and `(O,ParentId,Ordinal)`; FK parent. | Immutable stage identity/allocation revision; exact planned/filled/pending quantities and versioned state. Validated receipt/deadline evidence retained. **H/F**. Deadline nullable only for an explicitly supported no-expiry policy, disabled initially. Index eligible deadline/status. |
| **Reservations** | PK `(O,ReservationId)`; FKs stage, parent, domain and active epoch; unique owned stage-purpose binding. | Immutable identity and purpose; version/head, lifecycle, active epoch. **H/F**. Active epoch required for admitted persisted state, with deferred creation FK where needed. Index account/status and stage/purpose. No silent unrelated-parent merge. |
| **ReservationEpochs** | PK `(O,ReservationId,EpochId)`; FK reservation, exact profile/domain, admission operation; predecessor FK to the same reservation. | Immutable certificate/envelope/canonical provenance and original resource requirements. Predecessor nullable only at root. **I/F**. Index predecessor and profile. Initial writer rejects replacement; future activation must be atomic with proven successor effects. |
| **ReservationBalances** | PK `(O,ReservationId,EpochId,DimensionCode)`; FKs epoch and domain dimension. | Exact Granted/Remaining/Consumed/Released; nonnegative and locally conserved. **H/F**. Mutation requires event and version checks. Recovery preserves historical consumption and release; no grant reset. |
| **ProtectedCloseObligations** | PK `(O,ObligationId)`; FKs epoch, stage and owned position when bound; unique dependency identity. | Immutable creation/certificate facts; versioned remaining dependency and status, exact quantity/resource references. Position nullable only while tied to pending exposure. **H/F**. Index live dependencies by position/stage. UNKNOWN retains obligation; release needs verified dependency termination. |
| **ReservationEvents** | PK `(O,ReservationId,EventVersion)`; unique event UUID; FK epoch and operation receipt/seal. Unique operation/reservation/effect ordinal. | Immutable kind, cause, before/after head/version, original grammar and canonical evidence. **I/F**. Index `(O,OperationId)` and ordered reservation replay. One operation may affect multiple reservations. |
| **ReservationEventAmounts** | PK `(O,ReservationId,EventVersion,DimensionCode)`; FKs event and dimension. | Exact grant/consume/release/transfer deltas in explicit units. **I/F**. Signed deltas only where the operation template permits them. Supports independent projection reconstruction. |
| **FinancialOperationReceipts** | PK `(O,OperationId)`; unique original operation namespace/key; FK operation seal and original provenance. | Immutable original canonical request, grammar, digest, exact result and profile references. **I/F**. Account/key lookup index. Same key with changed payload conflicts. Source-fill namespace uniqueness must also prevent duplicate execution through another facade. |
| **OperationEffects** | PK `(O,OperationId,EffectOrdinal)`; FKs receipt and concrete affected event/head identities. | Immutable complete affected set and before/after commitments. **I/F**. Typed effect variants require their applicable FKs; nullable variant fields cannot bypass ownership. Index each affected aggregate and operation. |
| **OperationSeals** | PK `(O,OperationId)`; deferred FK correspondence with receipt/effects. | Immutable canonical complete-write-set commitment and validated effect counts. **I/F**. Deferred completeness checks. A reservation seal is not evidence of a complete cash/residual ledger until those later participants exist. |
| **WriterGrants** | PK `(O,WriterGrantId)`; FK recovery generation; unique `(O,GenerationId,Fence)`. | Immutable writer identity, monotonic in-generation fence, authorization and takeover cause. **I/R**. Optional lease expiry affects worker authority, never reservation release. Retain prior grants. |
| **WriterAuthorityHeads** | PK `O`; FK account and current writer grant. | Current grant/version. **H/R**. Checked under account authority locking and again by financial mutation predicates. Cannot substitute a historical valid grant for the current one. |
| **RecoveryGenerations** | PK `(DeploymentId,GenerationId)`; predecessor-generation FK. | Immutable lineage, independent expected-head reference, verified restore evidence and authorizer. Predecessor nullable only for initial generation. **I/R**. Index lineage/predecessor. UUID novelty alone is not proof of authorized promotion. |
| **RecoveryAuthorityHead** | PK `DeploymentId`; FK current generation. | Versioned current-generation and recovery-hold state. **H/R**. Every financial writer checks it. Shared writer lock/exclusive promotion lock prevents promotion overlapping participating financial transactions. |
| **ReservationCheckpoints** | PK `(O,ReservationId,Version)`; FKs exact event/head, epoch/profile and producing operation. | Immutable canonical exact projection and integrity evidence. **I/F or S**. Ordered checkpoint lookup. A later checkpoint transaction verifies the existing committed anchor; it does not advance financial state. |
| **RecoveryManifests** | PK `(DeploymentId,ManifestId)`; FK generation and prior manifest. | Immutable consistent head-vector commitment, schema/grammar/profile inventory and archive references. Prior manifest nullable only at root. **I/S**. Index generation/order. Local storage is an export record, not independent attestation. |
| **RecoveryManifestMembers** | PK `(ManifestId,MemberOrdinal)`; typed composite FKs to owned checkpoint/account/pool/parent heads. | Exact member versions/digests and operation completeness references. **I/S**. Unique member identity per manifest; exactly the fields for its member kind are required. Index scoped aggregate identity. |
| **FinancialOutbox** | PK `(O,MessageId)`; FK receipt/seal; unique `(O,OperationId,EventKind,EventOrdinal)`. | Immutable exact payload and ownership/provenance. **I/F**. Pending delivery eligibility is separate. External effects follow committed authority and any approved D12 attestation gate. |
| **OutboxDeliveryState** | PK `(O,MessageId)`; FK outbox. | Versioned attempts/lease/next delivery/status only. **H/O**. Index due delivery. Cannot alter financial payload or hold delivery locks while acquiring financial locks. |
| **OperationControls** | PK `(O,OperationId)`; unique original operation namespace/key. | Immutable original request identity/policy/start deadline; versioned charged-attempt count and resolution status. **H/O**. Index unresolved/deadline. May exist without a financial receipt; grants no reservation or execution authority. |
| **OperationAttemptFacts** | PK `(O,OperationId,AttemptNumber,FactOrdinal)`; FK operation control; unique attempt token. | Append-only start/outcome/classification facts, elapsed units and safe correlation. **I/O**. Retained across restart; no automatic attempt replenishment. Missing outcome remains unresolved. |

Owned order, fill, position, instrument, source, and configuration references require actual composite alternate keys or explicit owned bindings. Their existence must be verified during schema preparation; UUID uniqueness alone is insufficient.

Additional enforcement requirements:

- Reject NaN/infinity, fractions in integral components, invalid signs, oversized representations, and invalid rational pairs before coercive conversions.
- Canonical ratios require positive denominator, coprime components, and zero `0/1`.
- Cross-row conservation, profile compatibility, dependency termination, and complete receipt/effect membership require controlled routines and deferred validation; row CHECKs alone cannot prove them.
- Explicit resource limits cover ingress bytes, component bits, collections, encoding, hashing, SQL work, index keys, replay, evidence and operational overhead.
- The accepted SELECT provider’s **65,536-bit ceiling is a verified boundary, not a production default or writer certification**.
- Keep `ExactFinancialDbContext` write refusal intact. A separately reviewed writer adapter must participate in the caller’s connection/transaction.

PostgreSQL unconstrained NUMERIC remains finite, and constrained NUMERIC can coerce scale. Neither removes the need for application limits or exact component validation. [PostgreSQL numeric types](https://www.postgresql.org/docs/18/datatype-numeric.html)

**5. Legacy numeric compatibility plan**

The controlling inventory remains **46 columns: 19 D + 10 E28 + 13 B + 2 R + 2 L**.

| Class | Complete affected inventory | Compatibility treatment |
|---|---|---|
| **D — 19** | `Orders.Price`; `PaperPositions.Leverage`, `Multiplier`, `PriceTick`, `QuantityStep`; `PaperProtections.TriggerPrice`; all 11 audited `RiskProfiles` fields; `RiskSnapshots.AppliedLeverage`, `AppliedRisk` | Preserve exact decimal atom/settings semantics and business limits. `Orders.Price` remains nullable. Preserve RiskPercent’s four-place policy. Wider results compare against settings without downcasting. |
| **E28 — 10** | `Fills.Price`, `Quantity`; `Orders.Quantity`; `PaperFills.Price`, `Quantity`; `PaperOrders.FilledQuantity`, `Quantity`; `PaperPositions.Quantity`; `PaperProtections.Quantity`; `Positions.Quantity` | New explicit scale-28 integer components with pinned instrument/domain semantics. Preserve nominal values exactly; support authoritative remainders outside CLR decimal. |
| **B — 13** | `PaperAccounts.Available`, `Balance`, `DeficitLiability`, `OrderReserved`, `PositionMargin`, `ReservedMargin`; `PaperFills.Fee`, `RealizedPnl`; `PaperFundingAudits.Amount`; `PaperJournalLines.Amount`; `PaperOrders.ReservedMargin`; `PaperPositions.RealizedPnl`, `ReservedMargin` | New explicitly named money-unit components with asset/quantum version. For the accepted linear-USDT grammar, one unit is `10^-112` USDT. Preserve posted gross versus exact economic residual meaning. |
| **R — 2** | `PaperPositions.AverageEntryPrice`; `Positions.EntryPrice` | Retain historical scalar values as historical observations. New authority uses cost/quantity anchors and normalized ratios; no fabricated finite average or required decimal downcast. |
| **L — 2** | `PaperBalanceEntries.BalanceChange`, `MarginChange` | Preserve original numeric(28,10) values and historical meaning; forbid new financial writes. Do not repurpose them as exact unit counts. |

The 11 RiskProfiles fields are: `FixedRiskUsdt`, `Leverage`, `MaxDailyLoss`, `MaxExposure`, `MaxLeverage`, `MaxOpenRisk`, `MaxPositionNotional`, `MaxRiskPercent`, `MaxRiskUsdt`, `MinAvailableMargin`, and `RiskPercent`.

Recommend an **additive versioned component model**:

1. Retain existing nominal columns/history and identify their representation version.
2. Derive exact components from coefficient/scale or exact validated database values using BigInteger—not decimal multiplication by `10^112`.
3. Prove `old nominal value = new units × declared quantum` for every converted finite value.
4. Preserve source value, conversion provenance, asset, unit, and operation linkage.
5. Reconcile accounts, fills, fees, PNL, liabilities, and residuals before cutover.
6. Switch authoritative readers/writers deliberately; avoid competing independently maintained representations.
7. Keep nonterminating ratios as ratios.

A historically rounded average cannot recover its original exact cost basis by multiplying it back. If immutable fills are incomplete, retain that limitation and require reviewed reconciliation rather than inventing an anchor.

The new reservation model also needs explicit anchors, residual/counterparty records, certificates, fee attribution, and exact operation links; these are additional state, not hidden members of the 46-column inventory.

**6. Recommended transaction and lock protocol**

Recommend the later Stage 3B proposal’s protocol consistently across writers:

**Caller-owned SERIALIZABLE transaction + ordered authority locks + explicit version/head/generation/fence checks.**

SERIALIZABLE addresses predicate anomalies; locks serialize known aggregates; CAS detects stale requests and unexpected writers. These serve different purposes. PostgreSQL also documents that sequences are not rolled back, so sequence allocation is not proof of committed financial order. [PostgreSQL transaction isolation](https://www.postgresql.org/docs/18/transaction-iso.html)

The historical frame→account→policy→order→position order conflicts with the later authority→account→pool→parent→position→reservation→order order. Recommend making the latter normative, with recovery authority first:

| Rank | Required mutable authority, ordered by fixed category and stable key |
|---|---|
| 1 | Recovery-generation gate; system Stop/publication; user/scope gates; genuinely shared resource pools; mutable frame/liquidity consumption |
| 2 | Owned accounts and current writer authority, sorted by `O` |
| 3 | Account-local margin/risk/capacity pool or group |
| 4 | Parent intent/budget |
| 5 | Position/leg |
| 6 | Reservation/active epoch |
| 7 | Stage/order |
| 8 | Protection set/rows |
| 9 | Remaining predeclared projections and bookkeeping |

Immutable metadata/profile revisions are read by retained identity. Mutable publication pointers that affect eligibility belong at their earlier authority rank.

The caller must:

1. Authenticate and derive ownership; bound/canonicalize the original command.
2. Discover the complete owned authority set without relying on unlocked values as final authority.
3. Begin SERIALIZABLE and acquire all required locks in rank/key order.
4. Resolve the original receipt coherently before present business-state checks.
5. Read the complete applicable set: current heads/fences, pool balances, parent lifetime grants, stages/orders, fills and duplicate identities, position/protection dependencies, pending/UNKNOWN commitments, policy/Stop/period state, and pinned market/fee/configuration facts.
6. Recompute the exact transition and validate conservation and complete attribution.
7. Stage all required effects, projections, receipt, seal, and outbox on that same transaction.
8. Commit once; acknowledge committed authority only.
9. Resolve ambiguous commit outcomes under D06.

The first participant harness may use a synthetic caller marker. Later integrated finance must include applicable order/fill/position/protection changes, margin/risk/capacity, fees, PNL, deficit, cash and rational subsidiary records, joint seal, receipt, and outbox. Harness success must not be described as full financial atomicity.

Absent child rows are protected by their existing parent authority plus uniqueness. If locked state reveals an earlier authority or an out-of-order same-rank key, abort and rediscover; do not acquire it late.

Any participant exception or failed predicate aborts the whole caller. Savepoint recovery cannot retain a partial financial write-set. No participant may open another connection to commit its portion.

Every mutation class must obey this protocol:

- Admission, matching, fills, cancellation and expiry.
- Manual/protective/emergency reductions and protection revision.
- Reservation release and eventual rebase.
- Funding, deficit settlement, and authorized corrections.
- Funding/swap/fee/mark updates affecting applicable gates.
- Parent/stage changes, Stop/Play, and configuration publication.
- Financial reconciliation corrections and recovery promotion.

Delivery bookkeeping remains operational; it cannot hold its low-ranked locks while calling back into finance.

Review deadlock paths involving position/order inversion, opposing parent/pool order, late user-gate acquisition, uniqueness/FK checks, triggers, and administrative routines. Consistent order reduces deadlocks but does not eliminate every database conflict. [PostgreSQL explicit locking](https://www.postgresql.org/docs/18/explicit-locking.html)

External venue requests occur after local intent/reservation/outbox commitment. Actual outcomes are recorded in subsequent complete local transactions. Holding a PostgreSQL transaction across an exchange call cannot provide distributed atomicity.

**7. Security and permission proposal**

The documented unsafe issue is that API `DefaultConnection` named a PostgreSQL superuser, and the API accepted it without a privilege-level guard. This is a retained documented finding; **no credentials or current secret configuration were inspected here**.

| Role | Proposed permitted authority | Explicit exclusions |
|---|---|---|
| **Database/object owner** | Separate controlled NOLOGIN owners for prerequisite and financial objects | Never API, worker, runner, or normal administration login |
| **Migrator** | Separate non-superuser deployment identity; explicitly approved owner assumption and reviewed schema changes | No request processing, trading, or shared runtime credential |
| **Application runtime** | Narrow owned reads and reviewed operation-specific financial routines | No superuser/elevated attributes, owner/migrator/admin membership, arbitrary journal insertion, projection mutation, DDL, or history mutation |
| **Dedicated test runner** | Exact dedicated test target; current SELECT scope retained; eventual reviewed operation calls only after separate approval | No development/default fallback, privileged seeding, owner assumption, arbitrary writes, or cleanup/reset |
| **Administrative financial service** | Separately authenticated and authorized funding/deficit-settlement operations with explicit amount, reason, audit and original key | No arbitrary lines, silent funding/settlement, ordinary trading authority, or caller-selected actor |
| **Read-only reconciliation/audit** | Consistent exact reads through approved views/routines and bounded replay | No repair, financial operation execution, projection rewriting, or history alteration |
| **Recovery authority** | Separately controlled fencing, verification, generation promotion and resumption | No normal trade execution or invention of missing financial facts |

Object ownership itself carries alteration authority; revoking ordinary DML from an owner does not turn it into a safe runtime identity. [PostgreSQL privileges](https://www.postgresql.org/docs/18/ddl-priv.html)

Future verification must demonstrate:

- Session and effective runtime identities are non-superuser and have no elevated or indirect owner/migrator/admin paths.
- Startup refuses unsafe runtime identity.
- Every endpoint derives user/administrator identity from authenticated authority.
- Queries and routines enforce ownership; composite FKs reject cross-owner linkage.
- Runtime and runner cannot update/delete/truncate history, forge receipts, alter seals, disable enforcement, or mutate projections directly.
- Controlled routines use reviewed fixed search paths and qualified relations.
- Administrative actor spoofing and ordinary-runtime invocation of administrative routines fail.
- Test credentials and setup authority remain separate; each connection verifies its target and identity.
- Exchange capability/credential policy excludes withdrawals.

A shared runtime database login does not cryptographically establish an individual HTTP principal. UUIDs or caller-set session variables are not authentication. The application-to-database principal-binding boundary needs explicit tests and an honest trusted-service threat model.

**8. Proposed deterministic acceptance cases**

These are planned cases, **not executed tests**. Preserve existing tests rather than duplicating their assertions under new names.

| Case | Deterministic scenario and required result | Evidence stage |
|---|---|---|
| **A01** | Validated receipt plus approved 30-minute duration; test immediately before, at, and after the deadline. No implicit extension. | Pure |
| **A02** | Delayed approval, duplicate delivery, signal edit, stage activation, restart and Play retain the original applicable deadline. | Pure |
| **A03** | Fill/expiry and fill/cancel in both forced orders; late actual fill remains recorded and protected; UNKNOWN releases nothing. | Pure, then durable |
| **A04** | Ten units ordered, four filled, six confirmed cancelled: release six-unit entitlement only; preserve four-unit exposure, fees and protection. Include a fifth fill before effective cancellation. | Pure, then durable |
| **A05** | Cancel request, transport acknowledgement, missing position row, expired worker lease and false flat assertion cannot authorize release. | Pure/security |
| **A06** | LONG/SHORT partial/full partitions, repeating averages, negative floor and sub-book residuals match the accepted exact oracle; final residue settles once. | Pure, later financial |
| **A07** | Protected obligations survive pending/UNKNOWN fills, partial close, Stop and restart; verified flat releases only proven unused obligations. | Pure, then durable |
| **A08** | Successor proof fails, staging fails, second participant fails, and close/rebase compete: old epoch remains usable or the complete approved successor commits. Unsupported success remains rejected initially. | Pure, then authorized replacement scope |
| **A09** | Change each profile triple component; use distinct equal-domain epochs; restore an empty pool; remove archived profile. Reject incompatible authority without rebinding. | Pure, then durable |
| **A10** | Same operation/payload after changed direction, profile, current version and closed state returns the original receipt without new effects. | Pure, then durable |
| **A11** | Same key with changed amount, owner, source fill, expected version or grammar conflicts. Same source fill through another facade cannot settle twice. | Pure, then durable |
| **A12** | Commit succeeds and acknowledgement is lost; resolver waits for the original authority and returns one receipt. No-receipt-before-original-completion does not authorize retry. | Controlled connection faults |
| **A13** | Missing, duplicated, reordered or altered events; changed checkpoint; mismatched seal/receipt; missing historical grammar all reject recovery. | Pure, then durable |
| **A14** | Internally valid restore at 900 versus independently expected 950 holds growth. Witness at 940 does not certify absence of later acknowledged work. | Recovery harness |
| **A15** | Old generation/fence attempts mutation after promotion; a still-live former primary prevents promotion until isolated. | Independent processes, approved scope |
| **A16** | Independent authority unavailable, export tail missing, or verification budget exhausted: no fresh grants, reset, or automatic resume. | Recovery harness |
| **A17** | Unequal large amounts in all dimensions; exact conservation; release restores allowed account availability but not parent lifetime budget. | Pure, then durable |
| **A18** | Independent signals compete for one remaining pool; filled/pending/UNKNOWN collectively exceed a ceiling. Only valid capacity commits. Distinct profile pools cannot duplicate one backing ceiling. | Forced schedules, then independent connections |
| **A19** | Inject failure after each staged reservation/event/pool/parent/receipt/seal/outbox effect and synthetic participant. Independent observer sees all or none. | PostgreSQL |
| **A20** | Forced serialization/deadlock, lock timeout, crash around commit and restart after charged attempts. Same identity; whole rollback; no replenished budget. | PostgreSQL/process faults |
| **A21** | Cross-user/account/venue reads and links, forged administrator, direct history mutation, unsafe role membership and default-connection fallback all fail. | Security integration |
| **A22** | Exact nominal-to-unit round trips, nullable price, P4 setting, wide money, ratio `1/3`, NaN/infinity/fractional component rejection and frozen legacy history. | Mapping/schema acceptance |

Use barriers, injected clocks, explicit outcomes, and bounded waits rather than timing-dependent stress. PostgreSQL acceptance requires independent committed-state observations; rollback-only tests cannot establish durability.

**9. Owner decision package**

Approved portions remain approved. The following rows concern only unresolved choices; these are not new D identifiers.

| Decision | Problem and feasible options | Recommendation and implications | Deferral and dependent work |
|---|---|---|---|
| **D01 — deadline boundaries** | Exact equality, mandatory deadline precedence, parent/stage timing and clock anomalies remain unspecified. Options include shared parent deadline versus explicitly versioned stage exceptions. | Expire local entry eligibility at `now >= deadline`; retain the validated receipt origin; use the earliest applicable mandatory deadline; no implicit reset. External release still requires confirmation. | Pure expiry conformance needs selected semantics. Thirty minutes and no automatic extension require no reconfirmation. |
| **D02 — unused entitlement** | Cancellation must allocate remaining margin, fees and resources without refunding spent amounts. Options: retain uncertain buffers or release an exactly proven unused portion. | Release only proven unused entitlement using actual fills and pinned fee/allocation facts; retain uncertainty. Conservative resource retention may delay new entries. | Exact cancel adapter and later persistent cancellation depend on it. |
| **D03 — provisioning and replacement** | Logical allowance does not establish physical availability. Options: retain old certified domain; enable proven atomic successor; unsupported replacement. | Initially retain the old domain and reject replacement. Approve actual pool ceilings, operational overhead and evidence retention before financial admission. No ceiling is invented here. | Restricted participant can retain rejection. Replacement and close-availability claims remain blocked. |
| **D04/D05 — supported and emergency envelope** | Select supported market/fee domain and authorized response to unsupported observations or unavailable protection. Options: bounded paper scope, independently certified wider path, operator-assisted hold. | Bounded explicitly certified paper scope; preserve actual observations; no clamps. Emergency workflow requires separate certification and authority. | Synthetic participant work can proceed after gates; execution and general exit guarantees cannot. |
| **D06 — retry policy** | Bounded automatic retries versus immediate operator handling; indefinite retries remain unsuitable. | Adopt classified whole-transaction retries and UNKNOWN resolution from section 2. Proposed 3 attempts/5 seconds and timeout/backoff values require approval. Nominate the incident owner; no automatic budget renewal. | Production retry controller and persistent fault acceptance remain blocked without budgets and escalation responsibility. |
| **D12 — trust model** | DB-only crash trust, asynchronous independent backup/evidence, or pre-acknowledgement independent attestation. | Initial asynchronous independent recovery architecture with explicit restore hold. Choose destination, custodian, retention, acceptable tail risk, and resumption authority. Stronger acknowledged-loss promises require the stronger protocol. | Durable restore acceptance and deployment promotion depend on this selection. No independent destination is assumed available. |
| **D12 — objectives** | Tradeoff between recoverable tail loss, downtime, cost and availability. | Initial paper objectives: RPO ≤60 seconds and verified RTO ≤60 minutes, subject to successful drills and demonstrated archive coverage. | Objectives remain unapproved and unproven; no production readiness claim. |
| **D07/D09 — initial financial scope** | Full Cross/staged financial model versus a restricted reservation participant supplied with trusted facts. | Begin with one owned account/venue/domain in a synthetic caller harness. Preserve Cross and staged seams; keep one parent budget and approved 30/70 and 20/30/50 defaults. Do not enable reallocation or Cross settlement through this choice. | Detailed collateral, maintenance, trigger and reallocation models remain later blockers, not reasons to invent them now. |
| **D10/D11 — financial gate semantics** | Calendar/currency/residual accounting and Stop/Play authority are not fully selected. | Preserve all six gates and approved growth-block/cancel-unfilled/retain-protection behavior. Keep net realized economics a proposal. Play clears only authorized causes and rechecks all others. | Financial admission using these gates requires selected definitions; a synthetic participant must not claim their implementation. |

D08 remains ONE-WAY V1 with explicit unsupported Hedge rejection. Future Hedge Mode remains a requirement; it is not reopened or enabled here.

Routine choices—composite FKs, canonical normalization, complete rollback, index-backed identity lookup, immutable history, and private validated preparation—follow accepted requirements and do not need separate product-policy decisions.

**10. Dependencies and proposed implementation order**

1. Obtain separately authorized **nonauthor F1/F2 acceptance review** at the unchanged checkpoint.
2. Resolve the applicable D01/D02 semantics and D06/D12 choices; approve the restricted persistent scope and one transaction protocol.
3. Authorize remaining **3B.1 pure conformance** work: owned deadline/release/fill/recovery facts and adversarial cases, reusing accepted arithmetic and retaining unsupported features.
4. Independently review that conformance slice.
5. Turn this **3B.2 proposal** into separately authorized exact mappings/constraints/security and additive conversion review. No migration execution follows automatically.
6. Separately approve restricted runtime/test identities, deployment artifacts, independent backup destination, restore procedure, and storage/workload budget.
7. Authorize the PostgreSQL participant in a caller-owned synthetic harness; run committed-state ownership, atomicity and concurrency acceptance.
8. Authorize bounded restart/restore/process-fault work and independently review its evidence.
9. Only afterward, separately authorize remaining exact financial posting/store integration and combined financial acceptance.
10. Continue integrated paper and later product phases only through their existing gates.

Cross Margin, staged execution, Hedge, six periodic gates, Global Stop/Play, protected reductions, emergency exits, cryptocurrency/Forex, official exchange adapters, and server-side exact finance remain requirements. Independent parser and messaging boundaries remain intact. This order neither drops those requirements nor claims the first participant implements them.

**11. Exact source references**

Repository links refer exclusively to the active checkout.

| ID | Source |
|---|---|
| **R1** | [Current checkpoint and pending review](/E:/Development/TradeCore/docs/PROJECT_STATUS.md:3), [roadmap checkpoint](/E:/Development/TradeCore/docs/ROADMAP.md:3) |
| **R2** | [Stage 3B draft: proposed milestone requirements](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md:307); transaction boundary begins at line 68, recovery at 119, schema at 142 |
| **R3** | [Architecture: common invariants](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md:372), [deadline proposal](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md:310), [transaction/lock reconciliation](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md:598), [recovery](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md:660) |
| **R4** | [Latest approved D01–D12 portions and defaults](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_DECISION_PACKAGE.md:3), [D06 detail](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_DECISION_PACKAGE.md:280), [D12 detail](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_DECISION_PACKAGE.md:370) |
| **R5** | [Delivered offline scope](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_OFFLINE_CONTRACTS.md:25), [conservation](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_OFFLINE_CONTRACTS.md:45), [remaining limits](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_OFFLINE_CONTRACTS.md:86) |
| **R6** | [P2 accounting-domain correction](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_P2_REMEDIATION.md:47), [whole-caller failures](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_P2_REMEDIATION.md:57) |
| **R7** | [F1/F2 lifecycle and construction correction](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_F1F2_REMEDIATION.md:28), [remaining limits and independent-review gate](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_F1F2_REMEDIATION.md:131) |
| **R8** | [Accepted offline exact settlement scope](/E:/Development/TradeCore/docs/PHASE5_EXACT_SETTLEMENT_CONTRACT.md:3), [replay amendment](/E:/Development/TradeCore/docs/PHASE5_EXACT_SETTLEMENT_CONTRACT.md:17), [exact formulas](/E:/Development/TradeCore/docs/PHASE5_EXACT_SETTLEMENT_CONTRACT.md:46) |
| **R9** | [46-column declaration inventory](/E:/Development/TradeCore/docs/PHASE5_FINANCIAL_PRECISION_AUDIT.md:7), [resource/close proof](/E:/Development/TradeCore/docs/PHASE5_FINANCIAL_PRECISION_AUDIT.md:356), [controlling D/E28/B/R/L matrix](/E:/Development/TradeCore/docs/PHASE5_FINANCIAL_PRECISION_AUDIT.md:390) |
| **R10** | [Paper ledger roles and limits](/E:/Development/TradeCore/docs/PHASE5_PAPER_LEDGER_SCHEMA_REVIEW.md:29), [ledger/reconciliation limitations](/E:/Development/TradeCore/docs/PHASE5_PAPER_LEDGER_SCHEMA_REVIEW.md:59) |
| **R11** | [Dedicated role boundary](/E:/Development/TradeCore/docs/PHASE5_TEST_DATABASE_BOOTSTRAP.md:34), [documented unsafe runtime configuration](/E:/Development/TradeCore/docs/PHASE5_TEST_DATABASE_BOOTSTRAP.md:100) |
| **R12** | [Concurrent multi-signal requirement](/E:/Development/TradeCore/docs/PRODUCT_REQUIREMENTS_ADDENDUM.md:3), [preserved PR-01–PR-10](/E:/Development/TradeCore/docs/PRODUCT_REQUIREMENTS_ADDENDUM.md:121), [six gate definitions](/E:/Development/TradeCore/docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md:523) |
| **R13** | [Historical conflicting transaction protocol](/E:/Development/TradeCore/docs/PHASE5_TRANSACTION_ARCHITECTURE.md:181) |
| **R14** | [Recovered exact shared agreement and amendments](/E:/Development/TradeCore/TRADECORE_HANDOVER_CODEX_02.md:42), [root instructions](/E:/Development/TradeCore/AGENTS.md:1) |
| **R15** | [Original master specification](</C:/Users/Tarahan/.codex/attachments/b4fe0baf-2c33-44cf-b5be-1b29e281b8a4/Pasted text.txt>), [original unified workflow](</C:/Users/Tarahan/.codex/attachments/51197aef-2c46-4232-ba4f-a5092d472009/Pasted text.txt>) |
| **R16** | [Current handoff](/E:/Development/TradeCore/docs/DEVELOPER_HANDOFF.md:3), [recorded current decisions](/E:/Development/TradeCore/docs/DECISIONS.md:73) |
| **R17** | [Recognized Stage 3A.2.1 acceptance and retained limitations](/E:/Development/TradeCore/docs/PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md:3) |
| **C1** | [Owned reservation contracts/evaluator](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:13); private preparation at 68; evaluation at 96; participant interface at 188 |
| **C2** | [Offline transaction authority](/E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:25); Stage at 106; Commit at 160 |
| **C3** | [Older journal and checkpoint contracts](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:18), [trusted-root/head recovery](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:240) |
| **C4** | [Existing pure prospective rebase](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CloseReservation.cs:118), [profile/resource limits](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityProfile.cs:8) |
| **C5** | [Exact units](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Units.cs:5), [provider ceiling](/E:/Development/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:10), [intentional write refusal](/E:/Development/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialDbContext.cs:27) |
| **C6** | [Existing participant regressions](/E:/Development/TradeCore/tests/TradeCore.UnitTests/ReservationParticipationTests.cs:33), [P2 regressions](/E:/Development/TradeCore/tests/TradeCore.UnitTests/ReservationRemediationTests.cs:72), [F1/F2 regressions](/E:/Development/TradeCore/tests/TradeCore.UnitTests/ReservationLifecycleTests.cs:92), [older recovery/rebase cases](/E:/Development/TradeCore/tests/TradeCore.UnitTests/ReservationJournalTests.cs:26) |

Latest dated approvals supersede only their stated older proposal portions. In particular, older “provider pending,” “no expiry default,” and “no stage weights selected” statements do not override the recorded acceptance and approved defaults.

**12. Remaining risks and limitations**

- No persistent writer, transaction manager, exact production ledger, or independent restore authority was implemented or validated.
- F1/F2 independent review remains pending; this report supplies no acceptance verdict.
- Logical resource proof does not establish physical provisioning, availability, or safe production timeout values.
- Independent backup destination, custody, archive coverage, and restore performance remain unverified.
- Current runtime credentials/permissions were not rechecked; the documented unsafe configuration remains a blocker until separately resolved.
- Asynchronous evidence leaves a potentially unresolved committed tail; local hashes, UUIDs, sequences, and database timestamps do not independently eliminate rollback risk.
- Complete Cross, staged financial allocation, periodic accounting, emergency behavior, Forex, and external execution need their own approved models.
- Existing browser and other retained acceptance limitations remain unchanged.

**13. Repository preservation confirmation**

No repository files, documentation, configuration, credentials, permissions, databases, or Git state were changed. No evidence directory, migration, build, test, installation, cleanup, historical-repository access, or trading action occurred.

The initial and final hashes of all **209 Markdown, C#, and SQL project files** matched. The 265-file inventory and Git checkpoint also matched. This is a preservation check, not a test result or a claim that every configuration file was content-audited.

Final C: free space was **6,246,273,024 bytes**, above the **5 GiB floor plus 256 MiB allowance**. No new matching storage events after recorded baseline 179564 were observed. Disk health and independent backup assurance remain uncertified.

**DESIGN PREPARATION COMPLETE — PROPOSALS ONLY — PENDING OWNER DECISIONS AND INDEPENDENT REVIEW**

<!-- END VERBATIM ORIGINAL REPORT -->

