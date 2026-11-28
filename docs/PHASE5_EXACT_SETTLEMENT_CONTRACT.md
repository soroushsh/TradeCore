# Phase 5 — Exact Financial Settlement Contract

## Independently accepted offline settlement checkpoint — 2026-11-28

Developer 2's read-only audit returned ACCEPT for P2 replay, P3 fixtures, offline replay/admission resource boundaries, retained evidence credibility and the complete offline exact settlement contract within this report's limited grammar. No P0/P1/P2 remains identified in that scope. The reviewer authored continuation documentation, not audited production/tests; this shared-conversation review was not blinded and used retained Developer 1 execution evidence. Historical pending-review labels below are retained history. Complete Stage 3A.2.1 provider, production authentication/durability and Phase 5 are not accepted.

New supplemental coverage adds 30 deterministic cases: three successive profile rebases, changed keys/source misses, wrong-key source responses, throwing sources, unrelated close profiles, exact byte/work budget boundaries and unchanged state/no new financial plan on replay. No production behavior changed. Fresh full Debug/Release solution builds: 11 projects, zero warnings/errors. Fresh supplemental 30/0/0; settlement 229/0/0; complete Debug and Release unit suites each 1,111/0/0 with zero exclusions, same actual test IDs and all previous 1,081 retained. These new tests are not themselves independently audited. No integration/PostgreSQL/browser/frontend execution.

See PHASE5_EXACT_SETTLEMENT_REPLAY_REMEDIATION.md for complete coverage, exact checkpoint inventory, trust limitations and evidence at bin\AcceptedSettlement-20261128T164941Z-1c042da3. C:\Projects\TradeCore is the sole sequential developer repository. A new recovery/checkpoint commit cannot restore unavailable original commit 2f332a696b150c572ddd5aa395b6dea13dec031b. GitHub preservation excludes local TRX/log/recovery evidence, which still needs independent backup. Next gate remains separately approved full provider acceptance; database permission freeze, runtime identity and deferred-browser blockers persist. No database, later-stage, persistence or execution integration is authorized.


## Developer 2 continuation checkpoint — 2026-11-28

Developer 1's usage-limit interruption was followed by Developer 2's sequential continuation in the existing C: repository. The implementation and complete validation reports were already saved. Developer 2 verified the unchanged main/32f baseline, all 235 source-checkpoint hashes, all 50 retained artifact hashes, final PDB/non-generated source checks and all 1,016 previous passing names in the identical 1,081-case Debug/Release suites. No new source/test changes or fresh test execution were necessary. The 199 settlement passes, 65 new regression cases and clean Debug/Release solution builds are Developer 1's retained remediation results, checked by Developer 2; the four pre-fix failures are intentional controls. See PHASE5_EXACT_SETTLEMENT_REPLAY_REMEDIATION.md for attribution, full inventory and continuation evidence. Six documentation files alone were updated in this continuation. This is not independent acceptance; Settlement/provider/Phase 5 acceptance and production persistence/security gates remain pending. No database or later-stage work is authorized.


## Current replay amendment — 2026-11-28, pending independent review

P2 historical replay/profile-rebase and P3 fixture corrections are implemented. See PHASE5_EXACT_SETTLEMENT_REPLAY_REMEDIATION.md for the four expected pre-fix failures, source references, compatibility/security boundaries and 65 new regressions. Current settlement selection **199/0/0**; full Debug and Release unit suites **1,081/0/0**, zero full-suite exclusions, full solution builds 0 warnings/errors. The earlier 134/1,016 results and source line references below are historical pre-remediation evidence.

Current replay requires an application-owned ISettlementReplaySource plus an explicit, separate historical-profile verification budget. The source supplies authenticated committed receipt/provenance and the retained expected integrity fingerprint. A raw receipt/self-computed hash is not authority. The original `exact-reduce-fill-v1` command hash and financial formulas are unchanged; replay hashes with the ARCHIVED original profile, not current admission policy. New plans retain current profile/certificate/version validation. Replay returns the original receipt with no Plan/capacity/financial/outbox intent and leaves the close meter and reservation unchanged; verification has its own metered computation cost.

New format-1 replay evidence must be stored/authenticated atomically with future financial commits; no persistent implementation exists. Unknown/lost provenance is rejected, not inferred from current state. Immutable fingerprints are corruption/substitution checks, not signatures or proof of commitment. Trusted source injection is a host boundary, not client input. Future providers must enforce authenticated provenance, bounded lookup, unique fill/account-key constraints and transactional recovery. No durable-idempotency or production acceptance claim.

Advance fixtures now give each new fill a distinct deterministic ID; retries retain the original identity. Accepted arithmetic/capacity/provider source, RiskCalculator and Phase 4 remain unchanged. Complete Settlement/Stage 3A.2.1/Phase 5 acceptance pending; no persistence, database, Stage 3B/4/6 or execution approval. Earlier history below is retained.


2026-11-28, Developer 1, `C:\Projects\TradeCore`. **Isolated contract implemented and freshly validated offline; independent review pending.** No acceptance of complete Stage 3A.2.1, production financial correctness or Phase 5 is implied.

## Scope, architecture and trust boundary

The recovered slice plans one trusted, already-proposed reduce-only fill for a ONE-WAY linear-USDT position. It performs no IO, order execution, persistence, funding, clock/random identity generation or notification. No production implementation changes were necessary after review. This task adds 35 settlement regression cases and documentation.

- `src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementContracts.cs:9`: user/account/position/order/fill identity; request expected versions; pinned market/schedule facts; segregated balances; immutable financial/capacity/receipt/outbox intents.
- `ExactSettlementContracts.cs:31`: prior snapshot must be assembled from owned, locked, authenticated facts by a future orchestrator. Its identity contains the fill being proposed, not an assertion that a stored position belongs to that fill.
- `ExactSettlementPlanner.cs:14`: typed result and fail-closed capacity/range/argument rejections.
- `ExactSettlementPlanner.cs:40`: authenticated NameIdentifier must identify exactly one nonempty user and match the owned snapshot/request. Caller-supplied IDs are not proof of authentication.
- `ExactSettlementPlanner.cs:55`: registry and immutable profile/certificate hash/version remain pinned. Trusted market facts, fee/slippage schedule versions and instrument identifiers are hash-bound. Effective price already includes approved slippage; no second slippage charge.
- `ExactSettlementPlanner.cs:113`: compare prior allocation, wallet/margin/deficit projections and step alignment; prepare one reduce event through the existing capacity coordinator.
- `ExactSettlementPlanner.cs:135`: derive permitted, attributed cash and subsidiary postings; zero lines are omitted.
- `ExactSettlementPlanner.cs:186`: derive immutable exact receipt and `ReduceFillSettled.v1` outbox intent.
- `ExactSettlementPlanner.cs:197`: validator recomputes the complete expected write-set from trusted prior facts and compares every component; a balanced journal alone is insufficient.

Market metadata, state and retained receipts are trusted backend inputs, never authoritative client input. The pure planner is not an authenticated API or commit authorization boundary. It does not validate market-frame age or select prices: the future trusted market/orchestration boundary must do so. Retained receipt replay assumes authenticated committed storage provenance; an unkeyed hash does not authenticate that provenance.

## Exact representation and formulas

Let S=10^28 and B=10^112. PriceUnits p and QuantityUnits q represent p/S and q/S. Contract multiplier k and fee rate r use scale 28. MoneyUnits represent integer multiples of 1/B. All authoritative settlement calculations use BigInteger and normalized Rational with the existing pinned shared budget. No decimal, float or double conversion is used in this slice.

For a fill:

```text
notional book units N = p * q * k * S
exit-fee book units F = p * q * k * r
```

Rates and trusted maximum price/quantity/tick/step bounds are validated by the pinned envelope and existing capacity reduction. No universal price rounding, guessed fee, implicit funding or display precision policy is added.

For fixed anchor quantity Q, exact remaining-cost anchor C, carried gross G0, cumulative closed quantity c and cumulative exit notional X, with side s=+1 for LONG and -1 for SHORT:

```text
remaining quantity       = Q - c
remaining cost           = C * (Q - c) / Q
cumulative gross P(c, X)  = G0 + s * (X - C * c / Q)
posted gross U(c, X)      = mathematical floor(P(c, X))
residual R(c, X)          = P(c, X) - U(c, X), 0 <= R < 1
fill cash gross          = U_after - U_before
fill residual transition = R_after - R_before
```

Negative gross uses mathematical floor, not truncation toward zero. Repeating fractions stay rational. Cash and exact subsidiary transitions satisfy `delta_P = delta_U + delta_R`; subsidiary residuals are not an additional cash payment. At full close the admitted anchor invariant makes R_after=0. Any decreasing residual is reversed through equal-opposite subsidiary postings; there is no second dust refund. Rebase is not implemented by settlement; already-rebased trusted reservation facts are supported and tested.

For original segregated margin M:

```text
cumulative released margin L(c) = floor(M * c / Q)
fill release                    = L(c_after) - L(c_before)
remaining margin                = M - L(c_after)
```

Prefix differences telescope to M at flat for any accepted partition. Margin release does not enter realized PNL. Exact fees are charged once for each effective fill; opening fees and historical fees are not recharged.

## Cash, deficit and subsidiary invariants

Release margin before allocating realized PNL and exit fees. Available and PositionMargin are debit-normal assets; DeficitLiability is credit-normal. The operation-specific templates are:

| Component | Debits | Credits |
|---|---|---|
| Margin release m | Available m | PositionMargin m |
| Positive gross g | Available g | PnlClearing g |
| Gross loss l | PnlClearing l | Available min(available,l); DeficitLiability shortfall |
| Exit fee f | FeeExpense f | Available min(available,f); DeficitLiability shortfall |

All nonzero cash amounts are positive integers. Every operation balances exactly, and component/account attribution is fixed. For balances A (available), M (remaining margin), D (deficit):

```text
checkpoint wallet = A + M
net financial assets = A + M - D
net_after - net_before = delta_U - exit_fee
```

An existing deficit does not prevent this reducing planner from planning a valid in-envelope close. Positive PNL does not automatically repay a deficit. Administrative funding and repayment are absent from this slice and require explicit audited integration. Entry admission must block new exposure with outstanding deficit; settlement does not implement entry admission or silently create simulated funds.

For positive residual change, debit FractionalPnlReceivable and credit SimulationFractionalPnlPayable. For negative change reverse the sides using its exact positive rational magnitude. Both lines must have identical normalized amounts. These claims are separate from spendable Available. The validator rejects a balanced but incorrectly attributed or duplicated journal as well as an unbalanced one.

## Write-set validation and version/idempotency semantics

The plan includes identity and market facts, account previous/next version, before/after balances, exact fill and allocation, position and order transitions, cash and subsidiary lines, old reservation plus prepared capacity event, receipt and outbox intent. Immutable records are not trusted merely because they are immutable.

Validation checks authenticated ownership; open status; opposite closing direction; reduce-only; positive fill price/quantity; order remainder and position remainder; expected account/position/order versions and counter headroom; tick and quantity-step alignment; pinned instrument/multiplier/fee bounds; certificate/checkpoint integrity; prior projections; exact formulas and all derived intents. Missing/default arrays, oversized line collections, changed component attribution, duplicate fees and inconsistent receipt/outbox/capacity facts fail exact expected-plan comparison.

All three business versions and the prepared reservation version advance once. Plan/Validate may consume logical computation budget but do not consume or mutate a reservation. Repeated calls on the same prior snapshot can produce the same plan; this is not durable idempotency or concurrency protection.

Canonical request hashes bind owned identities, operation key, expected versions, exact fill price/quantity, all market/versioned schedule fields and profile identity/hash. An authenticated retained receipt with matching scope/key and hash returns Replay before stale-version checks, without another capacity event. Changed payload conflicts. Future storage must resolve receipts atomically before version CAS and enforce unique fill/operation identities. A supplied receipt or plan must never be accepted directly from a client.

## Fresh SSD validation

Artifact root: `C:\Projects\TradeCore\bin\SsdValidation-20261128T152402Z-f085fb60`. Logs, all eight TRX files, source-before/after hashes, package-cache checks, asset-path verification, cleanup assessment and final validation summary are retained there. Recovery manifests remain historical checkpoints and are not rewritten to mask intentional later documentation/test changes.

All 14 direct package/version pairs were already installed. Offline restore of all 11 projects used only the existing installed package store and an empty local feed, with NuGet audit network checks disabled for that invocation. No version or dependency contract changed; no downloads or software installation. All 11 restored asset graphs identify C: project/output/package paths. CLI home, temp and scratch were explicitly on C:; automatic certificate generation was disabled.

| Fresh validation | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Initial recovered settlement selection | 99 | 0 | 0 |
| Exact arithmetic Debug selection | 105 | 0 | 0 |
| Capacity/reservation Debug selection | 248 | 0 | 0 |
| Provider Debug selection | 387 | 0 | 0 |
| Additional concurrency Debug selection | 26 | 0 | 0 |
| Final settlement Debug selection | 134 | 0 | 0 |
| Complete unit project Debug, no filter | 1,016 | 0 | 0 |
| Complete unit project Release, no filter | 1,016 | 0 | 0 |

Focused selections overlap the complete suites and are not additive. Full Debug and Release each have **zero exclusions**, the same 1,016 passing names, 134 settlement cases and all 26 concurrency cases. Every earlier focused passing name remains present. Relative to the final unit catalog, rows omit respectively 917, 911, 768, 629, 990 and 882 cases; these are coverage differences, not runner-reported skipped tests. The 35 new cases did not exist during the earlier selections.

Full Debug solution build (initial and final corrected) and full Release solution build: **0 warnings / 0 errors**, all 11 projects. One intermediate build failed with CS0121 in the new test's ambiguous ImmutableArray.AddRange overload; corrected to two typed Add calls without changing assertions or production code, then rebuilt successfully. The failed-build log is retained. No test invocation failed.

Integration project compiled in both solution builds but was not executed. All PostgreSQL, browser, frontend and live-service tests were intentionally unrun; no PostgreSQL access occurred. Historical five ledger skips are not claimed as fresh skipped tests. No fresh financial database atomicity, durability, benchmark or production-performance claim.

### Added regression evidence

- `tests/TradeCore.UnitTests/ExactSettlementTests.cs:448`: **32** mixed-price cases = LONG/SHORT x four partial/full-close partitions x low/normal funds x fee/no-fee. Independent BigInteger quotient/remainder bookkeeping checks signed floor, cumulative gross, residual changes, per-fill fees, margin prefixes, available/deficit balances, aggregate fees/exits and version changes. Existing conservation assertions independently compare all ledger projections and validate every plan.
- `ExactSettlementTests.cs:515`: **3** balanced-but-forged write-sets: extra balanced fee pair, equal forged subsidiary amounts and balanced component substitution. Each fails exact-template validation without changing prior capacity.
- Existing 99 cases cover tiny prices through 10^-28, tiny quantity, a one-book-unit fee, delta/2 and delta/3, beyond-decimal values, existing deficits, zero economic change, rebase, replay/conflict, ownership/stale state, malformed input, capacity limits and incomplete/tampered write-sets.
- Current production contracts SHA-256: `8BBE17C928DF0659AC93C0222F0753471006E555EB4AB0ED7237A8EB2C189BB1`.
- Current production planner SHA-256: `698C000442FA2C97567077FD10A3DDA902802816490DA91104A1544EBBA36021`.
- Current settlement test SHA-256: `00E1A437CF7058308A53FB49DA1A648E192543BC22C83F0D466A9EBBD6035918`.

These are fresh unit checks of the isolated implementation, not a mathematical proof over unbounded inputs or an independent acceptance audit.

## Storage interruption, reconstruction and historical evidence

Source reconstruction uses verified Git baseline `32f2fb435423c223dd699829d650ee4410a6582e`, existing main. Original `2f332a696b150c572ddd5aa395b6dea13dec031b` remains unavailable. Preflight reverified all 231 recovery-manifest files, actual Git inventory and object integrity. All production source/configuration and recovered financial implementations remain byte-identical to that preflight; only the settlement test was extended, with additive documentation changes.

The interrupted original settlement run recorded 93 passes before six additional unexecuted cases. Fresh initial SSD execution now verifies all recovered 99 cases; final execution verifies 134. Historical C: concurrency 223/0/0 and earlier 197/0/0, and original-workspace Release 856/0/0 are retained evidence, not current results or additive totals. Frozen recovery sources, original TRX and provenance remain unchanged. This new report completes the previously missing contract documentation; it is not a recovered historical report.

## Cleanup and backup decision

C: is physical Disk 1, healthy status observed, independent of the failed HDD. Preflight free bytes: 8,992,108,544. Subsequent measurements stayed above 8.17 GiB, comfortably above 5 GiB. No new matching System storage event was observed after validation began. Earlier Event 7 entries explicitly identify Harddisk0; HDD health is not cleared by successful SSD validation.

`cleanup-assessment.json` records exact paths, file counts and sizes. Generated project bin/obj directories total **203,124,511 logical bytes** and are regenerable, but retained for current validation/PDB/artifact review. Run temp holds 381,573 bytes of workload logs and simulated restart JSON evidence, so it is retained. NuGet scratch and HTTP-cache directories are empty. No unnecessary non-evidence file was identified that warrants deletion. **Removed files: none; space recovered by deletion: 0 bytes.** No installed dependencies, configuration, Git object or recovery evidence was removed.

Protected sources: priority recovery 316,071 bytes; validation snapshot 589,520,828 bytes. Both remain unchanged. They are on the same SSD as the active repository and do not establish a complete independently backed-up latest repository/history. The remote preserves the baseline, not the recovered uncommitted tree.

**Legacy E: deletion is BLOCKED and was not attempted.** No E:/F: access: complete independent healthy backup and assurance of no unique historical/configuration/validation evidence are not established; the missing original commit remains unavailable; safe HDD access is not established. Approval of transparent reconstruction is not proof that deletion loses nothing. F: is on the failed HDD and does not qualify. A future separately approved backup/evidence-loss review must precede reconsideration; do not repair, scan or probe that disk now.

## Remaining limitations and future transaction boundary

1. Only segregated ONE-WAY linear-USDT reducing fills. Cross Margin, staged entry budgets, funding/admin settlement, openings, alternate products and active protective/OCO transitions are not implemented here. Active protections currently reject this isolated slice; production reducing/protective-exit integration must address them before activation. No invented policies or exchange metadata.
2. Capacity limits, pinned exact arithmetic and hashing are reused. Logical budgeting/closure proofs do not certify the whole future provider/ledger/receipt/outbox path, physical memory reservation, scheduler fairness, permanent storage availability or guaranteed production close execution. No fresh 24-process performance acceptance.
3. Durable idempotency, fill uniqueness, crash recovery, cross-process exactly-once consumption, financial journal immutability and atomicity are unverified. Pure replay and simulated test recovery are not durable storage.
4. A future separately approved serializable transaction must lock trusted market/account/position/order/reservation state in a fixed order, resolve receipt before stale-version checks, authenticate user ownership, validate trusted frame freshness and the pinned certificate, derive/validate this write-set, then atomically commit all fill/order/protection changes, position/anchor, cash/subsidiary journals and seals, projections/deficit, capacity transition, receipt and outbox. Failed commit rolls back everything; no external messaging inside the transaction.
5. Future acceptance requires actual PostgreSQL precision/constraint/privilege tests, per-step failure injection, competing closes, duplicate requests/fills/fees, crash/restart and exact ledger/projection reconciliation. No schema/permission/migration approval is implied.
6. Complete provider Stage 3A.2.1 acceptance, independent review of settlement/new regressions and broader integration remain pending. Permission freeze, runtime API credential-security blocker, deferred browser verification, preserved RiskCalculator/Phase 4 and disabled trading remain. Phase 5 incomplete; no Stage 3B/4/6 authorization.

## Current complete Git working-tree inventory

All entries were already present at reconstruction except this new report; the existing untracked settlement test has 35 additional cases and the four current project documents have additive checkpoints. Nothing staged or committed. Ignored current validation artifacts are listed separately in the run directory.

```text
 M docs/DECISIONS.md
 M docs/PROJECT_STATUS.md
 M docs/ROADMAP.md
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs
 M tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj
 M tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj
?? docs/DEVELOPER_HANDOFF.md
?? docs/PHASE5_EXACT_SETTLEMENT_CONTRACT.md
?? docs/PHASE5_STAGE3A21_CONCURRENCY_VALIDATION.md
?? docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_P3_LIFECYCLE_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_PROVIDER_REMEDIATION.md
?? docs/REPOSITORY_RECOVERY.md
?? docs/REPOSITORY_RECOVERY_INVENTORY.json
?? src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementContracts.cs
?? src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementPlanner.cs
?? tests/Shared/ExactTextObservationReader.cs
?? tests/TradeCore.IntegrationTests/ExactProviderTextNullPostgresTests.cs
?? tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs
?? tests/TradeCore.UnitTests/ExactProviderConcurrencyValidationTests.cs
?? tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs
?? tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs
?? tests/TradeCore.UnitTests/ExactSettlementTests.cs
```

Recommended next task: a separately assigned independent review of this isolated settlement contract, new 35 regression cases, actual fresh TRX/build/source-hash evidence and provider acceptance gates. Preserve the sequential shared C: workflow. Stop for manual approval; do not proceed to persistence or execution.
