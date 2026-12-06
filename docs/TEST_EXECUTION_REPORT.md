# Validation execution report

Every command below records native exit independently. Times are UTC; display client zone is Asia/Dubai (UTC+04:00). The orchestration completing is not a passing suite. Current executions are audit validation, not independent M06 acceptance.

## build-Debug-citext

```text
["dotnet", "build", "TradeCore.sln", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T16:17:31.858171+00:00`; end `2026-12-06T16:17:34.486827+00:00`; native exit `0`. Log: `build-Debug-citext.log`.


## build-Debug-delivery

```text
["dotnet", "build", "TradeCore.sln", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T16:20:47.324088+00:00`; end `2026-12-06T16:20:49.938172+00:00`; native exit `0`. Log: `build-Debug-delivery.log`.


## build-Debug-final

```text
["dotnet", "build", "TradeCore.sln", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T16:07:29.838868+00:00`; end `2026-12-06T16:07:32.724809+00:00`; native exit `0`. Log: `build-Debug-final.log`.


## build-Debug

```text
["dotnet", "build", "TradeCore.sln", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T15:57:12.696989+00:00`; end `2026-12-06T15:58:02.406270+00:00`; native exit `0`. Log: `build-Debug.log`.


## build-Release-citext

```text
["dotnet", "build", "TradeCore.sln", "-c", "Release", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T16:17:34.573803+00:00`; end `2026-12-06T16:17:40.964135+00:00`; native exit `0`. Log: `build-Release-citext.log`.


## build-Release-delivery

```text
["dotnet", "build", "TradeCore.sln", "-c", "Release", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T16:20:50.027147+00:00`; end `2026-12-06T16:21:13.840023+00:00`; native exit `0`. Log: `build-Release-delivery.log`.


## build-Release-final

```text
["dotnet", "build", "TradeCore.sln", "-c", "Release", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T16:07:32.834949+00:00`; end `2026-12-06T16:07:42.860198+00:00`; native exit `0`. Log: `build-Release-final.log`.


## build-Release

```text
["dotnet", "build", "TradeCore.sln", "-c", "Release", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false"]
```

Start `2026-12-06T16:01:29.512248+00:00`; end `2026-12-06T16:02:21.349102+00:00`; native exit `0`. Log: `build-Release.log`.


## citext-Debug

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~ExactProviderOptionalCitextAcceptanceTests|FullyQualifiedName~ExactProviderAud01NativeTests.NativeAuditAndDefaultReadonlyStateAreActual", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\citext-Debug"]
```

Start `2026-12-06T16:17:06.289560+00:00`; end `2026-12-06T16:17:14.275245+00:00`; native exit `1`. Log: `citext-Debug.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\citext-Debug\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_17_14_net10.0.trx`; outcomes: `{'Failed': 1}`.

- Failed: `TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport` — Assert.Equal() Failure: Strings differ

## citext-native-green

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~ExactProviderOptionalCitextAcceptanceTests", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\citext-native-green"]
```

Start `2026-12-06T16:20:09.856288+00:00`; end `2026-12-06T16:20:20.877241+00:00`; native exit `0`. Log: `citext-native-green.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\citext-native-green\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_20_20_net10.0.trx`; outcomes: `{'Passed': 1}`.


## citext-unit-green

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~ExactProviderTypmodTests", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\citext-unit-green"]
```

Start `2026-12-06T16:19:59.689360+00:00`; end `2026-12-06T16:20:09.744260+00:00`; native exit `0`. Log: `citext-unit-green.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\citext-unit-green\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_20_09_net10.0.trx`; outcomes: `{'Passed': 117}`.


## citext-unit-red

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~ExactProviderTypmodTests", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\citext-unit-red"]
```

Start `2026-12-06T16:19:23.271941+00:00`; end `2026-12-06T16:19:36.581454+00:00`; native exit `1`. Log: `citext-unit-red.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\citext-unit-red\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_19_36_net10.0.trx`; outcomes: `{'Passed': 112, 'Failed': 5}`.

- Failed: `TradeCore.UnitTests.ExactProviderTypmodTests.RemainingWireBytesNotCharacterCountDetermineAdmission(type: "public.citext", spare: 0)` — System.NotSupportedException : Exact text reads require a plain UTF-8 text field.
- Failed: `TradeCore.UnitTests.ExactProviderTypmodTests.RemainingWireBytesNotCharacterCountDetermineAdmission(type: "public.citext", spare: 1)` — System.NotSupportedException : Exact text reads require a plain UTF-8 text field.
- Failed: `TradeCore.UnitTests.ExactProviderTypmodTests.AllowedGrammarPreservesPayloadAndFullAccounting(type: "public.citext", value: "éفارسی\ud83d\ude42")` — System.NotSupportedException : Exact text reads require a plain UTF-8 text field.
- Failed: `TradeCore.UnitTests.ExactProviderTypmodTests.RemainingWireBytesNotCharacterCountDetermineAdmission(type: "public.citext", spare: -1)` — Assert.Throws() Failure: Exception type was not an exact match
- Failed: `TradeCore.UnitTests.ExactProviderTypmodTests.AllowedGrammarPreservesPayloadAndFullAccounting(type: "public.citext", value: "")` — System.NotSupportedException : Exact text reads require a plain UTF-8 text field.

## database-after

```text
["pwsh", "-NoProfile", "-File", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\work\\database-after.ps1"]
```

Start `2026-12-06T16:10:08.906591+00:00`; end `2026-12-06T16:10:11.234759+00:00`; native exit `0`. Log: `database-after.log`.


## database-before

```text
["pwsh", "-NoProfile", "-File", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\work\\database-before.ps1"]
```

Start `2026-12-06T15:57:02.070046+00:00`; end `2026-12-06T15:57:03.933799+00:00`; native exit `0`. Log: `database-before.log`.


## database-catalog

```text
["pwsh", "-NoProfile", "-File", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\work\\database-catalog.ps1"]
```

Start `2026-12-06T16:09:15.940193+00:00`; end `2026-12-06T16:09:19.343983+00:00`; native exit `0`. Log: `database-catalog.log`.


## database-citext

```text
["pwsh", "-NoProfile", "-File", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\work\\database-citext.ps1"]
```

Start `2026-12-06T16:16:10.040563+00:00`; end `2026-12-06T16:16:11.987565+00:00`; native exit `0`. Log: `database-citext.log`.


## database-final

```text
["pwsh", "-NoProfile", "-File", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\work\\database-final.ps1"]
```

Start `2026-12-06T16:23:54.269194+00:00`; end `2026-12-06T16:23:56.081001+00:00`; native exit `0`. Log: `database-final.log`.


## dependency-audit

```text
["dotnet", "list", "TradeCore.sln", "package", "--vulnerable", "--include-transitive", "--no-restore"]
```

Start `2026-12-06T16:07:52.241666+00:00`; end `2026-12-06T16:07:59.888984+00:00`; native exit `1`. Log: `dependency-audit.log`.


## discovery-Debug

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-build", "--no-restore", "--list-tests"]
```

Start `2026-12-06T16:03:32.206879+00:00`; end `2026-12-06T16:03:35.375108+00:00`; native exit `0`. Log: `discovery-Debug.log`.


## focused-Debug-corrected

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~RetentionOperatorDecision", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\focused-Debug-corrected"]
```

Start `2026-12-06T15:59:20.909673+00:00`; end `2026-12-06T15:59:31.551206+00:00`; native exit `1`. Log: `focused-Debug-corrected.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\focused-Debug-corrected\Tarahan_DESKTOP-K2AQRG4_2026-12-06_19_59_31_net10.0.trx`; outcomes: `{'Passed': 29, 'Failed': 3}`.

- Failed: `TradeCore.UnitTests.RetentionOperatorDecisionBoundaryTests.InvalidUtf16AndEmbeddedNulCannotBecomeActorBytes(actor: "���x")` — Assert.Throws() Failure: No exception was thrown
- Failed: `TradeCore.UnitTests.RetentionOperatorDecisionBoundaryTests.InvalidUtf16AndEmbeddedNulCannotBecomeActorBytes(actor: "���")` — Assert.Throws() Failure: No exception was thrown
- Failed: `TradeCore.UnitTests.RetentionOperatorDecisionBoundaryTests.InvalidUtf16AndEmbeddedNulCannotBecomeActorBytes(actor: "������")` — Assert.Throws() Failure: No exception was thrown

Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## focused-Debug-delivery

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-build", "--no-restore", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\focused-Debug-delivery", "--filter", "FullyQualifiedName~RetentionOperatorDecision"]
```

Start `2026-12-06T16:21:27.263554+00:00`; end `2026-12-06T16:21:30.936197+00:00`; native exit `0`. Log: `focused-Debug-delivery.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\focused-Debug-delivery\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_21_30_net10.0.trx`; outcomes: `{'Passed': 32}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## focused-Debug-final

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~RetentionOperatorDecision", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\focused-Debug-final"]
```

Start `2026-12-06T16:00:12.387560+00:00`; end `2026-12-06T16:00:22.328567+00:00`; native exit `0`. Log: `focused-Debug-final.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\focused-Debug-final\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_00_22_net10.0.trx`; outcomes: `{'Passed': 32}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## focused-Debug

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~RetentionOperatorDecision", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\focused-Debug"]
```

Start `2026-12-06T15:59:07.434648+00:00`; end `2026-12-06T15:59:09.858563+00:00`; native exit `1`. Log: `focused-Debug.log`.


## focused-Release-delivery

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Release", "--no-build", "--no-restore", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\focused-Release-delivery", "--filter", "FullyQualifiedName~RetentionOperatorDecision"]
```

Start `2026-12-06T16:22:35.346353+00:00`; end `2026-12-06T16:22:39.067947+00:00`; native exit `0`. Log: `focused-Release-delivery.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\focused-Release-delivery\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_22_38_net10.0.trx`; outcomes: `{'Passed': 32}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## focused-Release

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Release", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~RetentionOperatorDecision", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\focused-Release"]
```

Start `2026-12-06T16:05:35.064644+00:00`; end `2026-12-06T16:05:39.481432+00:00`; native exit `0`. Log: `focused-Release.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\focused-Release\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_05_39_net10.0.trx`; outcomes: `{'Passed': 32}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## frontend-tests-in-process

```text
["node", "--test", "--test-isolation=none", "frontend/tradecore-web/tests/localization.test.mjs"]
```

Start `2026-12-06T16:07:51.977771+00:00`; end `2026-12-06T16:07:52.097664+00:00`; native exit `0`. Log: `frontend-tests-in-process.log`.


## frontend-tests

```text
["node", "--test", "frontend/tradecore-web/tests/localization.test.mjs"]
```

Start `2026-12-06T16:07:41.567279+00:00`; end `2026-12-06T16:07:41.703962+00:00`; native exit `1`. Log: `frontend-tests.log`.


## git-final-fetch-controlled

```text
["git", "-c", "http.sslBackend=openssl", "-c", "maintenance.auto=false", "-c", "fetch.writeCommitGraph=false", "fetch", "--no-write-fetch-head", "origin", "main"]
```

Start `2026-12-06T16:28:53.492098+00:00`; end `2026-12-06T16:28:54.477351+00:00`; native exit `0`. Log: `git-final-fetch-controlled.log`.


## git-final-fetch

```text
["git", "-c", "http.sslBackend=openssl", "fetch", "--no-write-fetch-head", "origin", "main"]
```

Start `2026-12-06T16:27:59.037802+00:00`; end `2026-12-06T16:28:00.108855+00:00`; native exit `0`. Log: `git-final-fetch.log`.


## git-final-remote

```text
["git", "-c", "http.sslBackend=openssl", "ls-remote", "origin", "refs/heads/main"]
```

Start `2026-12-06T16:28:00.200859+00:00`; end `2026-12-06T16:28:01.026218+00:00`; native exit `0`. Log: `git-final-remote.log`.


## git-final-whitespace

```text
["git", "diff", "--check"]
```

Start `2026-12-06T16:28:01.114956+00:00`; end `2026-12-06T16:28:01.232957+00:00`; native exit `0`. Log: `git-final-whitespace.log`.


## git-stage

```text
["git", "add", "--pathspec-from-file=C:/Users/Tarahan/Documents/Codex/2026-12-06/files-pasted-by-the-user-tradecore/work/own-paths.txt"]
```

Start `2026-12-06T16:26:55.728399+00:00`; end `2026-12-06T16:26:55.762402+00:00`; native exit `128`. Log: `git-stage.log`.


## identity-Debug

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-restore", "--disable-build-servers", "-m:1", "-nr:false", "--filter", "FullyQualifiedName~IdentityFlowTests", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\identity-Debug"]
```

Start `2026-12-06T16:06:15.161273+00:00`; end `2026-12-06T16:06:30.709091+00:00`; native exit `0`. Log: `identity-Debug.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\identity-Debug\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_06_30_net10.0.trx`; outcomes: `{'Passed': 1}`.


## preflight-Debug

```text
["dotnet", "run", "--project", "src/TradeCore.DbMigrator", "-c", "Debug", "--no-build", "--no-restore", "--", "preflight"]
```

Start `2026-12-06T15:59:46.896677+00:00`; end `2026-12-06T15:59:48.320537+00:00`; native exit `0`. Log: `preflight-Debug.log`.


## preflight-Release

```text
["dotnet", "run", "--project", "src/TradeCore.DbMigrator", "-c", "Release", "--no-build", "--no-restore", "--", "preflight"]
```

Start `2026-12-06T16:05:39.609434+00:00`; end `2026-12-06T16:05:41.879516+00:00`; native exit `0`. Log: `preflight-Release.log`.


## safe-integration-Debug-citext

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAud01NativeTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.|FullyQualifiedName~TradeCore.IntegrationTests.G02DatabaseBootstrapTests.|FullyQualifiedName~TradeCore.IntegrationTests.HealthCheckTests.|FullyQualifiedName~TradeCore.IntegrationTests.IdentityFlowTests.|FullyQualifiedName~TradeCore.IntegrationTests.NotificationDeliveryTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperLedgerMigrationSqlTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestConfigurationTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestIdentityTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests.", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\safe-integration-Debug-citext"]
```

Start `2026-12-06T16:17:41.137683+00:00`; end `2026-12-06T16:18:22.625101+00:00`; native exit `1`. Log: `safe-integration-Debug-citext.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\safe-integration-Debug-citext\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_17_45_net10.0.trx`; outcomes: `{'Passed': 310, 'Failed': 1, 'NotExecuted': 5}`.

- Failed: `TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport` — Assert.Equal() Failure: Strings differ
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInsertJournalOrAlterAccountProjection` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.

## safe-integration-Debug-delivery

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAud01NativeTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.|FullyQualifiedName~TradeCore.IntegrationTests.G02DatabaseBootstrapTests.|FullyQualifiedName~TradeCore.IntegrationTests.HealthCheckTests.|FullyQualifiedName~TradeCore.IntegrationTests.IdentityFlowTests.|FullyQualifiedName~TradeCore.IntegrationTests.NotificationDeliveryTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperLedgerMigrationSqlTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestConfigurationTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestIdentityTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests.", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\safe-integration-Debug-delivery"]
```

Start `2026-12-06T16:21:31.166442+00:00`; end `2026-12-06T16:22:21.240612+00:00`; native exit `0`. Log: `safe-integration-Debug-delivery.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\safe-integration-Debug-delivery\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_21_35_net10.0.trx`; outcomes: `{'Passed': 311, 'NotExecuted': 5}`.

- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInsertJournalOrAlterAccountProjection` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.

## safe-integration-Debug-final

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAud01NativeTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.|FullyQualifiedName~TradeCore.IntegrationTests.G02DatabaseBootstrapTests.|FullyQualifiedName~TradeCore.IntegrationTests.HealthCheckTests.|FullyQualifiedName~TradeCore.IntegrationTests.IdentityFlowTests.|FullyQualifiedName~TradeCore.IntegrationTests.NotificationDeliveryTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperLedgerMigrationSqlTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestConfigurationTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestIdentityTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests.", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\safe-integration-Debug-final"]
```

Start `2026-12-06T16:07:43.092329+00:00`; end `2026-12-06T16:08:35.010123+00:00`; native exit `1`. Log: `safe-integration-Debug-final.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\safe-integration-Debug-final\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_07_47_net10.0.trx`; outcomes: `{'Passed': 310, 'NotExecuted': 5, 'Failed': 1}`.

- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInsertJournalOrAlterAccountProjection` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- Failed: `TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport` — Existing public.citext prerequisite absent: do not install it; leave optional branch unverified.

## safe-integration-Debug

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Debug", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAud01NativeTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.|FullyQualifiedName~TradeCore.IntegrationTests.G02DatabaseBootstrapTests.|FullyQualifiedName~TradeCore.IntegrationTests.HealthCheckTests.|FullyQualifiedName~TradeCore.IntegrationTests.IdentityFlowTests.|FullyQualifiedName~TradeCore.IntegrationTests.NotificationDeliveryTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperLedgerMigrationSqlTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestConfigurationTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestIdentityTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests.", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\safe-integration-Debug"]
```

Start `2026-12-06T16:04:41.946824+00:00`; end `2026-12-06T16:05:34.981643+00:00`; native exit `1`. Log: `safe-integration-Debug.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\safe-integration-Debug\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_04_46_net10.0.trx`; outcomes: `{'Passed': 309, 'Failed': 2, 'NotExecuted': 5}`.

- Failed: `TradeCore.IntegrationTests.IdentityFlowTests.RegistrationLoginRotationAuthorizationLocalizationAndExpiry` — System.AggregateException : An error occurred while writing to logger(s). (Cannot open log for source '.NET Runtime'. You may not have write access.)
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInsertJournalOrAlterAccountProjection` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- Failed: `TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport` — Existing public.citext prerequisite absent: do not install it; leave optional branch unverified.

## safe-integration-Release-citext

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Release", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAud01NativeTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.|FullyQualifiedName~TradeCore.IntegrationTests.G02DatabaseBootstrapTests.|FullyQualifiedName~TradeCore.IntegrationTests.HealthCheckTests.|FullyQualifiedName~TradeCore.IntegrationTests.IdentityFlowTests.|FullyQualifiedName~TradeCore.IntegrationTests.NotificationDeliveryTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperLedgerMigrationSqlTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestConfigurationTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestIdentityTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests.", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\safe-integration-Release-citext"]
```

Start `2026-12-06T16:18:22.854179+00:00`; end `2026-12-06T16:19:11.086036+00:00`; native exit `1`. Log: `safe-integration-Release-citext.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\safe-integration-Release-citext\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_18_27_net10.0.trx`; outcomes: `{'Passed': 310, 'Failed': 1, 'NotExecuted': 5}`.

- Failed: `TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport` — Assert.Equal() Failure: Strings differ
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInsertJournalOrAlterAccountProjection` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.

## safe-integration-Release-delivery

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Release", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAud01NativeTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.|FullyQualifiedName~TradeCore.IntegrationTests.G02DatabaseBootstrapTests.|FullyQualifiedName~TradeCore.IntegrationTests.HealthCheckTests.|FullyQualifiedName~TradeCore.IntegrationTests.IdentityFlowTests.|FullyQualifiedName~TradeCore.IntegrationTests.NotificationDeliveryTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperLedgerMigrationSqlTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestConfigurationTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestIdentityTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests.", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\safe-integration-Release-delivery"]
```

Start `2026-12-06T16:22:39.301277+00:00`; end `2026-12-06T16:23:30.397854+00:00`; native exit `0`. Log: `safe-integration-Release-delivery.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\safe-integration-Release-delivery\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_22_43_net10.0.trx`; outcomes: `{'Passed': 311, 'NotExecuted': 5}`.

- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInsertJournalOrAlterAccountProjection` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.

## safe-integration-Release-final

```text
["dotnet", "test", "tests/TradeCore.IntegrationTests", "-c", "Release", "--no-build", "--no-restore", "--filter", "FullyQualifiedName~TradeCore.IntegrationTests.ExactNumericPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAdditionalAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderArrayCodecPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderAud01NativeTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderReaderLifecycleAcceptanceTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderRemediationPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTextNullPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.ExactProviderTypmodPostgresTests.|FullyQualifiedName~TradeCore.IntegrationTests.FinancialPrecisionBoundaryTests.|FullyQualifiedName~TradeCore.IntegrationTests.G02DatabaseBootstrapTests.|FullyQualifiedName~TradeCore.IntegrationTests.HealthCheckTests.|FullyQualifiedName~TradeCore.IntegrationTests.IdentityFlowTests.|FullyQualifiedName~TradeCore.IntegrationTests.NotificationDeliveryTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperLedgerMigrationSqlTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestConfigurationTests.|FullyQualifiedName~TradeCore.IntegrationTests.PaperTestIdentityTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.|FullyQualifiedName~TradeCore.IntegrationTests.PostgresPaperLedgerSchemaTests.", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\safe-integration-Release-final"]
```

Start `2026-12-06T16:08:35.269098+00:00`; end `2026-12-06T16:09:30.597240+00:00`; native exit `1`. Log: `safe-integration-Release-final.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\safe-integration-Release-final\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_08_40_net10.0.trx`; outcomes: `{'Passed': 310, 'NotExecuted': 5, 'Failed': 1}`.

- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInsertJournalOrAlterAccountProjection` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- NotExecuted: `TradeCore.IntegrationTests.PostgresPaperLedgerPrivilegeTests.LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled` — Requires separately approved schema provisioning and runtime grants on the isolated paper test database.
- Failed: `TradeCore.IntegrationTests.ExactProviderOptionalCitextAcceptanceTests.ExistingPublicCitextMustQualifyBeforeNativeTransport` — Existing public.citext prerequisite absent: do not install it; leave optional branch unverified.

## unit-Debug-delivery

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-build", "--no-restore", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\unit-Debug-delivery"]
```

Start `2026-12-06T16:21:13.968220+00:00`; end `2026-12-06T16:21:27.145856+00:00`; native exit `0`. Log: `unit-Debug-delivery.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\unit-Debug-delivery\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_21_18_net10.0.trx`; outcomes: `{'Passed': 2159}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## unit-Debug

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Debug", "--no-build", "--no-restore", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\unit-Debug"]
```

Start `2026-12-06T16:01:04.083370+00:00`; end `2026-12-06T16:01:13.601171+00:00`; native exit `0`. Log: `unit-Debug.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\unit-Debug\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_01_07_net10.0.trx`; outcomes: `{'Passed': 2151}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## unit-Release-delivery

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Release", "--no-build", "--no-restore", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\unit-Release-delivery"]
```

Start `2026-12-06T16:22:21.371584+00:00`; end `2026-12-06T16:22:35.214380+00:00`; native exit `0`. Log: `unit-Release-delivery.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\unit-Release-delivery\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_22_26_net10.0.trx`; outcomes: `{'Passed': 2159}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## unit-Release

```text
["dotnet", "test", "tests/TradeCore.UnitTests", "-c", "Release", "--no-build", "--no-restore", "--logger", "trx", "--results-directory", "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\unit-Release"]
```

Start `2026-12-06T16:04:01.733156+00:00`; end `2026-12-06T16:04:12.185537+00:00`; native exit `0`. Log: `unit-Release.log`.

TRX: `C:\Users\Tarahan\Documents\Codex\2026-12-06\files-pasted-by-the-user-tradecore\outputs\evidence\unit-Release\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_04_05_net10.0.trx`; outcomes: `{'Passed': 2151}`.


Allocation output:

```text
Input=1048576 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
Input=8388608 bytes/chars; proof rejection=304 bytes; actor rejection=304 bytes.
```

## Identity preservation

```json
[
  {
    "config": "Debug",
    "old_path": "E:\\Development\\TradeCore\\bin\\G02M06-01a23e2c-20261206\\op-r1-matrix2\\unit-Debug\\Tarahan_DESKTOP-K2AQRG4_2026-12-06_18_27_16_net10.0.trx",
    "new_path": "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\unit-Debug-delivery\\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_21_18_net10.0.trx",
    "baseline": 2139,
    "current": 2159,
    "missing_or_changed": [],
    "added": 20
  },
  {
    "config": "Release",
    "old_path": "E:\\Development\\TradeCore\\bin\\G02M06-01a23e2c-20261206\\op-r1-matrix2\\unit-Release\\Tarahan_DESKTOP-K2AQRG4_2026-12-06_18_28_49_net10.0.trx",
    "new_path": "C:\\Users\\Tarahan\\Documents\\Codex\\2026-12-06\\files-pasted-by-the-user-tradecore\\outputs\\evidence\\unit-Release-delivery\\Tarahan_DESKTOP-K2AQRG4_2026-12-06_20_22_26_net10.0.trx",
    "baseline": 2139,
    "current": 2159,
    "missing_or_changed": [],
    "added": 20
  }
]
```

## Database preservation

```json
{
  "table_count": 89,
  "changed_tables": [],
  "catalog_differences": [],
  "extended_catalog_differences": [],
  "other_active_transactions": [],
  "retained_fixture_ids": [],
  "temporary_roles_created": []
}
```
