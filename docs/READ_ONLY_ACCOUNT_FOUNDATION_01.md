# Read-only account foundation — Implementation Mission 01

Date: 2026-12-03, Asia/Dubai. Repository: `E:\Development\TradeCore`.
Branch/HEAD: `main / bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`.

**IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW.**

## Authority and scope

The owner's Read-Only Account Integration Foundation / Implementation Mission 01 explicitly authorizes this bounded implementation. It supersedes historical implementation-stop labels only for this account-observation slice. It does not approve the broader Stage 3B.2 package, O06–O10, detailed D06/D12, final Cross N, persistence or later phases. Phase 5 remains incomplete. Implementation-author testing is not independent acceptance; a future reviewer must establish eligibility from actual contribution history.

Inspection found eight source projects and three test/harness projects in TradeCore.sln, existing exchange contracts and pure paper helpers, but no concrete IExchangeAdapter, complete paper adapter or mock account provider. No external exchange has been selected. Missing PaperExchangeAdapter.cs was an incorrect assumed path, not evidence of storage failure. This mission uses one sequential writer; no second instance or subagent was dispatched, and no assertion about another process being stopped is made.

## Components and dependency decision

| Component | Implementation |
|---|---|
| Read-only contract | `src/TradeCore.Exchange.Abstractions/AccountSnapshot.cs`: AccountBinding, AccountBalances, AccountPosition, AccountOpenOrder, AccountSnapshotMetadata, AccountSnapshot, AccountReadResult and IReadOnlyAccountProvider |
| Validation | `src/TradeCore.Application/Accounts/AccountSnapshotValidator.cs`: explicit AccountSnapshotPolicy, deterministic SnapshotValidation, no clocks or IO |
| Reconciliation | `src/TradeCore.Application/Accounts/AccountReconciliation.cs`: immutable internal commitment view and pure AccountReconciliation result |
| Mock | `tests/TradeCore.UnitTests/AccountObservationFixture.cs`: TEST-ONLY DeterministicAccountProvider and fixed synthetic fixtures |
| Tests | AccountSnapshotValidationTests, AccountReconciliationTests, AccountProviderContractTests |

Application now explicitly references the existing dependency-free Exchange.Abstractions project. That project references no Application, Infrastructure or venue transport. Domain is unchanged. IExchangeAdapter and its existing execution/read DTOs remain byte-preserved; their mandatory decimal fields and mutation methods are unsuitable as the sole read-only snapshot boundary. Existing PositionSide and MarginMode enums and ExchangeAccountContext are reused. The existing Paper project, PaperMarketSimulator and accepted arithmetic/reservation/settlement code remain unchanged. The mock is test support, not a second concrete exchange adapter.

One provider call reads balances, positions and all open-order pages into one coherent snapshot. Separate independently timed getter interfaces were deliberately avoided. Actual IO belongs to a separately approved infrastructure/venue implementation. Neither the new provider nor reconciliation is registered in API dependency injection, endpoints, workers, RiskCalculator or financial write paths.

## Field mappings and unknowns

There are no real API endpoint or field mappings in this mission. The following are normalized contracts and deterministic fixture mappings only. Each snapshot uses one explicit settlement asset; unsupported mixed collateral or currency conversion must be marked incomplete by a future provider.

| Requested information | Normalized representation / synthetic fixture |
|---|---|
| Owned identities | Existing ExchangeAccountContext (UserId, AccountId), ExchangeId, ExternalAccountId, SettlementAsset; fixed synthetic-venue / synthetic-account / USDT |
| Wallet / equity / available | Nullable decimals: 100 / 102 / 60 |
| Used / maintenance margin / unrealized PnL | Nullable decimals: 25 / 3 / 2 |
| Available-balance semantics | Unknown or ExcludesPositionAndOpenOrderMargin, with explicit semantic version; fixture uses synthetic-semantics-v1 |
| Positions | External ID, instrument ID, side, quantity, entry, mark, nullable liquidation, initial/maintenance margin, unrealized PnL, Cross/Isolated mode |
| Position fixture | Long quantity 4, entry 10, mark 10.5, liquidation unavailable, initial margin 25, maintenance 3, PnL 2; Cross and Isolated scenarios |
| Open orders | External ID, instrument ID, side, Open/PartiallyFilled/Unknown, original/filled/remaining quantity, reserved margin, optional position link |
| Partial-fill fixture | Original 10, filled 4, remaining 6, reserved margin 15, linked position-1 |
| Metadata | Stable ObservationId, nullable ExchangeTime, ReceivedAt, completeness flags, optional nonnegative sequence/epoch and opaque SourceVersion |
| Completeness | Balances, Positions, OpenOrders, PaginationComplete and Coherent must all be asserted; default/uninitialized arrays are not empty evidence |
| Failures | Typed Timeout, AuthenticationFailed, RateLimited, Disconnected and InvalidResponse; no raw exception/API payload or credentials |

Null is never converted to zero. Missing required balance, position or order values reject usability. Missing liquidation price remains explicitly unavailable; it does not produce liquidation-risk or financial authority. Wallet, equity and PnL may be negative; available/used/maintenance margin cannot be negative for a usable observation in this bounded contract. No equation between wallet, equity, available balance and margin is invented. The synthetic available value deliberately differs from equity minus used margin.

## Validation and lifecycle

Provider contract: request owned data, validate/bind source identity, normalize supported facts, exhaust pagination and verify component coherence, then return one observation or typed failure. The validator independently checks the binding, closed enums/flags, required fields, IDs/count bounds, timestamp chronology/freshness, order quantities and referenced position/instrument consistency. Sum checks use existing DecimalPrecision.AddExact so silent decimal rounding rejects.

Time and policy are explicit function inputs. Test policy is 30 seconds maximum age, 2 seconds permitted clock skew, 128 records per collection; these are synthetic fixture choices, not approved production defaults or D06 retry/timeouts. Source time and receipt time are checked separately; a later receipt never renews source freshness. Boundaries are inclusive. No retry loop, cache fallback or stale-state financial authorization is implemented.

Optional sequences require an epoch. Regression, disappearance after a sequenced observation, or epoch reset rejects until a future explicit reconciliation policy exists. Duplicate observation ID, sequence or source version must retain identical source metadata and payload; only receipt time and collection ordering may differ. Providers must preserve a stable source observation identity on retransmission. Changed duplicate content rejects. An unvalidated previous snapshot cannot supply replay trust. Version strings are opaque equality tokens, not guessed sortable numbers.

## Pure reconciliation and exact retention

InternalAccountCommitments is a host-created owned, complete, immutable view with a version and disjoint commitments. Each commitment has a unique ID, closed kind, instrument/side/quantity, optional external ID, explicit settlement-asset FinancialHold and existing ReservationAmounts. Shared backing must be represented once by the trusted host. Duplicate IDs or same-kind external references, negative resources, malformed or foreign/incomplete internal state reject.

The four existing resource dimensions are retained as exact existing ReservationAmounts. FinancialHold is an independent decimal observation of margin; no conversion from Logical/ProtectedClose or resource vector to cash is performed. Financial-core types, quantities, original resource domains, accepted S3/PDR logic, profiles and hashes are unchanged.

Only explicit provider semantics that available balance already excludes both position and open-order margin permits an availability estimate. Matching requires external ID, instrument, side and quantity. Filled positions match active quantity; open orders match remaining quantity. Covered hold is the lesser of internal FinancialHold and the matched source initial/reserved margin. Only the exact uncovered difference and local unsubmitted/separate protective holds are deducted from source available balance. Equity is never used as a fallback balance. A negative or unrepresentable result holds with no estimate, rather than clamping or silently rounding.

Filled commitments and all protective resources remain retained even when their margin is already reflected externally. UNKNOWN internal orders always hold. Missing externally identified orders/positions, mismatched quantities/instruments/sides, stale/partial/contradictory data and failed responses hold. Missing data is never final cancellation or non-use proof. External UNKNOWN status is represented but cannot make a usable complete snapshot.

Every result has AuthorizesNewExposure=false and ResourcesReleased=Zero. Valid results are observation estimates only. Rejection publishes no partial availability estimate or adjusted commitment plan; original immutable commitments remain unchanged. For well-formed internal facts, ResourcesBefore equals ResourcesRetained in all four dimensions on success and external failure. Malformed internal facts have no certified aggregate totals; their original input is still not mutated.

The S3 regression retains exact disjoint resources for 400 filled, 600 remaining and a separate protective allocation. Its monetary 1000/400/600 scenario labels are not a proportional release algorithm. No missing response, cancellation inference or balance reconciliation can release the 600 remainder. This module never invokes a reservation participant, journal writer or store.

## Preserved financial requirements

The original 100-dollar wallet / configurable 2% risk example produces 2 dollars of hypothetical risk, quantity 2 at entry 10 / explicit SL 9, with explicit TP 13 giving 3:1 reward/risk and reward 6. A wider stop produces quantity 1; changing the user's percentage changes sizing. The regression uses the existing unchanged RiskCalculator. TP remains a fixture/requirement, not a new execution or automatic protective-order feature.

Cross/Isolated information remains distinct. No N value, equality, scope or reopening policy is selected. Isolated observations do not share or clear Cross commitments or protective resources. No double spending, release or trading capability follows from these observations. Existing independent messaging and signal boundaries remain unchanged.

## Executed validation and raw evidence

Evidence directory: `bin/ReadOnlyAccountFoundation01-20261203/` (ignored local evidence; not staged). Commands ran sequentially, with no installation or database operation:

```text
dotnet build TradeCore.sln -c Debug --no-restore -v minimal
dotnet build TradeCore.sln -c Release --no-restore -v minimal
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c <Debug|Release> --no-build --no-restore --filter "FullyQualifiedName~AccountSnapshotValidationTests|FullyQualifiedName~AccountReconciliationTests|FullyQualifiedName~AccountProviderContractTests" --logger "trx;LogFileName=focused-<configuration>-final.trx" --results-directory bin/ReadOnlyAccountFoundation01-20261203 --verbosity minimal
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c <Debug|Release> --no-build --no-restore --logger "trx;LogFileName=unit-<configuration>-final.trx" --results-directory bin/ReadOnlyAccountFoundation01-20261203 --verbosity minimal
```

| Final check | Debug | Release |
|---|---|---|
| Whole solution build | PASS, 0 warnings / 0 errors | PASS, 0 warnings / 0 errors |
| Focused account tests | 87 passed / 0 failed / 0 skipped | 87 passed / 0 failed / 0 skipped |
| Complete unit project | 1825 passed / 0 failed / 0 skipped | 1825 passed / 0 failed / 0 skipped |

The 87 focused cases are included in each 1825-case full run, not additional distinct full-suite cases. Exact parameterized identities and outcomes are retained in four final TRX files and `final-test-identities.csv`; `validation-summary.json` records counters and cross-configuration identity comparisons. Both initial build-Debug.log and focused-Debug.trx/log (85 passed before final side-matching/example changes) remain historical, not final-source evidence. Final files use distinct names and do not overwrite the initial results.

Coverage includes all 18 requested categories: valid account data; six missing balance fields; five identity substitutions; stale source/receipt; invalid chronology and skew; partial/coherence/pagination failures; rate limiting; timeout; duplicate/replay and conflicts; position reconciliation; order reconciliation and remaining quantities; Cross/Isolated preservation; covered/uncovered reservations; UNKNOWN retention; protective retention; mock and alternate synthetic provider conformance; atomic rejection; exact four-dimensional retention. Additional cases cover sequence resets/regression, malformed internal state, duplicate backing references, direction mismatch, precision failure and original financial examples.

IntegrationTests were built as part of the solution but not executed. No PostgreSQL acceptance, physical capacity, live API timeout/authentication, credential security, live reconciliation or independent review is claimed. Historical allocation cause 99,528 > 16,384 bytes remains UNRESOLVED; later unit passes do not resolve or recertify it.

## Exact mission changed-file inventory

One existing source-project file modified:

```text
src/TradeCore.Application/TradeCore.Application.csproj
```

Seven new source/test files:

```text
src/TradeCore.Exchange.Abstractions/AccountSnapshot.cs
src/TradeCore.Application/Accounts/AccountSnapshotValidator.cs
src/TradeCore.Application/Accounts/AccountReconciliation.cs
tests/TradeCore.UnitTests/AccountObservationFixture.cs
tests/TradeCore.UnitTests/AccountSnapshotValidationTests.cs
tests/TradeCore.UnitTests/AccountReconciliationTests.cs
tests/TradeCore.UnitTests/AccountProviderContractTests.cs
```

Eleven existing documents updated additively, with incoming bytes retained:

```text
docs/PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md
docs/PHASE5_STAGE3B2_DATABASE_DESIGN.md
docs/PHASE5_STAGE3B2_SECURITY_DESIGN.md
docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md
docs/PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md
docs/PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md
TRADECORE_HANDOVER_CODEX_02.md
docs/PROJECT_STATUS.md
docs/ROADMAP.md
docs/DECISIONS.md
docs/DEVELOPER_HANDOFF.md
```

One new documentation file: `docs/READ_ONLY_ACCOUNT_FOUNDATION_01.md` (this report). Total mission inventory: 20 paths. Local raw logs, TRX, inventories, helper scripts, identity CSV and fingerprints live in the separate ignored evidence directory. Normal ignored compiler outputs are also produced by the authorized builds.

Entry checkpoint was 304 Git-enumerated tracked/nonignored untracked files, 8 modified tracked / 31 untracked / zero staged. Expected closure is 312 enumerated files, 9 modified tracked / 39 untracked files / zero staged, same branch/HEAD. File counts use `git status --porcelain=v1 --untracked-files=all`; default compact status shows 38 untracked entries because it collapses the two new Accounts files into one directory entry. The first closure-verifier count assertion exposed this display distinction and was corrected without source changes; its diagnostic is retained in `verification-initial-diagnostic.txt`. Cumulative Git changes include prior source/tests/docs and must not be attributed to this mission. `incoming-files.json` and `incoming-git-status.txt` preserve the entry inventory. Final preservation verification checks 292 unrelated whole-file hashes, 11 original document-byte suffixes and the exact single csproj reference insertion; results and exact final porcelain inventory belong to `final-verification.json` and `final-git-status.txt`.

## Limits, remaining decisions and stop

Final closure verification passed: all 304 incoming files accounted for (292 unchanged whole-file hashes, 11 preserved original document suffixes, one exact project-reference insertion), 312 final enumerated files, 20 mission paths, unchanged main/HEAD, 9 modified tracked / 39 untracked files / zero staged. Debug/Release identity sets match for both focused and full unit runs, and every focused identity is present in its full run. `git diff --check` exited 0 with no whitespace findings; Git emitted working-copy LF-to-CRLF conversion notices for existing incoming files, which are not build warnings. Final source/report fingerprints and cumulative exact porcelain status are retained in the evidence directory. No broader evidence seal, storage-health conclusion or independent acceptance is claimed.

No concrete venue mapping, adapter selection, live calls, credentials, encrypted credential implementation, runtime registration, storage model, migration, production posting or execution is included. Provider implementations must later verify venue-specific collateral/margin semantics, authenticated account binding, bounded transport deadlines/parsing, pagination and coherent source provenance. Fixture flags/semantic versions and raw caller-created records are not cryptographic or independent authority. No real transport exception/deadline controller or durable snapshot history is tested here; the mock reproducibly models classified failures. The validator is stateless: the trusted caller must supply its retained previous observation if duplicate/regression checks across reads are required.

The reconciliation estimate requires a coherent disjoint internal view and does not establish its provenance or atomic relationship with future financial transactions. Shared backing discovery, multi-currency collateral, FX, unsupported products, position splitting/aggregation, production policy/calibration and authoritative sequence reset handling remain future reviewed work. Optional liquidation information is not sufficient to satisfy unresolved Cross risk gating.

Next: eligible independent review of these exact source/test fingerprints and this bounded scope. Only later, after owner direction, select one exchange and define official mappings/security/transport tests. O06–O10, detailed D06/D12, S01–S04, Cross N and the broader Stage 3B.2 design gates remain open. No automatic progression to a concrete adapter, Stage 3B.3, financial posting, order execution or later phase.

**STOP — IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW.**
