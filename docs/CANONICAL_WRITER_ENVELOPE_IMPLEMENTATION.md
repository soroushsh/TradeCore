# TC-EX-G02-M02 — Canonical writer envelope and golden vectors

2026-12-04, Asia/Dubai. **IMPLEMENTED AND AUTHOR-VALIDATED — PENDING INDEPENDENT REVIEW.**

## Authority, prerequisites and checkpoint

The current owner assignment (attachment `811c5103-d493-44b7-9e21-3adeab6ca6c5/Pasted text.txt`) explicitly accepts G02-M01-A/R1 and authorizes full G02-M02 implementation and offline validation. The accepted checkpoint is also recorded in the recovery independent-review report and the leading six shared documents. Its ConfirmedFlat prohibition and accepted fingerprints are preserved. This assignment supersedes historical “do not start G02-M02” directions only for this mission.

Actual entry: `E:/Development/TradeCore`, branch `main`, HEAD `96cc321425c24d903e2dc243f636849eddf62b84`, one worktree, zero staged files, 326 Git-enumerated tracked/nonignored untracked files, seven modified tracked paths and ten untracked paths. All were incoming. App inventory showed this implementation chat active and the preceding remediation-review chat idle; no other writer, reviewer or subagent was dispatched. One sequential writer performed edits and validation. Source edits ended before final validation; starting/ending source fingerprints match.

The exact mission card is in execution phases section 6, G02-M02. Section 11's original recommendation and the Stage 3B.2 handoff remain historical; their codec dependency is now addressed by the explicitly authorized [fourteen-field contract](CANONICAL_WRITER_ENVELOPE_CONTRACT.md). That contract freezes the selected files, requirements, dependencies, scope, exclusions, byte grammar, bounds, tests and review gate. Current assignment permits the isolated O10 codec slice; it does not select an owner-only financial, security, production or database policy. No such decision was needed for this pure artifact. Wider O10 and S01–S04 remain open.

## Implemented behavior

One `TCWE` v1 outer envelope carries either the original exact-reduce-fill-v1 payload or PDR-S1 with PDR-W1 metadata. Immutable records retain user/account/venue scope, namespace/key, source/signal/fill/order-generation, parent/stage/position/mode/leg/epoch, original profile ID/version/hash, ordered expected business versions, pinned revision/exact-ratio facts, observed/deadline UTC times, all ten capture/private-plan/cumulative work components, original payload bytes and inner SHA-256. These are supplied facts, not authenticated capability objects.

The codec explicitly pins big-endian fixed integers and RFC/network UUID bytes, scalar type/presence tags, strict UTF-8 without normalization/replacement, NULL versus empty, minimal signed two's-complement components, normalized ratios, UTC Unix 100ns ticks and closed ordered collections with exact per-item lengths. Noncanonical, unknown, incomplete, duplicate, reordered, over-bound or mismatched payload-hash input throws before any result is returned. Decode additionally requires an exact expected owned scope from its caller and parses a detached bounded byte image. The inner payload remains opaque: this codec neither certifies its validity nor changes its encoding.

`WriterCodecBudget` atomically prepays a fixed conservative logical reservation per encode/decode/full-byte comparison. A caller shares the monotonic budget across operations; there is no reset, refund, child budget or input-seed override. Representation ceilings and the conservative bit-work reservation are in the contract. Exhaustion leaves the counter unchanged; later semantic failure retains the charged reservation. These are offline format/resource bounds, not production admission limits, physical-memory certification or real-time measurements.

PDR cumulative work cannot fall below either established capture or private-plan component floor, even if another component increases. The codec does not independently derive inner work: original participants must still enforce their own capture/private/stage/commit floors. Original work cannot pay for codec work. Reduce-fill has no PDR floor and rejects nonzero PDR fields. ONE-WAY/null leg and variant-specific fields fail closed; the module grants no Grow/ReplaceEpoch, ConfirmedFlat or financial consume/release authority.

The outer SHA-256 uses its own explicit domain plus all outer bytes. Full-byte equality takes no hash and compares complete bounded bytes. Neither equality nor a digest establishes authorization, commitment, source uniqueness, fresh restore state or idempotent persistence. Original registries/inner semantic validators and a future authorized transactional caller remain required. No runtime, API, Domain, Infrastructure, database mappings or existing finance algorithms were changed; Application owns the pure codec.

## Golden corpus and test evidence

Four checked-in vectors contain logical inputs, exact hex, expected digest and named byte offsets. The independent Python standard-library producer uses explicit `struct`, UUID network bytes, signed integer conversion and hashlib; it imports no codec and never consumes C# output. It was generated after the first implementation draft and pinned before final verification, not retrospectively derived from passing codec output. A final producer rerun reproduced its SHA-256 exactly (`vectors-reproduction.json`). It uses already bundled Python; no installation occurred. Default `python --version` was unavailable through the Windows alias, so the bundled runtime was used.

The vectors cover both variants, absent/present/empty fields, non-ASCII and decomposed Unicode, embedded NUL, UUID order, signed/zero/normalized ratios, both timestamp endpoints, profile UInt32 maximum, maximum signed 512-byte integers and inclusive PDR work 100000. Test-only payloads in the corpus are opaque transport examples, not semantically valid inner financial requests. A separate composition case reads an actual existing PDR-S1 canonical image without altering the production exporter and proves exact byte/capture-floor retention. Existing exact JSON/canonical integer conventions are checked against the new exact-value transport.

84 new focused cases also cover every truncated prefix, trailing data, foreign user/account/venue, empty UUIDs, bad tags/presence, malformed UTF-8/UTF-16, text byte versus character bounds, counts/item lengths, unknown/duplicate/reordered keys, integer sign padding/magnitude, invalid ratios, time overflow/non-UTC input, profile/grammar substitution, every work-floor component, inclusive/one-over work and payload boundaries, tampered hashes, detached results, null/default shapes and 24 competing operations against an eight-operation shared budget. There are exactly eight successful reservations with deterministic bytes.

## Final validation

SDK **10.0.404**, installed dependencies only, `--no-restore` throughout. Evidence directory: `bin/CanonicalWriterEnvelope-20261204/`. `validate.ps1` and `commands.json` retain all ten final expanded commands, arguments, UTC start/end times and exit codes; each has a separate log. TRX files contain exact parameterized identities/outcomes.

| Check | Debug | Release |
|---|---|---|
| `dotnet build TradeCore.sln -c CONFIG --no-restore` | exit 0; 0 warnings, 0 errors | exit 0; 0 warnings, 0 errors |
| Focused unit project, `--no-build --no-restore --filter FullyQualifiedName~WriterEnvelopeCodecTests` | exit 0; 84 passed, 0 failed/skipped | exit 0; 84 passed, 0 failed/skipped |
| Complete unit project, `--no-build --no-restore` | exit 0; 1996 passed, 0 failed/skipped | exit 0; 1996 passed, 0 failed/skipped |
| `dotnet build tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c CONFIG --no-restore` | exit 0; 0 warnings, 0 errors | exit 0; 0 warnings, 0 errors |

Both `dotnet format whitespace TradeCore.sln --no-restore --verify-no-changes --include [three new C# paths]` and `dotnet format analyzers TradeCore.sln --no-restore --verify-no-changes --severity warn --include [same paths]` exit 0 with no diagnostics. Whitespace application was limited to those same new files before final validation. Integration tests, database-dependent tests, API/browser startup and PostgreSQL operations were **NOT EXECUTED**. No integration runtime/DB acceptance is claimed.

`audit.py`, `audit.json` and `test-identities-{Debug,Release}.json` compare all **1912** previously accepted stable IDs, exact names and outcomes from `OwnedReservationRecovery-R1-Independent-01a23df8/unit-{CONFIG}.trx`. All are preserved; exactly **84** new cases are the focused set; focused cases are included in 1996, not added to it. Debug/Release identity/name/outcome sets match. Existing 1912 includes the earlier 1906/1825 history; none of those tests or outcomes was renamed, removed or weakened.

### Retained development diagnostics

Development logs and TRX remain distinct from final evidence. Initial Application Debug build exited 1 with one namespace-collision error and nine new nullable warnings; the new namespace was renamed to `Envelopes` and validation flow annotated, without touching existing code. The second Application build passed, zero warnings/errors. Initial unit build exited 1 for an incorrect test reference to nonexistent `Rational.Zero`, corrected to the existing constructor. First development focused run exited 1: 78 passed/2 failed; xUnit also reported a duplicate new test identity because attribute metadata replaced invalid lone surrogates. Those inputs are now constructed at runtime from integer parameters. Second development focused run exited 1: 83 passed/1 failed plus one nullable warning; the test helper enumerated a default ImmutableArray while checking preservation. Its identity assertion now uses structural handle equality and explicit intentional-null handling. Third development focused run passed 84, zero failures/skips/warnings. These were newly authored test/compile corrections, not historical test failures. Final validation uses the later frozen source and all diagnostics above remain preserved.

## Exact mission file inventory

Seven new files:

- `src/TradeCore.Application/FinancialArithmetic/Encoding/WriterEnvelope.cs`
- `src/TradeCore.Application/FinancialArithmetic/Encoding/WriterEnvelopeCodec.cs`
- `tests/TradeCore.UnitTests/WriterEnvelopeCodecTests.cs`
- `tests/TradeCore.UnitTests/Fixtures/generate_writer_envelope_vectors.py`
- `tests/TradeCore.UnitTests/Fixtures/writer-envelope-v1.json`
- `docs/CANONICAL_WRITER_ENVELOPE_CONTRACT.md`
- `docs/CANONICAL_WRITER_ENVELOPE_IMPLEMENTATION.md`

Twelve existing files changed:

- `tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj`: one additive None/CopyToOutputDirectory entry for the golden fixture; no reference/package changes.
- `docs/TRADECORE_EXECUTION_PHASES.md`
- `docs/TRADECORE_MASTER_REQUIREMENTS.md`
- `docs/PROJECT_STATUS.md`
- `docs/ROADMAP.md`
- `docs/DECISIONS.md`
- `docs/DEVELOPER_HANDOFF.md`
- `TRADECORE_HANDOVER_CODEX_02.md`
- `docs/PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md`
- `docs/PHASE5_STAGE3B2_DATABASE_DESIGN.md`
- `docs/PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md`
- `docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md`

The eleven documentation updates are additive prefixes; every incoming byte remains an exact suffix. `entry-files.json`, exact `.before` document copies, final mission fingerprints and `audit.json` verify **314 untouched incoming files**, all eleven historical document suffixes, source stability during validation and **175** separately snapshotted historical recovery evidence files. The recovery evidence snapshot was taken after development validation; it is not misrepresented as a pre-development whole-bin snapshot. No earlier evidence path was used as an output destination. Ignored build outputs necessarily update during builds; no byte-preservation assertion covers those ordinary output binaries. The retained evidence scripts/logs/snapshots in this mission's unique bin directory are additional ignored review artifacts, not staged project files.

## Dispositions, limits and next handoff

WE-01: selected the isolated O10 codec slice under current owner authority; broader O10 remains OPEN. WE-02: TCWE v1 exact constants/tags/order and a fixed conservative prepaid resource model are engineering decisions for independent review, not production financial defaults. WE-03: preserve original opaque inner bytes/profile/epoch and ten PDR-W1 component floors; no financial meaning/authenticity is inferred. WE-04: author validation complete; independent acceptance is pending. This session `01a23e09-fa2b-72c0-bdd9-df173626d251` authored the contract, implementation, tests, corpus and original validation and cannot independently accept them. An eligible same-team nonauthor must establish actual scoped contribution independence and review exact fingerprints/corpus/raw evidence. No third team or external reviewer is required, and no reviewer was automatically dispatched.

Next action is that independent G02-M02 review. The exact subsequent roadmap mission is **TC-EX-G02-M03 — Executable schema and privilege specification**, only after codec acceptance and the selected O10/S01–S04 decisions; it is not started. DB03/DB04 and AC06/AC07 have new offline representation/retention evidence only; DB16/DB17 schema/routines, durable replay/source uniqueness and installed database enforcement remain unimplemented/unverified. DB18 codec evidence is author-validated, pending review. Historical acceptance rows remain untouched beneath additive checkpoints.

Final repository checkpoint remains `main / 96cc321425c24d903e2dc243f636849eddf62b84`, one worktree, zero staged files; no stage, commit, reset, stash or branch switch. There are 333 Git-enumerated files (326 entry + seven new). Incoming recovery/account work remains separate from this 19-file mission delta. Phase 5, broader O06–O10/D06/D12/S01–S04, MR-AT-29, historical allocation cause and production/live gates retain their previous limits. No credential/DB/exchange access, software installation, disk diagnostics/repair/cleanup/deletion, trading or deployment occurred. **STOP after G02-M02 documentation synchronization; no later mission begins.**
