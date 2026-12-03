## Master requirements deterministic future acceptance — 2026-12-03 (current)

[Canonical inventory and classification](TRADECORE_MASTER_REQUIREMENTS.md) supplies TC-MR IDs; existing A01–A22, AC/DB/SEC/OPS, AF and PDR rows below remain unchanged. Every new row is **PLANNED / NOT RUN**. No test file, harness, build or execution is created by these specifications.

Fixture protocol: numbers below are test-only, never product defaults or owner-selected settings. Before execution, freeze the selected approved policy/version, scope, instrument metadata, clock/calendar, financial basis and applicable authority in the fixture; cases needing an unresolved policy remain blocked until disposition in the [register](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md). Check exact original state/events/receipts/obligations before and after each forced ordering; replay must reproduce the original result with zero duplicate effects. This makes future assertions deterministic without silently choosing unresolved semantics. For threshold equality, record the approved comparator in the fixture before execution; expected equality follows that comparator, not an assistant proposal.

| Scenario | Canonical requirements (TC-MR- prefix) | Fixed setup, action and expected future result | Status |
|---|---|---|---|
| MR-AT-01 | F01/F07–F09,G | Daily-profit fixture cap 100 units; approved metric 99 -> 101. Below remains eligible subject to all gates; crossing blocks growth, requests unfilled cancellation and retains fills/UNKNOWN/protection. Run exactly 100 under frozen approved equality; no forced liquidation | PLANNED / NOT RUN |
| MR-AT-02 | F02/F07–F09,G | Daily-loss/max-loss fixture cap 100; loss metric 99 -> 101 and exactly 100. Assert approved crossing/equality, cancellation/retention and valid reducing exits even above cap; no automatic budget reset | PLANNED / NOT RUN |
| MR-AT-03 | F03/F07–F09,G | Weekly-profit fixture cap 100; metric 99 -> 101 and equality. Daily rollover cannot clear still-active weekly cause; no stale Play bypass | PLANNED / NOT RUN |
| MR-AT-04 | F04/F07–F09,G | Weekly-loss/max-loss fixture cap 100; loss 99 -> 101 and equality. Daily limit reset leaves weekly halt; authorized reduction settles truthfully | PLANNED / NOT RUN |
| MR-AT-05 | F05/F07–F09,G | Monthly-loss/max-loss fixture cap 100; loss 99 -> 101 and equality. Force week/day boundary while same approved month remains; monthly cause persists | PLANNED / NOT RUN |
| MR-AT-06 | F06/F07–F09,G | Yearly-loss/max-loss fixture cap 100; loss 99 -> 101 and equality. Month/day rollover leaves annual halt; annual transition follows signed reset policy and does not erase history/other causes | PLANNED / NOT RUN |
| MR-AT-07 | F08,E02–E06 | Freeze approved timezone/week start/period calendar and two adjacent UTC periods; facts at end-minus-one-tick, boundary and boundary-plus-one-tick map to the signed intervals exactly once. Exercise year/month/week, leap/DST if applicable, late correction and timezone edit; no fresh-budget loophole or mixing USD/USDT | PLANNED / NOT RUN |
| MR-AT-08 | E01/E07–E08,Q04 | Cap 2 slots, 1 occupied; two independent parents race for final slot in both serial orders. At most one admits. Repeat with final slot held by pending/UNKNOWN under approved counting: no over-admission or inferred free slot | PLANNED / NOT RUN |
| MR-AT-09 | E03/E06–E08 | Daily accepted-signal cap 2; 3 distinct valid authorized signals and 1 duplicate delivery. At most 2 accepted logical signals, receive count distinct from accept count under signed event definitions; duplicate/restart cannot renew quota or create an extra parent | PLANNED / NOT RUN |
| MR-AT-10 | E02/E06–E08 | Configure separately named new-trade and opened-trade caps 2 in signed policy; partial fills and two stages of one parent interleave with a second parent. Assert each definition independently and race a third parent: no cap bypass, no accidental count per retry/fill unless explicitly defined | PLANNED / NOT RUN |
| MR-AT-11 | E04/E06,G02,J05–J06 | Daily closed-trade cap consumed at 2; one partially open position still has an authorized SL/manual close. Reduction must remain allowed, actual partial/full-close events stay exact, and the approved admission/reporting policy applies without suppressing a real close | PLANNED / NOT RUN |
| MR-AT-12 | E05/E08,M04 | Two users, two markets, channels C1/C2 and strategies S1/S2, each scoped cap 1 plus user cap 2. Interleave admission in both orders; consumption stays in owning configured scopes, aggregate user cap applies and User B's budget is unaffected by User A. Include pending/UNKNOWN, no shared backing counted twice | PLANNED / NOT RUN |
| MR-AT-13 | B01–B04,M04,O03 | Signed source policy allows C1 and denies C2. C1 can continue applicable checks; C2 and disabled C1 reject new signal admission. Dual-list/empty-list outcomes equal the frozen approved precedence. Bot/MTProto/webhook/internal producer cannot sidestep per-user policy; revocation preserves exposure/protection | PLANNED / NOT RUN |
| MR-AT-14 | B05–B06,C01/C05,D03,I01 | External LONG and internal SHORT target same owned ONE-WAY instrument; evaluate both arrival orders and duplicate/revised versions. Detect conflict and reject/defer conflicting growth under signed policy; never reverse/merge unrelated parents or give each the same net position/protection/budget | PLANNED / NOT RUN |
| MR-AT-15 | D01/D03–D04,G02 | LONG_ONLY accepts only LONG growth, SHORT_ONLY only SHORT, BOTH allows either subject to gates. Opposite-side valid reducing close remains allowed. Different-instrument LONG+SHORT may coexist; unsupported same-instrument Hedge rejects and notifies without active mode switch | PLANNED / NOT RUN |
| MR-AT-16 | D02,H01/H07 | Resolve Follow Signal Cross/Isolated using trusted supported capability; missing mode resolves Isolated, unsupported mode rejects/notifies. Exercise user/channel risk and leverage policies independently; no new precedence or mode-switch authority | PLANNED / NOT RUN |
| MR-AT-17 | A01–A04,Q01/Q03 | Two fixture instruments share a symbol spelling but have distinct venue/product IDs: crypto contract and Forex lot/pip/conversion/swap contract. Assert separate metadata/units/formula paths; unsupported Forex model rejects rather than invoking linear-USDT settlement. Unknown mapping/capability cannot pass | PLANNED / NOT RUN |
| MR-AT-18 | H02/H06,Q01 | Wallet USD 100, risk 2% gives USD 2 budget. Synthetic zero-cost LONG E=10, SL=9, TP=13, multiplier 1, step 1 yields qty 2 and planned gross reward 6 / risk 2 = 3:1. Add configured costs/adverse ticks: size cannot exceed USD 2 modeled budget. These prices are new synthetic fixture facts, not reconstructed historical values | PLANNED / NOT RUN |
| MR-AT-19 | H03/H05 | Minimum 3:1: exact 4:1/equal 3:1 ratio-pass, 2:1 rejects without manual bypass. Repeat a custom 2:3 threshold with exact rational comparison, LONG/SHORT and effective costs/rounding; ratio-pass still fails final admission if another gate fails. Weighted multi-TP basis requires disposition first | PLANNED / NOT RUN |
| MR-AT-20 | H04–H06,B05 | Supply valid Entry/SL/TP, then separate missing-Entry/missing-SL/missing-TP variants. Preserve all supplied valid fields; resolve only corresponding missing fields from approved provenance/configuration. Invalid/ambiguous field does not silently count as missing; no mandatory manual price form. Changed revision revalidates without deadline/budget renewal | PLANNED / NOT RUN |
| MR-AT-21 | H07–H08,G03 | For approved Cross policy and exact N, evaluate N-minus-one-unit, N, N-plus-one-unit and a concurrent entry/state-change schedule. Trigger/equality, scope and reopening follow signed policy; no stale entry/Play/restart bypass. Independent Isolated collateral cannot be consumed by Cross, and protection/reductions remain represented | PLANNED / NOT RUN |
| MR-AT-22 | H09,Q04,K04 | S3 USD 1,000 initial / 400 filled / 600 remainder: cancellation request/ACK, missing API row or UNKNOWN releases zero unproven resources. After separate release authority and conclusive non-use, release at most exact proved-unused subset per original domain, once; filled/shared/protective backing and lifetime grants retained. Replaying a late fill invalidates stale proof | PLANNED / NOT RUN |
| MR-AT-23 | I01–I03,H06,Q04 | Parent risk 100 fixture units: two-stage 30/70 and three-stage 20/30/50 exact risk grants. Interleave partial fills/pending/UNKNOWN/cancel/revision in all selected orders; never exceed parent/lifetime ceiling, double-reserve or recycle released risk. No trigger/reallocation fires without signed policy; sum/conservation exact after rounding | PLANNED / NOT RUN |
| MR-AT-24 | J01/J05,L03 | Synthetic approved TP plan: qty 10, targets T1/T2/T3 with test-only 20/30/50 close percentages. Fill 1 of T1's 2, replay fill, fill remaining 1, then fill T2's 3: residual is 5, duplicate closes zero; stop/TP race cannot over-close. TP count/percentages are fixture choices pending product approval | PLANNED / NOT RUN |
| MR-AT-25 | J02/J05 | Freeze an approved breakeven condition/entry anchor; run below condition, exact trigger and duplicate trigger after partial fill. SL movement affects only actual residual at approved effective entry/tick, once, with valid coverage and no increased unauthorized risk. UNKNOWN amend retains original resources; condition/anchor not selected here | PLANNED / NOT RUN |
| MR-AT-26 | J03/J05 | Freeze signed trailing rule and supplied price trace [100,110,105], times and metadata. Compare exact expected stop sequence from the selected rule; duplicate/stale ticks and restart create no extra amendment or wider unauthorized risk. Missing data/UNKNOWN replace retains protection under approved failure policy; no trailing distance chosen here | PLANNED / NOT RUN |
| MR-AT-27 | J04/C02–C03 | Freeze momentum strategy/data version and known continuation/reversal/stale/warm-up trace. Compare approved target decisions; only unexecuted residual can defer, prior fills immutable and hard protection effective. Backtest must not read future observations or gain live authority | PLANNED / NOT RUN |
| MR-AT-28 | G01–G04,F07,E07,L03 | Parent has filled, confirmed-unfilled and UNKNOWN components. Stop blocks growth, requests only applicable remainder cancellation and leaves valid exits/protection. Play clears authorized user cause while weekly/deficit/recovery causes remain; no stale resubmit, budget reset or UNKNOWN release after restart | PLANNED / NOT RUN |
| MR-AT-29 | K01–K04,H09 | Coherent snapshot plus covered/uncovered disjoint internal holds: deduct only uncovered obligation, retain every financial/protective dimension. Repeat missing/stale/partial/contradictory/duplicate/sequence-reset/API-timeout/rate-limit inputs: no invented zero, equity-minus-margin formula, release or financial authority. These future scenarios do not reclassify AF results | PLANNED / NOT RUN |
| MR-AT-30 | L01–L03,B05 | Validated receipt at fixed UTC t, default deadline t+30min. Retry/edit/manual confirmation/Play at t+29min cannot move origin/deadline. At deadline-minus-tick/equality/plus-tick use signed comparator and mandatory deadlines; late actual fill remains recorded/protected and cancel/release proof remains separate | PLANNED / NOT RUN |
| MR-AT-31 | L04–L06,Q05,J06 | Unknown submit/cancel response and lost commit ACK resolve original identity before mutation; same key/same bytes replays, changed bytes conflicts, second facade/source key cannot duplicate fill/fee/TP. Manual close/SL/TP partial race never reverses or discards actual fills; no blind network retry | PLANNED / NOT RUN |
| MR-AT-32 | M01–M05,E08,N03 | Swap owned user/account/channel/strategy/period/TP/snapshot/replay IDs between two users; every lookup/command denies foreign disclosure/effects. Parser/internal strategy/ranking/manual-confirmation cannot mint authority; service assertions are assessed only against approved O10 trust model | PLANNED / NOT RUN |
| MR-AT-33 | N01–N04,P03–P04,C05 | Render Persian RTL and English LTR with independent settings, period consumption/counters and all active stop reasons. Templates/Telegram escaping remain in their modules; no secret or browser financial computation. Use future static fixtures, no real messaging or venue execution | PLANNED / NOT RUN |
| MR-AT-34 | O01–O06,M04 | Candidate favorite/subscription/display permission cannot grant collection/processing/ingestion/execution rights. Show five performance classes independently with a missing-trade fixture; no fabricated trades/popularity-based superiority/ranking risk override. Rights and methodology versions must be selected before activation | PLANNED / NOT RUN |
| MR-AT-35 | Q01–Q09,AR01–AR12 | Review module dependencies and exact units/profiles/grammars; inject participant failure before commit and stale writer/recovery reference after restore. Zero partial financial effects, no local-hash freshness proof or new protected release/Grow/ReplaceEpoch; require original evidence and separate durable harness authority | PLANNED / NOT RUN |
| MR-AT-36 | H10,F07,G02,Q03 | Supported authorized close creates genuine loss/exit-fee deficit: settle reduction exactly, block growth until explicit audited admin settlement, never silently net positive PnL to repay. Apply user-wide/period causes without denying valid protection or inventing funds | PLANNED / NOT RUN |

New scenario family: 36 unique IDs MR-AT-01–MR-AT-36. No original acceptance row is converted to PASS; author-run account AF results and accepted retention-only/R1 evidence retain their separate scopes. Implementation and execution of these scenarios require a later bounded authorization and preceding dependencies. **STOP after documentation synchronization.**

---

## Read-only account foundation Mission 01 — 2026-12-03 (current)

Owner-authorized Implementation Mission 01 is **IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW** for the bounded read-only account foundation only. This supersedes historical implementation-stop labels only within this explicitly authorized slice. No concrete exchange is selected; no live calls, credentials, runtime adapter registration, financial posting, resource release, migration or execution is included. Stage 3B.1 contracts are unchanged; Phase 5 and broader Stage 3B.2 remain incomplete. O06–O10, detailed D06/D12, final Cross N and S01–S04 remain open. Historical allocation cause 99,528 > 16,384 bytes remains UNRESOLVED. Author verification is not independent acceptance.

Final Debug and Release solution builds each passed with 0 warnings / 0 errors. Each configuration passed 87 focused cases and all 1825 unit cases, 0 failed / 0 skipped; the focused set is included in the unit total. IntegrationTests were built but not executed. Exact commands, parameterized identities, raw TRX/logs, limits and the 20-path mission inventory are recorded in the linked implementation report and bin/ReadOnlyAccountFoundation01-20261203/. No historical planned acceptance row is converted to PASS by these results.

Bounded foundation evidence below uses new AF identifiers; the existing 56 design acceptance rows and original historical scenario/test identities remain unchanged. AF evidence is author-run offline verification, not full Stage 3B.2 acceptance. Exact parameterized identities are in final-test-identities.csv and final TRX files.

| ID | Requested category | Representative executed test identity (TradeCore.UnitTests) | Debug / Release |
|---|---|---|---|
| AF01 | Valid account snapshot | AccountSnapshotValidationTests.CompleteExternalValuesArePreservedWithoutInventedBalanceEquation | PASS / PASS |
| AF02 | Missing balance information | AccountSnapshotValidationTests.MissingBalanceNeverBecomesZero (six fields) | PASS / PASS |
| AF03 | Account identity | AccountSnapshotValidationTests.ForeignBindingsAreRejected (five bindings) | PASS / PASS |
| AF04 | Freshness | AccountSnapshotValidationTests.BothSourceAndReceiptFreshnessAreRequired | PASS / PASS |
| AF05 | Chronology | AccountSnapshotValidationTests.FutureSourceOrReceiptOutsideSkewIsRejected | PASS / PASS |
| AF06 | Partial/pagination/coherence | AccountSnapshotValidationTests.PartialPaginationAndIncoherentResponsesAreRejected | PASS / PASS |
| AF07 | Rate limiting | AccountReconciliationTests.ApiFailureDoesNotFallbackOrRelease (RateLimited) | PASS / PASS |
| AF08 | Timeout | AccountReconciliationTests.ApiFailureDoesNotFallbackOrRelease (Timeout) | PASS / PASS |
| AF09 | Duplicates | AccountSnapshotValidationTests.DuplicateDoesNotRenewExchangeFreshnessOrGrantAuthority; ConflictingSameIdentityPayloadIsRejected | PASS / PASS |
| AF10 | Position reconciliation | AccountReconciliationTests.FilledPositionMarginRemainsProtectedAndIsNotDeductedTwice | PASS / PASS |
| AF11 | Open-order reconciliation | AccountReconciliationTests.ExternalOpenOrderMarginIsNotReservedTwice | PASS / PASS |
| AF12 | Cross/Isolated normalization | AccountSnapshotValidationTests.MarginModesRemainIndependentAndUnmodified | PASS / PASS |
| AF13 | No double reservation | AccountReconciliationTests.OnlyUncoveredLocalMarginIsDeducted | PASS / PASS |
| AF14 | UNKNOWN preservation | AccountReconciliationTests.UnknownInternalOrderRetainsEverythingEvenWhenExternalRowExists | PASS / PASS |
| AF15 | Protection retention | AccountReconciliationTests.ProtectiveResourcesAndSeparateProtectiveMarginAreRetained | PASS / PASS |
| AF16 | Provider conformance | AccountProviderContractTests.DeterministicMockScenariosConformToReadOnlyPort; DifferentFutureProviderCanUseSameValidatorAndReconciliationWithoutFinancialCoreChanges | PASS / PASS |
| AF17 | Atomic invalid reconciliation | AccountReconciliationTests.LateInvalidCommitmentRejectsAtomicallyWithoutPublishingPartialAvailability | PASS / PASS |
| AF18 | Exact resource conservation | AccountReconciliationTests.ExactS3ResourcesAreRetainedWithoutProportionalRelease | PASS / PASS |

Additional executed boundaries include missing responses, authentication/disconnection, sequence regression/reset, internal direction mismatch, default arrays, duplicate IDs, invalid internal state and decimal representability. AccountProviderContractTests.OriginalHundredDollarTwoPercentStopDistanceAndThreeToOneExampleIsPreserved verifies the original sizing example against unchanged RiskCalculator. No live endpoint mapping, authenticated exchange response, production grant, durable transaction or final Cross policy is accepted by AF01–AF18.

[Implementation report, evidence and exact mission inventory](READ_ONLY_ACCOUNT_FOUNDATION_01.md).

**STOP — pending independent review.**

---

# Stage 3B.2 Requirement and Acceptance Matrix

Mission: `TC-PHASE5-3B2-ARCHITECTURE-DATABASE-SECURITY-DESIGN-01`  
Revision: design-01, 2026-12-03, Asia/Dubai  
**STAGE 3B.2 DESIGN COMPLETE — PENDING OWNER APPROVAL.**

## Reading the matrix

This is requirement-to-design traceability and a future acceptance specification. Every AC/DB/SEC/OPS row below is **PLANNED / NOT RUN IN THIS MISSION**. A design location is not proof of implementation or owner approval. No builds, tests, database operations or source/test changes occur in this documentation mission.

Design keys: **AR** = [Architecture](PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md); **DB** = [Database](PHASE5_STAGE3B2_DATABASE_DESIGN.md); **SE** = [Security](PHASE5_STAGE3B2_SECURITY_DESIGN.md). Section names below identify the design location. [Open decisions](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md) govern approval; [implementation handoff](PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md) governs sequencing. The original A01–A22 in [archived preparation §8](PHASE5_STAGE3B_DESIGN_PREPARATION.md) and all 90 historical PDR scenario identities remain unchanged. These new acceptance IDs organize future evidence; they do not rename, replace or claim execution of historical cases.

## Accepted baseline versus proposed realization

| Source / authority | Accepted requirement retained | Proposed durable realization / boundary |
|---|---|---|
| [Exact settlement contract](PHASE5_EXACT_SETTLEMENT_CONTRACT.md), current replay amendment | Original `exact-reduce-fill-v1`, authenticated original receipt, historical profile, exact economic/cash/residual attribution | AR Financial and resource invariants; DB later exact-finance bridge. Stage 4 implementation and cash ledger acceptance remain separate |
| [Offline contracts](PHASE5_STAGE3B_OFFLINE_CONTRACTS.md) and [decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md), scoped dated approvals | Caller atomicity, four-dimensional conservation, original identity, parent lifetime budget, owned lineage and approved defaults | AR caller protocol; DB dictionaries and enforcement. SERIALIZABLE, ranks and routines are O10 proposals |
| [Protected-dependency contract](PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md), latest acceptance | O01–O05 offline TEST-ONLY retention-only; Retain/Hold/Reject/Original Replay; valid incomplete facts may Hold; malformed envelopes reject | DB 33–38 persist complete dependency evidence; no new consumption/release, ConfirmedFlat or Grow/ReplaceEpoch |
| [R1 remediation](PHASE5_STAGE3B1_WORK_BUDGET_BYPASS_REMEDIATION.md), [independent acceptance](PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md) | Componentwise capture/private-plan work floors and cumulative stage/commit; R1 closed for accepted fingerprints | Durable reconstruction must preserve floors. Historical 99,528 > 16,384-byte allocation cause remains UNRESOLVED; no production physical ceiling certified |
| [Pending decisions](PHASE5_STAGE3B_PENDING_DECISIONS.md) | Approved portions of D01–D12 stay approved; O06–O10 and detailed D06/D12 remain unapproved | Proposed database/security policies and retry/recovery numbers require explicit dispositions; design completion grants no implementation authority |

Accepted inclusive TEST-ONLY limits remain **32 nodes / 64 edges / 128 combined records / 65,536 evidence bytes / 256 identifier bytes / 100,000 work units**. Simultaneous input maxima may exhaust work. Historical per-configuration 73 focused / 1,738 complete / 124 O05 results are retained reports, not fresh execution here. Of 90 original scenario rows, 47 selected IDs map to 66 original runtime cases; 43 unselected scenarios are not claimed executed.

## Architecture and contract acceptance

| ID | Requirement / deterministic future acceptance result | Design location | Original cases / gate |
|---|---|---|---|
| AC01 | Pure evaluators have no IO/EF/transport dependency; only caller owns transaction; independent parser and Phase 4 delivery cannot create financial authority | AR Architectural shape; Inter-subsystem contracts | A19; O10 |
| AC02 | At deadline boundaries and after edits/restart/Play, preserve validated receipt origin and approved 30-minute default without implicit extension; unresolved equality policy must be selected first | AR Owned command / trusted facts; DB 11–12 | A01–A02; D01/O09 |
| AC03 | Release restores only authorized account availability; exact G=R+C+L in each distinct domain; parent lifetime charge includes released/terminal stages | AR Financial and resource invariants; DB 09–18 | A17–A18; O09 |
| AC04 | Force fill/cancel/expiry in both orders; preserve actual late fills, fees, filled exposure and protection; request/ACK/UNKNOWN/missing rows cannot prove unused entitlement or flatness | AR Order/Position/Resource Protection; DB 16,33–38 | A03–A05,A07; D02/O09 |
| AC05 | Unsupported Grow/ReplaceEpoch rejects; failed successor/participant leaves original epoch/backing usable; no unrelated-parent merge or active Hedge | AR Financial and resource invariants; DB 14 | A08–A09; D03/O09 |
| AC06 | Zero/reduced/restored seeds cannot erase capture or private-plan floors; stage/commit continue exact PDR-W1; 100,000 inclusive and one-over rejection; no protected backing debit for operational work | AR Financial and resource invariants; DB Durable identity | O05 retained; O07/D06 for durable attempts |
| AC07 | Pin original profile ID/version/hash, units and canonical bytes; equal values or empty pool cannot rebind authority; missing historical grammar holds/rejects safely | AR Inter-subsystem contracts; DB 02–05,14 | A09–A10,A13; O10 |
| AC08 | LONG/SHORT partitions, signed floor, per-fill fees, nonspendable rational residual and deficit attribution match accepted exact oracle; balanced forged lines fail | AR Financial invariants; DB later exact-finance bridge | A06; Stage 4 separate |
| AC09 | Concurrent gates include all filled/pending/UNKNOWN and shared backing once; Stop blocks growth while valid protection remains; Play clears only authorized causes and rechecks | AR Risk/authority protocol; DB 06–12,40 | A18; D07,D09–D11/O09 |
| AC10 | Venue side effects occur only from committed outbox; local replay creates no second intent; external timeout is UNKNOWN and reconciled with stable source/client identity | AR caller steps 8–9; DB 29–30,39 | A11–A12; O07, later execution |

## Database acceptance

| ID | Requirement / deterministic future acceptance result | Design location | Original cases / gate |
|---|---|---|---|
| DB01 | Cross-user/account/venue keys fail in all joins, alternate keys, FKs and replay; missing child protected by existing parent authority | DB notation, dictionaries, Integrity | A21; O10 |
| DB02 | All 46 legacy columns reconcile exactly: 19 D + 10 E28 + 13 B + 2 R + 2 frozen L; nullable price and RiskPercent four-place policy retained | DB Exact representation and legacy compatibility | A22; O10 |
| DB03 | Reject nonfinite/fractional integral components, excess magnitude, invalid sign and noncanonical ratio before coercion; wide exact amounts and 1/3 round-trip without float/downcast | DB Exact representation | A06,A22; writer codec review |
| DB04 | Same key/full bytes returns original authorized receipt before current business-version rejection; changed bytes conflict; digest alone never establishes equality or commitment | DB 19–21, Durable identity | A10–A12; O10 |
| DB05 | Same actual source fill through another facade/key or changed revision cannot post twice; typed expected template and provenance match actual owned source | DB 20–21,39; Integrity | A11; Stage 4 templates separately |
| DB06 | Stale Version/Head/Generation/Grant/Fence changes zero rows and aborts; no upsert creates backing; conflicting shared-pool admissions cannot both succeed | DB Integrity; AR rank table | A15,A18; O10 |
| DB07 | Missing/extra/orphan/reordered effects, wrong counts, append-after-seal, mutable history or unlinked audit/outbox prevent finalization | DB 17–21,29,39–41; Integrity | A13,A19; O10 |
| DB08 | Inject failure after each staged participant/effect; independent committed observer sees entire receipt/effects/seal/audit/outbox/marker or none | DB Integrity; caller F boundary | A19; approved DB harness |
| DB09 | Persist complete membership/edges/buckets/finality and canonical versus held attribution; changed snapshot invalidates prepared plan and cannot erase prior history | DB 33–38; AR Protection evidence | A05,A07,A09; O06 |
| DB10 | Crash before/after durable attempt charge and financial commit preserves original identity/deadline/charged budget; known rollback differs from UNKNOWN; no restart renewal | DB 31–32; Durable identity | A12,A20; O07/D06 |
| DB11 | Checkpoint/replay validates complete scoped head and operation membership against retained original grammar/profile; bounded interrupted reconstruction cannot publish partial authority | DB 26–28; Backup/recovery | A13,A16; O08/D12 |
| DB12 | Valid restore 900 versus independent expected 950 holds; witness 940 cannot certify absent 941–950; live former primary blocks promotion until isolated | DB Backup/recovery; AR Recovery authorization | A14–A16; O08/D12 |
| DB13 | Additive conversion retains originals/provenance and exact nominal equality; missing cost basis quarantines; one fenced cutover; wide exact writes prohibit lossy decimal rollback | DB Migration strategy | A22; separate migration approval |
| DB14 | Financial outbox payload immutable and unique per operation/kind/ordinal; retry updates delivery only; Phase 4 deduplication creates no financial effects | DB 29–30 and messaging bridge | A10,A19; O10 |
| DB15 | Review every writer, FK/unique/deferred trigger/admin/config/recovery path against the same ranks; earlier rank/key discovery aborts; delivery releases locks before finance | AR lock table; DB Integrity | A18–A20; O10 |

## Security acceptance

| ID | Requirement / deterministic future acceptance result | Design location | Original cases / gate |
|---|---|---|---|
| SEC01 | Reject forged/expired/wrong issuer/audience/algorithm or ambiguous subject/session; validate current active/lockout/session/action, not token role alone | SE Authentication and session design | A21; S01/S02 |
| SEC02 | Owned lists, cursors, links, queries, mutation and receipt resolution disclose zero foreign rows/effects; client owner/admin/flat assertions rejected | SE API isolation; DB composite ownership | A05,A21; O10 |
| SEC03 | Financial authorization/revocation serialize on root/session/action heads; forced schedules obey selected linearization; expired/revoked replay cannot disclose receipt | AR rank 1; SE Authentication; DB 42 | A21; S01/O10 |
| SEC04 | Concurrent refresh has one rotation winner and no second usable session; logout/reuse/key rotation/queued worker behavior follows selected family policy | SE Authentication | S01/S02; browser evidence still deferred |
| SEC05 | Funding/deficit settlement derives authenticated administrator, explicit amount/reason/key; ordinary runtime cannot invoke admin function or spoof actor | SE RBAC; DB admin bridge,41 | A21; O10 |
| SEC06 | Logs/errors/evidence/backups contain no raw secrets; User Secrets remain local separated credentials; no fallback to unsafe DefaultConnection | SE Secrets and credential protection | A21; S02 |
| SEC07 | Verify effective privileges/membership/SET ROLE/default ACLs per connection; unsafe owner/superuser/BYPASSRLS or schema mismatch fails readiness | SE RBAC database matrix | A21; O10/provisioning |
| SEC08 | Direct/indirect generic DML/history changes, PUBLIC execute/search-path injection and routine escalation fail under real runtime/runner identities | SE controlled routines; DB Integrity | A21; O10/provisioning |
| SEC09 | Bound strict Unicode/bytes/counts/numeric/work/pages before expensive allocation; enforce approved origin/CSRF/proxy rules without starving protection | SE API security | AC06; S03 |
| SEC10 | Credential-envelope tag/owner/venue/version substitution fails; decrypt capability separated; reviewed rotation and backup decryptability survive recovery | SE Secrets | S02; no cipher/provider selected |
| SEC11 | Success finance/admin/recovery audit has server-derived actor and sealed operation; audit failure prevents new mutation under proposed policy; denied attempts bounded separately | SE Audit; DB 40–41 | A19,A21; S03/S04 |
| SEC12 | Narrow machine protection grants permit only owned verified reduction/protection; trusted-service limitation explicit; no arbitrary URLs/withdrawal or invented venue facts | SE boundaries/RBAC/API; AR Execution | S01/O10; later verified adapters |

## Operational acceptance

| ID | Requirement / deterministic future acceptance result | Design location | Original cases / gate |
|---|---|---|---|
| OPS01 | Corruption/contradiction holds affected new authority with immutable evidence; no automated historical rewrite, compensation or flatness | AR Failure isolation; DB 37,40 | A13; O06 |
| OPS02 | Isolated restore demonstrates usable base backup/WAL, independent custody/freshness, former-primary isolation, bounded reconciliation and authorized generation/resumption | DB Backup/recovery; SE recovery identity | A14–A16; O08/D12 |
| OPS03 | Commit-response loss resolves original current authority; external submit/cancel ambiguity retains obligations and never blindly resubmits | AR caller; DB Durable identity | A12,A20; O07 |
| OPS04 | Measure physical/native/managed/DB/WAL/index/audit/outbox and recovery capacity; do not infer physical guarantee from logical counters or later allocation passes | AR Failure isolation; SE DoS controls | O05 remains TEST-ONLY; S03; allocation unresolved |
| OPS05 | Safe target/effective role/grammar checks fail closed; retained read-only provider and ExactFinancialDbContext write refusal remain until separate reviewed adapter | DB migration/Integrity; SE readiness | A21; O10 and deployment gate |
| OPS06 | Independently reviewed evidence includes commands/exits/identities/forced schedules/committed observations and failure cases; unrun cases and limitations explicit | AR Acceptance; DB/SE acceptance | A01–A22; independent review required |

## Coverage of original acceptance specifications

| Original IDs (preserved) | Package rows carrying forward future evidence |
|---|---|
| A01–A02 | AC02 |
| A03–A05 | AC04, DB09, SEC02 |
| A06 | AC08, DB03 |
| A07–A09 | AC04–AC07, DB09 |
| A10–A12 | AC07, AC10, DB04–DB05, DB10, DB14, OPS03 |
| A13–A16 | DB07, DB11–DB12, OPS01–OPS02 |
| A17–A18 | AC03, AC09, DB06, DB15 |
| A19–A20 | AC01, DB08, DB10, DB15, SEC11, OPS03 |
| A21 | DB01, SEC01–SEC08, SEC11, OPS05 |
| A22 | DB02–DB03, DB13 |

A07's future proven-unused release and A08's successful successor are outside the accepted retention-only capability. A06's future durable financial evidence is outside a reservation-only harness. Coverage does not authorize either. All O06–O10 and detailed D06/D12 approvals remain pending. **STOP. Do not start implementation.**

## Documentation review acceptance supplement — 2026-12-03

Every added row is **PLANNED / NOT RUN IN THIS MISSION**, with no PASS or approval implied. These extend the preceding 43 IDs without changing them or historical A01–A22. Execution requires separately approved scope and preceding dependencies. S3 denotes Exact Resource Allocation; S03 remains the separate security decision.

| ID | Independent future acceptance requirement | Design / owner gate |
|---|---|---|
| AC11 | With an explicitly approved N and calculation basis, demonstrate below-threshold, exactly-N and above-N Cross observations. At the trigger selected by the approved equality policy, new entries are blocked. No guessed threshold or unapproved equality expectation is permitted | AR Cross Margin Safety Gate; O09-CM |
| AC12 | Concurrent Cross entries and threshold/state changes cannot both rely on stale eligibility to bypass the gate; final admission revalidates the coherent scope. Every entry path, staged entry, queued intent, retry/restart and Play observes the active cause; valid protection/reduction remains represented | AR Cross Margin Safety Gate; DB authority enforcement; O09-CM/O10 |
| AC13 | Verify approved affected-scope boundaries and reopen rules: unauthorized Play, stale inputs or an uncleared cause cannot reopen; reopening requires the approved authority and fresh complete checks. Assertions await explicit scope/reopen/equality selection | AR Cross Margin Safety Gate; O09-CM |
| AC14 | **S3: USD 1,000 initial, USD 400 filled, USD 600 remaining.** With pending/UNKNOWN remainder or nonfinal cancellation evidence, release zero unproven resources; retain filled commitments and protection. Do not release USD 600 merely from subtraction, ACK, expiry or missing records | AR S3; DB S3 evidence; D02/O09; retention-only restriction preserved |
| AC15 | For the same S3 fixture, only after conclusive complete final non-use proof and separate release-capability approval, release at most the exact proved-unused subset per original domain; retain filled/UNKNOWN/protective/shared obligations. Inject late fill, changed membership/finality and concurrent protection change: invalidate stale proof and hold/reconcile without double release; preserve G=R+C+L and parent lifetime charges | AR S3; DB 33–38 and review supplement; D02/O06/O09/O10 |
| DB16 | Future review provides a complete column dictionary for all selected tables: type/precision/scale or exact domain, null/default/sign/range, unit/profile/owner, mutability/version and provenance; every constraint/key/index/relationship has named coverage and failure semantics, including cross-row and deferred finalization | DB executable-specification deliverables; O10; documentation deliverable, not installed schema proof |
| DB17 | Future controlled-routine specifications enumerate signature, authenticated principal/grant, owned reads/writes, full expected template, lock/CAS order, validation timing, rollback/replay/UNKNOWN and effective privileges; no generic caller assertions substitute for authority | DB executable-specification deliverables; SE O10 trust supplement; O10 |
| DB18 | Future deterministic codec specification and reviewed golden vectors cover exact bytes/digests, NULL/empty, UUID/endian, UTF-8/invalid Unicode, signed integer/ratio canonicality, time/count/size bounds, ordering and malformed variants. Preserve original inner grammars; equivalent valid producers yield identical bytes, malformed/noncanonical input rejects | DB executable-specification deliverables; O10; no vectors executed here |
| SEC13 | A service-authenticated request with a claimed user/session/owner but no valid user authority cannot be represented as independently authenticated user activity. Verify declared user and machine-grant paths separately, including owned scope, current authorization and revocation | SE trust supplement; O10/S01; no compromised-service resistance claimed from shared login |
| SEC14 | After O10 selects its threat boundary and permission model, demonstrate relevant denials for forged actor/grant, wrong action/scope/operation/audience, expiry/revocation/replay and unavailable verifier. If independent permissions are required, show the service cannot mint/alter its own accepted authorization. Explicitly document residual DB-owner/issuer risks | SE trust supplement; O10; stronger model conditional, not selected here |
| OPS07 | A restored internally valid database cannot certify its own freshness. Compare lineage and complete scoped heads/acknowledgement coverage to the independently controlled reference; stale, missing, conflicting or unavailable reference holds dependent new authority. Witness 940 cannot certify absent 941–950 | DB/SE recovery supplement; O08/D12; independent reference/Custodian unselected |
| OPS08 | In a future split-brain schedule the former primary remains alive or partitioned and attempts commit/stale dispatch. Promotion stays blocked until independently effective isolation is proved for every writer/dispatch path. New local generation, lease expiry or self-reported shutdown alone does not pass | AR/DB/SE recovery supplement; O08/D12; no drill run |
| OPS09 | Future isolated recovery evidence identifies Custodian, authoritative reference/coverage, backup/WAL lineage, unresolved tail/UNKNOWN obligations, verified former-writer isolation and explicit promote/resume authority. Reconcile before reopening; if zero acknowledged loss is required, demonstrate selected pre-ack protocol and its failure behavior | DB/SE recovery supplement; O08/D12; final policy and RPO/RTO unapproved |

Supplement adds **13 IDs**: AC11–AC15 (5), DB16–DB18 (3), SEC13–SEC14 (2), OPS07–OPS09 (3), for **56 planned acceptance rows** overall. No build/test/database operation has been run for this review. Retry numbers stay proposals, Stage 3B.1 acceptance stays unchanged, and historical allocation cause remains **UNRESOLVED**. **STOP pending owner approval; no implementation.**
