# G02-M03/M04 database remediation R1

2026-12-04. Author `01a23e2c-e0eb-7872-a1f6-c88504dd3dd9`. **Implemented and author-validated; eligible nonauthor review required. Original REQUEST CHANGES remains until that review. G02 incomplete; M05 not started.**

Original findings and evidence are retained in [independent review](G02_SCHEMA_DATABASE_INDEPENDENT_REVIEW.md). This increment addresses G02-DB-IR-01 through a new applied migration and G02-DB-IR-02 through the [normative selected writer contract](G02_RESTRICTED_WRITER_CONTRACT.md). No previous applied migration/helper/artifact was rewritten. New ignored evidence is isolated under `bin/G02Phase-01a23e2c-20261204/R1/`; original author/reviewer evidence is preserved.

## Seal race

The original BEFORE trigger could see no seal while another transaction was still creating it. A deferred receipt FK eventually became satisfied, allowing a different transaction's source-use row to commit after the original seal. The new `validate_member_transaction()` is an **AFTER INSERT, DEFERRABLE INITIALLY DEFERRED** constraint trigger on fourteen declared member tables. At validation it requires the exact owned operation seal and its server-stamped full transaction identity to equal the current transaction. Missing/invisible seal fails closed, including fixed-snapshot isolation. Dependency children derive their operation from the exact owned immutable snapshot; event amounts derive it from their exact event; observations use their own operation. Null-operation operational audit events remain distinct from financial members.

The new function is invoker-authority, fixed `pg_catalog,pg_temp`, fully qualified permanent relations and no PUBLIC execution. It changes no financial row and grants no runtime capability. It adds prospective enforcement; the old zero-cash test/probe fixtures are retained as nonauthoritative synthetic schema evidence, not repaired into valid financial state. They lack the controlled admission/service/authority path and cannot bootstrap the new financial writer. There is still no enabled runtime financial participant.

Twenty new deterministic PostgreSQL cases cover: source insertion before/after an uncommitted seal; same-transaction source before receipt/seal; dependency children of an uncommitted snapshot; observations on an existing committed snapshot but a new invisible seal. All four isolation names are exercised: ReadCommitted, ReadUncommitted (PostgreSQL's ReadCommitted behavior), RepeatableRead and Serializable. Parent FK rejection/wait is recorded without assuming it proves the observation race. Independent sessions verify original receipt durability and absent rejected members.

Negative control before migration: the initial sixteen-case harness had eight failures, including four overly narrow parent-wait assertions; that raw evidence remains. The corrected twenty-case control had **14 passed / 6 failed**, reproducing the actual unsafe ReadCommitted/ReadUncommitted schedules. After migration all twenty pass, alongside eighteen unchanged prior focused cases. No assertion was weakened to accept a durable late member.

## Explicit transaction and recovery verification

Target **localhost:5432 / tradecore_paper_test / PostgreSQL 18.7**, dedicated non-superuser `tradecore_paper_test_migrator`, explicit SET to NOLOGIN ledger owner. Owner authorized this valueless synthetic development/test target; production is excluded.

Fresh independent build invocation returned exit **0**, recorded separately in `independent-build-exit.json`, with zero warnings/errors. EF script generation was repeated **without** `--no-transactions`. The complete default-generated SQL has `START TRANSACTION` and `COMMIT`; its entire inner body equals the earlier no-transaction generation. Both files and exit records remain. Full inspection found one CREATE FUNCTION, one REVOKE, fourteen CREATE CONSTRAINT TRIGGER statements and one history INSERT. Added target/history/role guards, SET LOCAL controls and advisory transaction lock are also transactional. No concurrent index, extension installation, database/role creation, external action or transaction-suppressed EF operation is present. No nontransactional stage is needed.

Applied EF migration: **`20261204004832_G02OriginalMemberTransaction`**. [Standalone transactional artifact](G02_ORIGINAL_MEMBER_TRANSACTION.sql), SHA-256 **`81F574EA8D3608002F96F537F2BDDAF7C707616A0CE322BF98F3009AD9DC84D9`**. Its exact full bytes are pinned before execution. The dedicated `G02TransactionalMigration` executor implements the artifact's outer transaction using one `NpgsqlTransaction`, executing only its exact captured inner body so there is no nested BEGIN/COMMIT. Only the known pinned outer delimiters are removed; the SQL body is not regenerated or substituted at execution.

The executor requires full prerequisite preflight exit **0** for the exact prior two G02 migrations, plus exact legacy history/role architecture. Every nonzero preflight stops execution. It uses no arbitrary SQL path, live credential, automatic retry or destructive Down recovery. New artifact guard repeats exact target/session/effective role, writable transaction, prior migration identities and absence of the new function under the migration transaction lock.

Two actual rehearsals ran: a separate verification-only command, and the apply command's mandatory verification. Each executed the **complete** DDL/history body, then deliberately raised SQLSTATE **22012** before commit, explicitly rolled back, and compared fresh-connection repeatable-read snapshots. Catalog/constraints/indexes/triggers/functions/schema/role/membership ACLs and every table's row-count/content fingerprint were exactly equal; original two-migration readiness passed again. The rehearsal is a PostgreSQL failed-transaction recovery test, not an in-memory simulation or destructive rollback migration.

Apply then committed once. Fresh connections observed all eleven original public EF IDs and all three G02 IDs, 42 financial tables/455 columns, seven functions and fourteen new enabled initially-deferred guards. There are now **62 user triggers** (460 including internal FK triggers; 446 before apply). All **42 financial-table row fingerprints** were unchanged across apply. The history table alone changed from two to three rows as expected. Post-commit restricted preflight returned 0 in both configurations. Original data was not backfilled, deleted or reinterpreted.

If acknowledgement is uncertain, do not rerun this migration or use Down. Inspect exact history/function/trigger state using a fresh verified session and the recorded artifact hash. A failed transactional body is rolled back/disposed; interrupted connection closure aborts an uncommitted transaction. An acknowledged installed third migration is the current checkpoint, not a pending apply.

Exact recorded command families:

```powershell
dotnet build src/TradeCore.Infrastructure -c Debug --no-restore
dotnet ef migrations script 20261203235806_G02SealedMembershipClosure 20261204004832_G02OriginalMemberTransaction --context G02FinancialDbContext --project src/TradeCore.Infrastructure --startup-project src/TradeCore.Infrastructure --no-build --output bin/G02Phase-01a23e2c-20261204/R1/member-transaction-transactional-generated.sql
dotnet run --project src/TradeCore.DbMigrator -c Debug --no-build --no-restore -- verify-financial-member-transaction docs/G02_ORIGINAL_MEMBER_TRANSACTION.sql bin/G02Phase-01a23e2c-20261204/R1/rollback-rehearsal
dotnet run --project src/TradeCore.DbMigrator -c Debug --no-build --no-restore -- apply-financial-member-transaction docs/G02_ORIGINAL_MEMBER_TRANSACTION.sql bin/G02Phase-01a23e2c-20261204/R1/install-transactional
```

## Missing predecessor specification

[G02_RESTRICTED_WRITER_CONTRACT.md](G02_RESTRICTED_WRITER_CONTRACT.md) pins the C# and exact SQL signatures, trusted runtime binding, one-account ownership, caller-owned SERIALIZABLE transaction, provisional/result/error contracts, selected zero-delta retention template, original byte/command replay, complete expected version/head/generation/grant/fence predicates, exact one-row CAS outcomes, immutable membership, current authorization on replay, original work/deadline floors, ConfirmedFlat and mixed-input exclusions, failure/UNKNOWN/hold handling, and actual selected FK/unique/trigger lock paths.

It also explicitly specifies prospective ServiceAccountBindings, EntryLifecycleHeads and RetainOperationEvidence companions and their canonical encodings, ownership/keys/guards. These are implementation prerequisites to enabling M05, not claims about installed capabilities. No production trust/calibration/custody/RPO/RTO policy is invented. Existing accepted pure evaluators/codecs/financial representations remain unchanged.

## Final author validation

| Actual command family | Debug | Release |
|---|---|---|
| Complete solution build `--no-restore` | exit 0; 0 warnings/errors | same |
| Complete unit project `--no-build --no-restore` | **2005 passed / 0 failed / 0 skipped** | same |
| Focused PostgreSQL integration `FullyQualifiedName~G02` | **38 passed / 0 failed / 0 skipped** | same |
| Complete unfiltered integration | **346 passed / 1 failed / 5 skipped**, exit 1 | same |
| Restricted installed-state preflight | exit 0 | exit 0 |
| Scoped whitespace / warning analyzers | exit 0 | shared source check |

The sole full-suite failure remains `ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport`; installed optional citext fails its original native-I/O qualification. It remains **UNVERIFIED**. Neither its assertion nor PostgreSQL type was changed to manufacture a pass. Five historical disabled ledger privilege cases remain skipped, not executed. The 351-case applicable subset is 346 passed/0 failed/5 skipped within each full run; no separate filtered run is represented as executed here.

`validate-final.ps1` / `final-validation-commands.json` preserve argument arrays, UTC times, exits and separate TRX/logs. Identity audit verifies every historical unit identity/name/outcome, all 332 prior full integration identities/outcomes, exactly twenty added integration cases, focus inclusion and equal Debug/Release identity sets. Negative controls, initial harness diagnostics, rollback proof and final successes stay separate.

## Continuation and review

Shared status, roadmap, decisions, developer handoff, execution phases, master requirements, root handover and Stage3B.2 database/security/open-decision/matrix/handoff documents receive additive checkpoints. Original reviewed reports and incoming Markdown suffixes remain intact. R1 source/artifact fingerprints and file inventory are in this increment's evidence directory. Main / `96cc321425c24d903e2dc243f636849eddf62b84`, one shared worktree, no staged files or commits. No install/Docker/Redis/RabbitMQ, live credentials/trades, reset/stash/cleanup or G03.

Owner-requested one-time automation `tradecore-g02-one-time-continuation` was confirmed ACTIVE for **4 December 2026 09:50 Windows local time, UTC+04:00**, targeting this same conversation. It checks completion and the unified-team work slot before resuming the exact latest checkpoint; it must not replay this committed migration.

Next: eligible nonauthor remediation review of both original findings. The author cannot accept this increment. Once M03/M04 are independently accepted, continue M05–M11 in order under existing owner authority. Current prototype/schema evidence is not durable reservation/ledger/paper-exchange acceptance. Historical allocation cause **99,528 > 16,384 remains UNRESOLVED**. G02 is not ready for final phase acceptance.
