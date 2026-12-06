# TradeCore security review

Audit date: 6 December 2026 (Asia/Dubai). Audited base: `main/40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`. Current checks are audit execution, not independent milestone acceptance. See [current project status](PROJECT_STATUS.md), [test evidence](TEST_EXECUTION_REPORT.md) and [approval scope](POSTGRESQL_TEST_APPROVAL_REPORT.md).

## Verified boundaries

`src/TradeCore.Api/Program.cs` restricts JWT algorithms to HS256, validates issuer/audience/signature/lifetime with zero clock skew, and rechecks active user, lockout, refresh-session identity/expiry/revocation and current roles. IdentityEndpoints hashes refresh tokens and sets Secure/HttpOnly/SameSite cookies; RiskEndpoints filters owned resources. The in-memory identity regression now executes without Windows Event Log privilege. These checks do not constitute production penetration testing.

`RetentionAttemptRepository` and `RetentionAttemptReceiptReader` require the exact development target, matching transaction/connection, no ambient transaction and no multiplexing. Inspection verifies current principal/deployment/writer and original receipt identities separately. OriginalReceiptVerifier checks full command/envelope, seal/hash, dependency, work and expected state/version transition. Missing remains unknown; same-transaction receipt remains provisional. TAOD1 never yields a live evidence capability, authenticated decision or permit.

Read-only PostgreSQL catalogs verify effective runtime financial EXECUTE is zero, no direct runtime table/column reads or writes are granted in the recorded financial inventory, service bindings are disabled, the ten M06 helpers and fixed operator role are absent. Relevant function owners/bodies/search paths/config/ACLs, role memberships and schema ACLs are captured and unchanged. Catalog inspection is not an executed denial test or authenticated operator-network proof.

## Threats and residual gates

No newly confirmed Critical exploitable defect was established. High closure gates are TC-AUD-03 and TC-AUD-04: no separately authenticated explicit human decision/audit application and no installed durable M06 end-to-end path. An internal reference permit protects trusted orchestration; it cannot protect against a fully compromised trusted service with arbitrary credentials. No decoder or receipt absence can confer financial authority.

TC-AUD-05 records the already acknowledged privileged inverse-state limitation. Runtime DML denial limits current exposure but does not close the guard requirement. Shared-role test mutations, fixed session_user and prospective constraint replacement conflict with the latest owner execution restrictions; those suites were withheld, not marked passed. No privilege, role or migration change occurred.

NuGet vulnerability discovery failed with TLS/Schannel SEC_E_NO_CREDENTIALS. No advisory result or vulnerability-free status is inferred. Frontend dependencies are not installed; no full frontend build, dependency audit or browser security/accessibility acceptance is claimed. Production key custody, CSRF/browser workflows, exchange credential handling, backup/restore freshness, former-writer isolation and RPO/RTO remain owner/design/verification gates.

The report package contains role names and catalog metadata, never credentials/connection strings/password hashes/private keys. Historical independent results remain attributed to their original reviewers. No live exchange, production database or scheduler was contacted or changed.
