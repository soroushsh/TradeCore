# Master requirements reconciliation — closure report

2026-12-03, Asia/Dubai. Documentation-only mission, one sequential writer; no subagents or other chat dispatched.

**MASTER REQUIREMENTS RECONCILED — DOCUMENTATION SYNCHRONIZED — IMPLEMENTATION NOT STARTED BY THIS MISSION.**

## Deliverables and complete requirements inventory

[Canonical master](TRADECORE_MASTER_REQUIREMENTS.md) contains **115 requirements and four separate evidence records**, covering mission A–N, original specification sections 1–20, PR-01–PR-16 and retained exact-financial/shared-development contracts. Its source index, prior-ID map and classifications are the complete reconciled inventory. Existing detailed contracts and all historical text remain authoritative within their original scopes; consolidation does not replace them.

| Canonical IDs (TC-MR- prefix) | Count | Inventory / principal future acceptance |
|---|---:|---|
| A01–A04 | 4 | Crypto Futures/Forex, independent product economics, historical LBank/Ourbit, metadata/capabilities; MR-AT-17 |
| B01–B06 | 6 | Channels/source enablement, allow/deny lists, Bot/MTProto/API/webhook, revisions/duplicates/conflicts; MR-AT-13–14,20,30 |
| C01–C05 | 5 | Independent external/internal engines, indicators/strategies/backtesting, parser/messaging; MR-AT-14,27,33,35 |
| D01–D04 | 4 | LONG/SHORT/BOTH, Follow Signal, ONE-WAY V1, future Hedge rejection/boundary; MR-AT-15–16 |
| E01–E08 | 8 | Open-position and daily signal/new/opened/closed quotas, scoped counters and concurrent pending/UNKNOWN admission; MR-AT-08–12 |
| F01–F09 | 9 | Six period gates, four maximum-loss periods, approved halt direction, unresolved accounting and proposal; MR-AT-01–07 |
| G01–G04 | 4 | Stop/Play, cancellation/protection/UNKNOWN and permission gates; MR-AT-28 |
| H01–H11 | 11 | Fixed/percent/custom risk, examples, minimum R:R, missing-only fallback, margin/Cross N/S3/deficit and independent policy defaults; MR-AT-16,18–22,36 |
| I01–I03 | 3 | One parent, 30/70 and 20/30/50, no recycling, open triggers/reallocation; MR-AT-23 |
| J01–J06 | 6 | Multi-TP, breakeven/trailing/momentum, residual/protection/idempotency and manual closing; MR-AT-24–27,31 |
| K01–K05 | 5 | Read-only account fields/provider/validation/reconciliation, future source semantics; MR-AT-29 |
| L01–L06 | 6 | Automatic/manual, expiry/D02 cancellation, lifecycle/UNKNOWN/replay/recovery; MR-AT-30–31 |
| M01–M05 | 5 | Backend-only/no-withdrawal, ownership/common authorization/paper/live controls and open trust policy; MR-AT-32 |
| N01–N04 | 4 | Persian/English RTL/LTR dashboard, settings/consumption/causes, backend finance; MR-AT-33 |
| O01–O06 | 6 | Discover, research candidates/rights, analytics and five evidence classes; MR-AT-34 |
| P01–P08 | 8 | Original stack/environment/modularity, messaging/templates, data/API/quality/workflow/infrastructure requirements; MR-AT-33,35 plus retained package acceptance |
| Q01–Q09 | 9 | Decimal/exact domains, 46-column partition, cash/residual/deficit, caller atomicity/replay, proposed durability and unresolved physical/recovery limits; MR-AT-22,31,35–36 |
| AR01–AR12 | 12 | Twelve bounded responsibilities and common admission; MR-AT-14,32,35 |
| EV01–EV04 | 4 evidence records, outside 115 requirements | Account implementation/author validation, accepted retention-only/R1 slice and earlier implementation milestones; no new acceptance |

Requirement classifications: **63 OWNER APPROVED; 19 OWNER CONFIRMED — CONFIGURATION VALUES PENDING; 20 HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING; 2 PROPOSED DESIGN — NOT APPROVED; 11 OPEN OWNER DECISION**. Evidence classifications separately use IMPLEMENTED (2), VALIDATED (1), INDEPENDENTLY ACCEPTED (1). Labels do not imply complete product delivery.

[Acceptance supplement](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md): **36 unique MR-AT-01–MR-AT-36 scenarios, all PLANNED / NOT RUN**. Fixed synthetic values are future test inputs, not production defaults. Unresolved policies require signed disposition before fixtures run; equality assertions use the policy actually selected. All historical A/AC/DB/SEC/OPS/AF/PDR rows/outcomes remain unchanged.

[Open register supplement](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md): **12 MR-OD-01–MR-OD-12 cross-reference rows**, all OPEN OWNER DECISION; no D/O/S decisions created or reassigned.

## Confirmed decisions versus unresolved settings

Confirmed: Follow Signal with missing-mode Isolated and unsupported reject/notify; existing independent user/channel risk/leverage settings; LONG/SHORT/BOTH growth controls; ONE-WAY V1/future Hedge boundary; one parent monetary-risk budget, increasing two-stage 30/70 and three-stage 20/30/50, no recycling; configurable 30-minute validated-receipt expiry without automatic extension; inclusive minimum Reward:Risk with below-minimum rejection/no manual bypass; preserve valid supplied Entry/SL/TP, approved fallback only for missing values; retain fills/fees/history/protection and pending/UNKNOWN, cancel confirmed unfilled remainder; Stop blocks growth, Play clears only authorized causes and freshly rechecks other gates.

Six period gates remain daily profit/loss, weekly profit/loss, monthly loss and yearly loss. Maximum loss is configurable for all four periods. No monthly/yearly profit gate is invented. Net realized economics including fees/funding/swap remains proposed technical accounting.

Open: quota values/event definitions/scopes/reset/precedence (including separately named new/opened trades), source-list conflict/empty/precedence and external/internal conflicts; period basis/realized/unrealized/residual/calendar/timezone/currency/FX/reset/resume; fallback provenance/percentages/anchors; multi-target ratio basis; Cross N; TP count/percentages; breakeven anchor/trigger; trailing/momentum/indicator/strategy algorithms; stage triggers/reallocation; detailed D06/D12, O06–O10 and S01–S04. No new numeric default, exchange selection, TP plan or financial algorithm is approved.

## Conflicts and missing source material

- Incoming account foundation remains implemented and author-validated, pending independent review. Historical global “implementation not started” labels cannot erase it; closure means no implementation **by this mission**. Phase 5 remains incomplete; designs still await approval.
- Older PR-11 target/tolerance/range/manual-review alternatives remain historical; latest minimum-filter clarification supersedes them only for the primary automatic flow. Weighted net multi-target R:R is not selected.
- Older D01/default and stage/margin pending labels remain historical; later explicit approval governs only its selected defaults/high-level direction. Detailed race/precedence/financial policies remain open.
- Daily new/opened/closed trades and accepted signals remain separate named requirements, not guessed aliases. Closed-trade caps must coexist with approved authorized reductions; MR-OD-02 requires compliant count/admission/reporting semantics before implementation. No real fill may be suppressed to satisfy a quota.
- Original decimal-only wording is retained alongside later accepted exact BigInteger/rational/integral-NUMERIC scope. No downcast, float/double or universal scale/Forex assumption is introduced. Existing schema and 46-column classification remain untouched.
- Follow Signal is approved margin-mode resolution; growth-side LONG/SHORT/BOTH and ONE-WAY/Hedge are separate axes. Inconsistent historical lock proposals remain preserved; authority-first realization is still unapproved O10 design.
- Original master/shared agreement attachments are available and hashes match their archive headers. PR-01–PR-10, PR-11–PR-15, PR-16/default approval and account directives are available. A separately attached original PR-11 minimum-only clarification and lost earlier conversation history were not located. Source-labelled repository clarification remains available; missing material is not reconstructed as a decision.
- Older raw owner material underlying $100/2%/3:1 was not independently recovered. Current and account directives explicitly reconfirm it. MR-AT-18 labels added prices as new synthetic inputs, not historical facts.
- Historical allocation cause **99,528 > 16,384 bytes remains UNRESOLVED**. Storage events, independent backup/physical capacity, deferred browser, runtime privilege and real financial PostgreSQL evidence retain existing limitations. No diagnostics/repairs/cleanup or new storage assurance occurs.

## Preservation and documentation verification

Entry: E:\Development\TradeCore, branch main, HEAD bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e, one worktree, zero staged. Snapshot covered **312 Git-enumerated tracked/nonignored untracked files**. Expanded entry inventory: **9 modified tracked / 39 untracked files** (48 paths); ordinary collapsed status showed 47 entries because two Accounts files share one directory entry.

Closure: **300 incoming whole-file SHA-256 values unchanged**, including every source/test/config and every non-target incoming document; **12 original full-byte document suffixes unchanged** by SHA-256. No missing incoming path or preservation mismatch. Two new Markdown files produce **314 enumerated files**. Ignored build/evidence directories were neither traversed/sealed by this audit nor modified by this mission; no fresh whole-evidence validation is claimed. Baseline hashes/original Markdown bytes and entry status were retained in temporary session records; no repository copy/worktree/branch was created.

Documentation verification covers unique IDs, allowed labels, all 36 PLANNED / NOT RUN scenarios, all 12 MR-OD rows, mandatory A–N/AR01–AR12 coverage, and new local Markdown links. Original master/shared source hashes match archive headers. Two initial PowerShell reporting-helper syntax errors caused no file changes; corrected read-only checks/report generation followed. These are document/preservation checks, not builds/tests or independent acceptance.

No builds/tests, restore/install, credentials, database connection/operations/migrations, disk diagnostics/repairs/cleanup/deletion, exchange/source network operations, real trades, staging/commit/reset or history edits occurred. No current external licensing/legal terms were researched; owner-supplied constraints remain requirements for later action-specific review.

## Next bounded recommendation and stop

First obtain a separately authorized eligible independent review of the existing read-only account foundation using actual contribution history and exact retained fingerprints. Resolve findings within a separately bounded remediation mission; do not self-accept or select an exchange. Owner dispositions and independent review of pending architecture/security precede broader implementation.

If review identifies a contract/validation defect, the recommended next implementation is a minimal offline correction within existing AccountSnapshot/provider/validator/reconciliation and directly related deterministic cases, with accepted reservation/financial contracts unchanged and no IO/runtime wiring/release/venue selection. If no defect is found, record acceptance only through the authorized independent process, then obtain a separate assignment for the next preceding dependency; do not invent work merely to advance a phase. Quota/period/TP/Cross/strategy work must first select unresolved policies and name exact TC-MR/MR-AT coverage, scope and exclusions.

**STOP. Documentation synchronized; no implementation started by reconciliation, no later phase opened.**

## Source attachment provenance

Paths below are C:\Users\Tarahan\.codex\attachments\<ID>\Pasted text.txt. Hashes identify actual available files, not historical immutable attestation or external terms verification.

<!-- GENERATED INVENTORY FOLLOWS -->


| Attachment ID | Role | SHA-256 |
|---|---|---|
| b4fe0baf-2c33-44cf-b5be-1b29e281b8a4 | Original master | B4CFBB010039580438D7058DEADA00BDF583206C8CA7D0EA12F3D7545629AD21 |
| 51197aef-2c46-4232-ba4f-a5092d472009 | Shared agreement | 546F7D2F8AF587F853E056EE0B88BE930D7E3C75E9415DCF4D592B75427D38D5 |
| dcd67632-f219-4bb6-b3e4-432add6b2746 | PR-01–PR-10 | A8638983AC3BC2978EA5266C57B9831A8E0F06EEAE8F667A3AE1B45723FFC537 |
| 8f2d1422-d3e5-445d-8027-4d5e11160da0 | PR-11–PR-15 | C1A7141A85151E7B7190C9C684AFEFC0DFA2B75E0F3AD292316B4427CB9856B4 |
| cc2dffaf-2d51-45bf-91e5-d9e4923ba3db | Defaults / PR-16 | F43E64282E148431DCAD83F71B76BCDFF561B0FD2B3C0FF01FB29E0227E1A88B |
| 2485c3b8-184a-4362-87fa-d4b565679cec | Account / risk example | 117F262A0E60B665F4FFAE470DC3455B4BCC8C0AED7025E0D0B3C0D393C2A626 |
| 5e763119-fbdd-4fb7-952b-06b0d2679eb5 | Historical documentation directive | C923DAE559D361DB4B749C45A2138D758389A4EEA07F86E2770DED520F1AF7DB |
| c9a6524b-af06-43dc-89fe-8115d2b65dd3 | Current mission | 3A48D2BB9C74D41908E21DBAC501BD22961F0D9A232803C8D25E601A9E1EEB8A |

## Exact mission changed-file inventory and hashes

Fourteen Markdown paths only: twelve existing files additively prefixed, one new canonical master and this new report. Every prefix retains the complete original byte suffix, including line endings/BOM if present. The following SHA-256 values are final for the other thirteen paths. A self-hash cannot be embedded in the same report; this report final SHA-256 is supplied in the final chat response. No original source, test, SQL, config or retained evidence file was modified.

| Mission file | Operation | Entry SHA-256 | Final SHA-256 |
|---|---|---|---|
| docs/TRADECORE_MASTER_REQUIREMENTS.md | New canonical inventory | Absent | 67D5EDEC99B5A16DC1E6625BA086E9E5875167991A3F105C0DCB687769523799 |
| docs/PRODUCT_REQUIREMENTS_ADDENDUM.md | Additive prefix; original bytes preserved | 5CCE7FE3896880EED2C7DCEC68435BF85AC19E52E8D619A9DF42454522CA5BF1 | A1575BA97BBBA25B43DC837CE3962E338DBA04E64131D7EA907F365C04ECB6E4 |
| docs/PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md | Additive prefix; original bytes preserved | 982ED66A31E9D9068011472F8B13D51F4CF17349B11F895BDD59BF040EFC2434 | 67E38B416BE77AFB4E1AAB6213F183DD9C570548CE5CCCF522455154EE87E434 |
| docs/PHASE5_STAGE3B2_DATABASE_DESIGN.md | Additive prefix; original bytes preserved | 8FB5954672485A8D16AE4380D51BDC663947CB6DE41F35730FB5AC5200E3636F | 8F9D746C1DB570717C8B3B6407E0710134A3D1583D338D70D9EB6CC6F9DB852B |
| docs/PHASE5_STAGE3B2_SECURITY_DESIGN.md | Additive prefix; original bytes preserved | 43C76603DE864039BCF61B935E98ECA0F06BDABF91056D2C999696856F63EA3E | D7C7E478CA2E47F8F7A6C8446023F11D53BBB8992E51CA1603080AC860D16FB5 |
| docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md | Additive prefix; original bytes preserved | B0C39932119490F09ED11CB216AF84A668253DFE6620B1B9B181CA3587299CAA | 519BB78C797B4087DD1E5659B6E44F44568830FD7135A96C2734616C92C27A3C |
| docs/PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md | Additive prefix; original bytes preserved | EE6A7C24D90BFC15B86A982082E2380658694236114C3AF5F07D82DEAE94B3B4 | CF6F4681AB8E19647CBF1DCE49652777360D2ED705454826D026D84038FA2F3C |
| docs/PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md | Additive prefix; original bytes preserved | 54C782099E2DBBF75B789A89DE868EA59D1560303F59E269EC21E2749EBAA3D3 | 9BC81AAD027E80C064F6687A98CDDDB1308BF029E9A5A8C3715018873A0513AA |
| TRADECORE_HANDOVER_CODEX_02.md | Additive prefix; original bytes preserved | 975DE35CE374D15499715C7638BA043335B6BCE947FFEF42181F5387585AF316 | 3D868EB9ADB98B2ED3A43B0582C96F6B33D4B608ED350A4ABFFA66FAC91ADB3F |
| docs/PROJECT_STATUS.md | Additive prefix; original bytes preserved | BE6526F9679D59288C1FCCB7DE8A064D7286584CBA3A270AACCB361C2517FC2D | 7292A90531E7C2240AA322F17F4C057F18698B5BA0CF11C1406F325D3F294409 |
| docs/ROADMAP.md | Additive prefix; original bytes preserved | C557C2DEB5D0554D84A4CFC6AE0D4F434D4341071482ECBF7E5002E8A2FD8B54 | 52F6A1F578923E8A18E6B8E1F179740D06AD00985AEB04AA86BDD58266FF7310 |
| docs/DECISIONS.md | Additive prefix; original bytes preserved | 7FED9CA33485060E8BA99F1FC68460D6882066592FCBB39E84666ABA0B28FD4D | F581E814E5FDCE6910227F7D8936AFC2D9D96804AB2F401641E5D91F82806C70 |
| docs/DEVELOPER_HANDOFF.md | Additive prefix; original bytes preserved | C49AFD0005DCA7EDA3838D16D0B297C898937535B97C8BDD3151B1932000EDD0 | 3F95FE529C5136E329B29939B96554BDFAB0DC93251AABDC885D992BE02C16B8 |
| docs/TRADECORE_MASTER_REQUIREMENTS_RECONCILIATION_REPORT.md | New report | Absent | Final SHA-256 in chat; self-reference excluded |

## Current Git status and cumulative dirty-file fingerprints

This includes incoming work, not just mission authorship. Final expanded status: 10 modified tracked / 41 untracked files, zero staged; branch/HEAD/worktree unchanged. Incoming architecture proposal, pending decisions, csproj and test changes are preserved. No file was staged or committed. Report self-hash is in the final response.

```text
 M TRADECORE_HANDOVER_CODEX_02.md
 M docs/DECISIONS.md
 M docs/DEVELOPER_HANDOFF.md
 M docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md
 M docs/PHASE5_STAGE3B_PENDING_DECISIONS.md
 M docs/PRODUCT_REQUIREMENTS_ADDENDUM.md
 M docs/PROJECT_STATUS.md
 M docs/ROADMAP.md
 M src/TradeCore.Application/TradeCore.Application.csproj
 M tests/TradeCore.UnitTests/OfflineReservationTransaction.cs
?? docs/PHASE5_STAGE3B1_B1_ACCEPTANCE_REVIEW.md
?? docs/PHASE5_STAGE3B1_B1_INDEPENDENT_REVIEW_HANDOFF.md
?? docs/PHASE5_STAGE3B1_B1_REMEDIATION.md
?? docs/PHASE5_STAGE3B1_FIRST_SLICE_ASSIGNMENT.md
?? docs/PHASE5_STAGE3B1_FIRST_SLICE_IMPLEMENTATION.md
?? docs/PHASE5_STAGE3B1_FIRST_SLICE_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RETENTION_IMPLEMENTATION.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_SELF_AUDIT.md
?? docs/PHASE5_STAGE3B1_SUCCESSOR_PROFILE_IMPLEMENTATION.md
?? docs/PHASE5_STAGE3B1_SUCCESSOR_PROFILE_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B1_WORK_BUDGET_BYPASS_REMEDIATION.md
?? docs/PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B2_ARCHITECTURE_DATABASE_SECURITY_HANDOFF.md
?? docs/PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md
?? docs/PHASE5_STAGE3B2_DATABASE_DESIGN.md
?? docs/PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md
?? docs/PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md
?? docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md
?? docs/PHASE5_STAGE3B2_SECURITY_DESIGN.md
?? docs/PHASE5_STAGE3B_OFFLINE_FINAL_ACCEPTANCE.md
?? docs/READ_ONLY_ACCOUNT_FOUNDATION_01.md
?? docs/TRADECORE_MASTER_REQUIREMENTS.md
?? docs/TRADECORE_MASTER_REQUIREMENTS_RECONCILIATION_REPORT.md
?? src/TradeCore.Application/Accounts/AccountReconciliation.cs
?? src/TradeCore.Application/Accounts/AccountSnapshotValidator.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/EntryEligibility.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/EntryProfileHistoryConformance.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/ProtectedDependencyRetention.cs
?? src/TradeCore.Exchange.Abstractions/AccountSnapshot.cs
?? tests/TradeCore.UnitTests/AccountObservationFixture.cs
?? tests/TradeCore.UnitTests/AccountProviderContractTests.cs
?? tests/TradeCore.UnitTests/AccountReconciliationTests.cs
?? tests/TradeCore.UnitTests/AccountSnapshotValidationTests.cs
?? tests/TradeCore.UnitTests/EntryAttributionPinRemediationTests.cs
?? tests/TradeCore.UnitTests/EntryCancellationConformanceTests.cs
?? tests/TradeCore.UnitTests/EntryEligibilityTests.cs
?? tests/TradeCore.UnitTests/EntryProfileSuccessorTests.cs
?? tests/TradeCore.UnitTests/ProtectedDependencyRetentionTests.cs
```

| Cumulative dirty path | SHA-256 |
|---|---|
| TRADECORE_HANDOVER_CODEX_02.md | 3D868EB9ADB98B2ED3A43B0582C96F6B33D4B608ED350A4ABFFA66FAC91ADB3F |
| docs/DECISIONS.md | F581E814E5FDCE6910227F7D8936AFC2D9D96804AB2F401641E5D91F82806C70 |
| docs/DEVELOPER_HANDOFF.md | 3F95FE529C5136E329B29939B96554BDFAB0DC93251AABDC885D992BE02C16B8 |
| docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md | 561FEAF89D94A84C61D1E0D6D37AF486FFA614B3D0F56CCA0DFF455E85DFC3AF |
| docs/PHASE5_STAGE3B_PENDING_DECISIONS.md | 0329BE335A7366DB873B8FF4D8E10F879C71B2DDCEBADAE5ED487E8CC9EA89D8 |
| docs/PRODUCT_REQUIREMENTS_ADDENDUM.md | A1575BA97BBBA25B43DC837CE3962E338DBA04E64131D7EA907F365C04ECB6E4 |
| docs/PROJECT_STATUS.md | 7292A90531E7C2240AA322F17F4C057F18698B5BA0CF11C1406F325D3F294409 |
| docs/ROADMAP.md | 52F6A1F578923E8A18E6B8E1F179740D06AD00985AEB04AA86BDD58266FF7310 |
| src/TradeCore.Application/TradeCore.Application.csproj | 253B099EE2685A3BF812A35D4FF8B9D7D3F03217247218DDF913F4B2C323350D |
| tests/TradeCore.UnitTests/OfflineReservationTransaction.cs | 7E45210D38CFC56B0074D87FA2EAFD2C721D6484576175DA04F60ECCB09118FB |
| docs/PHASE5_STAGE3B1_B1_ACCEPTANCE_REVIEW.md | B21069C3D6732915B56150584E272A0D7A04408ACC47A87CD08B94D036C2EBFB |
| docs/PHASE5_STAGE3B1_B1_INDEPENDENT_REVIEW_HANDOFF.md | 11D84856EFFDF0FE47FE15CC30D0ED3BB0FACB829356CB00515997BB777119F3 |
| docs/PHASE5_STAGE3B1_B1_REMEDIATION.md | 126F4C5273244B231DA60CE6A31A1AF348DA9CCCC3F3A47B86192E64A5256E1C |
| docs/PHASE5_STAGE3B1_FIRST_SLICE_ASSIGNMENT.md | 859EEAF45440C1EBD1B436EEF381144F700D5BF61258B0F4BA4E939F917870BF |
| docs/PHASE5_STAGE3B1_FIRST_SLICE_IMPLEMENTATION.md | 23820990FF7A7C178B933CD6B265B605A85C09D1F5D2283682FD3D280175DC9C |
| docs/PHASE5_STAGE3B1_FIRST_SLICE_INDEPENDENT_REVIEW.md | 6FCBD9680DF16135641EC915750DFDC57C9280E0C4EE422165F1D0504C8DB5FF |
| docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_INDEPENDENT_REVIEW.md | 14475DBA286F27C4CF3DBE8C7D0515099CE7FE2A21D03B88B1B8B34B3F99F2C2 |
| docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md | 47D445B867E0F4BF2C85555183C79755AC3B8A0AFBE32B89B7CA89D7B007CFFF |
| docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RETENTION_IMPLEMENTATION.md | D69E7E98A28ACA833D27B72C07A72CDBCE188BD998A9FEAAD2A8D950B49B4973 |
| docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_SELF_AUDIT.md | 997F532BB62B19297A1028573D017A0C3B38B425CC1AE5DD64C32DF74E110C63 |
| docs/PHASE5_STAGE3B1_SUCCESSOR_PROFILE_IMPLEMENTATION.md | 5336B9E5FB7454BEE3A70BFB1F281E9D651803B1EB2D5A7A68974F259225BC8D |
| docs/PHASE5_STAGE3B1_SUCCESSOR_PROFILE_INDEPENDENT_REVIEW.md | 6203C5C01877D58E7184898B8044E8F52DF2A529CACBEE3746B82DC67774265D |
| docs/PHASE5_STAGE3B1_WORK_BUDGET_BYPASS_REMEDIATION.md | B73DC7663962DDDB0FAB487AD19F01D383FAE8D99B07B85B1D78153615816485 |
| docs/PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md | 5484230FEFC14EEEB95F7F8E73426CF96157193F5620E64CAAB5E2CDA52B19CD |
| docs/PHASE5_STAGE3B2_ARCHITECTURE_DATABASE_SECURITY_HANDOFF.md | 7DF62C33439551C6252BD808344C0AFCAA206CA1300CA07C08B459724FCA4965 |
| docs/PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md | 67E38B416BE77AFB4E1AAB6213F183DD9C570548CE5CCCF522455154EE87E434 |
| docs/PHASE5_STAGE3B2_DATABASE_DESIGN.md | 8F9D746C1DB570717C8B3B6407E0710134A3D1583D338D70D9EB6CC6F9DB852B |
| docs/PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md | 9BC81AAD027E80C064F6687A98CDDDB1308BF029E9A5A8C3715018873A0513AA |
| docs/PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md | CF6F4681AB8E19647CBF1DCE49652777360D2ED705454826D026D84038FA2F3C |
| docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md | 519BB78C797B4087DD1E5659B6E44F44568830FD7135A96C2734616C92C27A3C |
| docs/PHASE5_STAGE3B2_SECURITY_DESIGN.md | D7C7E478CA2E47F8F7A6C8446023F11D53BBB8992E51CA1603080AC860D16FB5 |
| docs/PHASE5_STAGE3B_OFFLINE_FINAL_ACCEPTANCE.md | E39EAA65601813F4D65CD354C6A15994582FFC4DC9A36E502D8690062D3F76F0 |
| docs/READ_ONLY_ACCOUNT_FOUNDATION_01.md | BD3782A9578B413EE9C429CF91530469B4FD74A346AF796F1E748D6B9BE7AD27 |
| docs/TRADECORE_MASTER_REQUIREMENTS.md | 67D5EDEC99B5A16DC1E6625BA086E9E5875167991A3F105C0DCB687769523799 |
| docs/TRADECORE_MASTER_REQUIREMENTS_RECONCILIATION_REPORT.md | Final SHA-256 in chat; self-reference excluded |
| src/TradeCore.Application/Accounts/AccountReconciliation.cs | F9AED7D96D16527997F4EBECFAE1B2BC05579924CBB2782AB4E5B244FA41ACEC |
| src/TradeCore.Application/Accounts/AccountSnapshotValidator.cs | ED7B076DA8D5A2E8AEDD09637D62CD6E8BACBB0B6D28BF48BE7BBE2710988201 |
| src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs | AB7CD30012FB3A4B678413ECB58AA63AFAAEAC2F826ED78681D94D515181BBD5 |
| src/TradeCore.Application/FinancialArithmetic/Reservations/EntryEligibility.cs | E207E0C57BB7DF2057B5C7D08D8139E982DA12D6B8CF11C5C2857ACADE0096E5 |
| src/TradeCore.Application/FinancialArithmetic/Reservations/EntryProfileHistoryConformance.cs | C4AD07786C92185417FDCA4E4FC72C428413FF2991DECC97CDC979976C2C9513 |
| src/TradeCore.Application/FinancialArithmetic/Reservations/ProtectedDependencyRetention.cs | D29194611787ECDC27977EB6F19EE6C27680B1BA00F85B090F128A58120303E1 |
| src/TradeCore.Exchange.Abstractions/AccountSnapshot.cs | CF06008ABE6F7C4CF830BAFCF438482A15FA11A0DA057EBBCAB8EE96D89F4CB4 |
| tests/TradeCore.UnitTests/AccountObservationFixture.cs | F92A0C73BCF50706C4C90E5F5221789AD0095E801270C0F6E4AF5494F487ED29 |
| tests/TradeCore.UnitTests/AccountProviderContractTests.cs | A83256869F8516E7FB09145E1332724378F41B0488CB079D60B401B52F6E12AF |
| tests/TradeCore.UnitTests/AccountReconciliationTests.cs | 1A4D971DCA1DA60655B7D25AF69F5A8E351D6F6144F63F3E16A367F6E8726067 |
| tests/TradeCore.UnitTests/AccountSnapshotValidationTests.cs | 8295D8C0689E6F204E9A534A4DABC22D89D9DD374C0CF8F752CFE6827F18AA70 |
| tests/TradeCore.UnitTests/EntryAttributionPinRemediationTests.cs | 854F6C8AD3F6EC40DDEE64E343F4E413DB688F26EDA3F6AC3C1BB81DDC60A6F0 |
| tests/TradeCore.UnitTests/EntryCancellationConformanceTests.cs | AD211F9C4C4C3E44DCB8F3CC7EDCE9B7D34C6E01C374A54CD6AA04372346BD89 |
| tests/TradeCore.UnitTests/EntryEligibilityTests.cs | 7D04E33DAB9B7A949C7FE38124C3BD5B130632932CF21C4FF9E8198925ADBAFE |
| tests/TradeCore.UnitTests/EntryProfileSuccessorTests.cs | D8DA2E08C02448E2B8A8693F4D0E5124D6884CE48EFAE11EDC70B3B73B6EFBB3 |
| tests/TradeCore.UnitTests/ProtectedDependencyRetentionTests.cs | 95FC4653E0B34DA73F28E95C6041B05DCDF8C75362402C9783D2B476758E1311 |
