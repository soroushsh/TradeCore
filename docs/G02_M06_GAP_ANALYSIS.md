# G02-M06 contract-to-code gap analysis

Audit date: 6 December 2026 (Asia/Dubai). Audited base: `main/40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`. Current checks are audit execution, not independent milestone acceptance. See [current project status](PROJECT_STATUS.md), [test evidence](TEST_EXECUTION_REPORT.md) and [approval scope](POSTGRESQL_TEST_APPROVAL_REPORT.md).

## Disposition and traceability

Full M06 is INCOMPLETE. No migration, financial activation, human decision, hold release or subsequent mission was performed. Status vocabulary is explicit: implemented source; author-tested evidence; independently tested evidence; independently accepted scope; externally blocked decision/environment; not implemented. Existing author/independent reports remain historical evidence rather than current reruns.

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

## Remaining acceptance sequence

1. Eligible nonauthor reviewer examines OP-IR-01 R1 frozen production correction, original counterexamples and current boundary evidence and issues a bounded verdict. This audit added tests and cannot independently accept those additions.
2. Resolve the scoped authenticated ADMIN/human-decision/immutable-audit contract, complete inverse-state and account dispatch guarantees while preserving closed slot10 until approved.
3. Generate complete additive M06 SQL and review impact/privileges; no migration is authorized now. Do not edit the five applied migrations.
4. Approve an isolated fixture design compatible with the owner's unchanged-role/object restrictions. Execute real authenticated, prior-commit, ACK-loss, restart, permission/lock-wait and concurrency evidence without mock substitution.
5. Retain the corrected citext evidence and resolve remaining withheld suites/skips through explicit acceptance criteria, preserve all prior IDs/history, then obtain full independent M06 acceptance. M07–M11 and G03 remain outside this task.
