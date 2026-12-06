# Test matrix reconciliation - final Release run attribution

6 December 2026. This notice supersedes only the inconsistent Release exit in the preserved pre-delivery matrix below. It reconciles existing archived evidence; no tests were rerun.

| Recorded run | Native exit | Passed / failed / existing skips | Disposition |
|---|---|---|---|
| `safe-integration-Release-final` | 1 | 310 / 1 / 5 | Genuine earlier citext qualification failure; retained |
| `safe-integration-Release-citext` | 1 | 310 / 1 / 5 | Genuine intermediate qualified-name assertion failure; retained |
| `safe-integration-Release-delivery` | 0 | 311 / 0 / 5 | Final permitted Release subset; log, command JSON and TRX agree |

The final permitted integration row is therefore Debug **311/0/5, exit 0** and Release **311/0/5, exit 0**. The old Release cell combines final counts with an earlier failing exit; it is a summary inconsistency, not evidence that a failing run succeeded. Original failure records and all five existing skips are unchanged. See [exact archived paths, UTC times and analysis](audits/2026-12-06/DELIVERY_RECONCILIATION.md) and the unchanged [execution report](TEST_EXECUTION_REPORT.md).

**M06 acceptance and G02 acceptance remain INCOMPLETE; Phase 5 independent acceptance and OP-IR-01 R1 remain PENDING.** Full/unfiltered and restricted PostgreSQL suites remain WITHHELD. These selected-suite results do not establish financial persistence, independent acceptance or release readiness.

<details>
<summary>Original delivered pre-reconciliation document - preserved verbatim; current corrections above</summary>

# G02-M06 test coverage and execution matrix

Audit date: 6 December 2026 (Asia/Dubai). Audited base: `main/40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`. Current checks are audit execution, not independent milestone acceptance. See [current project status](PROJECT_STATUS.md), [test evidence](TEST_EXECUTION_REPORT.md) and [approval scope](POSTGRESQL_TEST_APPROVAL_REPORT.md).

## Current executed matrix

| Check | Debug | Release |
|---|---|---|
| Final whole-solution build | Exit 0; 0 warnings/errors | Exit 0; 0 warnings/errors |
| Complete unit suite | 2159 passed / 0 failed / 0 skipped; exit 0 | Same; exit 0 |
| Focused TAOD1 | 32 passed / 0 failed / 0 skipped; exit 0 | Same; exit 0 |
| Read-only migrator preflight | Exit 0 | Exit 0 |
| Permitted integration subset | 311 passed / 0 failed / 5 skipped; exit 0 | Same; exit 1 |
| All G02 / operator privilege / unfiltered integration | WITHHELD: shared-role/DDL/fixture restrictions | WITHHELD |
| Genuine M06 fault injection / committed restart / authenticated operator | NOT EXECUTED | NOT EXECUTED |

The selected integration set includes real read-only PostgreSQL provider/catalog tests and isolated SQLite API tests; it is not the full integration suite and does not prove PostgreSQL financial writes. The exact 20-class allowlist and 10 withheld classes are in safe-integration-selection.json. Historical full unfiltered 440/1/5 remains separately attributed and is not the current selected-suite total.

Both old unit TRX sets preserve all 2139 stable IDs/exact names/outcomes; 20 cases added (12 TAOD1 and 8 provider), none missing/changed. New allocation probes measure direct synchronous compiled calls with preallocated input, warmed exception paths and assertions/output outside measurement. Full captured output is in TEST_EXECUTION_REPORT.md and TRX. Invalid surrogate cases are constructed at runtime because attribute metadata does not preserve lone surrogates. The first compile failure and failed attribute-fixture run are retained; they are test-development failures, not demonstrated product bugs.

The initial selected Debug integration run was 309 passed/2 failed/5 skipped. After the test-only logging correction, the same identity test passes and the intermediate selected suites were 310/1/5. Investigation then proved public.citext1.8 was installed: the old qualification wrongly compared wrapper OIDs, and Npgsql metadata uses public.citext. After the qualification and exact metadata alias corrections, the final selected suites are 311/0/5. The original citext failure and intermediate qualified-name failure are retained. Five pre-existing PostgresPaperLedgerPrivilegeTests skip attributes were left unchanged. No failure was converted into a skip.

Node's default child-process test runner failed EPERM; the same localization test passed in-process (1/0/0), with both commands retained. Frontend node_modules is absent, so Next build/lint/typecheck/browser validation was not run and packages were not installed. NuGet vulnerability scanning failed TLS and supplies no vulnerability assurance.

## Layered strategy and remaining work

Level 1 is the complete deterministic unit/codec/arithmetic/transition suite plus 20 added boundary cases. Level 2 requires genuine PostgreSQL committed atomicity and receipt/restart proofs; current read-only tests cannot replace it. Level 3 requires separately authenticated operator/service sessions and actual denial/revocation behavior, rather than privileged SET SESSION AUTHORIZATION. Level 4 requires actual network/process interruption, controlled concurrent lock schedules and acknowledged/uncertain commit distinctions; no mock result counts as execution. Level 5 requires the unfiltered suite under an approved isolated environment, resolved failures and an explicit disposition for existing skips. See the approval report before any privileged fixture run.

Exact argument arrays, UTC start/end, native exits, warnings, counts, errors, skip identities and TRX paths are in TEST_EXECUTION_REPORT.md and validation-summary.json, included in the evidence archive. The report's focused and full counts overlap and must never be added as distinct coverage.
| Contract requirement | Source implementation (under src/TradeCore.Infrastructure/Persistence/G02 unless stated) | Test coverage | Evidence/status |
|---|---|---|---|
| A: original owned attempt/start/command/envelope/deadline/ticks/work | RetentionAttemptProtocol.cs; RetentionAttemptRepository.ValidateProjection | RetentionAttemptProtocolTests; projection units | Implemented; current full units pass; live persistence gates open |
| A: duplicate/conflicting payload | G02RetentionAttemptSql.Charge; Repository.ChargeAsync | G02RetentionAttemptPostgresTests | Prospective; prior author-tested rollback cases; current privileged suite withheld |
| B: exactly-once durable charge | G02RetentionAttemptSql.Charge; OperationControls/fact0 | Charge duplicate tests; durability suite | Not installed; genuine committed M06 charge proof pending |
| B: acknowledged fresh commit only | Repository.OneUsePermit.ChargeAsync | Permit tests; repository code inspection | Implemented host branch; actual ACK-loss fault injection pending |
| B: replay/restart/decode never mint permit | Private permit constructor; created conditional after CommitAsync | RetentionAttemptProtocolTests; OneUse tests | Unit-tested/static; genuine restart/committed path pending |
| B: one-use / no replenishment | Interlocked.Exchange before StageAsync validation/I/O | Permit contention/cancellation units | Implemented/unit-tested; no financial retry route added |
| C: original command/receipt/envelope/seal/dependency/work | RetentionOriginalReceiptVerifier.cs; ReceiptReader.cs | Retention codecs; G02RetentionAttemptPostgresTests | Shared pure verifier unchanged; current units pass; live prior-commit M06 proof pending |
| C: current versus original principal | ReceiptReader.ReadCoreAsync; operator projection | G02RetentionOperatorAuthorityPostgresTests | Implemented inspection; prior author/independent bounded tests; current withheld |
| C: provisional/missing / no fallback | ReceiptReader Missing/Provisional/Committed; ReceiptReader SQL replaces fallback | Original reader/operator receipt tests | Implemented; no absent-as-aborted or snapshot/staging fallback found |
| D: sticky UNKNOWN / contradictory same-ID evidence | Transitions.Observe; G02RetentionOutcomeSql | Transition units; earlier IR-01 R1 PG counterexample | Earlier correction independently accepted only; current units pass |
| D: account holds / no automatic release | OutcomeSql; AttemptGuardSql deferred account guard | UNKNOWN/hold PG cases | Prospective SQL; existing privileged inverse-state gap remains |
| D: recovery preserves original positive proof | RetentionOutcomeEvidence; OutcomeRepository | Rollback proof and reader cases | Host/data implemented; genuine ACK-loss/committed outcome/restart gates pending |
| E: separately authenticated ADMIN human decision | No application endpoint; slot10 explicitly rejects | No current live human-decision tests | Not implemented; inspection/data are insufficient |
| E: exact session_user/current ownership/permission | G02RetentionOperatorAuthoritySql derives authority checks | 17 prior operator PG cases plus four original independent denials | Prospective inspected implementation; actual authenticated operator network test pending |
| E: server actor/purpose / role exclusions | OperatorAuthoritySql.Install; ReadForOperatorAsync | Prior operator boundary cases | Implemented inspection; no current grant or role installed |
| E: immutable audit and application revalidation | TAOD1 representation exists; application path absent | New boundary units plus existing TAOD1 cases | Audit DATA implemented; authenticated decision/application not implemented |
| F: isolation/account-before-control/lock freshness | AttemptSql/OutcomeSql authority and FOR UPDATE; SERIALIZABLE host | Existing PG lock/expiry probes | Code inspected; current mutation/concurrency execution withheld |
| F: permission revocation / expiry after BEGIN | Authority projection clock_timestamp and locks | Prior operator/authority tests | Prior attributed evidence only; after-relevant-lock forced schedule incomplete |
| F: concurrent create / duplicate execution / commit interruption | Charge SQL uniqueness/locks; permit consume | Existing concurrency/durability tests | M05 historical bounded evidence retained; genuine M06 tests pending |
| G: aggregate and complete inverse invariants | AttemptGuardSql: 10 facts / 671830 bytes, forward completion | Guard saturation/shape tests | Prospective forward guard; complete inverse/dispatch acceptance open |
| G: reserved slot10 / no hidden route | AttemptGuardSql else rejects operator slot; Program has no M06 route | Closed-slot PG case; composition inspection | Closed and unchanged; no operator application activation |
| TAOD1: 150 minimum / 149 / 65536 / 65537 / 1 and 8 MiB | RetentionOperatorDecisionRecord.CreateData | RetentionOperatorDecisionBoundaryTests + existing tests | Current both-config units pass; 65536 malformed proof rejects, not a valid maximum guarantee |
| TAOD1: actor UTF-16/strict UTF-8/63 bytes/NUL/surrogates/non-normalization | CreateData strict encoding; DecodeData | Existing actor tests plus new runtime-constructed surrogate/scalar byte tests | Current both-config 32 focused cases pass |
| TAOD1: exact bytes/EOF/length/identities/detachment/decision behavior | CreateData/DecodeData; full TACT1 digest | Fixed-offset oracle and existing roundtrip/rebinding/truncation tests | Representation verified; no binary contract change or signature claim |
| Allocation: preallocated/warm/direct sync/no closures in interval | CreateData proof/actor guards; new direct-call probe | DirectSynchronousOversizeRejectionAllocationDoesNotScaleWithInput | Both configs pass 64 KiB regression detector; not production capacity |

</details>
