# G02-M06 remediation report

Audit date: 6 December 2026 (Asia/Dubai). Audited base: `main/40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`. Current checks are audit execution, not independent milestone acceptance. See [current project status](PROJECT_STATUS.md), [test evidence](TEST_EXECUTION_REPORT.md) and [approval scope](POSTGRESQL_TEST_APPROVAL_REPORT.md).

## Changes made and verified

Production TAOD1/SQL/financial behavior was unchanged: inspection found the committed known-length ordering correction consistent with OP-IR-01's stated bounded-data requirement. The proof bound runs before clone; actor UTF-16 bound precedes NUL scan/strict UTF-8 count; encoded array allocation follows the 63-byte count. Exact non-normalized canonical bytes and strict surrogate behavior remain. No claimed source defect justified changing the accepted binary contract.

- Added tests/TradeCore.UnitTests/RetentionOperatorDecisionBoundaryTests.cs: 12 deterministic cases cover independent 297-byte wire oracle, proof 149/65536/65537, one-character actor, supplementary/composed/decomposed bytes, runtime malformed surrogates/NUL, and direct warmed 1/8 MiB rejection allocation output.
- Updated tests/TradeCore.IntegrationTests/IdentityFlowTests.cs: clear inherited logger providers and add console logging only to its in-memory WebApplicationFactory. This resolves the reproduced OS Event Log permission failure without changing product logging, identity behavior or test assertions/name.
- Updated src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs: accept the exact public.citext metadata spelling already intended by the citext branch; arbitrary schemas/arrays/domains remain rejected.
- Updated tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs: eight additional exact payload/accounting/quota and malformed-qualified-name cases; five fail against old production source and all117 targeted cases pass after correction.
- Updated tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs, ExactProviderAud01NativeTests.cs and ExactProviderNativeTextAcceptanceTests.cs: shared strict extension-owned internal text-I/O signature qualification and pinned qualified name, preserving existing identities and running actual native values/nulls/byte boundaries. See CITEXT_QUALIFICATION_REMEDIATION.md.
- Updated continuity/documentation entry points: one authoritative current status and clearly marked preserved historical prefixes; added the required audit/gap/security/testing/preservation reports and approval/evidence package.

Both final builds are clean; both unit suites 2159/0/0 and focused TAOD1 32/0/0. Final permitted integration is 311/0/5 in each configuration; the full unfiltered suite remains unexecuted. Raw failed experiments remain: first test compile had an extra closing parenthesis; the next run used surrogate strings in metadata and failed three cases because values were replaced; a console-encoding error occurred after the native exit was already saved. These were corrected test/runner defects, not hidden product results. First integration logging failure and Node/NuGet/Git environmental failures are retained separately.

## Independent-review preparation

Preserve docs/G02_M06_OPERATOR_INSPECTION_INDEPENDENT_REVIEW.md and docs/G02_M06_OPERATOR_REVIEW_REMEDIATION_R1.md unchanged, plus original bin/G02M06-Operator-Independent-01a23df8-20261206 and bin/G02M06-01a23e2c-20261206 evidence. The new review package freezes current source hashes, own test delta, exact commands/TRX, direct allocation results, data/catalog preservation and explicit limitations. Review scope: OP-IR-01 known-invalid creation lengths and representation compatibility, not human-decision or full M06 acceptance.

Acceptance criteria: reject 1/8 MiB inputs before caller-sized work, preserve strict UTF-8/NUL/63-byte/exact-byte and proof semantics, preserve old test IDs and canonical layout, no source changes beyond a justified defect, no approval/permit/hold-release path, clean builds and unit regressions both configurations, explicit evidence limits. Eligible designated nonauthor disposition remains PENDING; no reviewer was dispatched and no self-acceptance is claimed. The audit author cannot independently accept the new implementation/test changes. Full M06/G02 remains incomplete.
