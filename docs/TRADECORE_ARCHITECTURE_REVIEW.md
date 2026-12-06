# TradeCore architecture review

Audit date: 6 December 2026 (Asia/Dubai). Audited base: `main/40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`. Current checks are audit execution, not independent milestone acceptance. See [current project status](PROJECT_STATUS.md), [test evidence](TEST_EXECUTION_REPORT.md) and [approval scope](POSTGRESQL_TEST_APPROVAL_REPORT.md).

## Scope and actual architecture

The audit inventoried all 446 tracked files, scanned 257 C#/TS/TSX source files for declarations and floating-point sites, inspected all project references and SDK/dependency manifests, and inspected the financial critical path and API/frontend composition. This is repository-wide coverage of components and a focused manual financial review, not a proof of every path, external integration or production readiness. `source-inventory.json` identifies the scanned files; evidence citations below are implementation paths, not documentation substitutes.

| Boundary | Actual implementation / conclusion |
|---|---|
| Domain | Entities and owned user/account identifiers; `TradeCore.Domain.csproj` has no infrastructure reference |
| Application | FinancialArithmetic/Rational.cs and integral units preserve exact economics; Reservations/Capacity carry budgets and invariants; Application references Domain and Exchange.Abstractions |
| Infrastructure | TradeCoreDbContext applies FinancialPrecisionGuard and legacy decimal(28,10); separate ExactNumerics and G02 contexts prevent assuming one scale covers exact finance |
| API | Program.cs composes JWT/identity, owned risk preview, messaging and health checks; it registers no M06 execution route |
| Finance | RetentionTransactionParticipant/RetentionCallerBoundary stage in caller-owned SERIALIZABLE transaction; staging and same-transaction receipts remain provisional |
| Attempts | RetentionAttemptProtocol retains original bytes/ticks/work; Repository privately creates one-use reference permit only after acknowledged charge commit; no replay/restore factory |
| Reconciliation | ReceiptReader uses a current owned non-staging endpoint and unchanged OriginalReceiptVerifier; Missing/Provisional/Committed remain distinct |
| Operator | TAOD1 is detached bounded audit DATA; OperatorAuthoritySql projects current ADMIN inspection only; no approval/application/hold-release route |
| Exchange/Paper | Abstractions, matcher and order-state components exist. PaperMarketSimulator requires caller-atomic liquidity consumption; no complete live or Paper adapter is established |
| Messaging | MessageBuilder/localization/templates are independent of parsers. NotificationWorker retries notification processing, not financial attempts; worker logging omits exception details |
| Frontend | App Router page/actions use server-side API fetches, secure HttpOnly cookies and en-US/fa-IR; only a foundation UI is present. Browser workflow/accessibility acceptance is unverified |

```mermaid
flowchart LR
  UI[Next.js server actions] --> API[Identity / risk preview / notifications]
  API --> APP[Application contracts and exact calculations]
  APP --> DOMAIN[Domain and exchange ports]
  API --> INFRA[EF / PostgreSQL infrastructure]
  INFRA --> DB[(Development PostgreSQL)]
  HOST[Prospective trusted M06 host] --> CHARGE[Separate durable charge transaction]
  CHARGE --> PERMIT[Fresh acknowledged one-use reference permit]
  PERMIT --> CALLER[Caller-owned financial transaction / M05 participant]
  CALLER --> READER[Original receipt inspection]
  READER --> OUTCOME[Operational observation / UNKNOWN hold]
  ADMIN[Prospective ADMIN inspection] --> READER
```

The M06 host portion is prospective and unregistered. The diagram does not create an execution path. No new infrastructure, business requirement, financial arithmetic representation or accepted binary contract was introduced.

## Findings register

| ID | Severity | Component and evidence | Impact | Correction / required tests | Status |
|---|---|---|---|---|---|
| TC-AUD-01 | Medium | Active continuity prefixes identify parent 96cc321 and 153 dirty files; actual entry Git is clean at 40cdcbb | Wrong source freeze/ownership may be selected | One current status, dated historical sections; verify byte preservation and links | Corrected documentation; history retained |
| TC-AUD-02 | Medium | TAOD1 tests lacked independent fixed-offset byte oracle, explicit 149/65536/65537 proof cases and direct no-delegate allocation output | Boundary regressions could escape existing tests | 12 deterministic cases, both configurations; retain all old identities | Added; 2159/0/0 units each; no production codec change |
| TC-AUD-03 | High | G02RetentionAttemptGuardSql rejects slot10; no authenticated human-decision/application/audit endpoint | Full M06 cannot safely resolve UNKNOWN or authorize account resumption | Explicit decision contract, positive original evidence, immutable audit, authenticated-network and denial tests | Not implemented; closure gate, no activation |
| TC-AUD-04 | High | Catalog has no ten prospective M06 helpers; no additive M06 migration file; repository ChargeAsync commits before private permit construction but installed path is absent | No genuine end-to-end committed charge/ACK-loss/restart proof | Reviewed SQL/migration and isolated real commit/fault/concurrency evidence | Prospective implementation / prior author rollback tests only; deployment forbidden |
| TC-AUD-05 | Medium | Contract explicitly documents privileged inverse-state guard gap; completion guard is forward implication and slot10 stays closed | Cannot claim complete administrative-DML invariant enforcement | Reconcile inverse-state/dispatch design; positive/negative controlled direct-DML tests | Known, open; runtime direct DML denied |
| TC-AUD-06 | Medium | Optional citext test assumed native text OIDs; actual installed1.8 uses extension-owned wrappers, and Npgsql reports public.citext | Supported native text path rejected by test and provider metadata grammar | Verify internal source/signatures/extension membership; accept only exact public.citext; preserve quota/UTF-8; actual native and negative grammar tests | Corrected; five red regressions retained, 117 focused green; final permitted suites311/0/5 each |
| TC-AUD-07 | Medium | IdentityFlowTests failed writing Windows Event Log through default test host | Security regression tests depended on OS event-log privileges | Test-only console logger, same test identity and full selected suite both configs | Corrected; focused pass and both final selected suites preserve identity |
| TC-AUD-08 | Medium | Existing privileged suites change shared test-role grants; M06 fixture drops/re-adds CK_T31_2 transactionally | Conflicts with latest owner restrictions; unsafe to run unchanged | Separate isolated/uniquely scoped plan and explicit permission/DDL disposition | Withheld by explicit owner answer; approval report produced |
| TC-AUD-09 | Low | SQL authority/operator projections are derived by string substitution (ReplaceOnce guards some sites) | Maintenance can accidentally change generated security boundary | Keep fail-closed projection checks and full generated-SQL review; future structural extraction only with tests | Inspected; no speculative refactor |
| TC-AUD-10 | Medium | NuGet audit fails TLS/Schannel; frontend node_modules absent | Dependency advisories and full frontend build cannot be verified | Restore advisory connectivity and approved reproducible dependency environment | Open; no dependency vulnerability-free claim |
| TC-AUD-11 | Low | 123 Markdown files scanned; 86 distinct missing link targets by document, predominantly historical E:/Projects paths | Historical evidence navigation is machine-specific | Preserve historical references; current portable entry/index and working source paths | Current navigation improved; historical link backlog remains |

## Improvement decisions

| Improvement | Existing state / why needed | Benefit | Cost / risk | Scope |
|---|---|---|---|---|
| Structured logging | ILogger exists; worker loses error detail | Diagnose failures without secrets | Low / accidental sensitive logging | Future operations |
| Correlation/traces | No end-to-end trading trace established | Bind workflow evidence | Medium / identity leakage | Future orchestration |
| Error contracts | API uses localized error objects; SQL uses closed TC codes | Stable client handling | Medium / compatibility | Future API work |
| Health | Liveness/readiness exist | Bound readiness claims | Low / revealing details | Preserve existing |
| DI boundaries | Current project dependencies are directional; M06 unregistered | Preserve fail-closed composition | Low / accidental activation | M06 review |
| Configuration validation | JWT startup rejects missing/short key; risk configuration validated separately | Early failure | Medium / incorrect defaults | Future broader config |
| API versioning | v1 routes exist; no version-negotiation library required | Stable evolution | Low / needless complexity | Future only if needed |
| Authentication | JWT session/user/role freshness implemented; ADMIN finance application missing | Prevent stale authority | High / approval bypass | M06 ADMIN contract gate |
| DB connections | Dedicated identity guards and no ambient transactions in M06 | Avoid authority/transaction confusion | Medium / pooling assumptions | M06 genuine connection proofs |
| Resilience | No automatic financial retry in reviewed M06 path | Preserve uncertain operations | High / double spend if generalized | M06 fault evidence |
| Performance | Bounded logical work and allocation regression exist | Catch caller-sized rejection work | Medium / false production guarantee | M06 regression; production later |
| Test isolation | SQLite API test logger fixed; shared PG grants remain | Reproducible safe validation | High / changing privilege contract | Separate approved fixture design |
| Migration safety | Five applied migrations remain unchanged; M06 not installed | Review exact deployment delta | High / destructive or premature apply | M06 later approval |
| Observability | No production signal/trade trace proof | Explain UNKNOWN safely | Medium / secrets | Future operations |
| Frontend errors | Actions catch failures and render localized codes | Honest user feedback | Medium / masking root causes | Future frontend |
| Accessibility | Labels, alert/status, lang/dir exist; browser audit absent | Usable workflows | Medium / unverified static inference | Future frontend acceptance |
| Input validation | Risk/profile and canonical codecs validate inputs | Reject malformed/foreign values | Low / compatibility drift | Added boundary evidence only |
| Secrets | User Secrets used by guarded local diagnostic APIs | Keep credentials outside reports | High production custody decisions | Preserve; production pending |
| Vulnerability scan | NuGet scan attempted and failed TLS | Supply-chain assessment | Medium / stale advisory data | Open environment blocker |
| Reproducible build | SDK pinned; clean no-restore builds pass | Repeat validation | Medium / frontend packages missing | Current evidence; frontend open |

No broad refactoring is justified by this audit. Preserve the modular monolith and approved exact financial contracts. No Redis/RabbitMQ/Docker/package installation was performed.
