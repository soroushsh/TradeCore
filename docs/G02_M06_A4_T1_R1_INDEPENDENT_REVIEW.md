# Independent unchanged A4 and T1-R1 bounded source reviews

**REQUEST CHANGES — M06-A4-DEFERRED-GUARDS CODE ONLY**

**PASS — M06-T1-R1-AUTH-POLICY CODE/DATA ONLY**

7 December2026, Asia/Dubai. Reviewer01a23df8-bd13-7ee0-a829-6779d317433c; author/primary01a24d51-3d5c-7d30-b580-00038cfcc1aa. A4 has one blocking P2 static source finding, A4-IR-01. No blocking finding remains identified in the commissioned T1-R1 code/DATA scope. Shared package presentation finding R1-PKG-01 is nonblocking. Each verdict is confined to its named child; neither accepts full application, connected adapter, authentication, installed SQL or M06.

## Eligibility, actual ownership and historical stop

The human manually submitted this new uncontested handoff to the same reviewer. Fresh author-turn inspection establishes that the primary authored the T1 production/test pair, new authentication tests and all remediations. Earlier direct contribution inspection establishes the same for the unchanged A4 production/test pair. The reviewer implemented none of them. Earlier findings/reviews and this external evidence do not make the reviewer an author of these children. `eligibility-and-human-authorization.json` retains actual file-change records and the human's TLS DESIGN-only choice; original A4 authorship records remain in the untouched earlier review evidence.

At acquisition, the primary was actually idle with its turn completed and explicit hands-off safe release; other relevant peer was notLoaded, and no active dotnet/testhost/MSBuild/VBCSCompiler/git process was observed. COMPLETE/RELEASED FINALIZATION.json named this reviewer and all_author_operations_finished=true. Every current/frozen repository and package row matched before the slot was acquired. No other reviewer, subagent, automatic dispatch, interruption or other-chat message was used. This is an actual activity reconciliation, not reliance on the marker alone.

The original ownership-gate REQUEST CHANGES report remains byte-exact, SHA256`8b574b4609e4839c3dc68f2c81d106d399aba46c6ccd963f2fb6c4e35ffecc6f`, including all8 manifest entries. It asserted no technical defect and executed no independent build/test. Its incomplete review is not relabeled PASS. This new handoff resolves that ownership gate; the A4 P2 below is a new technical finding from the completed source review. T1-R1 supersedes only the original unaccepted T1 candidate. Accepted OP/A0/A1/A2/A3 decisions remain unchanged and were reused without repeating their focused reviews/tests.

## Exact reviewed identities

Repository E:/Development/TradeCore, branch main, full HEAD **839c9d6c60d694461c455d9a8c2c349a8a4b18a8**, plus513-file uncommitted repository manifest. Forty-two pending paths, zero staged; index SHA256`b8f89344bb223d77a9795e509b5ffb0d9f3c1e86839b36fb90cb8d5222460cb2` remains unchanged.

Current package: C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-phase5-independent-exhaustion/a4-t1-r1-review-package/.

| Identity | SHA-256 |
|---|---|
| repository-manifest.json,513 files | `32ec22b1e3a209361ce41d8a1eb676c9d96be39a411ca0f7dff33b836eb7ba88` |
| package-artifact-manifest.json,1126 artifacts | `8ddec45d85e16fdbb0ffe18e7294dbdab083e704d6cf72f996b68b09ad5a0699` |
| G02RetentionAdminDeferredGuardSql.cs,unchanged A4 | `7121216aed1e33e3d4216fdbd2e7154c28914ecf4764f0d4f781e2a153a3d797` |
| RetentionAdminDeferredGuardSqlTests.cs,unchanged A4 | `9edde7c56cbd6b1e2404cbb114ead89cdccba1b4c7df9d803d34abc6149e9e27` |
| IsolatedPaperTestTargetData.cs,T1-R1 | `510188647b1527557fc2edd384446098cd6c4ebe254fe5a870e14f7e9810921d` |
| IsolatedPaperTestTargetDataTests.cs,one assertion changed | `5df9e8219a4ad56a67af148eca2140ea0f1ed084bbd59a4642f98c0e52970505` |
| IsolatedPaperTestAuthenticationPolicyTests.cs,new14 cases | `691920c1da0100ea8d076fb37c49c784e9be579cab6a96c24d2c0bfa31d5353b` |

The old505-file/616-artifact package is preserved at C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-m06-a4-guards/a4-t1-review-package/. The current source intentionally differs in two unaccepted T1 paths plus one new test; it is not falsely compared against the old505 manifest as though unchanged. All292 other incoming source/test/project/configuration paths, including both A4 files and all nine accepted A1/A2/A3 paths, match exactly.

The four accepted-only commits remain ancestors/current HEAD. A3's actual parent14a5722f, five-path allowlist, Git blobs and raw worktree hashes were independently inspected. A4/original T1 author commands ran on14a5722f before the source-identical accepted-only A3 metadata commit; no postcommit author rerun is invented. Current independent runs occurred on839c9d6c. No reviewer Git mutation or remote check occurred.

## Blocking A4 finding — P2 A4-IR-01

**A forced early constraint firing consumes the new-O obligation before the first transaction actually commits.** Primary location: E:/Development/TradeCore/src/TradeCore.Infrastructure/Persistence/G02/G02RetentionAdminDeferredGuardSql.cs:171–175, supported by156–157 and189–192.

The control-event branch invokes RequireCommitted only for OLD U/NEW T. Both special event triggers are DEFERRABLE INITIALLY DEFERRED. PostgreSQL permits forcing their queued checks before commit with SET CONSTRAINTS; the setting controls constraint triggers as well. This timing premise is documented, not an executed database result. [PostgreSQL18 SET CONSTRAINTS](https://www.postgresql.org/docs/18/sql-set-constraints.html).

Static counterexample, assuming the later authorized narrow U→T/slot10 opening is composed as intended:

1. Begin with a valid original U/Held history, no O, at least one ordinary fact and a matching prior sealed receipt. Perform first U→T and insert canonical O in one operational transaction.
2. Force pending constraints IMMEDIATE while T/O/Held/P holds. Both special obligations pass.
3. Before commit, change T→U while retaining Held and immutable facts. This later control event fails the OLD U/NEW T condition, so it does not call RequireCommitted. FreezeGuards also allows T→U. General Completion accepts O+U/Held and calls the positive predicate only under status2.
4. No new O insertion occurs to queue another first-O check. The transaction can therefore reach its first O commit in U under the proposed predicates.

This violates accepted A0-R1§5.2–5.3: new O must first commit T/Held/P, and same-transaction success followed by invalidation must roll back. O's historical AppliedCommitted interpretation depends on that first-commit distinction. Merely switching constraints back to deferred before the later update does not fix the missing obligation; neither does assuming callers retain the default timing.

Required correction: preserve the first-O obligation across early trigger firing and later state mutations while continuing to allow later transactions to retain an already committed O+U. Add regression coverage for early firing, subsequent invalidation and attempted first commit. A separately authorized PostgreSQL schedule remains required to validate the correction in the real engine; this review executed no SQL. `A4-IR-01-static-branch-trace.json` records exact source identity, branches, preconditions and limitations.

The current unchanged immediate sticky-U and closed-slot10 guards still prevent the prospective first application entirely. This is a defect in the proposed A4 composition, not a claim of an enabled/deployed exploit. Existing13 tests inspect strings/layout and codec offsets; they all pass and none exercises constraint timing or actual commits. Successful text tests cannot close this finding.

## Other A4 assessment and limits

All new A4 source/tests and emitted definitions were read. Bounded null/length checks precede variable offset reads; TAOD Committed target, fixed actor representation, owned original/attempt/start hash and nested TAOB kind/observation/reason/length binding are checked. The extracted payload remains DATA; full pure original result verification/authenticated provenance is still a prerequisite of the future application. A header or represented actor does not establish authentication.

The read-only committed predicate locks account before control, requires Held/status2/charged1/selected namespace, same original and O token, optional exact inserted audit image, matching original receipt/control envelope/key, prior seal and result bytes, and rejects old positive contradictions. It is not the full original financial verifier. The derived general completion preserves the original ordinary and Abort branches, dense ordinary1–8 and optional9/10, up to11facts/737575 Evidence bytes versus10/671830 without O. O+U retains grammar and Held without demanding fresh positive proof; U→T with existing O is blocked, ordinary facts freeze after O, and safety/ordinary/decision identity collisions are checked. The foreign namespace event correction and control-trigger lock-inversion correction are present.

All five definitions use qualified relations/helpers, fixed pg_catalog,pg_temp search_path and PUBLIC revoke. There is no installer, new grant/role/migration, state/fact writer, helper/observer/ACK result or runtime registration. Definer owner/ACL composition, direct paths, transaction scheduling and real locks remain unverified. A4's specific P2 must be corrected before its code acceptance and dependent application composition; it cannot be deferred merely as absent runtime evidence.

## T1-R1 code/DATA assessment

The closed proposed profile/run/localhost55435/database/data-directory and allowed runner/service/operator set remain fixed. Mandatory explicit host/port/database/user/password and canonical system-ID/nonzero database/login OID/version DATA pins are validated; supplied observed DATA must exactly match all pinned fields, including direct role traits, loopback address and durability. Connection input4096/path512/system-ID20 bounds reject before larger parsing/copies. Directory normalization is lexical only, not filesystem/empty-directory/custody verification. Identity records/strings are immutable; no mutable byte buffer or authenticated capability escapes.

The closed caller keyword allowlist rejects caller auth/GSS/options/TLS/certificate/session overrides. Parser exceptions are replaced with a fixed message without a secret-bearing inner exception. Generated unopened settings force nonpool/nonmultiplex/nonambient flags, error-detail/security-info limits, RequireAuth=ScramSHA256, disabled GSS, fixed nonempty startup search_path options, VerifyFull/Postgres negotiation, and dedicated CA/per-login certificate/key paths. The actual Npgsql10.0.4 public setter parses the method list rather than merely storing a comment. [Version-pinned builder source](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/NpgsqlConnectionStringBuilder.cs).

Version-pinned connector inspection confirms the explicit Options and certificate paths precede their environment/default fallbacks, and explicit GSS settings take precedence. No certificate/key or secret-provider artifact was read or generated by this review. [Version-pinned connector source](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/Internal/NpgsqlConnector.cs).

The owner's choice selected TLS DESIGN only. It does not approve files, private-key custody, server HBA/roles, target provisioning or a connection. DATA pins can be fabricated; RequireIdentityDataMatch authenticates nothing. CreateUnopenedConnectionData returns a normal closed NpgsqlConnection, not a protected execution capability or immutable lease of its subsequently mutable settings. Future integration must genuinely collect and verify target/authentication/permission/custody evidence at its authorized boundary. Existing5432 defaults and A3's5432/empty-Options checks remain byte-exact and still reject this55435 component. No completed connected adapter, original receipt authority, permit or application result is introduced. Within these explicit code/DATA limits, no blocking T1-R1 finding was identified.

## Independently executed versus inspected evidence

Exactly four independent commands ran, once per configuration/scope, using structured argument arrays and new result directories:

```text
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c CONFIG --no-restore --disable-build-servers -m:1 -nr:false -p:UseSharedCompilation=false --filter FILTER --logger trx;LogFileName=focused.trx --results-directory NEW_OUTPUT
```

The logger and each filter are single arguments. FILTER is FullyQualifiedName~RetentionAdminDeferredGuardSqlTests for A4, or FullyQualifiedName~IsolatedPaperTestTargetDataTests|FullyQualifiedName~IsolatedPaperTestAuthenticationPolicyTests for T1-R1. Exact arrays/cwd/start/end UTC/native exits/log/TRX,295-source manifests and513-file pre/post drift checks are retained. The affected project graphs compiled successfully; this is not a clean whole-solution build.

| Attribution | Debug | Release |
|---|---|---|
| Independent A4 focused |13passed/0failed/0skipped,exit0|13/0/0,exit0|
| Independent combined T1/T1-R1 focused |73passed/0failed/0skipped,exit0|73/0/0,exit0|
| Inspected AUTHOR final full suite |2334/0/0,exit0|2334/0/0,exit0|
| Inspected historical ID/exact-name/outcome chain |2248→2261(+13)→2320(+59)→2334(+14)|Identical maps|

Both independent focused maps exactly equal the relevant author additions; all2320 prior identities/exact names/outcomes remain preserved plus14, including all2248 plus A4's13 and T1's59. Actual TRX definitions/results, command UTC/native exits, logs/source manifests and verification.json were parsed; summary counts alone were not accepted. Full suites were not independently rerun. Author final commands have zero source drift and295-path manifests; original A4 manifests292 and original T1294 match their frozen source versions.

All author unsuccessful attempts remain: internal-enum compile failure before tests; original auth/GSS counterexample4pass/6fail; initial10/0 green; Options red0/1; empty-Options10/1 and prematurely launched full2330/1. They are separate source revisions, not current failures or hidden reruns. The original T1 duplicate-ID audit is also retained:27 MemberData cases shared one ID in initial passing runs; canonical scalar-argument runs have unique IDs. No application test failed in independent execution.

Both independent A4 configurations emit identical prospective definition bytes. With the author's documented appended LF, raw SHA256 is`61a97454c4882f671494e3419bc80633ff0570d9f3f8986431abb40663b6c10b`, exactly matching the frozen file. No PostgreSQL parser, SQL statement or trigger was executed.

## Preservation, complete diffs and nonblocking P3

All505 incoming paths are independently accounted for:484 exact,17 additive prefixes retaining the complete original byte suffix, one versioned traceability JSON, one generated Markdown successor with the old view snapshotted, and exactly two explicitly unaccepted T1 source/test remediations. Eight paths were added, including the new authentication test. No other source/test/SQL/migration/project/config file changed. All current513 raw files/1126 artifacts and the old505/616 package match their manifests; the prior stop report/eight outputs remain exact.

Independent reconstruction covers all13 tracked,29 untracked,29 incremental and20 accepted-base patch blocks against complete actual/Git/frozen normalized text. Raw byte/EOL preservation is checked separately. **P3 R1-PKG-01:** current complete-untracked-additions.diff concatenates missing-final-newline content and the next header at lines1158,2685,3719. This prevents strict ordinary reconstruction as packaged. Exact raw snapshots/hashes remain intact, making it nonblocking. Do not repair the frozen package; preserve it and create a separately identified machine-applicable supplement only if later needed.

The first reviewer inspection assumed HTML escaping unlike this view's documented pipe/newline escaping. The next strict pass exposed the concatenated header; another pass assumed all named old505 diff paths existed rather than allowing verified new empty images; another omitted the author's appended SQL-file LF. All four failed inspection scripts/records remain. A separately identified v5 follows the actual rules, interprets only the three known header boundaries in memory, reconstructs every full file and exits0. No frozen artifact, product code or test was changed, and no application test repeated to resolve parser assumptions.

All878 original traceability rows remain unchanged. A4's old record and superseded T1 record are preserved in version histories; T1-R1 adds the884th row. All884 Markdown records/19086 fields match current JSON under documented escaping. The32-node graph covers all884 exact requirement/source records and refers only to defined nodes; the22-scenario M01-B audit and graph remain AUTHOR audits, not independent whole-M01/Phase5 acceptance or IO authority. Accepted reports and the historical raw P3 evidence remain preserved.

## Limits, required next action and release

No database connection/query/preflight, SQL execution/install/migration, role/privilege, credential/certificate access, service/binary/financial/scheduler operation, integration/discovery or application startup occurred. Public official documentation/source was read to establish constraint timing and provider configuration semantics; this was not application or database runtime activity. No repository source/test/docs/Git fixes, staging/commit/reset/stash/cleanup/deletion or original evidence rewrite occurred.

Live ADMIN/protected explicit intent, actual prior original commit, installed SQL syntax/security/locks, composed application/observer and direct-path semantics, charge/ACK/restart/concurrency/revocation/durability and Abort owner disposition remain unaccepted. Database suites remain WITHHELD. Full M06/G02/Phase5 remain INCOMPLETE; no G03/Phase6, hold/Cause/work/deadline/attempt/resource release or automatic financial retry follows.

Primary's next action after reacquisition is to record these two separate dispositions additively, preserve the original ownership-stop result and this new A4 P2, then prepare a separately frozen bounded A4 remediation. T1-R1's PASS permits only its later separately bounded code integration; actual target/adapter/credential/certificate/SQL operations still require their exact security/owner approvals. Do not proceed with A4-dependent composed application on this REQUEST CHANGES.

**All independent operations are finished. Sole modifier/validator slot RELEASED to primary01a24d51-3d5c-7d30-b580-00038cfcc1aa, subject to its fresh actual-activity check.** Repository checkpoints were left unchanged during the frozen review. Stop after these bounded reviews, preservation and explicit release.
