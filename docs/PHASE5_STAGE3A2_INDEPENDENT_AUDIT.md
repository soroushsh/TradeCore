# Phase 5 Stage 3A.2 independent provider safety acceptance audit

2026-11-27, Asia/Dubai. **Recommendation: REQUEST CHANGES.** The original F1–F4 counterexamples remain corrected on the tested paths. A further **P2** preflight-ordering defect in text materialization prevents acceptance of complete provider resource accounting. One **P3** inherited literal-overload gap also remains. No application or repository test code was changed. Phase 5 is incomplete; stop for manual approval.

## Scope and method

Reviewed the required Stage 3A/3A.1/3A.2 reports, Stage 2.1 final independent audit, capacity/exact-arithmetic reports, financial precision matrix, status, roadmap and decisions against current source. Inspected public/inherited mappings, converters, readers, SQL translation, codec/parser implementations, regression cases, installed dependencies and tracked **and untracked** files. HEAD is `aabd55a` plus the existing uncommitted remediation; it was neither reset nor committed.

Captured SHA-256 hashes of tracked/untracked files before inspection. **Zero baseline files changed during builds, tests and probes**, before writing these four audit documentation deliverables. Independent C# probes live outside the repository; they link the existing fixture/verified connection as the system under test. Expected arithmetic uses System.Numerics.BigInteger, separately constructed base-10000 wire vectors, and independently calculated byte/resource formulas. No remediation-report count is used as the correctness oracle.

## Findings by severity

| Finding | Outcome | Independently observed evidence |
|---|---|---|
| F1, integer division | Original P1 resolved in tested scope | Actual `pg_catalog.div` agrees with the CLR oracle for signs, exact/zero/large cases, predicates and CASE. Original rounded NUMERIC division retained as a control. |
| F2, canonical rational pair | Original P2 resolved in tested scope | Constructor validates complete pairs; invalid direct/DTO/anonymous results reject. Existing six-shape tests also pass. |
| F3, numeric arrays | Original P2 counterexamples resolved | Explicit count policy, bounded snapshots/converters/comparers, guarded native parameters, count/header-first coefficient decoding; original outbound/inbound bypasses reject under unchanged tight quotas. |
| F4, literal/JSON codecs | Original large/noncanonical/culture counterexamples resolved; residual P3 below | Bounded non-null literals and explicit canonical JSON; default/cloned mapping JSON helpers unavailable. |
| **F5: text length discovery executes before resource preflight** | **P2, blocking** | Two million characters decoded/scanned before an input-limit rejection, with zero scan work/input charged. Missing-scope/exhausted-work controls still scan. Ordinary EF string SELECT reaches this path. |
| **F6: inherited embedded NULL literal escapes guards** | **P3** | Public embedded-provider literal method returns `NULL` with no active scope or zero remaining output quota. No numeric loss or expensive allocation was observed. |

No P1 numeric-correctness failure was found. Passing suites do not resolve F5 or satisfy the no-public-bypass acceptance condition.

### F5 — P2: text materialization scans before checking its arena

Source: [ExactProviderDataReader.cs:71](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:71), particularly **line 74**, which calls `inner.GetChars(ordinal, 0, null, 0, 0)` before Require at line 75, input checks at line 76 and the first text reservation at line 78. Ordinary EF string materialization invokes this GetString override directly.

`GetChars` with a null destination is **not a constant-time length metadata lookup** in the installed driver. [NpgsqlDataReader.GetChars](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/NpgsqlDataReader.cs) invokes its text converter. [GetCharsTextConverter](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/Internal/Converters/Primitive/TextConverters.cs) consumes the entire text using a 512-character stack buffer to discover its length. This is preventable, application-initiated decoding work, separate from previously disclosed socket/row receipt buffering.

Independent reproduction:

1. Open the existing restricted, identity-verified, read-only test connection/transaction. Policy: 1,024 component bits, InputBytes=2,000, EstimatedBytes=8,000,000; other limits remain explicit synthetic test settings.
2. Execute `SELECT repeat('9', @count)` with count=2,000,000. Advance the real Npgsql reader before the measured boundary, separating initial row receipt from the investigated call.
3. Invoke the actual ExactProviderDataReader.GetString around that reader. A thin observational delegating reader counts calls to the **real** Npgsql GetChars; it does not supply text or fabricate the expected result. Reflection only constructs the internal wrapper, as the repository's existing decode-trap tests do.
4. Observe **one GetChars call, 2,000,000 characters scanned, then CapacityExceededException; work delta=0 and input delta=0** at this boundary. Prepared data/row receipt are excluded from its allocation interval.
5. With no active scope, a 1,000-character field is scanned before InvalidOperationException. With the logical work allowance already fully consumed, the same field is scanned before CapacityExceededException. These are deterministic call/count observations, not sleep-dependent timing assertions.
6. Independently execute the normal EF path:

```csharp
await db.Database.SqlQueryRaw<string>(
    "SELECT repeat('9',2000000) AS \"Value\"").SingleAsync();
```

It also rejects only after reaching this text path. Whole EF usage is **5 operations / 429,312 modeled bytes / 429,312 work / 84 input bytes**; the two-million-character scan is absent. The wrapper measurement observed **4,352 current-thread allocated bytes / approximately 1,665 microseconds** in the final run. This is a single diagnostic sample, not a physical-memory, latency or statistical guarantee. The bug is unreserved decoding work, not a claim that the scan allocated two million characters.

**Impact:** server-returned text, including exact NUMERIC-to-text verification projections, can trigger work unrelated to the remaining configured quota before rejection. The result does not escape as a valid financial value, but the resource boundary is violated. This path pre-existed the latest changes; this audit newly identifies it rather than claiming Stage 3A.2 introduced it.

**Required after separate approval:** require the pinned scope before any decode; obtain bounded wire-length metadata without decoding or use a prepaid bounded stream/chunk strategy; reject oversized fields before GetChars/GetString; include actual encoding and temporary work in the shared meter. Keep provider-owned initial receipt limits distinct. Add decoder-call traps for missing/disposed/mismatched scopes, exhausted work, oversized ASCII/multibyte text and cumulative byte boundaries, plus real read-only EF text tests. Merely moving Require earlier does not fix the unmetered scan.

### F6 — P3: embedded NULL literal overload remains unguarded

[ExactTypeMappingSource.cs:50](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:50) overrides GenerateProviderValueSqlLiteral, including its four-byte NULL charge at line 62, but does not override the inherited embedded literal methods. [NpgsqlTypeMapping.GenerateEmbeddedProviderValueSqlLiteral](https://raw.githubusercontent.com/npgsql/efcore.pg/v10.0.4/src/EFCore.PG/Storage/Internal/Mapping/NpgsqlTypeMapping.cs) returns its NULL constant directly, without dispatching to that override.

The actual Money model mapping is an NpgsqlTypeMapping. Independently exhausting OutputBytes, then invoking:

```csharp
((NpgsqlTypeMapping)moneyMapping)
    .GenerateEmbeddedProviderValueSqlLiteral(null);
```

returns `NULL`; output usage stays unchanged. Retaining that same mapping after scope disposal also returns `NULL`. The model-value embedded method has the same null branch after EF's normal null converter bypass. Non-null embedded literals do reach bounded formatting and reject the original large coefficient.

This is a fixed interned string, with **no demonstrated expensive allocation, malformed numeric value or financial execution impact**, hence P3. It nevertheless contradicts complete literal scope/output accounting and the audit's no-alternate-public-path condition. After approval, guard or explicitly reject both embedded overloads, including null, and test no-scope plus 3/4/5-byte remaining-output boundaries. Do not re-enable the unsafe JSON helpers.

## Independent F1 and F2 verification

[ExactSqlVisitorFactory.cs:23](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactSqlVisitorFactory.cs:23) replaces BigInteger `/` with schema-qualified integer quotient; static Divide follows at line 36. Generated SQL from the independent probe:

```sql
SELECT pg_catalog.div(t."Coefficient", @b)
FROM (
    SELECT 1::integer AS "Id", 1::numeric AS "Price",
      1::numeric AS "Quantity", 1::numeric AS "Money",
      @c::numeric AS "Coefficient", NULL::numeric AS "OptionalPrice",
      @n::numeric AS "Ratio_Numerator", @d::numeric AS "Ratio_Denominator"
) AS t
```

**42 independent vectors**, each executed as a quotient, predicate and CASE: 20 small signed/exact/zero combinations, 20 sign combinations near integer boundaries at 97/511/2,049/8,193/65,536 bits, and the original positive/negative `(10^40-1)/10^40`. All match BigInteger truncation toward zero. Actual scalar parameters are **System.Numerics.BigInteger / NpgsqlDbType.Numeric**. The original SQL NUMERIC division control still returns `1.00000000000000000000`; `div` and CLR return zero. Actual zero-divisor execution becomes DivideByZeroException. Existing 44 SQL vector cases, static/inline cases and zero-divisor regressions pass independently in the full suite. No rounded quotient followed by truncation, mathematical-floor substitution or CLR floating/decimal intermediate was found.

[ExactFinancialMappings.cs:73](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:73) is the sole private whole-pair constructor; it validates through the current pinned policy before publication. Public From/ToRational preserve this boundary/profile identity. Independently checked canonical 0/1, -1/3 and a 2,002-bit signed-domain pair through direct, DTO and anonymous projections; 2/4, 0/2, 1/0 and 1/-3 reject in all three shapes. Existing tests additionally cover full-owner/tracking/no-tracking, NULL/fraction/special values and cap asymmetry. No constructed noncanonical pair escaped.

Two audit-harness corrections are retained as diagnostic evidence, not product failures: one initial divisor was 65,537 bits and correctly rejected; one DTO oracle reused tracked Id=1 across different synthetic rows and observed EF's normal identity-map reuse. Fresh/no-tracking projections return current values. A canonical object is not a freshness guarantee for a reused tracked entity; future concurrent store logic must use its separately approved refresh/locking strategy. No application assertions were weakened.

## Arrays, codecs and shared accounting

Reviewed [ExactNumericArrays.cs:31](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericArrays.cs:31), [ReadBinary:51](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericArrays.cs:51), [mapping/converter/comparer boundary:31](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:31), interceptor and typed reader.

- Count caps are explicit and scope/model-cache matched; the one-argument policy disables array conversions. Only native one-dimensional BigInteger/nullable arrays and Lists are supported. Unknown/lazy enumerables reject before GetEnumerator; nested/multidimensional/nonstandard-bound results reject. List copies call concrete List APIs, not an arbitrary enumerable.
- Snapshot reserves count/copy/framing before allocation, then checks/pays each coefficient/native encoding; native/raw EF array parameters cannot bypass it. Mutable input cannot alter an already captured parameter snapshot. Concurrent caller mutation is not a promised atomic snapshot of external mutable data.
- Binary results inspect rank/OID/count before result allocation; payload metadata/byte costs before coefficient work; each bounded base-10000 prefix/final value is validated. No whole-array native BigInteger decode precedes count checks. Null/empty/signed/scaled-integral values preserve value; fractional/special/malformed values reject without returning partial results.
- Independently reproduced the **original 8 MB / 2,000 input-byte** outbound Contains rejection: **541,952 modeled bytes / 24 input bytes** consumed before failure. Original incoming 6,000-digit array under a 16,384-bit policy rejects: **443,968 modeled bytes / 121 input bytes**; in that tight profile its byte gate wins first. Separate repository PostgreSQL tests with adequate byte allowance exercise the bit-header gate itself.
- Independently decoded **100 seeded synthetic wire vectors** with a separately written DivRem base-10000 builder; tested ten malformed count/bit/rank/bound/OID/truncation/trailing/sign/digit/fraction mutations. Additional actual PostgreSQL array parameters/results cover counts 0/1/7, signs, nullable scaled-zero/integral arrays and normal Contains. Actual array parameter CLR type is **BigInteger[]**, NpgsqlDbType **Array | Numeric** (integer value -2147483635), and returned elements compare as BigInteger.
- An independent formula for direct Snapshot([1]) is **140,616 modeled bytes / 42 input bytes / 4 operations** at factors 2. Separate -1/exact/+1 remaining-byte checks agree. **100 parallel snapshots** in one shared scope charge exactly **14,061,600 modeled bytes / 4,200 input bytes / 400 operations**, without resets or lost increments. Existing aggregate, count/bit boundaries and converter/comparer tests pass.

Actual Contains SQL:

```sql
SELECT t."Coefficient" = ANY (@values)
   AND t."Coefficient" = ANY (@values) IS NOT NULL
FROM (
    SELECT 1::integer AS "Id", 1::numeric AS "Price",
      1::numeric AS "Quantity", 1::numeric AS "Money",
      @c::numeric AS "Coefficient", NULL::numeric AS "OptionalPrice",
      @n::numeric AS "Ratio_Numerator", @d::numeric AS "Ratio_Denominator"
) AS t
```

[ExactProviderJson.cs:20](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderJson.cs:20) preserves Stage 1's ASCII integer-string and ordered numerator/denominator string-pair contract. [Input encoding:11](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs:11) uses strict UTF-8 count before encoded-buffer allocation; [token preflight:86](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderJson.cs:86) bounds digits before GetString. The independent probe checks scalar/ratio full-document quotas and multibyte input at -1/exact/+1, non-null direct/provider/embedded literals at the same boundaries, malformed surrogates/escaped/localized/ambiguous components, and en-US/fa-IR exact signed round trips. Two hundred additional seeded wide MoneyUnits round trips pass.

The original 19,729-digit literal and 19,731-character JSON cases reject under the same tight quotas before formatting/parsing. JSON getters are null on actual scalar/array/element mappings and clones, including attempts to inject native JSON metadata through Clone/WithComposedConverter. EF's nonvirtual JSON helpers therefore have no advertised reader/writer to invoke on these supported mappings. Explicit JSON arrays and unsupported shapes fail. Deliberately obtaining a separate ordinary Npgsql mapper or Stage 1 codec is outside this opt-in provider, not an implicitly protected global serializer. No default API or Phase 4 codec changed.

Shared accounting requires the immutable profile hash and explicit array policy; budget charges are cumulative and locked. Failed operations throw and retain already consumed logical resources; no failed partial array/pair is published as success. No financial close reservation or durable receipt is consumed by this isolated provider. Provider format/resource model v3 is not a silently upgraded Stage 2 certificate. F5/F6 limit the complete-boundary claim.

## Actual build, tests and dependencies

| Fresh Release audit run | Passed | Failed | Skipped | Excluded |
|---|---:|---:|---:|---:|
| Full solution build | **0 warnings / 0 errors** | 0 | — | — |
| Full unit suite | **660** | **0** | **0** | **0** |
| Full permitted integration suite | **163** | **0** | **5** | **0** |
| Real PostgreSQL SELECT cases, subset | **138** | **0** | — | **0** |
| Offline/SQLite integration, subset | **25** | **0** | — | — |

Counts are xUnit cases, not independent statistical samples or extra assertions. All **660/163 previous passing names** remain present/passing. The **55 new unit / 21 new PostgreSQL** cases cover substantive supported-shape, encoding, boundary and negative branches; many share fixtures and are not independent proofs. Missing text-decoder trap coverage and embedded-null overload coverage explain the new findings. No repository test was edited. The independent probe completes **585 checks**, including deliberate assertions reproducing F5/F6; those are not additional xUnit passes or acceptance of the defects.

The 138 PostgreSQL cases are **30 original transport + 78 prior remediation + 21 array/codec + 9 older read-only cases**. The nine are two catalog/session cases, one identity case, four legacy numeric-cast cases, one decimal-read boundary and one installed-column inventory. Zero filter exclusions. An empty-schema inventory is not proof of installed ledger constraints. Legacy decimal compatibility tests are separate from the exact provider and do not introduce a decimal intermediate into it.

Actual stack: **SDK 10.0.404 / executing CLR 10.0.15 / EF 10.0.15 / Npgsql EF and ADO 10.0.4 / PostgreSQL 18.7**. Checked project/resolved dependencies and loaded/server versions; no package changes. Supported exact mappings retain unconstrained NUMERIC with integral BigInteger carriers and semantic scales **28/28/112**. Native metadata may describe DbType.Decimal/default CLR Decimal; inspected authoritative parameters/results remain BigInteger. No decimal/float/double calculation or materialization fallback was found on the supported exact paths.

All **14 existing Release benchmark cases** execute in the unit suite. This audit makes no new 24-isolated-process benchmark or production performance claim; historical evidence remains historical. Diagnostic timing/current-thread allocation is distinguished from logical estimates, peak live heap, RSS and Npgsql/network/EF/JIT/server resource usage.

### Exact five skips

All retain [PostgresPaperLedgerPrivilegeTests.cs:12](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/PostgresPaperLedgerPrivilegeTests.cs:12)'s existing reason: separately approved schema provisioning/runtime grants required.

| Skipped case | Why it cannot establish acceptance here |
|---|---|
| RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator | Final named role/schema prerequisites are not approved/installed. |
| RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution | Requires installed ledger tables/functions to inspect final ACLs. |
| RuntimeRoleCannotInsertJournalOrAlterAccountProjection | Requires installed schema; negative INSERT/UPDATE probes also violate this audit's restrictions. |
| RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs | Installed function/ACL prerequisites absent; administrative invocation is not authorized. |
| LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled | Requires installed reviewed triggers/deferred constraints. |

No unsafe case was enabled to inflate counts; no offline SQL assertions are reported as PostgreSQL execution tests.

## Database safety and evidence limits

Only existing **ConnectionStrings:PaperTradingTest** User Secrets and the restricted test runner were used. Independent SELECTs confirm **tradecore_paper_test / session_user=current_user=tradecore_paper_test_runner / public / transaction_read_only=on / PostgreSQL 18.7**. The unchanged fixture additionally rejects superuser, CREATEDB, CREATEROLE, replication, BYPASSRLS, ownership/migration memberships and prohibited permissions; read-only startup protects identity checks too. No credential or connection string is logged.

Data/catalog statements are SELECT only; transaction control is BEGIN and read-only disposal/ROLLBACK. No PostgreSQL write, DDL, migration, role/grant, permission/credential change, new database, superuser or development-database connection. SQLite/offline application regressions remain separate. No persisted entity fixture/table was created.

| Category | Verified scope / limitation |
|---|---|
| Verified | Supported scalar/unit/native transport and exact SQL quotient; canonical whole pairs; bounded supported arrays; explicit JSON and non-null literal boundaries; shared logical counters/concurrency; real restricted SELECT execution; new F5/F6 counterexamples. |
| Simulated / instrumented | Synthetic wire vectors, observational wrapper counters, Stage 2.1 deterministic reservation/recovery provider and logical capacity models. No production persistence authority is implied. |
| Unverified production | Durable entity round trips, immutable ledger/seals/reconciliation, transactional rollback/concurrent settlement, durable cross-process reservation/recovery, authenticated administration, physical resource reservation/calibration and provider-inclusive close-capacity certificates. |

The 46-column architecture remains **19 D + 10 E28 + 13 B + 2 R + 2 frozen L**. Existing model/snapshot/migrations/nominal values were not reinterpreted or changed. Nothing in these SELECT tests proves deployment of that storage design or guaranteed closure. Internal EF/Npgsql extension points are version-sensitive; upgrades need revalidation. Count-policy retention, query/model compilation, initial provider receipt buffers, native memory and server workloads remain explicit future composition obligations.

## Reproduction and stop

Evidence: **C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage3A2Audit-f7e3df497e854ab5990fbd27f154ceb4**. Contains before/after hashes, Release build log, audit-unit.trx, audit-integration.trx, integration classification, independent-probe.txt, Probe source/project and diagnostic earlier probe runs. Temporary evidence is not durable production audit storage.

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore
# Outside the repository, with the evidence directory's existing probe build:
dotnet <evidence-directory>/Probe/bin/Release/net10.0/Probe.dll
```

Only this report, PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md change in this audit. RiskCalculator, MessageBuilder/Phase 4, all application/test sources, existing EF model/snapshot/migrations/SQL and security configuration remain unchanged. Phase 2 browser verification stays DEFERRED. No automatic shutdown, commit/push, execution activation or next-stage work.

Completion checks: all four documents were saved and read back; all baseline application/test hashes remain unchanged and RiskCalculator matches its prior SHA-256. Build/test/probe commands finished, compiler/build servers stopped normally, and no matching build/test/probe subprocesses remained. No subagents were spawned. Git tracked/untracked state and verification evidence were retained.

**Next requires explicit manual approval:** remediate F5 and the inherited-null gap, add the identified boundary/decoder-call regressions, then request an independent re-audit. No remediation is performed by this audit. **REQUEST CHANGES; Stage 3A/Phase 5 are not accepted or complete. No Stage 3B/4/6 or trading.**
