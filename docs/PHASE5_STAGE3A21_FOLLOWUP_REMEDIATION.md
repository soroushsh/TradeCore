# Stage 3A.2.1 follow-up remediation

2026-11-27, Asia/Dubai. Baseline: `main`, `2f332a696b150c572ddd5aa395b6dea13dec031b`, initially clean. **F1 confirmed and corrected; F2 not reproduced because the pinned array mapping has no embedded-literal API. Await manual review and independent acceptance. Phase 5 remains incomplete.**

## Authorization and storage boundary

Only Begin ownership/accounting and the suspected array NULL dispatch gap were investigated. Reported E: Event ID 7/bad-block and Git CRC incidents were not independently resolved. No Release build, full solution build, full test suite, database test/connection, repair, Git integrity scan/repack/GC, commit, or shutdown was performed.

Small Debug projects and offline probes were created under `%USERPROFILE%/AppData/Local/Temp/TradeCoreStage3A21Followup-fe412a11d4d64918b86abc8f25b0a849`. All compilation/test artifacts stayed there. Existing cached packages were resolved using an empty local package source, with network/audit access disabled for restore; no packages/software were installed. SDK 10.0.404 was explicitly pinned in that temporary workspace. Only source/test/documentation edits were made on E:; the F: backup was not modified.

## F1 — confirmed: rejected Begin consumes another owner's budget

Original [Begin](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:27) charged `CapacityOperationBudget` before obtaining the per-budget authority lock and checking `Active`. An independently scheduled context with suppressed ExecutionContext flow has no ambient owner, so it passed the ambient check, paid the opening charge, and then rejected at `Active`. The existing owner test asserted only rejection and subsequent arithmetic, not unchanged counters.

Independent reproduction before source edits used the existing compiled baseline provider, real capacity budget and pinned dependencies, without a database:

1. Open an operation; precharge its work budget to leave 16,384 units.
2. Suppress ExecutionContext flow and start another worker sharing that budget.
3. Attempt Begin three times, capturing exceptions and all resource counters.
4. Attempt `policy.Validate(BigInteger.One)` in the original owner.

| Observation | Before | After |
|---|---|---|
| First two contenders | InvalidOperationException, each charged | InvalidOperationException, no charge |
| Third contender | OverflowException when adding to Int64.MaxValue work usage | InvalidOperationException, no charge |
| Rejected-attempt delta | 2 operations / 16,384 modeled bytes / 16,384 work | 0 in every resource counter |
| Original owner's subsequent validation | CapacityExceededException | Exact result `1` |
| Eight simultaneous workers, winner retained until every decision | 1 owner but 8 opening charges | 1 owner and 1 opening charge |

The signed-counter overflow was an existing checked failure, not wraparound. Its classification is preserved; a dedicated regression now confirms that it publishes neither counters nor ownership.

### Correction and synchronization

[ExactProviderOperation.cs:34](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:34) now performs `Active` check, complete opening reservation, operation construction and publication under the same authority lock. Ambient installation precedes publishing `Active=true`. A failed reservation reaches neither publication; a rejected contender never calls ChargeResources. Accepted operations retain exactly one node and `4096 × safety factor` modeled bytes/work, with zero input/output charge. No profile, cost formula, numeric representation or certificate grammar changed.

`CapacityOperationBudget.ChargeResources` validates and computes the complete next immutable usage record before assigning Usage. Its nested budget lock is reentrant. Begin and Reserve both acquire **authority gate → budget gate**; Dispose acquires only the authority gate. Budget methods neither acquire an authority gate nor invoke callbacks. No reverse acquisition path was found in the inspected lifecycle. Independent budgets have independent authorities. Normal async continuations share the ambient operation and reject nested Begin before charging; suppressed-flow workers must compete for the shared authority. Old-owner repeated disposal cannot release its successor. This is process-local synchronization, not persistent or cross-process ownership.

## F2 — unconfirmed: no array embedded NULL entry point exists

The actual installed dependency metadata and offline calls show this inheritance chain:

```text
ExactArrayTypeMapping<TCollection,TElement>
  NpgsqlArrayTypeMapping<TCollection,TCollection,TElement>
    NpgsqlArrayTypeMapping
      RelationalTypeMapping
        CoreTypeMapping
```

It does **not** derive from `NpgsqlTypeMapping`. The attempted baseline probe cast to that type threw InvalidCastException; reflection and actual model mappings then independently established the correct chain. Neither `GenerateEmbeddedSqlLiteral` nor `GenerateEmbeddedProviderValueSqlLiteral` exists on its public/inherited surface. Those methods do exist on the separate scalar mapping hierarchy. The initial probe cast failure is a harness correction, not an application finding.

With EF Core **10.0.15** and Npgsql EF **10.0.4**, the array's complete public SQL literal method set is:

- `GenerateSqlLiteral(object?)` → overridden `GenerateProviderValueSqlLiteral(object?)`.
- `GenerateProviderValueSqlLiteral(object?)` → scope check, then shared `ExactProviderLiterals.Null()` for null; non-null literals reject.

See [ExactTypeMappingSource.cs:117](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:117) and [shared NULL boundary:149](../src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:149). Arrays, nullable-element arrays, Lists and nullable-element Lists, including four mapping/clone forms, retain the same dispatch. **No production mapping change or unnecessary embedded overrides were added.** Such overrides would not compile against this hierarchy.

NULL remains exactly four ASCII/UTF-8 output bytes. Remaining output 3 rejects with all counters unchanged; remaining 4 or 5 emits SQL `NULL` and charges exactly four bytes plus one codec node and its modeled work/bytes. For the synthetic safety factors of two, the NULL codec costs 131,328 modeled bytes and work units. Missing/disposed scopes reject without returning a literal. The existing scalar four-entry-point regressions were also rerun. These conclusions are version-sensitive; an EF/Npgsql upgrade must revalidate the method surface.

## Profiles and resource evidence

- New regression profile: `provider-followup`, **version 31**, explicit test-only limits based on the existing `provider-fixture` v2, array count 4. Boundary profile `provider-begin-boundary` v31 explicitly selects finite work and separate operation/node ceilings. No production allowance is defined.
- Independent probe profile: `followup-probe` v31, hash `C8483F396EAC9C5639982C4226CCCD69067657F2033DF3F0F0900AE902DF605A`.
- Unchanged provider markers: `bigint-numeric-components-v4` / `exact-provider-resources-v4`. Stage 1 scales 28/28/112, Stage 2 profiles/certificates and Stage 2.1 reservation contracts remain unchanged.
- All assertions compare actual complete budget Usage records or independently derived exact deltas. These are logical resource counters; rejection still entails ordinary exception/lock/runtime overhead. **Zero budget charge does not mean zero physical allocation.**

## Regression procedures and results

New source: [ExactProviderBeginLiteralTests.cs](../tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs).

| Coverage | Reference | Cases |
|---|---|---:|
| 64 rejected retries through each public Begin entry point; original budget remains usable | line 38 | 2 |
| Barrier-forced 2/8 independent contenders, retained winner, one complete reservation and subsequent reuse | line 62 | 4 |
| Memory/work/operation/node boundaries at −1/exact/+1; failed reservation recovery | line 107 | 12 |
| Checked overflow leaves no partial state | line 140 | 1 |
| Inherited ambient context; simultaneously active independent budgets; stale-owner disposal | lines 151, 165, 185 | 3 |
| Null arguments/profile mismatch | line 200 | 3 |
| Four collection shapes × two public methods × 3/4/5 remaining bytes; four clone forms per case | line 228 | 24 |
| Actual absence of embedded APIs; missing/disposed scope checks across all shapes/clones | lines 255, 270 | 8 |
| **Total new xUnit cases** | | **57** |

Workers use barriers, countdowns and explicit lifetime gates, not sleeps. Suppressed ExecutionContext flow establishes independently owned facades; inherited-flow tests exercise the other path. Gate timeouts only bound a broken test, not establish interleavings.

The temporary harness copies the 13 isolated provider source files, shared fixtures and selected test files onto C:. It references cached baseline Application/Domain assemblies and the exact installed EF/Npgsql/xUnit packages. It does not reference or invoke API startup, configuration secrets or database fixtures. A second temporary provider source copy restores only the independently inspected original Begin ordering; no Git checkout/reset or primary-source rollback is involved.

| Run | Passed | Failed | Skipped | Meaning |
|---|---:|---:|---:|---|
| Original-ordering source control, new tests only | 50 | **7 expected** | 0 | Deterministically detects the accounting defect; F2/boundary controls pass |
| Final corrected source, focused Debug selection | **180** | **0** | **0** | 57 new + 122 existing text/NULL + 1 existing owner regression |

Both focused provider/test builds completed successfully. The independent after-probe also reports zero rejected-attempt deltas and a usable active owner; no probe observations are added to xUnit counts. An initial test-harness run had 178 pass/1 fail because a work-boundary vector used Int64.MaxValue, exercising overflow instead of the intended finite quota. The finite quota vector was corrected; the overflow behavior is preserved and separately asserted. No production error behavior or existing assertion was weakened.

Reproduction commands in the retained C: workspace:

```powershell
dotnet test BeforeTests/FocusedTests.csproj -c Debug --no-restore --disable-build-servers `
  -p:UseSharedCompilation=false -p:BuildInParallel=false `
  --filter 'FullyQualifiedName~ExactProviderBeginLiteralTests'
# Expected: 50 pass, 7 failures in the original Begin control.
dotnet test FocusedTests/FocusedTests.csproj -c Debug --no-restore --disable-build-servers `
  -p:UseSharedCompilation=false -p:BuildInParallel=false `
  --filter 'FullyQualifiedName~ExactProviderBeginLiteralTests|FullyQualifiedName~ExactProviderTextNullTests|FullyQualifiedName~IndependentWorkerCannotOwnAnAlreadyActiveArena'
# Expected: 180 pass, zero failures/skips.
dotnet run --project AfterProbe.csproj -c Debug --no-restore --disable-build-servers `
  -p:UseSharedCompilation=false -p:BuildInParallel=false
```

Evidence includes `before-probe.txt`, `after-probe.txt`, baseline DLL copies, controlled before/after sources/projects and `results/focused-before.trx` / `focused-after.trx`. Temporary evidence is not durable production audit storage. Cached prerequisite assemblies were not rebuilt; this does not establish a full-source solution build.

## Deferred validation and remaining risks

- **Not run:** Release/solution builds, full suites, benchmarks, integration/database tests and Git object integrity scans. The user restricted heavy work until storage is independently safe. No full-regression or hardware/Git-integrity acceptance is claimed. Database cases were not submitted, so there is no new PostgreSQL pass/skip count; the historical five installed-ledger skips remain unresolved.
- Earlier integer division, rational canonical validation, numeric array/canonical codecs, exact NUMERIC transport and arithmetic/capacity/reservation algorithms were not changed. Only the focused existing text/NULL/owner regressions were rerun; their other suites remain unverified in this follow-up.
- All ownership remains in-process; no durable provider, guaranteed physical allocation reservation, cross-process settlement, ledger or transactional execution is proven or added.
- Preserve the database permission freeze, credential/security configuration, corrected RiskCalculator, MessageBuilder/Phase 4 and deferred browser verification. No database connections, financial persistence, execution, paper/live trading, Stage 3B/4/6 or automatic shutdown.

## Exact repository changes and stop

1. `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs` — atomic ownership/reservation ordering.
2. `tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs` — 57 focused regressions.
3. `docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md` — this report.
4. `docs/PROJECT_STATUS.md` — actual checkpoint, restricted validation and blockers.
5. `docs/ROADMAP.md` — follow-up state and review gate.
6. `docs/DECISIONS.md` — Begin ordering, pinned array API evidence and storage boundary.

Completion checks: all six tracked/untracked changes inspected; documentation saved/read back; `git diff --check` reports no whitespace errors (only existing LF/CRLF conversion warnings). The 13 tested provider source copies and new regression source match the repository bytes. RiskCalculator SHA-256 remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`; MessageBuilder and mapping sources are unchanged. All task-owned builds, test workers and probes have finished; no subagents were used. These small read/hash/diff checks do not certify E: storage or Git object integrity.

No commit/push. Stop for manual review. Storage safety and a fresh independent audit remain gates; do not mark Stage 3A or Phase 5 accepted/complete.
