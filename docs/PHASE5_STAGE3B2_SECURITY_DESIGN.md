## Master requirements security supplement — 2026-12-03 (current)

The [canonical inventory](TRADECORE_MASTER_REQUIREMENTS.md) preserves OWNER APPROVED isolation, backend-only/no-withdrawal/paper-first and common-admission requirements. Realization below remains **PROPOSED DESIGN — NOT APPROVED** under O10/S01–S04; no deployed guarantee, grant, encryption provider or live capability is created.

Treat external messages, MTProto/Bot payloads, webhooks, internal indicator/strategy output, ranking results and client configuration as separate untrusted inputs to financial authority. Authenticate each action's source and owned scope, check action-specific access/licensing and allowlist/denylist policy, then independently authorize risk/capital. Source enablement, favorites, strategy approval, parser success, manual confirmation or a ratio pass cannot replace financial authorization. Source revocation cannot erase fills or disable valid protected reduction.

Keep per-user/channel/account/market/strategy policies independent; server-derived ownership applies to every source, snapshot, period/quota event, parent/stage, TP fill, stop cause, replay and analytics query. User A cannot alter User B's quota consumption, subscriptions, direction, threshold or protection. Shared-login context is not independently authenticated human authority; preserve existing O10 trust choice. Concurrent source/strategy changes and financial admission require the approved authorization/version protocol before implementation.

Stop blocks growth, requests unfilled cancellation and preserves pending/UNKNOWN/filled/protective obligations. Play may clear only permitted causes and must re-evaluate every remaining gate. Closed-trade and direction restrictions do not block authorized reducing exits. TP/breakeven/trailing/momentum changes require owned versioned authority, valid capabilities and continuous protection; duplicate decisions or UNKNOWN replacement cannot broaden authority or free resources. Cross and Isolated collateral remain separate under approved scope; no guessed N or transfer authority.

Backend credentials remain encrypted at rest, absent from browser/logs and without withdrawals; local secrets use .NET User Secrets. No credentials were accessed or encryption tested here. Paper-first/live-disabled remains; no concrete exchange is selected and no operational source/venue access is enabled. Independent freshness/Custodian, former-primary isolation, retry budgets and physical capacity remain unresolved. See [MR-AT planned scenarios](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md) and [open decisions](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md). STOP.

---

## Read-only account foundation Mission 01 — 2026-12-03 (current)

Owner-authorized Implementation Mission 01 is **IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW** for the bounded read-only account foundation only. This supersedes historical implementation-stop labels only within this explicitly authorized slice. No concrete exchange is selected; no live calls, credentials, runtime adapter registration, financial posting, resource release, migration or execution is included. Stage 3B.1 contracts are unchanged; Phase 5 and broader Stage 3B.2 remain incomplete. O06–O10, detailed D06/D12, final Cross N and S01–S04 remain open. Historical allocation cause 99,528 > 16,384 bytes remains UNRESOLVED. Author verification is not independent acceptance.

Final Debug and Release solution builds each passed with 0 warnings / 0 errors. Each configuration passed 87 focused cases and all 1825 unit cases, 0 failed / 0 skipped; the focused set is included in the unit total. IntegrationTests were built but not executed. Exact commands, parameterized identities, raw TRX/logs, limits and the 20-path mission inventory are recorded in the linked implementation report and bin/ReadOnlyAccountFoundation01-20261203/. No historical planned acceptance row is converted to PASS by these results.

Security supplement: the read-only port exposes only an owned snapshot read and typed failures, with no credential or mutation API. All owner/account/exchange/external-account/asset components must match the backend-established binding. Malformed, stale, partial, UNKNOWN or contradictory data cannot grant exposure; every reconciliation result explicitly denies exposure authorization and releases no resources. The binding is a trusted host assertion, not independent human/service authorization or authenticated venue provenance. No credentials were accessed and no encryption, permission grant, real authentication or live transport control is claimed. Future IO implementations must establish read-only permissions, account identity and source semantics independently of fixture flags.

[Implementation report, evidence and exact mission inventory](READ_ONLY_ACCOUNT_FOUNDATION_01.md).

**STOP — pending independent review.**

---

# Stage 3B.2 Security Design

Mission: `TC-PHASE5-3B2-ARCHITECTURE-DATABASE-SECURITY-DESIGN-01`  
Revision: design-01, 2026-12-03, Asia/Dubai  
**STAGE 3B.2 DESIGN COMPLETE — PENDING OWNER APPROVAL.**

## Baseline and security scope

This proposal preserves existing authentication and owned-query behavior; it neither claims a deployed security boundary nor authorizes credentials, grants, certificate changes or database access. O10 remains pending for identities/privileges/principal trust; O06–O09 and detailed D06/D12 remain pending. [Architecture](PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md), [Database](PHASE5_STAGE3B2_DATABASE_DESIGN.md), [Acceptance](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md), [Open Decisions](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md) and [Handoff](PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md) are the same package.

Static source observations, not fresh tests: `src/TradeCore.Api/Program.cs` uses ASP.NET Identity, JWT bearer validation of issuer/audience/signature/lifetime, HS256 algorithm allow-list and zero clock skew. Token validation rechecks user active/lockout, an unrevoked unexpired owned `session_id`, and reloads current roles. `IdentityEndpoints.cs` currently issues 15-minute access and seven-day hashed refresh-token records, rotates refresh using the existing Version concurrency token, and uses Secure/HttpOnly/SameSite=Strict refresh cookies scoped to `/api/v1/auth`. Existing authentication limiter is 20 requests/minute per observed remote IP, no queue. Password minimum is 12; lockout is five failures for 15 minutes. These are current code facts, not newly approved production values or fresh browser verification. Existing deferred browser verification remains deferred.

Future financial mutation needs transactional authorization, machine grants and audit beyond the present middleware. Do not rewrite accepted Identity merely because more evidence is needed. The historical finding that DefaultConnection named a superuser remains a deployment blocker; current secrets/roles were not inspected here. An `EncryptedCredentials` byte array in the domain model does not establish that exchange credential encryption is implemented.

## Assets and trust boundaries

Assets: exact balances and liabilities; reservations/protected backing; original fills/receipts/epochs/profiles; immutable attribution/seals/audit; current generation/fence and authorization; JWT/refresh secrets, database/exchange credentials and encryption keys; independent backup/head evidence; availability for valid protection/recovery.

| Boundary | Trust assumption | Mandatory validation |
|---|---|---|
| User/browser -> API | User controls all IDs, amounts, headers, signal text, client receipts and retry timing | TLS, validated principal and session, schema/size bounds, server-derived owner/action, current authorization and anti-replay; no trusted flat/admin/price flags |
| API -> application caller | Host is trusted to bind one principal to an owned command; a compromised host is outside per-user DB proof | Explicit action/scope, typed host-only fact ports, complete locked revalidation, correlation without arbitrary actor injection |
| Caller/pure core -> database | Runtime login authenticates the service, not an individual HTTP user | Least privilege, owned composite FKs and operation-specific routines, current authorization and generation predicates, full template validation, fixed search path |
| Database owner/migrator -> runtime | Owners can alter enforcement; runtime must never inherit their power | Separate identities/custody and effective-membership checks; deployment authority controlled outside ordinary runtime |
| Worker -> execution/venue | Machine grant authorizes a narrow owned capability; transport can timeout, duplicate or reorder | Committed intent, current grant/fence, trusted endpoint/product mapping, stable source/client ID, response validation and UNKNOWN reconciliation |
| Signal/market source -> trusted facts | Message text/symbol/status is untrusted until independently verified by its adapter | Source provenance/revision/freshness, instrument/fee domain and owned attribution; no arbitrary URL fetch or symbol-name equivalence |
| Restored DB -> independent custodian | Internally consistent restored state may be stale | Independently controlled head/custody, backup lineage and former-primary isolation; no local UUID/hash can prove freshness |
| Financial outbox -> messaging | Consumer can retry delivery, but cannot create finance | Owned immutable event and dedupe mapping; text-safe rendering; separate delivery status; preserve independent Phase 4 messaging/parser boundaries |

For the first restricted harness, recommend a trusted application-service boundary plus operation-specific routines, with separate administrative/recovery DB identities. An arbitrary compromised runtime capable of claiming any user cannot be made a cryptographically authenticated per-user actor by a SET session variable. If owner requires resistance to that threat, O10 must choose independently verifiable delegated principal capabilities or stronger service/DB identity isolation before implementation. RLS may be defense in depth after review, never a substitute for authentic principal binding; table owners/BYPASSRLS and pooled session context must be addressed explicitly.

## Authentication and session design

Keep current closed local authentication as the baseline. Production federation/OIDC, MFA/step-up, token/key rotation and session-family compromise policy require S02 disposition; no identity-provider service or software is selected here. Validate all bearer signature, issuer, audience, allowed algorithm, expiry and unique subject/session claims; deny missing, duplicate/ambiguous or empty subject identity. Do not use an ID token as an API access token or rely solely on token role claims. Microsoft documents bearer-token validation and recommends standards-based access-token issuance; existing local issuance is recorded honestly as an integration decision before broader deployment. [Microsoft JWT guidance](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0).

Access tokens should remain server-side or memory-held under the approved frontend architecture, never in URLs/logs or persistent script-accessible storage by default. Refresh raw material exists only in the secure cookie/response flow; store only a strong hash and owned session metadata. Rotate once atomically, deny revoked/expired/reused tokens, and ensure a failed concurrent rotation creates no usable second session. Proposed session-family detection/global revocation is additional design, not a claim about existing source. Logout, disable, role change, password reset and machine-grant revocation must update the shared current authority used by future financial transactions. Preserve original operation identity on a later authorized resolution; a new session cannot resurrect a revoked capability.

For financial commands, use rank-1 authorization heads (DB table 42) and audit events, with a root user authority included alongside session and action-scope authority. Privilege mutation/revocation takes the conflicting exclusive authority lock. Candidate linearization: an operation authorized while holding the shared gate can finish before revocation; once revocation commits, later operations fail. Refresh/session rotation, admin role changes and user disable must participate in this same protocol or it provides no guarantee. Expiry is rechecked at the final authorization instant; an already committed operation is never clawed back because its token later expired. The exact race/queued-worker semantics remain S01/O10 pending.

Previously committed receipt replay requires current permission to view/resolve that owned operation; revocation blocks disclosure without deleting its receipt. A privileged resolver/recovery worker needs its own audited grant, not the expired user's bearer token. A valid protective worker uses an explicit narrow reducing/protection grant independent of an interactive session; interactive logout must neither silently disable protection nor grant new exposure. Owner must approve grant issuance/revocation/outage policy; until then no production machine action is enabled.

## RBAC, action scopes and least privilege

Application permissions below are proposed policy capabilities, not automatic new Identity roles. Existing User/Admin stay as they are until separately reviewed mapping. RBAC is always combined with user/account/venue ownership, action, current state, session/machine grant, risk and recovery gates. Admin does not imply arbitrary trading or history repair.

| Principal / capability | Allow only | Deny |
|---|---|---|
| Authenticated User | Owned queries/preferences; separately enabled owned commands within action/policy | Other user/account/venue data, caller-selected actor, administrator funding, global resume, arbitrary posts |
| Trading service grant | Specified owned intent processing within approved product/environment | Withdrawal, credential administration, global role changes, restore promotion |
| Protection service grant | Verified reduce-only/protection operation in an explicitly owned scope | Growth, reversal, funds creation, inferred flatness or replacement |
| Financial Administrator | Explicit funding/deficit-settlement amount/reason/original key through narrow interface, step-up policy if approved | Arbitrary lines, silent deficit repayment, selecting unowned account or self-asserted actor |
| Security Administrator | Reviewed identity/session/role revocation and security audit access | Cash ledger writes, trading, recovery self-promotion |
| Audit/Reconciliation Reader | Bounded exact consistent owned or explicitly authorized oversight views | Financial mutation, automatic repair, audit erasure |
| Recovery Authorizer / operator | Approved isolate/verify/promote/resume workflow | Fabricating receipts/grants, normal venue trading, discarding unresolved obligations |

| Database role | Proposed privileges | Prohibited effective privileges |
|---|---|---|
| Controlled object owner | NOLOGIN ownership of explicitly reviewed objects | Runtime authentication/use; uncontrolled membership |
| Migrator | Separate non-superuser deployment identity; explicit approved owner assumption for reviewed artifacts | Serving API/worker traffic; sharing runtime/test/admin credentials |
| API/financial runtime | Narrow owned reads via views/routines and EXECUTE on allow-listed operation functions | SUPERUSER, CREATEDB, CREATEROLE, REPLICATION, BYPASSRLS, owner/migrator/admin/recovery membership, DDL, generic history/projection DML |
| Delivery worker | Read committed approved outbox payload, update delivery state through narrow interface | Financial mutation, admin routine or recovery execution |
| Dedicated test runner | Verified exact test target, existing approved read-only scope; future narrow operations only after separate authorization | Development/default fallback, privileged seeding/reset, DELETE/TRUNCATE, owner assumption |
| Financial admin service | Separate authenticated service login with only audited admin operation execution | Runtime inheritance, generic posts or schema changes |
| Audit reader | Approved bounded views/read routines | DML, finance function execution, credential payload/key access |
| Recovery identity | Reviewed authority/promotion routines and required verified evidence | Ordinary trade function execution or uncontrolled financial projection rewriting |
| PUBLIC | No proposed financial-object or privileged routine rights | Implicit function EXECUTE/schema CREATE causing escalation |

Review inherited roles, SET ROLE paths, default privileges, schema ownership/CREATE, routine owners, extensions, trigger disabling and indirect function calls. A non-superuser that owns financial objects is still unsafe runtime. PostgreSQL ownership includes alteration power. [PostgreSQL privileges](https://www.postgresql.org/docs/18/ddl-priv.html).

Controlled SECURITY DEFINER functions, if selected under O10, have a narrow owner with only required table authority, an explicit safe search path with trusted `pg_catalog` and `pg_temp` last, schema-qualified relations/functions, no untrusted schema CREATE or unsafe dynamic SQL, and explicit allow-listed EXECUTE. Revoke PUBLIC execution in the same deployment transaction as creation. Routines independently verify request/scope/template/current authority and never accept arbitrary journal arrays as sufficient proof. Audit nested calls and errors for privilege leakage. [PostgreSQL function security](https://www.postgresql.org/docs/18/sql-createfunction.html).

Startup/readiness and each future test connection must verify exact database/identity/effective privileges, memberships and expected schema/grammar revision. Unsafe configuration fails readiness and financial operations. Liveness is not readiness. No default connection fallback, automatic migration or owner login in services. Future grants must preserve existing permission freeze until explicitly authorized.

## API security and user isolation

Every owned lookup, list, pagination cursor, replay, join, alternate key and mutation filters server-derived UserId plus applicable account/venue. Composite relational ownership prevents linking valid keys from different users. Nonowned resource requests return consistent non-disclosing outcomes (typically 404); malformed authentication returns 401 and authenticated forbidden action 403. Stable safe error codes distinguish conflict/UNKNOWN internally without exposing SQL, credentials or other tenants' existence.

Use parameterized commands and closed enums; limit content type, request bytes, collection counts, strict Unicode, numeric magnitude, canonical work, query page size and response size before allocation/expensive work. PDR TEST-ONLY quotas are not production ingress defaults. Apply per-principal/action/account and safe network limits without starving protected/recovery capacity; S03 sets calibrated values. Enforce CORS allow-list, HTTPS and trusted proxy configuration; do not trust arbitrary forwarded IPs for authentication throttling. Secure cookie endpoints require approved origin/CSRF handling and browser verification; SameSite alone is not a complete cross-origin review. Do not put bearer or refresh tokens in query strings or notification actions.

Client idempotency keys are bounded data, not permission or source-fill proof. Canonical operation identity includes the action and owned scope, but a second key must not repost a previously used canonical fill. Verify both same-key payload equality and cross-facade source uniqueness. A stale browser cannot override current policy, deadline, Stop, recovery hold or deficit by replaying a preview. Signal content and notification text remain inert text; adapters own output escaping and never execute supplied markup/scripts.

No arbitrary source URL/venue endpoint fetching, redirects to untrusted hosts or client-selected file path is permitted by future adapters. Endpoint allow-lists, TLS hostname validation, timeouts and bounded response parsing are required. No disabling certificate validation. Exchange credentials exclude withdrawal scope, use least venue capability/IP restrictions where supported and require verified official venue semantics before live integration.

## Secrets and credential protection

Use separate .NET User Secrets locally for API/migrator/test credentials and signing configuration; never put secrets in source, shell arguments, evidence, tests, logs or this package. User Secrets is a local development convenience, not an encrypted vault; apply OS account/ACL protection and do not use production secrets in development. Production custody/key store remains S02/O10 pending; no installation or account provisioning follows. [Microsoft User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0).

Proposed exchange-credential envelope: authenticated encryption from a reviewed platform primitive, per-envelope unique nonce, algorithm/format/key ID, tag and ciphertext; bind owner/venue/credential purpose/version as authenticated metadata. Keep wrapping keys outside the DB and its backups, restrict decryption to the executing service capability, expose no decrypt/read-secret endpoint, redact all logging, and audit key use by metadata only. Reject tag/owner/venue/version substitution. Rotate with retained decryptability for required backup lineage and explicit revocation; do not reuse nonce or silently overwrite keys needed for recovery. Algorithm, provider, custodian, rotation and compromise runbook await S02. No cipher or custom cryptography is implemented here.

Signing-key rotation needs explicit accepted key versions, algorithm pinning, validity overlap, session revocation and rollback-safe custody. Credential revocation disables new venue submission while preserving evidence and providing an approved path to reconcile/protect existing exposure; loss of a key cannot mean positions are flat. Backup-encryption and independent witness keys require separate access/retention, not copies only inside the restored database.

## Audit and threat model

Successful finance/admin/recovery authority changes must have actor type, server-derived subject/service identity, session/grant, owned target, action, original operation/attempt, generation/fence, policy version, before/after commitments, result and safe reason/correlation. Success financial audit commits in F; denied/failed attempts use separate bounded operational audit without inventing success. No password/token/key/connection string or full credential/signal payload. Security audit access is narrower than user financial queries. External tamper-resistant retention and personally identifying data policy await S04/D12; an in-DB hash is not independent tamper proof.

Audit failure for a new privileged/financial mutation prevents acknowledgement/commit under the proposed policy; a lost commit response remains UNKNOWN and is resolved. An unavailable denial-audit sink uses bounded safe operational buffering/alerting and cannot authorize a financial fallback or allocate unbounded memory. Exact outage policy/capacity is S03/S04 pending.

| Threat / actor | Attack or failure | Control / measurable future evidence | Residual risk / decision |
|---|---|---|---|
| Spoofing / external user | Forged/expired JWT, stolen refresh, fake admin/owner | Current signature/session/role checks; transactional authority; one rotation winner; SEC01–SEC04 | Compromised client/session until revoked; MFA/step-up S02 |
| Cross-user elevation | Substitute account/order/fill/receipt/leg or pagination token | Owned filters and composite FKs, typed routine authorization; zero foreign rows/effects in SEC02 | Compromised trusted service can lie unless stronger O10 model selected |
| Financial tampering | Balanced forged postings, changed history/held evidence/profile | Exact expected-template comparison, immutable insert/seal, full effect and source-use linkage; DB03/DB05/DB07 | Owners can alter enforcement; external custody and deployment controls required |
| Replay/race | New facade/key for same fill, CAS stale writer, lost ACK | Source-use uniqueness, receipt-first resolution, current generation/fence and bounded budget; DB04/DB06/DB10 | External venue exactly-once cannot be guaranteed by local DB |
| Repudiation | Spoof audit actor or erase admin trail | Separate admin identity, server-derived actor, immutable audit with operation seal; SEC05/SEC11 | DB-owner compromise and independent audit custody S04/D12 |
| Information disclosure | Secrets in logs/backups/errors or credential swapping | Redaction, AEAD-bound envelope, separated keys/ACLs; SEC06/SEC10 | Host compromise and key-loss recovery require incident runbook |
| Denial of service | Huge integers/graphs, retries, audit/outbox/WAL growth | Preallocation bounds, PDR-W1 floors, persistent attempt charges, separate protected resources; AC06/OPS04 | Historical allocation cause unresolved; production quotas uncalibrated |
| Privilege escalation | Inherited owner rights, PUBLIC execute, search-path injection | Fail-closed effective-role checks and narrow routines; SEC07/SEC08 | Controlled owner/migrator still powerful; no runtime grants approved |
| Rollback/split brain | Valid old restore, lagging witness, live former primary | Independent expected heads, hold, isolate before promotion; DB12/OPS02 | Async tail risk O08/D12; no automatic recovery certainty |
| External ambiguity | Late fill, ACK mistaken for final cancel, expired worker | Verified source observations, retain UNKNOWN/protection, no blind resubmit; AC04/OPS03 | Venue/source authentication and actual execution are later gates |

Acceptance SEC01–SEC12 and OPS01–OPS06 is **PLANNED / NOT RUN IN THIS MISSION**. Current auth code observations do not prove browser, grant, intrusion, live-venue or durable-recovery tests passed. Historical allocation cause **99,528 > 16,384 bytes remains UNRESOLVED**. Stop after design; no security deployment or credential inspection is authorized.

## Documentation review security supplement — 2026-12-03

This clarification adds no deployed security guarantee. Preceding source observations remain historical; no source, credential, privilege or authentication check was rerun for this mission. New SEC13–SEC14 and OPS07–OPS09 are **PLANNED / NOT RUN IN THIS MISSION**.

### Application Service and shared database trust limit — O10 OPEN

User authentication establishes the human user's principal/session; service authentication establishes the API/worker/database client's identity. Possession of a shared service DB credential does not prove which human authorized an operation. A service may legitimately act through a separately scoped machine grant, but that is machine authority with its own issuer, scope and revocation policy, not inherited human authentication.

In the trusted Application Service model, owner predicates, composite FKs, typed routines and audit can enforce consistency relative to the principal assertions they receive. They cannot independently establish that a compromised service told the truth about the user. Caller-supplied UserId/session variables, a claimed role, a self-generated digest or RLS based only on that context do not solve this boundary. A shared database also shares failure and privileged-control risks: its owner can change routines/ACLs/history and validators. A validator under that same control cannot establish resistance to that owner. No current tenant isolation against arbitrary service or DB-owner compromise is claimed.

**O10 explicitly retains the decision on independent, verifiable permissions.** If the owner requires authorization independent of the Application Service's claims, future design must select an independently controlled issuer/verifier or stronger identity isolation, and bind permission to authenticated subject/service, permitted action, owned scope, operation/payload or approved delegation, intended audience, validity, revocation and replay conditions. The service must not be able to mint or broaden the authority accepted by that verifier. Issuer/key custody, verification location, failure/outage handling and residual DB-owner trust require review. No mechanism, algorithm, grant format or provider is chosen here. Accepting a trusted-service boundary must explicitly record its residual risk and must not be described as independent per-user DB proof. SEC13–SEC14 supply conditional future evidence under the model actually selected by the owner.

### Independent recovery reference, Custodian and split brain

The reference used to prove restored freshness must survive outside the restored database's rollback/control boundary with independently controlled authenticity and retention. Its deployment/generation, scoped head/operation coverage and acknowledgement relation must be verified; restoring a local audit/hash/manifest alongside the database does not make it independent. Missing, stale, contradictory or unavailable evidence cannot certify freshness. The reference, Custodian, update/ack protocol, tail-loss treatment and final recovery policy remain **O08/D12 OPEN**.

An old primary may remain alive and accept its own valid local writer grants after another copy is promoted. That is split brain even if the new copy issues a new UUID/generation. Promotion requires independently effective isolation of old database writers and stale dispatch paths, including separately running workers; lease expiry or a shutdown assertion alone is insufficient. If isolation cannot be verified, hold promotion/dependent new authority and retain filled/UNKNOWN/protective obligations. Future evidence must demonstrate the selected external isolation/fencing control; this document neither selects nor verifies one. Async witness 940 cannot rule out acknowledged 941–950; zero-loss assertions require an approved stronger pre-acknowledgement protocol.

Cross gate reopening must use explicit approved scope/action authority (O09-CM), preserve other active causes and avoid disabling valid protection. S3 retains filled, UNKNOWN and protective resources until conclusive final non-use proof; no security actor gains an arbitrary release or recovery override. O07/D06 retry values remain unapproved. Stage 3B.1 acceptance is unchanged; historical allocation cause remains **UNRESOLVED**. **STOP pending owner review; no implementation.**
