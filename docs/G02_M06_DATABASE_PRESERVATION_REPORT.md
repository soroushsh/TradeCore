# G02-M06 database preservation report

Audit date: 6 December 2026 (Asia/Dubai). Audited base: `main/40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`. Current checks are audit execution, not independent milestone acceptance. See [current project status](PROJECT_STATUS.md), [test evidence](TEST_EXECUTION_REPORT.md) and [approval scope](POSTGRESQL_TEST_APPROVAL_REPORT.md).

## Actual target and inventory

Fresh guarded READ ONLY / REPEATABLE READ inspections used only localhost:5432/tradecore_paper_test. Server: PostgreSQL 18.7. Five applied G02 migrations, no pending compiled G02 migrations; 11 public prerequisite/Paper migrations. Financial inventory: 45 business tables and 484 columns (history table excluded), 89 public/financial table fingerprints, 27 installed M05 retention functions. Effective runtime financial EXECUTE is zero; recorded table/column SELECT and direct-write inventory is denied; all service bindings disabled. All ten prospective M06 helpers and the synthetic operator role remain absent. No other active transaction was observed.

Applied identities: 20261203233133_G02FinancialFoundation; 20261203235806_G02SealedMembershipClosure; 20261204004832_G02OriginalMemberTransaction; 20261204015950_G02RetentionCompanions; 20261204195500_G02RetentionWriter. No migration file was generated/applied, no role/grant changed and no object dropped.

## Preservation result

database-before.json and database-final.json match every one of the 89 table names/counts/content digests. Installed function definitions/owners/config/ACLs, triggers/constraints, relevant roles/bindings and both migration histories match. Additional RoleCatalog, Memberships, SchemaACLs, Indexes, RuntimeTablePrivileges, CatalogFunctions and Durability snapshots also match between database-catalog.json and database-final.json. database-preservation.json records empty differences and zero residual transactions. No synthetic fixtures were committed by this audit, no temporary roles were created, and no cleanup/deletion was performed.

The older independent-R1 comparison reports 41 tables changed before this audit's acquisition, reflecting retained historical fixtures. That is not a new audit delta and must not be reported as a preservation failure or silently removed. The comparison for this audit is its own entry-to-postflight equality.

Digests use the existing row_to_json/MD5 sorted-row inventory convention. They are operational change detectors under consistent snapshots, not cryptographic financial signatures or a proof of hardware durability. No table content or credential was exported. Existing protected evidence remains intact.

## Unexecuted requirements

Shared-role/committed-fixture/constraint-replacement suites remain withheld by the owner's latest explicit answer. Safe SELECT-only checks cannot verify financial writes, commit atomicity, crash recovery or authenticated operator behavior. public.citext1.8 was already installed and was not changed. Its historical test failure was an erroneous I/O qualification plus qualified-metadata spelling; see CITEXT_QUALIFICATION_REMEDIATION.md. Server settings fsync/synchronous_commit/full_page_writes were recorded, but settings alone do not prove physical persistence.

A future native durability test requires a reviewed disposable test fixture, fresh committed identity/evidence recording, real process/network fault at defined charge/financial commit boundaries, reconnect/restart observation, original receipt/hash verification and complete retention/preservation evidence. Hardware power-loss claims additionally require a separately approved isolated server/storage experiment and recovery criteria. No such test was run and no production RPO/RTO/capacity guarantee is made.
