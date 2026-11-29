# Independent review of P2 remediation: F1/F2 findings — original report archive

Archived 2026-11-29 (Asia/Dubai) during documentation synchronization. Source: Codex chat `01a22876-e6c6-7920-8868-76129a54b127`, assistant message `msg_033d981e86aae247016b0c69e88c4487d2b99216d40a4c81ca`, retrieved through read_thread. The complete available final report below is preserved verbatim as text; its claims, line anchors, historical paths, qualifications and verdict belong to that assignment. No original report text was reconstructed. Historical line anchors may move after additive documentation updates.

Current authority: **F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW**. Historical REQUEST CHANGES verdicts are preserved; neither remediation nor this archive supplies new acceptance. Newly proposed policies in the design report are **PROPOSED — PENDING OWNER APPROVAL**; recorded approved portions remain approved. See [current pending register](PHASE5_STAGE3B_PENDING_DECISIONS.md) and [synchronization record](DOCUMENTATION_SYNCHRONIZATION_20261129.md). The older report's no-file-change statement describes its original assignment, not this archival task.

<!-- BEGIN VERBATIM ORIGINAL REPORT -->

**REQUEST CHANGES**

The retained evidence is consistent and both original counterexamples are addressed. A transaction-closure race and an incomplete construction guarantee prevent acceptance.

**1. Repository and storage verification**

Verified `E:\Development\TradeCore`, branch `main`, HEAD `e4a52f8c3658d695412f7fb11c3c91764a51df6e`: **9 modified tracked files, 28 untracked files, 0 staged files, 1 worktree, 263 project files**.

Closing source hashes and working-tree inventory match the remediation checkpoint. At **22:06:40 Dubai time, 29 November 2026**, C: had **6,272,131,072 bytes free**, above the 5 GiB floor plus 256 MiB allowance.

Monitoring baseline and closing System record were both **179564**. No new relevant storage errors or diagnostic I/O failures were observed. Historical disk Event 7 records **179560/179561** remain preserved. These observations certify neither disk reliability nor independent backup integrity.

**2. Reviewer independence**

Within the available contribution history, I qualify as a nonauthor reviewer: I contributed to none of the original implementation, latest remediation, regression tests, retained validation commands/evidence, or latest implementation report.

I inspected the original implementation, prior independent review, and remediation execution records to check attribution; this statement is not based merely on a different chat or account label. Unavailable account history remains outside my attestation.

**3. P2-01 — Original publication bypass corrected; construction requirement incomplete**

The ordinary public API now prevents arbitrary construction, property replacement and record cloning. Nested sealed records, immutable strings, `BigInteger`, and readonly `MoneyUnits` provide no ordinary mutable-payload alias.

`IsValidFor` recomputes preparation and compares previous state, next state, resource delta, domain, aggregate version and fence. The offline `Stage` invokes it before provisional mutation and creates the receipt from the validated request/next state.

The original grant-10/positive-100-delta forgery therefore rejects. Reflection regressions meaningfully exercise staging defenses across all four dimensions; they establish no authentication boundary.

However, the internal constructor itself performs no preparation validation. Finding F2 below addresses this explicit acceptance requirement.

The participant retains no independent commit or publication authority.

**4. P2-02 — Satisfied within the conservative offline model**

[ReservationAccountingDomain](E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:24) identifies the complete four-dimensional domain through exact **ProfileId/ProfileVersion/ProfileHash** equality. Hash comparison is case-sensitive; accepted hashes require uppercase hexadecimal syntax.

Different epoch IDs can share an equal profile triple. Any incompatible ID, version or hash rejects admission. Consume/release retain the pinned epoch and require matching domain; original receipts resolve before present-domain checks.

The backing domain remains readonly through exhausted and restored balances. No conversion, rounding or automatic rebinding exists. The report explicitly requires the trusted financial caller to bind currency, book quantum and resource-unit definitions. This adequately states the offline obligation without claiming authentication or physical certification.

**5. Partial-staging failure review**

All **nine** retained cases cover Admit, Consume and ReleaseUnused, each failing after provisional state, receipt, or availability/version mutation.

Their assertions substantively check rollback-only behavior, refusal of subsequent staging/publication, preservation of prior committed operations, discarded earlier provisional operations, unchanged financial marker, fresh retry and receipt replay.

Those sequential fault cases are supported. They do not cover the overlapping lifecycle schedule in F1.

**6. Multi-participant failure review**

All **three** cases stage a synthetic financial obligation and then fail its validation during caller commit. They verify unchanged committed state, receipts, availability, version and marker, transaction closure, successful fresh retry and replay.

For the inspected throwing validators, validation finishes before publication begins. Publication uses field assignments without intervening user callbacks. The callbacks are explicitly trusted preparation/validation actions; this is narrow simulation evidence, not a general transaction protocol or PostgreSQL guarantee.

**7. Financial invariant review**

For normally sequenced operations, source inspection supports:

- Exact four-dimensional accounting and nonnegative availability.
- `Granted = Remaining + Consumed + Released`.
- Account conservation, with no refund of consumed resources.
- Immutable epochs/receipts and protected unused-release restrictions.
- Parent lifetime grants, no automatic recycling, and admission-only direction policy.

Accepted arithmetic/provider files are byte-preserved. Beyond-decimal and unequal-dimension assertions remain substantive. F1 creates an exception to the publication/conservation guarantees.

**8. Ownership, replay, CAS and fencing**

Complete user/account/venue ownership is checked before resolution. Existing-state operations require full identity equality; changed requests sharing an operation key conflict.

Receipt-first behavior precedes current-state CAS/policy checks, subject to request validity, ownership and fencing. Independent competing transactions face account CAS and writer-fence checks at publication.

These are trusted-host consistency checks. They do not authenticate callers. Same-transaction lifecycle exclusion remains defective under F1.

**9. PR-16 and future requirements**

PR-16, parent/stage/source/mode/leg identities, ONE-WAY V1, and declarative aggregate-admission extensions remain intact.

Staged entries, Hedge Mode, Cross Margin, Forex, exchange adapters and live execution remain preserved future requirements. Their production behavior has neither been removed nor prematurely implemented.

**10. Independent raw test and provenance verification**

I parsed retained raw TRXs and compared distinct IDs and saved identity records:

| Retained execution | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Pre-fix reproduction | 0 | 2 expected | 0 |
| Targeted Debug | 89 | 0 | 0 |
| Complete Debug | 1,411 | 0 | 0 |
| Complete Release | 1,411 | 0 | 0 |

Debug/Release identities match. All **1,372 baseline IDs** remain; **39 are new**, with zero missing IDs. Overlapping selections are not additive.

The actual pre-fix failures were:

- Forged admission: expected availability **100**, actual **200**, in every dimension.
- Incompatible profile: expected **Rejected**, actual **Prepared**.

All three retained build logs report zero warnings/errors. Existing reservation-test changes only establish explicit compatible fixtures; prior assertions remain intact.

Independent hashing and metadata inspection verified:

- **261** preserved entry source files.
- **928** preserved entry artifacts, totaling **105,108,213 bytes**.
- **8** pre-fix DLL/PDB pairs and **150** source-document matches.
- **16** final DLL/PDB pairs and **300** source-document matches.
- Explicit SDK/virtual generated-source exclusions: **2 pre-fix, 4 final**.
- **254** unrelated project files and **990** earlier evidence files unchanged.
- All **1,575** sealed-manifest entries match; only the manifest itself is unlisted.
- All **263** current project files match the final source manifest.

The PowerShell wildcard inventory mistake is transparently retained. Recomputed ordinal-prefix counts and source hashes support its correction without evidence of repository drift.

This establishes internally consistent local provenance, not immutable historical execution attestation.

**11. Documentation and scope compliance**

The exact recovered shared agreement was inspected and remains unchanged. All four shared documents preserve their historical tails. The nine changed project paths match the remediation inventory.

Documentation consistently states **pending independent review**, preserves Phase 5 incompleteness and does not advance the roadmap.

This review changed no files and created no evidence directory. No builds, tests, database access, credentials, installations, Git mutations, historical-repository access or trading occurred.

**12. Remaining findings**

**F1 — P2: Transaction closure is checked outside the publication lock.**

Locations: [Stage entry](E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:82), [Commit/publication](E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:133), and [Rollback](E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:152).

Reproducible source-level schedule:

1. Prepare a valid admission of 10 against availability 100.
2. Let `Stage` pass `EnsureActive`, then pause before acquiring `backing.Gate`.
3. Commit the same transaction. Commit publishes its dictionary references and ends it.
4. Resume `Stage`. It acquires the lock without rechecking closure and mutates those now-published dictionaries.

Committed state/receipts can then contain the grant while committed availability remains **100** and committed aggregate version remains **0**. The local availability/version updates do not update those backing fields.

Similarly, a `Commit` paused after its outside-lock closure check can publish after another thread completes `Rollback`.

Affected guarantees: transaction closure, provisional isolation, account conservation, receipt/state/version atomicity and rollback. The API currently neither rejects overlapping lifecycle operations atomically nor states an enforced exclusive-use contract. Retained concurrency tests exercise separate transactions, not this schedule.

This finding concerns the offline test authority. It is not a production exploit claim. The schedule was traced, not executed.

**F2 — P3: Internal construction bypasses the claimed validated-preparation boundary.**

Location: [PreparedReservationChange constructor](E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:77).

Any code in the application assembly can construct a prepared object containing a valid grant-10 next state and arbitrary positive-100 delta. The constructor simply assigns its arguments; it performs no validation.

Current staging revalidation rejects that object, so the original publication vulnerability is closed. Nevertheless, the requested guarantee that internal construction cannot accidentally bypass preparation validation is unmet. Restrict construction to a validation-controlled path while retaining independent staging checks.

**13. Review limitations**

No new reproduction, build or test was executed. F1/F2 are source-derived findings.

Fresh execution would require separate authorization for deterministic lifecycle regressions, any associated source/test changes, and bounded offline builds/tests under the existing storage gates.

Production authentication, financial integration, PostgreSQL durability/isolation, crash recovery, physical certification and independent backup integrity remain unverified and outside this acceptance scope.

**14. Exact independent verdict**

**REQUEST CHANGES**

**15. Recommended next separately authorized task**

Authorize narrowly scoped remediation of atomic transaction closure and validation-controlled prepared construction, with deterministic regressions and retained offline validation, followed by fresh nonauthor review.

Work is stopped pending owner authorization.

<!-- END VERBATIM ORIGINAL REPORT -->

