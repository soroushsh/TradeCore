# Phase 2 local HTTPS verification

This checklist remains **unverified in a real browser** because the computer-use runtimes could not initialize. Do not include passwords, cookie values, authorization headers, or screenshots containing them in logs or reports. Use a dedicated test account and do not save its password in the browser.

The existing .NET localhost development certificate was trusted for the current Windows user and exported to the access-restricted `%LOCALAPPDATA%\TradeCore\https` directory. It contains a private key; do not commit, share, or print it. The following commands use existing packages and keep TLS validation enabled. Run each in a separate PowerShell window from the repository root, or use the already-running services if available:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/TradeCore.Api --no-build --no-launch-profile --urls https://localhost:7174
```

```powershell
Set-Location frontend/tradecore-web
$env:Path = 'C:\Program Files\nodejs;' + $env:Path
$certDir = Join-Path $env:LOCALAPPDATA 'TradeCore\https'
$env:NODE_EXTRA_CA_CERTS = Join-Path $certDir 'localhost.pem'
$env:TRADECORE_API_URL = 'https://localhost:7174'
npx next dev --hostname localhost --experimental-https --experimental-https-cert (Join-Path $certDir 'localhost.pem') --experimental-https-key (Join-Path $certDir 'localhost.key')
```

Do not bypass a browser certificate warning. Confirm both sites show a trusted connection before proceeding. The API has no cross-origin allow policy; browser actions go to Next.js and Next.js calls the API server-to-server. Session cookies are HttpOnly, Secure and SameSite Strict.

1. Open `https://localhost:3000/` and register a new dedicated test account. Confirm the registration notice, then sign in with that account. Confirm the sign-out control appears.
2. Reload the page and confirm the signed-in state persists. Change the language and confirm the selected language and text direction persist after reloading and after signing out and back in. This exercises the authenticated profile and preference endpoints.
3. In the browser's cookie storage for `https://localhost:3000`, inspect only the attributes of `tradecore-session` and `tradecore-refresh`: both must be Secure, HttpOnly and SameSite Strict. Do not copy or share cookie values.
4. To exercise refresh without waiting 14 minutes, delete only the `tradecore-session` browser cookie, leaving `tradecore-refresh` intact. Change the language. Confirm the action succeeds, a new session cookie appears and the signed-in state survives a reload. The backend should record one revoked refresh token and one active replacement for this account; use the query below before and after the action without displaying token hashes.
5. Sign out. Confirm the sign-in form returns and the session cookies are removed. The same query should show no active refresh token for the account if this was its only session. An already revoked refresh token must not work; automated integration tests separately exercise replay rejection.
6. In a fresh private browser session, open `https://localhost:7174/api/v1/users/me`; confirm HTTP 401. Also confirm no browser certificate warning appears.

For steps 4–5, use your normal authenticated PostgreSQL client and replace `<test email>` with the test account email. The query deliberately returns counts only; never select `TokenHash`:

```sql
SELECT COUNT(*) FILTER (WHERE r."RevokedAtUtc" IS NULL AND r."ExpiresAtUtc" > now()) AS active,
       COUNT(*) FILTER (WHERE r."RevokedAtUtc" IS NOT NULL) AS revoked
FROM "RefreshTokens" r
JOIN "AspNetUsers" u ON u."Id" = r."UserId"
WHERE u."NormalizedEmail" = upper('<test email>');
```

Record only pass/fail, counts, and error categories. Do not record credentials or tokens. Report the results before starting Phase 3.
