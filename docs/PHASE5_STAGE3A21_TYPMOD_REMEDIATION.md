# Stage 3A.2.1 — P2 native text typmod remediation

## Current addendum — fresh native verification passed, 2026-11-28

Subsequent explicit restricted-runner authorization completed mandatory native revalidation using unchanged source/Release binaries. Fresh original P2 test **1/0/0**, new native **18/0/0**, complete core **217/0/0**, older controls **9/0/0**, identity **1/0/0**. **226 unique passing cases**, all 199 historical core names/IDs retained. Direct fresh metadata confirms character(16), 16 characters and 19 UTF8 bytes; the original padding/resource assertions remain unchanged. Prior P2 counterexample now resolves on actual PostgreSQL 18.7. No new P0/P1/P2 demonstrated.

Security preflight passed exact restricted runner/database/schema/read-only/UTF8/privilege checks; EF Core 10.0.15, Npgsql EF+ADO 10.0.4. No application/test/config/dependency changes or solution build/unit rerun. Optional citext catalogs find zero extension/type, so optional test NOT RUN/unqualified; unknown-OID unverified; five ledger cases excluded. Empty-schema older controls are not persistence proof.

See **PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md**, evidence **bin/FinalNativeRevalidation-20261128T191256Z-943e5b28**, for exact fresh results/IDs, SQL/budgets, per-gate space and closure. Original failed evidence and the offline remediation record below are preserved unchanged in their artifact directories; older pending-native text/commands below describe that earlier milestone, not current permission. Native validation gate passed; complete Stage 3A.2.1 independent acceptance still PENDING, Phase 5 incomplete. Next requires manually approved independent final review, not Stage 3B/4/execution/trading.


2026-11-28. **Implemented and offline-validated; fresh PostgreSQL execution and independent acceptance PENDING.** Complete Stage 3A.2.1 is not accepted; Phase 5 remains incomplete. This assignment opened no PostgreSQL connection.

## Checkpoint and scope

Verified C:\Projects\TradeCore, main, HEAD `e4a52f8c3658d695412f7fb11c3c91764a51df6e`; five incoming modified tracked and seven untracked paths, no active build/test processes. All **242** incoming file hashes matched the previous PG source manifest. No remote authentication, Git mutation/commit/push, E:/F: access, secret inspection or dependency change. Both developers remain sequential.

Only production change: `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs:48,64-87`. Two new test files and seven documentation paths complete this task. The original native padding test and every other pre-existing test/helper remain byte-for-byte unchanged from entry. RiskCalculator, MessageBuilder, capacity/settlement, operation lifecycle and project/configuration files are unchanged.

## Original counterexample and evidence

Retain **bin/ProviderReadOnly-20261128T183358Z-e215a82a** unchanged. Its actual historical results: identity 1/0/0; existing core 142/0/0; new core 56/1/0; combined unique core 198/1/0, including ten passing lifecycle and 21 additional numeric/accounting cases. These are not fresh execution results for the fix.

Original fixed/parameterized SELECT: `SELECT @v::pg_catalog.bpchar(16)`, v = `éیک`. Npgsql 10.0.4 / PostgreSQL 18.7 returned `character(16)`, System.String, 19 wire bytes, 16 Unicode characters (three letters plus 13 spaces). Bounded varchar returned `character varying(16)`, six wire bytes, three letters. The bare-name guard rejected the former at Encoding.cs:48-49 before length/payload access. The padding fixture is correct. No precision loss or arithmetic defect was demonstrated.

Before changing production, added two offline controls using those observed metadata names. Full Debug control build succeeded, zero warnings/errors; both controls failed with the original NotSupportedException. `results/control.trx`, original source copies and two original DLL/PDB pairs preserve that result. The same two cases pass after the fix; assertions were not weakened. The original PostgreSQL test at `ExactProviderNativeTextAcceptanceTests.cs:97-105` is untouched and **has not been rerun**.

## Metadata contract and selected correction

Evaluated stable native metadata: Npgsql offers provider-specific PostgresType metadata, but this boundary accepts DbDataReader decorations, including observation wrappers, with no provider-specific identity interface. Requiring or unwrapping a concrete native reader would enlarge the interface/trust change. Resolving domains to representational types would also broaden acceptance. Selected the smaller strict textual recognizer; this remains a display-metadata allowlist, not OID authentication or permission to introduce domains/extensions.

Evidence sources:

- [Pinned Npgsql 10.0.4 PostgresBaseType](https://github.com/npgsql/npgsql/blob/v10.0.4/src/Npgsql/PostgresTypes/PostgresBaseType.cs): canonical character/varying facets; fixed character length one displays as bare character. Five new tests invoke the **installed assembly's** metadata formatter offline and confirm those forms, including the varchar maximum. No server is consulted.
- [PostgreSQL 18 character typmod validation](https://github.com/postgres/postgres/blob/REL_18_STABLE/src/backend/utils/adt/varchar.c) and [MaxAttrSize](https://github.com/postgres/postgres/blob/REL_18_STABLE/src/include/access/htup_details.h): positive length, maximum 10 × 1024 × 1024 = **10,485,760**; size is characters, not UTF-8 bytes. This is a server-derived metadata bound, not a financial precision or application payload limit.

Exact accepted grammar (ordinal/case-sensitive):

```text
bare := text | character varying | character | varchar | bpchar | name | citext | unknown
qualified := character(n) | character varying(n)
n := canonical ASCII positive integer, 1 <= n <= 10485760
```

No leading zeros, sign, whitespace, exponent, decimal/comma, Unicode digits, nested/trailing syntax or schema qualification. Maximum entire name length **27 UTF-16 units**, maximum modifier eight digits. Check total length first; fixed prefix selection is followed by full suffix/digit/range validation. The eight-digit accumulator cannot exceed 99,999,999, safely below Int32 maximum. No regex, substring allocation, general numeric parsing or arbitrary stripping. `character(1)` is accepted by the grammar, though the pinned driver emits bare `character` for that facet.

Bare aliases retain their previous support. `varchar(n)` and `bpchar(n)` are rejected: the pinned driver emits canonical character names rather than these alias facets. Also reject text/name/citext/unknown/numeric facets, arrays, quoted/schema-qualified/domain-like names and oversized forms. No new OID/extension capability is claimed. Optional citext remains unqualified/unexecuted, and native unknown-OID delivery remains unverified.

## Resource and encoding invariants

ReadText still requires the pinned operation, then prepays FixedCost **before metadata access or parsing**. The constant-bounded scan fits the existing 512-unit metadata allowance; the resource model/cost schedule is unchanged. Tests with exhausted estimated-allocation/work/allocation-step budgets reject before any type lookup, including an already-created million-character metadata input. Those synthetic strings are test-owned input, not alleged zero-cost driver allocations.

GetBytes(null) still supplies actual wire length. The declared n is never used to allocate, truncate, pad, decode or estimate payload length. The complete input/buffer/decode cost is atomically reserved before stream acquisition; failed codec reservation publishes only the successful metadata charge. Strict UTF-8, exact stream length validation and caller-owned lifetimes remain unchanged. Parser and metadata costs are logical estimates, not a new measured physical heap guarantee; initial Npgsql metadata/network buffering remains driver-owned.

For the 19-byte padded control, complete incremental ResourceRequirements are: operations +2; estimated allocation +133,312; work +133,312; input +19; state/intermediate/GCD/output unchanged, with fixture factors two. For six bytes, allocation/work increment +132,480 and input +6. Tests compare the full record, not just InputBytes. One-byte-short quota and exhausted codec budgets open/read no payload. Invalid UTF-8 consumes its prepaid cost before failing; no refund. No Begin/Dispose, NULL, array, JSON, numeric, rational, division, settlement or reservation code changes.

## Fresh offline coverage and execution

Evidence: **C:\Projects\TradeCore\bin\TypmodRemediation-20261128T185115Z-bcc7dfa4**. All builds/test outputs remain on C:. No restores, package changes, PostgreSQL/integration execution, browser/frontend tests or real User Secrets loads. Child processes use fresh empty APPDATA/User Secrets fallback directories for the existing configuration-provider metadata unit test; those overrides are not persistent and must not be used for future PG validation.

New `tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs`:

| Method / source line | Cases | Evidence |
|---|---:|---|
| ObservedNativeMetadataUsesPrepaidWireBoundary:16 | 2 | Original 16-character/19-byte and varchar controls; complete cost/reader counters |
| AllowedGrammarPreservesPayloadAndFullAccounting:40 | 32 | Eight old bare names, both canonical families, minimum/near-maximum/maximum, empty/UTF8 |
| InvalidGrammarStopsBeforeLengthAndPayload:58 | 54 | Malformed, numeric, nested, trailing, alias, array, domain/schema, Unicode and above-max rejection |
| ExcessivelyLongMetadataHasConstantBoundedRejection:70 | 2 | Million-digit suffix, no wire-length/payload access |
| RemainingWireBytesNotCharacterCountDetermineAdmission:75 | 6 | Both families, exact / one-short / one-spare wire quota |
| ExhaustedMetadataBudgetRejectsBeforeEvenTypeLookup:88 | 3 | Allocation/work/steps prepayment before lookup |
| CodecReservationFailurePublishesOnlyMetadataCost:102 | 3 | Same three dimensions, no partial codec charge or stream |
| MalformedUtf8StillRejectsAfterCompletePrepayment:116 | 2 | Strict decode preserved for both families |
| PinnedNpgsqlMetadataFormatsCanonicalNamesOffline:130 | 5 | Installed native metadata formatter, no connection |
| **Total new offline** | **109** | All pass |

New `tests/TradeCore.IntegrationTests/ExactProviderTypmodPostgresTests.cs`, **18 compiled/discovered, NOT EXECUTED**: values/NULL/padding/Unicode supplementary scalars eight (line 22); exact/short/spare native wire boundaries six (line 44); small-payload native modifier edges four (line 62). Fixed char padding counts Unicode scalars, avoiding the UTF-16 PadRight trap for emoji. Maximum varchar metadata uses a tiny value; no giant fixed-char payload is needed. Synthetic unit payloads exercise recognition, not server enforcement of character widths. All native SQL is fixed or chosen by a closed switch, values parameterized, no table/write/admin function; Open delegates exclusively to the existing verified restricted-runner guard.

| Actual selection | Discovered at that revision | Passed | Failed | Skipped | Excluded |
|---|---:|---:|---:|---:|---:|
| Pre-fix controls | 1,121 | 0 | **2 expected** | 0 | 1,119 |
| Post-fix new typmod Debug | 1,228 | **109** | 0 | 0 | 1,119 |
| Complete provider unit selection Debug | 1,228 | **530** | 0 | 0 | 698 |
| Complete units Debug | 1,228 | **1,228** | 0 | 0 | 0 |
| Complete units Release | 1,228 | **1,228** | 0 | 0 | 0 |

All three solution invocations (pre-fix Debug control, final Debug, final Release), 11 projects each: **zero warnings/errors**, including compilation of all integration tests. Control catalog count derives from its 1,119 unchanged existing cases plus two controls; final CLI discovery independently enumerated **1,228 units / 257 integration cases**. Every prior **1,119 name AND test ID** is retained; final Debug/Release catalogs agree. Selections/configurations overlap and must not be summed.

Fresh PostgreSQL tests **zero**, not skipped results. All 257 integration cases are unexecuted in this assignment. Future core: old 142 + previous new 57 + typmod 18 = **217 unique cases** (new acceptance selection 75). Nine older controls, optional citext one, 25 noncore offline/config/SQLite cases and five installed-ledger cases account for the remaining 40. Ledger exclusions are preserved, no new skip/qualification claimed.

`validation-summary.json`, five TRXs, logs, identities/discovery, source manifests and immutable artifacts preserve attribution. **22 final DLL/PDB pairs** pass CodeView GUID/stamp/age linkage; **380 physical PDB source-document hashes** match, **six virtual generated documents** explicitly lack physical file verification. Original two control pairs/source copies remain separately retained. Prior PG/offline evidence manifests are independently checked without rewriting them. No full durability, persisted entity round trip or provider-inclusive financial capacity certificate is established by this task.

## Storage review

Evidence-entry free **6,448,185,344 bytes** (about 6.01 GiB, see entry.json); >=5 GiB floor plus **200 MiB** estimated incremental allowance checked before each invocation, actual before/after bytes saved. The allowance covers small rebuilt assemblies, TRXs/logs and copied own-project symbols using existing dependencies; no restore/download.

Read-only targeted review: historical root bin evidence only about 38 MiB before this task; Temp about 843 MiB, Package Cache about 1.12 GiB, .codex about 953 MiB (about 240 MiB recently written), small npm cache. System metadata shows a ~2.38 GiB pagefile and ~6.35 GiB hibernation file, timestamps newer than the previous offline checkpoint. There is **no prior size baseline** for those system files, so they are candidates, not proof of the approximately 2 GiB historical free-space reduction. Targeted scans do not attribute the whole volume or prove storage health. No deletion, cache cleanup, system setting change or E:/F: access. See storage-investigation.json and system-file-metadata.json; final bytes/closure in the manifest. Installed packages, old evidence and frozen recovery sources preserved.

## Exact future PostgreSQL revalidation — NOT executed / separate approval required

Use a fresh normal PowerShell process, normal existing runner User Secrets resolution (never list/export secrets), sequential gates, unchanged identity/read-only guard. Review current source/artifact hashes and require >=5 GiB + output allowance before each call. Never use the migrator/default key, repair grants, enable ledger cases or run integration unfiltered. This code block is a proposal, not current authorization.

```powershell
Set-Location -LiteralPath 'C:\Projects\TradeCore'
if ((Get-PSDrive C).Free -lt 5GB+200MB) { throw 'Storage floor plus output allowance' }
$pg='tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj'
$pgOut=Join-Path (Get-Location) ('bin\ProviderTypmodNative-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')+'-'+[Guid]::NewGuid().ToString('N'))
if(Test-Path -LiteralPath $pgOut){throw 'Never overwrite evidence'}
$null=New-Item -ItemType Directory -Path $pgOut
function Run-PG($filter,$name,$expected) {
    if((Get-PSDrive C).Free -lt 5GB+200MB){throw 'Storage allowance'}
    $trx=Join-Path $pgOut ($name+'.trx')
    if(Test-Path -LiteralPath $trx){throw 'Never overwrite a selection'}
    dotnet test $pg -c Release --no-build --no-restore --filter $filter --results-directory $pgOut --logger "trx;LogFileName=$name.trx" *> (Join-Path $pgOut ($name+'.log'))
    if($LASTEXITCODE){throw "Stop: $name failed"}
    [xml]$t=Get-Content -LiteralPath $trx
    $r=@($t.TestRun.Results.UnitTestResult)
    if($r.Count -ne $expected -or @($r|Where-Object outcome -ne Passed).Count){throw 'Unexpected count or non-pass'}
}
# 1. Restricted-runner identity/security preflight (1).
Run-PG 'FullyQualifiedName=TradeCore.IntegrationTests.PaperTestIdentityTests.DedicatedRunnerPassesReadOnlyIdentityVerification' 'identity' 1
# 2. Independently retained guarded security metadata SELECT (no financial operations).
$prior='C:\Projects\TradeCore\bin\ProviderReadOnly-20261128T183358Z-e215a82a'
# Verify the immutable helper and SQL against its artifact-hashes.json before reuse.
$manifest=Get-Content (Join-Path $prior 'artifact-hashes.json') -Raw|ConvertFrom-Json
foreach($name in @('MetadataProbe.dll','security-preflight.sql')) {
    $row=@($manifest|Where-Object Path -eq $name)
    if($row.Count -ne 1 -or (Get-FileHash -LiteralPath (Join-Path $prior $name) -Algorithm SHA256).Hash -ne $row[0].SHA256){throw 'Helper hash mismatch'}
}
Copy-Item -LiteralPath (Join-Path $prior 'security-preflight.sql') -Destination $pgOut
$runtime='C:\Projects\TradeCore\tests\TradeCore.IntegrationTests\bin\Release\net10.0'
dotnet exec --runtimeconfig (Join-Path $runtime 'TradeCore.IntegrationTests.runtimeconfig.json') --depsfile (Join-Path $runtime 'TradeCore.IntegrationTests.deps.json') (Join-Path $prior 'MetadataProbe.dll') $pgOut *> (Join-Path $pgOut 'security-preflight.log')
if($LASTEXITCODE){throw 'Security metadata preflight failed'}
if(-not (Get-Content (Join-Path $pgOut 'security-preflight.json') -Raw|ConvertFrom-Json).AllRequiredChecksPassed){throw 'Security mismatch'}
# 3. Original failing regression, unchanged (1); then new native typmod cases (18).
Run-PG 'FullyQualifiedName=TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.FixedCharacterPaddingIsServerSemanticsNotProviderTruncation' 'original-padding' 1
Run-PG 'FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests' 'typmod-native-18' 18
$old='FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests'
$new='FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests'
Run-PG $old 'existing-142' 142
Run-PG $new 'new-75' 75
# Optional redundant core rerun if authorized; otherwise form/check the unique union of the two TRXs.
# Run-PG ($old+'|'+$new) 'combined-217' 217
# Only after all preceding gates pass: nine older controls, including the already executed identity.
Run-PG 'FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests|FullyQualifiedName=TradeCore.IntegrationTests.PaperTestIdentityTests.DedicatedRunnerPassesReadOnlyIdentityVerification|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.PostgreSql|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.InstalledTestNumericColumns' 'older-9' 9
# Separate opt-in; this test first requires an already installed, catalog-qualified public.citext.
# Missing qualification is a blocker, never permission to install it or a passed/skipped result.
# Run-PG 'FullyQualifiedName=TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport' 'optional-citext' 1
```

Selection exclusions relative to 257 discovered cases: preflight/original/optional each 256; new typmod 239; existing 115; new 75 excludes 182; unique core excludes 40; older nine excludes 248. Repeated original/typmod/preflight/core executions overlap; core plus older controls is **226 unique**, optional adds one only if qualified and executed. Five `PostgresPaperLedgerPrivilegeTests` cases stay excluded; some issue negative DML or invoke administrative functions through SELECT and are forbidden here.

## Remaining gates and final inventory

Fresh restricted native execution must validate this fix; then independent review must assess the new parser/tests and retained/fresh evidence. No self-acceptance or claim of complete Stage 3A.2.1/Phase 5. Browser verification DEFERRED, unsafe historical API runtime identity, permission freeze/missing ledger owner, provider-inclusive physical/capacity calibration, authenticated durable reservations, ledger/store/atomic rollback/reconciliation, independent backup and execution integration remain gated. No Stage 3B/4/6 or trading authorization.

Modified tracked **6**: docs/DECISIONS.md; docs/DEVELOPER_HANDOFF.md; docs/PROJECT_STATUS.md; docs/ROADMAP.md; src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs; tests/Shared/ExactTextObservationReader.cs (**incoming only, not changed by this task**).

Untracked **10**: docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md; docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md; docs/PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md; tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs; tests/TradeCore.IntegrationTests/ExactProviderAdditionalAcceptanceTests.cs; tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs; tests/TradeCore.IntegrationTests/ExactProviderReaderLifecycleAcceptanceTests.cs; tests/TradeCore.IntegrationTests/ExactProviderTypmodPostgresTests.cs; tests/TradeCore.UnitTests/ExactProviderAllowlistAcceptanceTests.cs; tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs.

Ignored evidence files are inventoried separately, not presented as tracked source. All task subprocesses must finish before handoff; final closure/status/hash evidence records that check. No shutdown. Stop for manual approval of restricted native validation and independent review.
