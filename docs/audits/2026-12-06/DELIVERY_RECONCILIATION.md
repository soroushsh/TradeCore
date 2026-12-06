# Documentation reconciliation after verified Git delivery

6 December 2026 (Asia/Dubai). Documentation-only reconciliation of delivery commit `3dff4392c44c86f2005c446f492146c697ed2046` on `main`. No engineering acceptance or release readiness is asserted.

## Delivery and entry state

The owner supplied the verified 37-file audit delivery reference. Its original file bytes were preserved, and its working tree was confirmed clean. Recovery evidence records a successful server-side update despite a 60-second push-client timeout; fresh fetch, independent `ls-remote` and GitHub REST API (HTTP 200, request ID `DFCA:8341A:1AA4C22C:266F2D6A:6B159327`) all confirmed the exact SHA. A zero native push-client exit was not recorded and is not invented here.

Minimal read-only checks at reconciliation entry found branch `main`, clean staged/unstaged/untracked state and local HEAD equal to that delivered SHA. After the network capability grant, a fresh `ls-remote origin refs/heads/main` returned the same SHA. Git recovery was not repeated, and no ACL, ownership, database or security setting was changed.

## Documents inspected and corrected

| Document | Disposition |
|---|---|
| [AGENTS.md](../../../AGENTS.md) | Inspected current pointer and applicable preservation/ownership instructions; unchanged |
| [Project status](../../PROJECT_STATUS.md) | Added current delivery, matrix attribution, archive hash and pending-acceptance notice |
| [Dated audit README](README.md) | Added verified delivery, exact archive identity and provenance limits |
| [Test coverage matrix](../../G02_M06_TEST_COVERAGE_MATRIX.md) | Added a corrected final Release attribution, retaining genuine failed runs |
| [Continuation checkpoint](../../TRADECORE_CONTINUATION_CHECKPOINT.md) | Added resolved delivery status and retained next independent-review gate |
| [Execution report](../../TEST_EXECUTION_REPORT.md) | Cross-checked exact command exits, UTC times, TRX outcomes and existing skips; unchanged |
| [Documentation entry](../../README.md) | Inspected navigation and authority; unchanged |
| [Documentation audit](../../TRADECORE_DOCUMENTATION_AUDIT.md) and [completion report](../../TRADECORE_DOCUMENTATION_COMPLETION_REPORT.md) | Inspected provenance/completion limits; unchanged historical reports |
| [Citext correction](../../CITEXT_QUALIFICATION_REMEDIATION.md) | Cross-checked earlier failure causes and correction attribution; unchanged |
| [PostgreSQL approval report](../../POSTGRESQL_TEST_APPROVAL_REPORT.md) | Confirmed WITHHELD disposition; unchanged |
| This reconciliation | New dated explanation; does not replace original evidence |

The four existing documents receive dated notices followed by a clearly labelled historical disclosure containing each complete original delivered body verbatim. No original body byte is replaced or removed. This additive approach resolves current navigation/status while preserving the original snapshot, including the inconsistent matrix cell. All other delivered files, raw logs/TRX, manifests, tests and archive bytes remain unchanged. The original delivery commit is not amended or rewritten.

## Release exit 1: genuine failures versus the final run

The earlier matrix reports final counts of 311 passed/0 failed/5 skips together with a Release exit of 1. The archived command JSON, console log, TRX and execution report distinguish these runs:

| Archive command JSON under `evidence/` | UTC start to end | Native exit | Passed / failed / skipped |
|---|---|---|---|
| `safe-integration-Release-final.json` | 16:08:35.269098 to 16:09:30.597240 | 1 | 310 / 1 / 5 |
| `safe-integration-Release-citext.json` | 16:18:22.854179 to 16:19:11.086036 | 1 | 310 / 1 / 5 |
| `safe-integration-Release-delivery.json` | 16:22:39.301277 to 16:23:30.397854 | 0 | 311 / 0 / 5 |

All times are 6 December 2026 UTC. Each JSON has the exact argument array, working directory and native exit. The corresponding `.log` records the same run's console outcome. TRX members are:

- `evidence/safe-integration-Release-final/Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_08_40_net10.0.trx`
- `evidence/safe-integration-Release-citext/Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_18_27_net10.0.trx`
- `evidence/safe-integration-Release-delivery/Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_22_43_net10.0.trx`

The failed test in both earlier runs is `TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport`. The first reports a failed prerequisite qualification; the intermediate run asserts `citext` while actual metadata is `public.citext`. The unchanged citext correction report explains the original predicate and metadata corrections. These are genuine failed test executions; neither exit 1 is relabelled as success or a skip. The later delivery run independently records exit 0 and zero failed tests after the previously delivered corrections. Its TRX summary is `Completed`, with 316 total, 311 executed/passed and five `NotExecuted` records for existing skipped privilege cases; none was converted from failure to skip by this reconciliation.

The summary correction is therefore limited to attributing final Release **311/0/5, exit 0** to `safe-integration-Release-delivery`. It does not claim that the earlier failed run passed, that the unfiltered suite ran, or that five skips constitute completed privilege validation. No tests were rerun for this task.

## Original archive SHA-256: verified locally

Exact archive: [validation-evidence.zip](validation-evidence.zip). Size: **6,664,925 bytes**. SHA-256:

```text
d18345a0c53a36ae2e4bfd7d06fd1e23b74d02521bb8dcc87d8a309e0e57ddea
```

Python `hashlib.sha256` and PowerShell `Get-FileHash -Algorithm SHA256` independently recomputed the same value from the existing local archive. Binary comparison confirms exact equality to `git show 3dff4392c44c86f2005c446f492146c697ed2046:docs/audits/2026-12-06/validation-evidence.zip` and the original external `TradeCore_Engineering_Audit_Package.zip`. `ZipFile.testzip()` passed CRC checks for all 178 members. The archive was read in place, never extracted over the repository, regenerated or modified.

This establishes archive identity and local integrity for the exact delivered artifact. It is not a third-party attestation, a rerun of archived tests, or independent milestone acceptance. Archived pre-delivery Git status and historical summary errors remain historical evidence, superseded only by these additive notices.

## Acceptance and execution limits

| Requirement | Unchanged disposition |
|---|---|
| M06 acceptance | INCOMPLETE |
| G02 acceptance | INCOMPLETE |
| Phase 5 independent acceptance | PENDING |
| OP-IR-01 R1 | PENDING; eligible nonauthor review still required |
| Restricted/shared-role/committed-fixture PostgreSQL suites | WITHHELD |

No application, unit, integration, PostgreSQL, concurrency, recovery, security, migration or read-only database preflight suite was executed in this task. No database connection, role/privilege change, fixture write, production/exchange operation or reviewer dispatch occurred. All earlier failures, existing skips, unperformed tests and owner gates remain visible. Successful documentation delivery cannot close these requirements.

Documentation-only validation checks the exact five-path allowlist, complete original-body byte preservation, unchanged bytes for every other tracked file and archive, local link targets, Markdown disclosure/table structure, recorded run attribution and added-line whitespace. The complete diff is reviewed before a separate normal documentation-reconciliation commit. Delivery requires a fresh remote comparison, a safe fast-forward push and independent remote-SHA/clean-tree checks; no future self-referential commit hash or unperformed validation is asserted in this document.
