# Stage 3A.2.1 final concurrency validation

2026-11-27, Asia/Dubai. **Scoped concurrency verification passed. Complete Stage 3A.2.1 remains PENDING FULL VALIDATION.** No production correction was necessary or made.

## Isolated snapshot and integrity

- Read-only origin: `E:\Projects\TradeCore`. Validation root: `C:\TradeCore-Stage3A21-Concurrency-Validation`.
- Destination absence was checked before creation; no existing directory was overwritten. Copied the complete current working tree, including modified/untracked files and frontend dependencies, excluding `.git`, `.vs`, `bin`, `obj`. Included project/configuration files were preserved.
- User-supplied baseline: `2f332a696b150c572ddd5aa395b6dea13dec031b`. No Git command was run; HEAD was deliberately not reverified through Git. The authority for this validation is the SHA-256-verified current working-tree content, including its uncommitted patch.
- **22,762 files / 558,941,616 bytes** copied. Every file was hashed before copying, rehashed at its E: origin and hashed at C:. All three matched. No source copy/read/hash failure occurred. The process refused included reparse points and used create-new file writes.
- `CONCURRENCY_SNAPSHOT_MANIFEST.json` records every relative path, size and SHA-256. Manifest SHA-256: `4023D62AE0C777C4EDC960B3761612931C9D96841B4EC36AA8B8EBA9C62AD634`.
- After execution, all **22,762 original C: files** still matched the manifest. The **200 source/test/documentation/root project/configuration files** checked again against E: also matched. No copied file changed. These checks are in `validation-artifacts/snapshot-final-verification.json`.
- SDK **10.0.404**, Debug actual unit-test project and copied project references compiled on C:. NuGet restore used existing project dependencies without package/version changes. TEMP/TMP and result paths were explicitly on C:. No E: project was built.
- **27 Debug portable PDB files** (including copied dependency PDBs) were inspected: zero E: source documents. The final new-test PDB document points to C: and has the same SHA-256 as the final test file: `D52C8C895E55AA100B08E41A663C1ECE46894940D1320B5EF3CADFADB301A221`. See `validation-artifacts/pdb-verification.json`.

## Executed scenarios and synchronization

New test: `tests/TradeCore.UnitTests/ExactProviderConcurrencyValidationTests.cs` (26 cases). All paths call the actual copied production implementation. Read-only reflection obtains the existing authority monitor, ambient slot and disposed/active fields, and creates delegates to the actual internal reservation methods. It never rewrites private state.

| Test method / source line | Cases | Verified behavior |
|---|---:|---|
| ExistingAuthorityMonitorForcesBothReserveDisposeOrders :63 | 6 | Reserve-first and Dispose-first for successful, exhausted-estimate and checked-counter-overflow budgets. Exactly one ordering; full usage record preserved on rejection; no refund or partial publication; terminal disposed/inactive state. |
| ExhaustedOrExceededDimensionPublishesNoOtherCounters :101 | 7 | Rejection on memory, input, output, GCD, allocation-node, state-bit and intermediate-bit limits; owner remains live and can make a valid reservation. |
| CheckedCostMultiplicationFailsBeforeAnyReservation :120 | 2 | Estimated-byte and work safety-factor multiplication overflow before reservation; ownership and all counters unchanged. |
| ExactResourceBoundaryIsAcceptedAndFollowingUnitIsRejectedAtomically :131 | 6 | Memory, input, output, GCD, allocation-node and work exact boundaries accepted; next unit rejected without partial usage; disposal does not refund. |
| OldReservationAndRepeatedDisposalCannotReleaseOrChargeSuccessor :155 | 1 | Old operation rejects reservation; repeated old disposal cannot release or clear a same-budget successor; authority identity and cumulative successor usage preserved. |
| PrepaidTextCompletesAfterNonDrainingDisposeWithOptionalSuccessor :171 | 2 | Exact UTF-8 prepayment, paused before payload read, completed disposal while worker remains blocked, exact text result after resume, no second charge; optional successor retains ownership. |
| MultistageTextRejectsNextReservationAfterDisposeWithoutRefund :223 | 2 | Metadata phase paid before pause; disposal before payload reservation; second reservation rejects, no stream/payload access, retained metadata cost; optional successor untouched. |

**Monitor schedules:** one dedicated worker acquires the real authority monitor and waits for the competing worker's intent signal. It calls actual Reserve or Dispose reentrantly while retaining that monitor. The other worker calls the opposing production method. The chosen logical order cannot reverse with scheduling. Intent signalling does not assert that an OS thread is already parked inside `Monitor.Enter`. These tests force the two critical-section orders; they are not an exhaustive scheduler exploration or a pause inside an individual budget arithmetic instruction.

**Prepaid schedules:** a test-owned `DbDataReader` pauses either in metadata-length retrieval (after metadata payment, before payload payment) or in stream acquisition (after complete payload payment, before any payload read). `ManualResetEventSlim` signals control release. Dispose completes on a separate inherited worker while payload work remains paused. The controller then explicitly detaches its own stale ambient reference and optionally begins a successor using the same budget. Workers are awaited before reader disposal. There are no sleeps, production synchronization hooks, production task tracking or draining changes. Timeouts are failure bounds, not ordering mechanisms.

## Resource accounting evidence

All eight `ResourceRequirements` fields are compared as complete records. Raw observed records for all 26 cases are retained in the final TRX and `validation-artifacts/resource-evidence.json`. Synthetic fixture safety factors are both 2; these are logical estimates/work units, **not measured physical allocations or peak memory**.

Record order below: `(StateBits, IntermediateBits, Operations, GcdSteps, EstimatedBytes, WorkUnits, InputBytes, OutputBytes)`.

| Observed state | Full record |
|---|---|
| Opening | `(0,0,1,0,8192,8192,0,0)` |
| Reserve wins, successful nonzero cost | `(31,61,3,3,8209,8211,23,29)` |
| Dispose wins, otherwise usable budget | `(0,0,1,0,8192,8192,0,0)` |
| Completed prepaid text, no successor | `(0,0,3,0,141248,141248,15,0)` |
| Completed prepaid text plus successor opening/reservation | `(31,61,6,3,149457,149459,38,29)` |
| Second-stage rejection, no successor | `(0,0,2,0,9216,9216,0,0)` |
| Second-stage rejection plus successor opening/reservation | `(31,61,5,3,17425,17427,23,29)` |

The 15-byte payload contains Persian text and a non-BMP character and returns exactly. Overflow tests include WorkUnits already at `long.MaxValue`; Reserve converts checked counter overflow to `CapacityExceededException`, without publishing any other counter. FixedCost argument multiplication retains its existing `OverflowException` classification and similarly publishes nothing. No financial calculation was changed.

## Actual execution results

| Fresh Debug run | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Initial new concurrency cases | 26 | 0 | 0 |
| Combined focused regressions | 223 | 0 | 0 |
| Final rebuilt run with recorded resource output | 223 | 0 | 0 |

These are overlapping runs, **223 unique cases**, not 472 unique tests. The final 223 comprise 26 new cases plus 57 existing Begin/NULL, 17 lifecycle, 122 text/NULL and 1 active-arena ownership case. No test execution failed. Final Debug compilation succeeded. The first two TRXs retain their respective earlier test-source revisions; the final TRX and final PDB checksum identify the delivered test source.

Reproduce from the C: root (all continuation lines below belong to one PowerShell command):

```powershell
$env:TEMP='C:\TradeCore-Stage3A21-Concurrency-Validation\validation-artifacts\tmp'
$env:TMP=$env:TEMP
$env:MSBUILDDISABLENODEREUSE='1'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --configuration Debug --no-restore `
  --filter 'FullyQualifiedName~ExactProviderConcurrencyValidationTests|FullyQualifiedName~ExactProviderLifecycleTests|FullyQualifiedName~ExactProviderBeginLiteralTests|FullyQualifiedName~ExactProviderTextNullTests|FullyQualifiedName~IndependentWorkerCannotOwnAnAlreadyActiveArena' `
  --results-directory validation-artifacts/results --logger 'trx;LogFileName=concurrency-reproduction.trx' `
  --disable-build-servers -p:UseSharedCompilation=false -nodeReuse:false
```

Read-only snapshot/PDB verification can be rerun with `./validation-artifacts/Verify-ValidationSnapshot.ps1`. It reads E: hashes and writes verification evidence only on C:.

## Confirmed contract and limitations

- Reserve and Dispose serialize at the existing authority boundary. Reservation-first retains its complete cumulative cost; disposal-first rejects old reservations. A failed reservation leaves no partial record or ownership transition.
- Dispose is deliberately **non-draining**: it releases shared authority once and detaches only its caller's matching ambient slot. It does not join, cancel or track already-prepaid workers. Such local work may finish after Dispose. Any subsequent reservation on the old operation rejects.
- Same-budget successor authority survives old-worker completion, rejected old reservations and repeated old disposal. Budget usage is cumulative across successors, not refunded or reset.
- The reader and stream are exclusively owned by one worker. The controller accesses only test synchronization, ordered counters and operation state. No reader or DbContext thread-safety claim follows; no EF context is used by these new tests. Real provider buffering/reader disposal during active I/O, shared-context use and caller violations of lifetime ownership were not validated.
- This is deterministic process-local evidence for the selected contract, not production durability, physical memory calibration, all possible interleavings, all provider APIs or cross-process persistence.
- Release, full unit/regression/integration suites and PostgreSQL tests were **not executed**, as instructed. Zero selected cases skipped does not mean excluded suites passed. E: storage/Git integrity remains unresolved; successful reads/hashes are not disk repair or a health certificate.
- No new concurrency defect was demonstrated. Full Stage 3A.2.1 acceptance remains pending broader approved validation. No Stage 3B/4, persistence, ledger/store or execution work is authorized by this result.

## Exact change inventory and safety

Relative to the verified current-working-tree snapshot:

1. Added `tests/TradeCore.UnitTests/ExactProviderConcurrencyValidationTests.cs`.
2. Added `docs/PHASE5_STAGE3A21_CONCURRENCY_VALIDATION.md` (this report).
3. Added `CONCURRENCY_SNAPSHOT_MANIFEST.json` (copy evidence).
4. Added `validation-artifacts/Verify-ValidationSnapshot.ps1`, verification/resource JSON files, three build/test logs and three TRX result files. `validation-artifacts/inventory.json` lists every non-build file added and every generated build-artifact path with SHA-256.
5. Debug `bin`/`obj` outputs and temporary build/test files exist only on C:. No copied production, existing test, project, configuration, status, roadmap or decisions file was edited.

E: was only read. No Git commands, commits, PostgreSQL access, schema/migration/permission/credential change, disk repair, production synchronization hook or paper/live trading activation occurred. Existing RiskCalculator and Phase 4 sources remain byte-identical to the snapshot. Stop for manual approval; complete Stage 3A.2.1 and Phase 5 are not marked complete.
