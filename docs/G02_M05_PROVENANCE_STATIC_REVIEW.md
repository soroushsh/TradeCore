# G02-M05 provenance companion scoped static review

4 December 2026. Reviewer: separate nonauthor analysis agent `/root/m05_contract_analysis`. Author/exclusive shared-tree executor: chat `01a2419f-415e-7491-aa5e-7a49676bf248`. Owner explicitly allowed parallel independent analysis/preparation. Reviewer performed read-only source/contract inspection only: no files modified, builds/tests executed or PostgreSQL connections made. Author writes this record from the preserved reviewer messages.

Scope: selected retention-only contract versus original provenance and new TBS2/TOBL1/TOV1 companion implementation. This is not a full M05 review, database review, independently reproduced validation or mission acceptance. Accepted prior IR-01/IR-02 were not repeated.

Initial analysis confirmed no replacement-root writer belongs in the selected retention endpoint; positive validation of referenced protected obligations remains part of its coherent read. A mutable self-consistent obligation certificate alone is insufficient; the new wrapper binds its complete bytes in the original epoch and both original immutable receipt seals. Status stays opaque; existing PDR State alone determines Hold.

## Findings and recheck

1. **P2, wrapper byte floor:** Initial Charge counted three wrapper copies plus linked members. Snapshot supplies four copies (epoch certificate, dependency seal and both original receipt seals), plus linked members. Author corrected to `(4 + obligationCount) * wrapper.Length`, plus each certificate/vector carrier. Unit boundary verifies exact floor and one-unit-overbudget rejection.
2. **P2, identifier floor:** A fully linked certificate contains fifteen UUIDs plus MemberId. Author corrected the conservative floor to sixteen identifiers and fifteen UUID byte widths plus actual MemberId UTF-8 bytes. Unit positive case populates both optional IDs; PostgreSQL positive fixture also links actual owned position/protection rows.
3. **P3, field bound before allocation:** Generic string decoding previously permitted65,536 bytes before MemberId's256-byte check. Author added a TOBL1 field-specific bounded Blob read before UTF-8 decoding; malformed257-byte declared length is rejected before payload allocation.

Reviewer rechecked source and returned: “The three scoped findings are resolved by static inspection.” It found no further concrete issue in that recheck. Original epoch/both-seal equality, exact member/current-obligation equality, opaque status and retained-vector binding were inspected. SQL protection-link validation checks UserId, AccountId and exact PositionId because the historical FK alone contains UserId without AccountId. No permanent schema/grant change was made.

**Disposition:** these three scoped static findings are closed. Reported unit/PostgreSQL results are author evidence and were not independently executed. Full M05 acceptance, committed/authenticated durability, forced concurrency/final business-lock expiry and separately additive controlled-writer migration/review gates remain outstanding.
