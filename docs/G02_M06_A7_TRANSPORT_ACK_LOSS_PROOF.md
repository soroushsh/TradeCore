# M06-A7 — actual server transport COMMIT acknowledgement loss

**AUTHOR actual experiment verified; independent A7/full-M06 acceptance pending.** 8December2026.

Exact evidence: C:/Users/Tarahan/Documents/Codex/2026-12-08/tradecore-m06-application/faults/transport-commit-ack-loss-Debug/. Source-before manifest, native args/UTC/exits, actual test TRX, server/worker ancestry, staged barrier, actual backend/client-port mapping, relay counters, committed rows and recovery snapshots are preserved there.

The original operation f17937a1-2156-4022-aa8f-a312a5405f1c was newly charged once and provisionally staged in the real dedicated PostgreSQL cluster. An opaque owned IPv6-loopback relay forwarded encrypted traffic to the same actual owned cluster's IPv4 listener on55435. The unchanged T1 configuration explicitly supports either actual loopback server address; a test-only expected-address helper selected127.0.0.1. Actual end-to-end VerifyFull, dedicated client certificate, SCRAM and cluster/database/role/durability pins remained enforced. No TLS termination, private-key read, byte payload logging, hosts/firewall/service change or accepted T1/T2 source weakening occurred.

Before allowing COMMIT, the controller identified and armed only the financial connection through its actual backend PID/client-port mapping. An independent direct verified bootstrap session observed the genuinely committed original receipt/seal/retained/effects/account. The relay withheld78 encrypted server-response bytes and closed that exact flow. The unchanged driver returned UNKNOWN; the private host then denied original rollback proof and invocation reuse. The worker's actual test exited0, unlike the earlier deliberately killed process-fault workers (expected native1).

The owned cluster was immediately stopped and recovered with normal IPv4+IPv6 listeners restored. Public PostgreSQL/HBA configuration hashes were unchanged. The committed original financial/operational bytes were identical across actual crash recovery. Subsequent original inspection/charge returned no new permit, preserved exact original work/deadline/attempt/start and ended UNKNOWN/Held. Known current owned server PID15968; no active worker or financial transaction remains from this experiment.

Earlier active-transaction crash and committed process/application ACK-loss experiments remain separate genuine evidence. The latter had actually received driver COMMIT ACK and was never relabelled as transport loss. This new experiment supplies the previously missing transport observation. No independent execution/PASS, universal durability guarantee or full M06/G02/Phase5 completion is claimed.

Next: controlled compiled M06 migration/preservation/restore and remaining coverage/Release/full verification/self-review, followed by eligible human-manual acceptance. No financial retry or hold/resource release.
