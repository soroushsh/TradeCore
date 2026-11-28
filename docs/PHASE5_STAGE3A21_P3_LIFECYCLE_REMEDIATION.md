# Stage 3A.2.1 P3 lifecycle remediation and independent review

2026-11-27, Asia/Dubai. Repository baseline HEAD: `2f332a696b150c572ddd5aa395b6dea13dec031b`.

**Follow-up technical patch: INDEPENDENTLY ACCEPTED. Complete Stage 3A.2.1: PENDING FULL VALIDATION.** Developer 1's independent review accepted the scoped F1 atomic Begin correction, F2 actual array NULL dispatch conclusion and F3 AsyncLocal lifecycle correction. This report reconciles the retained implementation and audit evidence; no code, tests or project configuration were changed, and no validation was executed during this documentation reconciliation.

## Original counterexample and root cause

The ambient slot is an `AsyncLocal<ExactProviderOperation?>` ([ExactProviderOperation.cs:13](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:13)). Parent and child execution contexts inherit the same operation object O. The object's `disposed` field, authority and budget are shared; assigning an AsyncLocal value changes only the calling context's slot.

Original deterministic sequence:

1. Parent calls Begin and holds O in its ambient slot.
2. Child inherits O, calls Dispose, sets shared `disposed=true`, releases authority and clears its own ambient slot.
3. Parent resumes with its ambient still referencing O, although O is disposed.
4. Parent calls Dispose again. The original early return for `disposed=true` skips the parent's local ambient cleanup.
5. Parent Begin rejects the non-null stale ambient indefinitely in that flow. Current also rejects the disposed operation; no usable financial result is returned.

The defect was stale per-context cleanup, not resource refunding or arithmetic loss. Child disposal was already permitted: the implementation has no creator-only disposal token. The remediation preserves that behavior; it does not introduce reference counting or make child disposal local-only.

## Corrected lifecycle

[Dispose:77](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:77) keeps both steps under the existing authority gate:

- **One-time shared release:** only `if (!disposed)` changes `disposed` to true and `authority.Active` to false ([line 83](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:83)).
- **Per-context cleanup on every call:** outside that condition, clear the caller's Ambient only when `ReferenceEquals(Ambient.Value, this)` ([line 89](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:89)).

After child disposal, the parent's stale reference intentionally remains until the parent calls Dispose in its own context. Begin still rejects that stale reference ([line 32](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:32)); it neither silently detaches nor charges a rejected operation. Repeated parent Dispose now removes its own reference, allowing a subsequent Begin. No caller sweeps other execution contexts' slots.

| Lifecycle observation | Original Dispose | Corrected Dispose |
|---|---|---|
| Child's first Dispose | Shared release; child slot cleared | Same |
| Parent after awaiting disposed child | Stale O, disposed=true | Same until explicit parent cleanup |
| Parent repeats Dispose | Returns before local cleanup | Clears only the parent's matching O reference |
| Parent subsequently begins | Rejected by stale reference | Accepted if authority and cumulative budget permit |
| Old Dispose while successor is active | Does not release successor | Still does not release successor; can detach stale O locally |
| Disposal resource delta | Zero | Zero; no refund or reset |

Reference equality protects a different operation's ambient slot. The one-time `disposed` guard protects a successor using the same per-budget authority: repeating old Dispose never writes Active=false again. This remains valid whether the successor is in the same context or an independent worker.

## Synchronization and resource preservation

The F1 correction remains intact: [Begin:34](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:34) checks Active, reserves the unchanged opening charge and publishes ownership under one authority lock. [Reserve:63](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:63) takes the same gate, rechecks disposed and then charges the budget. [CapacityOperationBudget.cs:25](../src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs:25) publishes its complete next Usage record only after checked arithmetic and limit validation.

Lock order remains authority gate → budget gate; Dispose uses only the authority gate. No reverse acquisition/callback path was identified in the reviewed lifecycle. Disposal consumes no node, work, input/output or estimated-byte allowance and refunds none. Reopening the same budget pays another normal opening charge against retained cumulative usage; exhausted capacity remains exhausted.

Stage 1 scales 28/28/112, capacity profiles/certificates and Stage 2.1 reservation contracts remain unchanged. Lifecycle tests use explicit synthetic profile `provider-lifecycle` v32, based on existing test limits, with no production allowance. Begin/NULL tests retain their v31 policies. Provider markers remain `bigint-numeric-components-v4` and `exact-provider-resources-v4`.

## Deterministic lifecycle regression coverage

[ExactProviderLifecycleTests.cs](../tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs) contains 17 cases. Read-only reflection observes the actual caller-local Ambient, shared disposed field, authority identity/Active and complete budget Usage under the authority gate ([line 17](../tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs:17)). It does not write private state or repair failing scopes.

| Coverage | Test source line | Cases |
|---|---:|---:|
| Child disposal, parent stale cleanup, both Begin entry points and same-budget recovery | 69 | 2 |
| Borrowing child leaves disposal to parent | 95 | 1 |
| Repeated disposal preserves every resource counter | 106 | 2 |
| Old disposal preserves another ambient/authority on same/different budgets | 120 | 2 |
| Two/eight inherited children each detach their own slot | 133 | 2 |
| Normal completion, exception and running-child cancellation with finally cleanup | 155 | 3 |
| Cancellation before scheduling does not run delegate/finally or dispose parent | 203 | 1 |
| Stale-parent cleanup preserves an independently held successor | 223 | 2 |
| Exhausted capacity is not refunded; failed replacement publishes no owner | 257 | 1 |
| Captured cancellation callback detaches only its registered context | 271 | 1 |
| **Total** | | **17** |

Barriers/signals establish inheritance and retain successors across cleanup/rejected-Begin assertions. No arbitrary sleeps determine correctness. Parent observations execute synchronously in the intended context. Test cleanup releases gates and observes child completion. The tests distinguish cancellation inside an executing delegate from a pre-cancelled scheduling token, which can prevent the delegate and its finally block from running.

## Retained validation evidence

| Test run | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Original Begin control | 50 | 7 expected | 0 |
| Original Dispose control | 6 | 11 expected | 0 |
| Corrected combined focused Debug | 197 | 0 | 0 |

The 197 cases comprise **57 Begin/NULL tests + 17 lifecycle tests + 123 existing targeted regressions** (122 text/NULL and one existing ownership test). These are **retained validation artifacts independently reviewed by Developer 1**, not freshly executed during the independent audit or this documentation reconciliation. Control failures are deliberate defect reproductions, not failures of the corrected run.

The original Begin control detects rejected-contender budget charges. The original Dispose control retains the corrected Begin implementation and changes only Dispose to the earlier behavior; its 11 failures identify stale ambient references. Before/after lifecycle test sources are identical, so the control does not substitute weaker assertions. See the earlier [follow-up report](PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md) for original Begin evidence; it remains a historical pre-P3 checkpoint.

Evidence locations:

- Original Begin: `%TEMP%/TradeCoreStage3A21Followup-fe412a11d4d64918b86abc8f25b0a849/results/focused-before.trx`.
- Original Dispose and corrected combined run: `%TEMP%/TradeCoreStage3A21P3-6727f473e5c642ec8aa73c0a79907f2b/results/p3-before-final.trx` and `p3-after-final.trx`, with corresponding logs/projects/source copies.

Copied source, test projects, project references, package resolution and compilation outputs for the combined run were on **C:**. PDB source checksums matched the copied sources, and those provider/test copies matched the repository. The combined run built the copied arithmetic/provider/test dependency closure on C:; it was **not an E: project rebuild**. E: source was read to prepare the copies. This isolation does not establish a full original-solution build or repair E: storage. Temporary artifacts are not durable production evidence storage.

## Independent review and outstanding acceptance gates

Developer 1's combined read-only review returned **ACCEPT — technical follow-up patch only**, with no blocking P1/P2 code finding in F1/F2/F3. The remaining P3 documentation gap is addressed by this report and the reconciled status, roadmap and decisions. Independent acceptance of the complete provider is expressly excluded.

| Validation/property | Current state |
|---|---|
| Follow-up technical patch F1/F2/F3 | **INDEPENDENTLY ACCEPTED** |
| Full Release validation of current patch | **Pending** |
| Full regression suite of current patch | **Pending** |
| PostgreSQL validation of current patch | **Pending** |
| E: storage and Git object integrity | **Unresolved** |
| Production durability/cross-process ownership | **Unverified** |
| Complete Stage 3A.2.1 acceptance | **PENDING FULL VALIDATION** |

The tests do **not** force Reserve-versus-Dispose overlap. Static inspection finds the shared authority gate and disposed recheck, but this is not an executed overlap test. **Prepaid-work draining remains unverified:** Dispose does not join workers or wait for already-reserved work to complete; ownership/counter cleanup must not be presented as a task-lifetime or quiescence guarantee. Logical accounting is not a physical-memory reservation proof. Installed ledger, transactional-store and financial PostgreSQL consistency remain outside this patch.

Preserve the database permission freeze, RiskCalculator, Phase 4, existing security configuration and deferred Phase 2 browser verification. No builds/tests/database operations, Git mutations, commits, disk repair, execution/trading activation or Stage 3B/4 were performed or authorized by this documentation task. Phase 5 remains incomplete.

## Documentation backup and scope

Before editing, `F:/TradeCore-Backup-2026-11-27` was verified and a new non-overwriting snapshot created at:

`F:/TradeCore-Backup-2026-11-27/Stage3A21-Documentation-Before-20261127T171346Z-467eea730a744e4e89f84f901242274f`

All three source/copy SHA-256 pairs matched; the snapshot manifest records:

| Document | Pre-edit SHA-256 |
|---|---|
| PROJECT_STATUS.md | `39F5EFB277311700D9EDD90B1BDCBFCCDDF8868DA776412AC81D51A477088D44` |
| ROADMAP.md | `F10A1FFD008539ABA35200F5E8F243E258741C13A83994B0B56F9F0044C76D00` |
| DECISIONS.md | `89E6CB05128F9164975D6E66B2EBB5B442AA0CA92B9C7621F31D6B9388DEE889` |

Only this new report and those three existing documents are changed by the reconciliation. Previously prepared application/test changes and the earlier report are preserved. Historical checkpoint statements/counts remain historical; the current accepted-patch/pending-provider status above supersedes their earlier review gates. Stop for manual approval; no next stage is implied.
