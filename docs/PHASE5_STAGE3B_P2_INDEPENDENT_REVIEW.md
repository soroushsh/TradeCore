# Original Stage 3B offline contract independent review — original report archive

Archived 2026-11-29 (Asia/Dubai) during documentation synchronization. Source: Codex chat `01a2281a-e8da-7fe2-a685-5f13b2aca604`, assistant message `msg_0dd4231b2a4b80f8016b0c5117bb4c87d28583b6a6a9440811`, retrieved through read_thread. The complete available final report below is preserved verbatim as text; its claims, line anchors, historical paths, qualifications and verdict belong to that assignment. No original report text was reconstructed. Historical line anchors may move after additive documentation updates.

Current authority: **F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW**. Historical REQUEST CHANGES verdicts are preserved; neither remediation nor this archive supplies new acceptance. Newly proposed policies in the design report are **PROPOSED — PENDING OWNER APPROVAL**; recorded approved portions remain approved. See [current pending register](PHASE5_STAGE3B_PENDING_DECISIONS.md) and [synchronization record](DOCUMENTATION_SYNCHRONIZATION_20261129.md). The older report's no-file-change statement describes its original assignment, not this archival task.

<!-- BEGIN VERBATIM ORIGINAL REPORT -->

**REQUEST CHANGES**

The retained validation evidence is consistent, but two contract issues prevent acceptance of the offline slice.

1. **Repository and storage verification**

   Verified `E:\Development\TradeCore`, branch `main`, HEAD `e4a52f8c3658d695412f7fb11c3c91764a51df6e`: nine modified tracked files, 26 untracked files, zero staged files and one registered worktree.

   C: remained above the 5 GiB floor, finishing at approximately 5.87 GiB free. The storage-event query found no matching events since the implementation’s recorded monitoring start. These observations do not certify storage reliability or backups. No historical repository was accessed.

2. **Reviewer independence**

   I did not author the three implementation/test files, their corrections or validation evidence in the available conversation history. I cannot attest to activity outside that history; independence is not inferred merely from opening this chat.

3. **Ownership and trust**

   The participant checks the complete user/account/venue owner before resolution. Existing-state operations require full identity equality; replay requires full immutable request equality. Nested records, strings and numeric value types present no ordinary mutable-payload aliasing issue.

   These checks validate identity consistency, **not authenticated authorization**. Ownership provenance, resource availability, release authority, exposure facts and parent headroom explicitly depend on the trusted financial caller.

4. **Transaction participation — P2 finding: prepared transitions can bypass validation**

   Locations: [public prepared-change contract](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:51), [public staging method](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:71), [test authority staging](/E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:99).

   **Affected invariant:** state, receipt and account-resource conservation.

   **Reproducible scenario by static inspection:** construct a valid admission request and matching next state granting 10 units, but construct `PreparedReservationChange` directly with a positive availability delta of 100. Supply the current aggregate version and fence. Calling the transaction’s public `Stage` directly passes its checks; caller `Commit` can publish the grant while increasing available resources.

   The participant normally computes the correct delta, but the public contract permits bypassing it. The staging implementation neither validates the supplied transition nor establishes an explicit trusted-preparer-only boundary.

   **Recommended correction:** make prepared changes constructible only through validated preparation, or require staging implementations to validate request/next-state/delta correspondence. State the boundary explicitly and add an offline misuse regression. This is an API integrity issue, not a claim that the trusted host can be secured against malicious replacement.

   Separately, the participant exposes no commit authority. The double demonstrates caller-controlled provisional state and publication. Partial staging exceptions and failure across multiple participants are not demonstrated; the synthetic financial marker is narrower evidence than a second failing participant.

5. **Receipt and concurrency**

   Receipt lookup precedes current version/head, epoch and direction-policy rejection, subject to initial request validity, ownership and writer fencing. Changed payloads conflict; identical requests replay without another resource debit. Staging repeats receipt checks before CAS.

   Account-wide publication CAS prevents both simulated competing transactions from publishing. Lost-acknowledgement behavior requires a fresh transaction resolving the original identity. These are in-memory simulations, not PostgreSQL isolation, rollback or durability evidence.

6. **Financial/resource conservation — P2 finding: aggregate profile compatibility is unspecified**

   Locations: [profile-dependent amounts](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:23), [unqualified aggregate availability](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:48), [admission comparison](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs:113), [shared backing balance](/E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:14).

   **Affected invariant:** meaningful resource conservation across pinned profiles.

   **Reproducible scenario by static inspection:** admit two independent reservations against one backing account using different profile IDs, versions or hashes. Both debit the same scalar logical/protected balances. Neither snapshot nor backing identifies the profile or unit domain of those balances, and admission performs no compatibility check. The test admission helper itself generates independent profile identities.

   The amounts are documented as opaque units of the pinned profile. Consequently, numeric subtraction alone cannot establish that reservations under different profiles consume comparable resources.

   **Recommended correction:** define and enforce a common accounting-unit contract across compatible profiles, or key availability by the relevant profile/resource domain. Reject incompatible admissions and test that rejection. Physical capacity certification remains deferred.

   Within a consistent unit domain, the inspected transitions preserve `Granted = Remaining + Consumed + Released` independently in all four dimensions. Consumption refunds nothing; authorized unused release refunds only its specified dimensions. Parent headroom retains lifetime grants, preventing automatic recycling. Protected release checks, immutable epochs and unsupported growth/replacement rejection are present. BigInteger accounting avoids fixed-width amount/version overflow.

7. **PR-16 extensibility**

   Parent/stage/source identities, admission-only LONG_ONLY/SHORT_ONLY/BOTH gates and explicit mode/leg fields preserve useful extension boundaries. The double rejects duplicate signal/parent/stage conflicts and unrelated same-instrument ONE-WAY parents.

   Those binding checks reside in the double; future implementations must preserve them explicitly. Full aggregate requirements remain declarative. No Hedge, Cross Margin, Forex or live execution implementation is required for this review.

8. **Tests and source/artifact evidence**

   Independently inspected the test source and raw evidence:

   | Retained final selection | Distinct IDs | Passed | Failed/skipped |
   |---|---:|---:|---:|
   | Targeted Debug | 50 | 50 | 0 |
   | Complete Debug | 1,372 | 1,372 | 0 |
   | Complete Release | 1,372 | 1,372 | 0 |

   Debug and Release IDs match; all 1,322 prior IDs remain. These overlapping totals are not additive.

   Verified all 261 source-manifest entries and 989 sealed-evidence entries against current files. Independently read portable PDBs and DLL debug identities: **16 matching DLL/PDB pairs, 298 matching source-document checksums and four explicit external/virtual exclusions**.

   Commands, environment guard, snapshots and intermediate results remain retained. Six build logs show success: the initial build has two warnings; the subsequent five have zero warnings/errors. This is consistent local provenance evidence, not independent immutable attestation.

   **No builds or tests were run during this review.** The finding scenarios above were traced through source, not executed.

9. **Remaining limitations**

   Production authentication, persistence, certified successor replacement, complete financial integration, real database concurrency/rollback, durable recovery, physical capacity and later product capabilities remain outside acceptance. The current evidence also lacks partial-staging fault injection and an explicit failing multi-participant transaction case.

10. **Exact independent verdict**

    **REQUEST CHANGES**

    The two P2 findings concern the stated offline contract boundary. They do not require implementing deferred production capabilities.

11. **Recommended next authorized task**

    Authorize narrowly scoped remediation of prepared-transition integrity and aggregate unit/profile compatibility, with offline regressions and staging-failure evidence, followed by a fresh independent review.

    No files were changed, no fixes were applied, and no later stage was started.

<!-- END VERBATIM ORIGINAL REPORT -->

