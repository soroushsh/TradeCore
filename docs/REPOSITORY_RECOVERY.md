# Repository recovery — controlled SSD source reconstruction

Privacy note for the approved source checkpoint (2026-11-28): user-profile directory spellings in this report and the follow-up/provider remediation reports are represented as %USERPROFILE%. Original frozen recovery reports and their historical SHA-256 evidence remain unchanged. This is a documentation-only privacy redaction, not a change to reconstruction provenance or source content.


2026-11-28. Developer 1. **Source reconstruction and structural integrity checks complete; manual review required. No application validation or new feature acceptance.**

## Permanent repository and recovered history

- Permanent repository: `C:\Projects\TradeCore`; existing branch `main`.
- Verified GitHub baseline / current HEAD: `32f2fb435423c223dd699829d650ee4410a6582e`.
- Baseline tree: `d484d73742c9607d3cd1c4c396451722ce99763a`; parent: `aabd55a11a421488fb2bcc4fa5fa994b3b1594da`.
- Trusted remote: `https://github.com/soroushsh/TradeCore.git`.
- Original unavailable local commit: `2f332a696b150c572ddd5aa395b6dea13dec031b`. It is NOT the current HEAD and has not been fabricated, reconstructed as a commit, or represented as recovered. No new commit was created.
- Full recovered history: **8 commits / 114 trees / 295 blobs**, 417 reachable objects. Before checkout, only the existing `.git` directory was present. Initial and post-restoration `git fsck --full --strict` succeeded; no missing reachable objects. The existing main branch was checked out without force/reset/clean. No new repository, branch, worktree, merge or history rewrite.
- An initial object-type inspection mistakenly supplied SHA-plus-path lines to cat-file, producing invalid-lookup diagnostics. Corrected SHA-only inspection produced the counts above; neither fsck reported missing objects. This does not certify the unavailable HDD or missing commit.

## Failure and recovery chronology

1. Recurring HDD Disk Event 7/CRC errors made original-workspace development unsafe. E: and F: were previously established as the same failing physical disk. No E: or F: access occurred in this task.
2. A healthy C: validation snapshot retained source, provider corrections, later 26-case concurrency additions and historical focused evidence. It does not contain Git history and its declared original baseline was not independently reverified at snapshot creation.
3. Twelve priority files, including the interrupted exact-settlement implementation, were recovered separately on 2026-11-28 with SHA-256 evidence. They are preserved unchanged in the priority source.
4. Authenticated remote recovery established the 32f baseline. Earlier GitHub inspection/targeted fetch did not recover 2f (`not our ref`); remote main alone was not treated as proof of absence. Missing raw commit/tree metadata was not found in the healthy historical records reviewed previously.
5. Current explicit approval permits transparent source reconstruction over the verified baseline. No byte-for-byte equivalence to the unavailable original commit/tree is asserted.

## Frozen sources and fresh verification

- Snapshot: `C:\TradeCore-Stage3A21-Concurrency-Validation`.
- Priority source: `C:\TradeCore-Priority-Source-Recovery-20261128T143306Z-1a61046b`.
- Snapshot manifest SHA-256: `4023D62AE0C777C4EDC960B3761612931C9D96841B4EC36AA8B8EBA9C62AD634`.
- Freshly verified **226 manifest files** outside node_modules/.next/bin/obj/.vs. This classification includes two generated frontend files; **224** are retained source/document/configuration candidates. All 12 priority files and concurrency source/report/TRX also match recorded hashes. Recovery-source files were read only.
- Baseline has **216 files**. None is absent from the manifest. Comparing normalized line endings found **21 snapshot differences**: 19 reviewed restorations plus two generated exclusions. No baseline file was deleted; unchanged baseline files were not blindly recopied. All non-generated snapshot candidates match the final recovered tree by content, subject only to the four documented additive reconciliation edits.
- Restored **25 distinct paths**: 19 reviewed snapshot differences; 12 priority files (8 overlapping those 19); two snapshot-only concurrency additions. All 12 priority files were byte-verified immediately after restoration. Eight remain byte-identical; four project documents were then intentionally reconciled, preserving their complete historical text after the title. Original document bytes remain in the frozen priority source.
- `REPOSITORY_RECOVERY_INVENTORY.json` records every final working-tree file's byte count/SHA-256, the actual Git status, source provenance and before/after hashes. It excludes only `.git` and itself, avoiding a recursive self-hash. The final manifest hash is reported separately at handoff.

## Provenance of the unavailable commit and later work

Historical healthy Codex session evidence: `%USERPROFILE%\.codex\sessions\2026\11\26\rollout-2026-11-26T04-00-41-01a21527-8751-7e33-b026-25991fd84ed9.jsonl`, recorded output at line 11873, timestamp 2026-11-27T15:36:14.499Z. Re-read in this task. It reports `2f332a6 fix(phase5): bound provider text decoding and account null literals`, **15 files / 691 insertions / 26 deletions**. This is historical textual evidence, not the missing Git object.

- **A (11 paths):** reported in that 15-file commit footprint; restored byte-identically from the verified snapshot. No later change is established for these paths in the available records, but original committed blob hashes are unavailable. This supports content recovery, not a cryptographic assertion that these are original 2f blobs.
- **A+B (4 paths):** the other four reported commit paths, with known later uncommitted changes. ProviderOperation includes later atomic Begin and lifecycle corrections; three project documents include subsequent checkpoints and current reconciliation. Do not present their latest bytes as the original committed versions.
- **B (8 paths):** later uncommitted priority work: settlement contracts/planner/tests; Begin/NULL and lifecycle tests; follow-up/P3 reports; developer handoff. Handoff has an additive current recovery entry.
- **C (2 paths):** snapshot-only concurrency test/report, explicitly integrated under this approval. They preserve the 26 extra regression cases and historical 223-pass evidence.
- No additional unexplained non-generated baseline/snapshot content differences were found. Exact original 2f author/committer timestamps, raw message, tree and parent object are not recovered. The earlier 32f checkpoint is the verified reconstruction base; raw parentage of missing 2f is not cryptographically proven. Snapshot provenance cannot prove the absence of additional lost uncommitted files.

### Exact restored-path inventory and final SHA-256

The A plus A+B rows identify all 15 historically reported commit paths. Every row is a current working-tree change against the recovered baseline, not a new commit. SHA-256 reflects final bytes; reconciled-document source hashes are retained below and in the JSON manifest.

| Relative path | Provenance | Recovery source | Final SHA-256 |
|---|---|---|---|
| `docs/DECISIONS.md` | A+B | priority | `8A432A145D66BCB90F4FFB7C4E90B4CBAC6DA0606E0CE2ADB993285C06420359` |
| `docs/DEVELOPER_HANDOFF.md` | B | priority | `212F1ED656261564F3B022AE34852274CE38F2C9BEC01BB68E55D08106B9B584` |
| `docs/PHASE5_STAGE3A21_CONCURRENCY_VALIDATION.md` | C | snapshot | `64390A44BB02F4776071C9993192F9944CE2528FF85D3F8E7420150E65D67F8B` |
| `docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md` | B | priority | `E52300B50A6CCD96FBC30E333D3A32AFC6C5A585320E26171E3002E9D4D273DE` |
| `docs/PHASE5_STAGE3A21_P3_LIFECYCLE_REMEDIATION.md` | B | priority | `52E758CF7F658E601DFCD88BF0C89DB1694CE330CA6AA6D401838D5C73AE7224` |
| `docs/PHASE5_STAGE3A21_PROVIDER_REMEDIATION.md` | A | snapshot | `24937D8B6B5BE6962CAD08EB7A1458615AD2F35B3727972FA2929C0BB3BF1685` |
| `docs/PROJECT_STATUS.md` | A+B | priority | `5084A406AA2B65A000DCA858F63C436A0640B1798FD5B1F6448A7473D6346FAB` |
| `docs/ROADMAP.md` | A+B | priority | `1BD2AD200D23634CE235B0DAD7497F5E29E3502B2097187022CEBF2876705078` |
| `src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementContracts.cs` | B | priority | `8BBE17C928DF0659AC93C0222F0753471006E555EB4AB0ED7237A8EB2C189BB1` |
| `src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementPlanner.cs` | B | priority | `698C000442FA2C97567077FD10A3DDA902802816490DA91104A1544EBBA36021` |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs` | A | snapshot | `53F16D9BDA1E4118088E7D2D2311AA52205356771745D19FEA4BBDB8212738AE` |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs` | A | snapshot | `885E949E0A41289C6AE30D59967FA37FC51D7E1B0D2674092A1CECBBF9E53D88` |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs` | A | snapshot | `638BBAC7CD6DD978BF5FFF75B97AF9C3E6EEE1FA61B694AE7E4CBF0E834BBB77` |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs` | A | snapshot | `F3636469ECD01D1B3C30A7C4A4A40E718ACEC46593EEFBEB1AE6DEDCA0D94285` |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs` | A+B | priority | `C1C8A925AFF91E13CC42109F8FF88A2C4EC16937D726D52A062757FC52B9785E` |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs` | A | snapshot | `05518AFB9F6831BAD89DC597248251691C26E21A7E1466BAAC39AA8122EF7534` |
| `tests/Shared/ExactTextObservationReader.cs` | A | snapshot | `C9AA16E9C040B8369E5450A0EE6A9031C2932CBDAB1820EEB39B12B2BC9F0701` |
| `tests/TradeCore.IntegrationTests/ExactProviderTextNullPostgresTests.cs` | A | snapshot | `C8D812EAF680BFA9D55D1359DF42613FEB646E7C6B78F2588D3A2AD7C225B21F` |
| `tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj` | A | snapshot | `EFBB595C3B75B5D8652E921B7921059E63482B144A3B5BF43902851F92122EE1` |
| `tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs` | B | priority | `DE3EB53FE21D1F19AFFFC4130E19D5E6D412C28BF5F91BB5BF543263B8ABA226` |
| `tests/TradeCore.UnitTests/ExactProviderConcurrencyValidationTests.cs` | C | snapshot | `D52C8C895E55AA100B08E41A663C1ECE46894940D1320B5EF3CADFADB301A221` |
| `tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs` | B | priority | `60A05FEF34D58B47B80E747564040F8DC5453A615CE4560BF4612A971308C806` |
| `tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs` | A | snapshot | `E4AE1A6123B3FAABDB925793F0FAD45DC2AE2DABAB2627DB61F37E717F5968F9` |
| `tests/TradeCore.UnitTests/ExactSettlementTests.cs` | B | priority | `D107D13C4B6C5C0AED313EBACC03CC66DDF9F43B84CFB9992FBD00BF432D266A` |
| `tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj` | A | snapshot | `DF3A39844942AC5AF634698C10114E509CC536EEE573D236D161B7CBE30A535C` |

### All 12 priority incoming hashes

All matched before any documentation reconciliation. No source/test implementation was edited after its byte-exact recovery.

| Relative path | Incoming SHA-256 | Copy verification |
|---|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementContracts.cs` | `8BBE17C928DF0659AC93C0222F0753471006E555EB4AB0ED7237A8EB2C189BB1` | verified |
| `src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementPlanner.cs` | `698C000442FA2C97567077FD10A3DDA902802816490DA91104A1544EBBA36021` | verified |
| `tests/TradeCore.UnitTests/ExactSettlementTests.cs` | `D107D13C4B6C5C0AED313EBACC03CC66DDF9F43B84CFB9992FBD00BF432D266A` | verified |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs` | `C1C8A925AFF91E13CC42109F8FF88A2C4EC16937D726D52A062757FC52B9785E` | verified |
| `tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs` | `DE3EB53FE21D1F19AFFFC4130E19D5E6D412C28BF5F91BB5BF543263B8ABA226` | verified |
| `tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs` | `60A05FEF34D58B47B80E747564040F8DC5453A615CE4560BF4612A971308C806` | verified |
| `docs/DEVELOPER_HANDOFF.md` | `A35B1F7ACAF75A5A6C9298410BFC3341EC40FC837E23D03BBDEDCAC9CB579328` | verified |
| `docs/PROJECT_STATUS.md` | `102C4B88C8AB0218E5E866ECF818CE573A8ED11AC4B88C0AA61A16532B43A63A` | verified |
| `docs/ROADMAP.md` | `91BEF4343AC81A4827601A26445F2697C5AD051BC7DCD3CD41B7E89CB70DF851` | verified |
| `docs/DECISIONS.md` | `BE34B17C589500FD176138F009B769EC3C23707C96909152297E5D0DF1186451` | verified |
| `docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md` | `E52300B50A6CCD96FBC30E333D3A32AFC6C5A585320E26171E3002E9D4D273DE` | verified |
| `docs/PHASE5_STAGE3A21_P3_LIFECYCLE_REMEDIATION.md` | `52E758CF7F658E601DFCD88BF0C89DB1694CE330CA6AA6D401838D5C73AE7224` | verified |

Two additional files are new recovery documentation: `docs/REPOSITORY_RECOVERY.md` and `docs/REPOSITORY_RECOVERY_INVENTORY.json`. Final inventory: **232 working-tree files excluding `.git`; 11 modified tracked paths / 16 untracked paths**, none staged/deleted. The manifest lists all 231 other files and all 27 Git status entries. Existing tracked/untracked recovery status is intentional; no staging or commit.

## Structural, frontend and security checks

- All **11 solution projects** exist and parse as XML. All **18 ProjectReference** targets and **8 explicit Compile Include** targets resolve within the new repository. SDK default source globbing remains enabled; the recovered settlement and concurrency tests need no added project registration. This is static structure verification, not MSBuild execution.
- All original tracked files remain. Source/project changes are limited to the documented recovery set. Corrected RiskCalculator and tests, completed messaging/Phase 4, migrations/model snapshot/SQL, DbMigrator, API configuration and frontend are unchanged from baseline. No financial implementation changes were made beyond restoring pre-existing bytes.
- Frontend package.json, package-lock.json, tsconfig.json, next.config.ts and source remain present. Lockfile SHA-256: `8611656D32635281BC330665DFC903D26CF5FC8D0D6B6B2FC0D0DE7C7BE91223`. Package versions were not changed; no dependencies installed.
- Excluded node_modules, .next, bin, obj, .vs, generated `next-env.d.ts`, `tsconfig.tsbuildinfo`, snapshot manifests, scratch scripts, caches and validation build outputs. The generated Next type declaration referred to absent .next/dev files; regenerate it only in a future approved frontend validation. Existing C: validation evidence stays at its frozen source rather than becoming repository build output.
- No E:/F: absolute-drive reference was found in current src, tests, scripts, frontend, AGENTS.md, solution or root SDK/tool configuration. Historical documents still contain old workspace/evidence/cache paths; current reconciliation entries explicitly supersede them. Never execute historical scripts that access the HDD. Other accounts' environment variables, IDE/Codex saved workspace settings, external package sources and User Secrets were not inspected or rewritten; review them before future builds.
- No `.env`, secrets.json, private-key/certificate or credential-named working-tree file was found. No User Secrets store, credential manager data or machine-specific authentication data was copied. Existing baseline configuration remains unchanged; this is not a comprehensive secret-scanner audit.
- Read-only source review confirms dedicated PaperTradingTest and PaperTradingMigrator keys remain, with User Secrets loaders; no fallback/configuration edits were introduced. API DefaultConnection security remains an existing blocker: do not use a recorded superuser runtime identity. No connection was opened and no current login privilege was tested. Existing HTTPS/cookie/auth configuration and permission freeze remain binding.
- No configured Git worktree override, fsmonitor, hooks override or partial-clone setting was found in the recovered local config. No Git repair or maintenance operation was run.

## Validation evidence: retained versus fresh

| Evidence | Result | Scope and limitation |
|---|---|---|
| Fresh recovery checks | Hashes, reference resolution and Git integrity passed | No application build/test or database correctness claim |
| Frozen concurrency-final.trx | 223 passed / 0 failed / 0 skipped; all 223 result elements read; 26 from new concurrency class | Historical C: Debug execution, not rerun here; test-file SHA matches retained PDB evidence described in concurrency report |
| Earlier corrected combined focused Debug | 197 passed / 0 failed / 0 skipped | Historical reviewed artifact, overlaps the later selection |
| Original Begin / Dispose controls | 50 pass / 7 expected fail; 6 pass / 11 expected fail | Historical mutation controls, not current-tree failures |
| Original-workspace Release unit run | 856 passed / 0 failed / 0 skipped | Retained handoff report; excludes 26 concurrency cases and later settlement work; original HDD artifacts not accessed |
| Interrupted Settlement focused Debug | Recorded 93 passed / 0 failed / 0 skipped, followed by six additional unexecuted cases | Recovery does not validate current final settlement tests; no completion report recovered |
| Fresh build/unit/integration/PostgreSQL/benchmarks | NOT RUN | Explicit recovery restriction; no count inflation or new acceptance |

Concurrency source SHA-256: `D52C8C895E55AA100B08E41A663C1ECE46894940D1320B5EF3CADFADB301A221`.
Concurrency report SHA-256: `64390A44BB02F4776071C9993192F9944CE2528FF85D3F8E7420150E65D67F8B`.
Retained final TRX SHA-256: `4F8560681E22242B9E13DE5B47DAE2A1C59462BFFB0E8092FEAB8F679A697C0D`.
All remain at their unchanged validation-snapshot paths. Historical control/test counts are not additive. No historical verification script was executed.

## Documentation reconciliation and remaining gates

PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md and DEVELOPER_HANDOFF.md now give precedence to the SSD location and sequential single-repository workflow. All earlier history remains. E:-only cache/workspace rules and earlier absence of the concurrency files are historical, not current instructions.

Follow-up F1 atomic Begin / F2 array NULL dispatch / F3 AsyncLocal lifecycle technical patch remains **INDEPENDENTLY ACCEPTED**. Complete Stage 3A.2.1 is **PENDING FULL VALIDATION**. Concurrency execution evidence is retained, not a new independent acceptance decision. Settlement is recovered, **not accepted**. Phase 5 remains incomplete. `docs/PHASE5_EXACT_SETTLEMENT_CONTRACT.md` is absent from both sources and remains missing; do not invent it.

Outstanding: independent reconstruction review; storage-budgeted combined-tree validation; complete provider acceptance; Settlement contract review/completed validation; provider-inclusive capacity and durable reservation recovery; financial ledger/store/transaction/reconciliation implementation and real persisted PostgreSQL acceptance; runtime API credential-security remediation; deferred Phase 2 browser verification. Permission freeze remains; no Stage 3B/4/6, execution or trading approval.

## Storage budget and next authorized gate

Measured free SSD space after reconstruction/document reconciliation and before this small report/manifest: **8988114944 bytes** (approximately 8.371 GiB), above the **5 GiB** floor. No dependency/cache/build-output copying. Final free bytes and repository size are reported in the completion response. Frozen evidence and installed package stores remain untouched. This headroom does not approve future full dependency restoration/build growth.

Stop for manual review. Recommended next task, requiring separate approval: inspect this manifest/provenance, review healthy-C: environment/cache paths and storage budget, then authorize staged dependency restoration and focused Debug unit validation of the combined recovered tree (including settlement and all 26 concurrency cases), followed by separately scoped wider Release/provider review. Keep automatic database tests disabled; PostgreSQL validation, permissions/migrations and later implementation require their own approval. No builds, tests, database operations, installs, commits, pushes, repairs, trading or shutdown occurred during reconstruction.
