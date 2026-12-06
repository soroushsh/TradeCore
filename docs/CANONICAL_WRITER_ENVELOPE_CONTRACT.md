# TC-EX-G02-M02 — canonical writer envelope v1

Status: implementation contract, 2026-12-04, Asia/Dubai. Independent acceptance pending.

The current owner assignment explicitly authorizes specifying and implementing G02-M02 after accepted G02-M01-A/R1. This is the narrowly authorized O10 **offline codec slice** of the mission card, not approval of the wider transaction/schema/security/principal-trust design. No writer is enabled. Section 11's historical account/recovery recommendation is superseded by this assignment for this slice only.

## Fourteen-field assignment

1. ID/title: TC-EX-G02-M02 — Canonical writer envelope and golden vectors.
2. Objective: one deterministic bounded outer byte contract, detached from IO and financial authority.
3. Requirements: TC-MR-Q01/Q03/Q05–Q06; DB03–DB04/DB16–DB18, AC06–AC07, restricted to representation and original identity/work retention. DB16/17 schema/routines and durable replay remain future gates.
4. Reuse: CanonicalInteger/ExactJson conventions (strict exact components), Rational, original exact-reduce-fill-v1, PDR-S1/PDR-W1 and ProtectedDependencyWork. Their bytes and algorithms remain unchanged.
5. Files: Application/FinancialArithmetic/Encoding/{WriterEnvelope,WriterEnvelopeCodec}.cs; UnitTests/WriterEnvelopeCodecTests.cs and Fixtures/writer-envelope-v1.json; this contract and implementation report. Shared documentation receives additive checkpoints.
6. Prerequisites: recorded G02-M01-A/R1 acceptance verified at main/96cc321425c24d903e2dc243f636849eddf62b84. Current assignment supplies codec implementation authority; broader O10 remains open. Same-worktree sequential writer, no delegated agent.
7. Scope: one outer format, two explicitly tagged carriers for the existing reduce-fill and retention-only inner grammars. Fixed owned/source/target/profile/expected-version/fact/time/work fields; encode, strict decode with expected owned scope, full-byte equality, domain-separated digest, independent golden corpus.
8. Exclusions: inner parsing/re-encoding, financial validation, generic financial writer, database/schema/API/runtime registration, durable idempotency, authentication, releases/consumption/new grants, live calls and all other missions.
9. Checks: pinned golden bytes/digests, independent producer, roundtrip, Unicode/NULL/UUID/time/integer/ratio/count/size/order/version/truncation/overflow, component work floors, immutable atomic failure, concurrent shared-budget use; focused/full Debug/Release, solution/integration builds and scoped format/analyzers.
10. Invariants: original full bytes/profile/epoch and all ten PDR-W1 components retained; hashes never replace identity. No budget derived from supplied work seeds. No financial mutation or inferred authority/freshness/flatness.
11. Acceptance: exact constants/order/tags below; canonical bytes roundtrip unchanged; malformed/noncanonical/over-budget input rejects before publication. Owned decode cannot publish foreign scope. Golden producers agree.
12. Documentation: seven requested shared documents, Stage 3B.2 handoff/database/register/matrix, contract, corpus and implementation evidence/report.
13. Review: eligible same-team nonauthor must review exact code/corpus/fingerprints/evidence. This author cannot accept its own work.
14. Done: implementation/author validation and synchronized handoff; independent acceptance remains explicitly pending until separately performed. Stop at G02-M02.

## Exact binary grammar

All multibyte fixed numbers and lengths use **big endian**. Header: ASCII `TCWE` then unsigned 16-bit version **1**. There is no platform/native endian encoding.

Every subsequent scalar starts with one type byte and one presence byte. Type tags: UUID=1, UTF8=2, signed integer=3, ratio=4, UTC time=5, bytes=6, collection count=7, unsigned 32-bit=8, signed 64-bit=9. Presence is exactly 0 (NULL, no body) or 1. Required fields reject 0. Collections are required. No extension/trailing bytes are allowed.

UUID: 16 RFC 4122/network-order bytes, nonempty. UTF8/bytes/integer: unsigned 32-bit byte length followed by exactly those bytes. UTF8 uses throwing validation, no BOM removal, Unicode normalization, trimming, case folding or replacement; embedded NUL is retained. Identifiers are nonempty except optional source revision, whose NULL and empty encodings differ. Integer: minimal signed two's-complement big endian; zero is one `00` byte, redundant sign extension and zero-length reject. Maximum **512 encoded bytes**, including sign (not a universal economic bound). Ratio body: two required tagged integers, positive denominator and gcd(abs(n),d)=1; zero is 0/1. This preserves CanonicalNumbers/ExactJson exact-value conventions without changing their text encodings.

Time body: signed 64-bit **100ns ticks since 1970-01-01T00:00:00Z**, inclusive .NET UTC year 1 through year 9999 bounds (-621355968000000000 through 2534023007999999999). Encode rejects nonzero offset instead of silently converting. Null deadline is distinct from a time. Times do not prove freshness or ordering.

Collections: tagged count, then for each item a raw unsigned 32-bit byte length and that item's exact fixed grammar. Counts at most **32**; keys are closed numeric enums and must be strictly ascending, no sorting, duplicates or unknown keys. Expected-version keys Account=1, Parent=2, Position=3, Order=4, Reservation=5; fact keys Instrument=1, FeeSchedule=2, SlippageSchedule=3, RiskPolicy=4, DependencyHistory=5. Version item = tagged U32 key, tagged nonnegative integer version. Fact item = tagged U32 key, required UTF8 revision, required ratio value. These are supplied pinned facts, not authenticated financial instructions.

Fixed field order (groups introduce no extra bytes):

1. Scope: user UUID, account UUID, venue-account UUID.
2. Operation: namespace UTF8, idempotency key UTF8, action U32 (1 ReduceFill, 2 RetainProtection).
3. Origin: source UUID, optional signal UUID, optional fill UUID, required order-generation UUID, optional source-revision UTF8.
4. Target: parent UUID, optional stage UUID, optional position UUID, mode U32 (only 1 ONE-WAY), optional leg UUID (must NULL), epoch UUID.
5. Original profile: ID UTF8, positive version U32, hash bytes (exactly 32).
6. Expected-version collection; pinned-fact collection.
7. Observed UTC time; optional deadline UTC time.
8. Inner grammar UTF8; optional work grammar UTF8.
9. Capture floor, private-plan floor, cumulative work: each ten required tagged I64 components in PDR-W1 order Nodes, Edges, Records, Identifiers, IdentifierBytes, Bytes, Vectors, StagePasses, CommitPasses, Checks.
10. Original inner payload bytes (1..262144); payload hash bytes (32, SHA-256 over original inner bytes).

Variant 1 requires exact-reduce-fill-v1, NULL work grammar, nonnull position/fill; all work fields zero. Variant 2 requires PDR-S1/PDR-W1, nonnull stage and NULL origin fill. Each work vector must satisfy existing PDR-W1 <=100000 inclusive, with cumulative componentwise >= both capture and private-plan floors. These are established supplied floors, not proof they cover actual inner capture/planning; original participants must independently derive/enforce their floors. Codec cannot certify arbitrary inner bytes as valid finance. No caller work seed reduces codec costs.

## Resource and identity contract

Hard engineering ceilings for this offline format: **1048576 total bytes**, **256 UTF8 bytes** per text, **512 integer bytes**, **32 items** per collection, **262144 payload bytes**. These are representation rejection limits, not production D06/D12 or physical memory/time certification. No storage typmod or financial policy is selected. Callers must provide one shared monotonic `WriterCodecBudget`; every encode/decode/full-byte comparison prepays **10000000000000 logical work units**, atomically, before validation, allocations or hashing. Exhaustion leaves its counter unchanged and publishes no output. Successful reservation is not refunded on later rejection. There is no child/reset/seed API. This conservative fixed schedule reserves 32MiB of byte scans/copies/hashes plus 32 ratios * 4 * 4096^3 bit-work units and fixed overhead (<10^13). For each bounded 4096-bit pair, two Euclid normalizations are reserved at up to 2*4096 iterations each and a conservative quadratic bit-sweep per remainder. The closed key set currently permits only five ratios, below that 32-item reservation. The schedule is a logical upper reservation, not an allocation measurement. Integer length checks precede BigInteger construction/GCD; text length checks precede UTF8 scan; counts and total bytes checked before traversal/output allocation. Fixed bounded two-pass encoding sizes output before allocating it. Decode returns only after end-of-input and complete semantic checks. The budget is thread safe; codec state is invocation-local.

Digest: SHA-256 over ASCII `TradeCore.WriterEnvelope.SHA256.v1` followed by one zero byte and the complete outer bytes. Hex presentation is uppercase. Digest is corruption evidence only. Full-byte equality scans both bounded complete byte sequences; no hash parameter or hash shortcut exists. Expected owned scope is mandatory on decode; this is consistency checking, not authentication. Caller must obtain it from authenticated backend state and enforce original historical profile/grammar availability before financial use. No claims of commitment, uniqueness, independent freshness or former-writer isolation follow.

The checked-in JSON corpus pins logical inputs, bytes and digests before final validation. It was generated independently after the first implementation draft; it never consumes codec output. Golden bytes come from a separate Python standard-library producer using explicit struct/UUID/integer/hash operations, not this codec. Neither producer selects production defaults. Any future wire change requires a new version and separately reviewed vectors.
