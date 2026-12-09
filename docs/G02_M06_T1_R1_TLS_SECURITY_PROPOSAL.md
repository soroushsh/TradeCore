# T1-R1 isolated TLS and client-authentication proposal

7 December 2026. **DESIGN ONLY; execution WITHHELD.** The human selected “VerifyFull TLS with dedicated run certificates” in response to a question expressly limited to the next security proposal. That choice does not authorize certificate generation/access, database connection, bootstrap, services, SQL, role changes or credential custody. No such operation occurred.

The candidate client component now fixes localhost:55435, VerifyFull with PostgreSQL SSL negotiation, SCRAM-only requested authentication and disabled GSS encryption. It supplies explicit dedicated root/client certificate/key paths. This makes the generated unopened connection settings deterministic at those boundaries. It does not establish a TLS session, prove a certificate or authenticate supplied identity DATA. Existing accepted A3 and default5432 guards remain unchanged; this component is unregistered.

| Proposed artifact | Exact proposed location / binding |
|---|---|
| Run root | C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51 |
| Dedicated trust anchor | certificates/ca.crt beneath that root; actual fingerprint/issuer/validity UNKNOWN |
| Client certificate | certificates/{closed-login}.crt; one distinct certificate per runner/service/operator login |
| Client key | certificates/{closed-login}.key; same dedicated run, no ambient home-directory fallback |
| Closed logins | tradecore_paper_test_runner; tradecore_financial_test_service; tradecore_financial_test_operator |
| Server name | localhost; proposed server certificate must authenticate this name, with appropriate server usage and approved chain |
| Server target | loopback only,55435,tradecore_paper_test,new isolated data directory; supplied system/database/login identifiers still unverified |

The future server policy proposal pairs hostssl SCRAM-SHA-256 with clientcert=verify-full for the exact database/logins and loopback addresses, denying other transport/identity paths. Do not select certificate-only authentication: the client deliberately rejects an unauthenticated/trust method and requires SCRAM. PostgreSQL supports combining certificate identity verification with a hostssl password method; clientcert=verify-full additionally checks certificate CN against the requested username or an explicit mapping. The proposal uses exact login CNs without a broad mapping. These are specifications, not installed configuration. [PostgreSQL18 HBA documentation](https://www.postgresql.org/docs/18/auth-pg-hba-conf.html).

Before executable approval, the exact isolated package must enumerate server/CA/client artifacts and fingerprints; SAN/CN/usage/chain/validity; private-key format, custody, ACL and authorized operator; revocation/replacement handling; binary identity; config bytes and startup/stop operations; effective role membership/inherited rights; fixture and complete SQL/grant/install deltas; rollback/commit impact and evidence redaction. No encrypted-key password provider or credential fallback is approved. No keys, certificates, environment values or secrets were read to prepare this proposal. Missing artifacts/pins/approval keep execution withheld; supplied DATA cannot fill these gaps.

Future authorized verification must include wrong CA/name/expired or missing certificate, wrong client login certificate, absent/wrong password, rejected non-TLS/GSS/trust/MD5/cleartext paths, unintended role inheritance and endpoint mismatch. Offline property assertions do not execute or accept these cases. No new numeric cryptographic policy, credential lifetime, production custody or infrastructure authority is inferred from this proposal.

Npgsql10.0.4 source confirms Options and certificate paths may use environment/default values when absent, and the public RequireAuth property is a method-list string. T1-R1 fixes a closed nonempty startup search path to suppress PGOPTIONS, explicit authentication/GSS policy and dedicated certificate paths. [Version-pinned connector](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/Internal/NpgsqlConnector.cs), [version-pinned builder](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/NpgsqlConnectionStringBuilder.cs). Other runtime filesystem/credential/transport guarantees require the later real isolated adapter and accepted plan; this proposal makes no claim of independence from every possible process setting.
