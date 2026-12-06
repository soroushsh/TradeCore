# TradeCore documentation

Start with [current project status](PROJECT_STATUS.md), then the [English project brief](TRADECORE_PROJECT_BRIEF_FOR_CHATGPT_EN.md) and [code guide](TRADECORE_CODE_GUIDE_EN.md). Current implementation status belongs only in PROJECT_STATUS; dated reports retain their original scope and are evidence, not current acceptance.

| Purpose | Authoritative source |
|---|---|
| Product requirements / stable IDs | [Master requirements](TRADECORE_MASTER_REQUIREMENTS.md), preserved original specifications and owner decisions |
| Architecture / source boundaries | [Architecture](ARCHITECTURE.md), [code guide](TRADECORE_CODE_GUIDE_EN.md), [new architecture audit](TRADECORE_ARCHITECTURE_REVIEW.md) |
| Groups, missions, historical phases | [Execution phases](TRADECORE_EXECUTION_PHASES.md), [roadmap](ROADMAP.md); G02 is within historical Phase5 |
| Financial contracts | G02_M05_* and G02_M06_* contracts, exact settlement and protected-resource contracts; installed SQL/migrations remain distinct from prospective generators |
| Current M06 gaps and test mapping | [Gap analysis](G02_M06_GAP_ANALYSIS.md), [coverage matrix](G02_M06_TEST_COVERAGE_MATRIX.md) |
| Security / database evidence | [Security review](TRADECORE_SECURITY_REVIEW.md), [preservation](G02_M06_DATABASE_PRESERVATION_REPORT.md) |
| This audit's corrections | [Remediation](G02_M06_REMEDIATION_REPORT.md), [citext diagnosis](CITEXT_QUALIFICATION_REMEDIATION.md) |
| Exact command, exit, timing, TRX evidence | [Execution report](TEST_EXECUTION_REPORT.md), [dated evidence package](audits/2026-12-06/README.md) |
| Privileged test scope | [Approval report](POSTGRESQL_TEST_APPROVAL_REPORT.md); existing shared-role suites remain withheld |
| Safe continuation / ownership | [Checkpoint](TRADECORE_CONTINUATION_CHECKPOINT.md), [coordination](G02_TEAM_COORDINATION.md), AGENTS permanent rules |
| Documentation provenance | [Audit](TRADECORE_DOCUMENTATION_AUDIT.md), [completion limits](TRADECORE_DOCUMENTATION_COMPLETION_REPORT.md) |

Historical reviews, original REQUEST CHANGES, original dates, accepted bounded scopes and raw evidence are retained. Historical details blocks do not assign current ownership. M05 acceptance is selected retention only; OP-IR-01 R1 and full M06/G02 remain pending. A successful build, documentation update, commit or push cannot accept a milestone.

Use the pinned .NET10.0.404 SDK. Verified build form: `dotnet build TradeCore.sln -c Debug --no-restore --disable-build-servers -m:1 -nr:false` (repeat Release). Unit tests: `dotnet test tests/TradeCore.UnitTests -c Debug --no-build --no-restore --logger trx --results-directory <new-directory>` (repeat Release). Read-only preflight: `dotnet run --project src/TradeCore.DbMigrator -c Debug --no-build --no-restore -- preflight`. Do not run unfiltered PostgreSQL suites, apply migrations, grant privileges or install extensions without their specific safety/owner prerequisites. Full exact safe-test filters are in the execution evidence; no filter is evidence of full-suite completion.

No production connection, real exchange, financial retry or timer/scheduled continuation is authorized here. Preserve original bytes/receipts/holds and do not treat missing evidence as zero or abort. Acquire the sole modifier/validator slot before shared-tree validation. Never stage incoming work or overwrite another contributor's changes.
