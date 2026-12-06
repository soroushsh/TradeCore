# Engineering audit evidence - verified delivery and archive identity

6 December 2026. The original 37-file audit delivery is complete at `main/3dff4392c44c86f2005c446f492146c697ed2046`, with original file bytes preserved and a clean working tree verified at delivery. Fresh fetch, `ls-remote` and GitHub REST API confirmed that SHA; the entry read-only check for this reconciliation confirmed the same local and remote SHA. The metadata-access contingency in the preserved index below is historical and resolved.

Original archive: [validation-evidence.zip](validation-evidence.zip), **6,664,925 bytes**. SHA-256, independently recomputed locally with Python and PowerShell:

```text
d18345a0c53a36ae2e4bfd7d06fd1e23b74d02521bb8dcc87d8a309e0e57ddea
```

The bytes equal both the archive blob in the delivered commit and the original external audit package. ZIP CRC checks pass for all 178 members. This verifies local archive identity and integrity; it does not supply independent engineering acceptance. The archive and its historical reports, failures, logs and TRX have not been regenerated or rewritten.

See [delivery reconciliation and Release exit attribution](DELIVERY_RECONCILIATION.md), [current project status](../../PROJECT_STATUS.md), [continuation](../../TRADECORE_CONTINUATION_CHECKPOINT.md) and the unchanged [execution report](../../TEST_EXECUTION_REPORT.md).

**M06 and G02 acceptance remain INCOMPLETE; Phase 5 independent acceptance and OP-IR-01 R1 remain PENDING.** Withheld suites remain WITHHELD. This documentation task executes no database or application tests and makes no release-readiness claim.

<details>
<summary>Original delivered pre-reconciliation document - preserved verbatim; current corrections above</summary>

# Engineering audit evidence - 6 December 2026

Audited base main/40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4. See [current status](../../PROJECT_STATUS.md), [continuation](../../TRADECORE_CONTINUATION_CHECKPOINT.md), [commands and outcomes](../../TEST_EXECUTION_REPORT.md), [code changes](../../CODE_CHANGES.md), [approval restrictions](../../POSTGRESQL_TEST_APPROVAL_REPORT.md) and [citext correction](../../CITEXT_QUALIFICATION_REMEDIATION.md).

validation-evidence.zip freezes original baseline/hash inventories, exact argument/UTC/native-exit logs, TRX including failures/skips, final2159unit/32TAOD1/311safe-integration results per configuration, direct allocation output, role/catalog/89-table read-only preservation, original documentation bytes, approval source snapshot, source delta and review-source copies/manifests. It contains no credentials or table contents. The same complete package is delivered to the owner outside the repository. This is author/audit evidence, not independent acceptance. The five skipped and all withheld suites remain explicit.

No production, migrations, extension installation, privilege changes or synthetic fixture commits occurred. Native fsync/capacity/crash claims remain unverified. Git delivery is contingent on metadata access and a fresh fast-forward remote check; see the separately recorded delivery receipt rather than assuming a commit/push from this evidence.

</details>
