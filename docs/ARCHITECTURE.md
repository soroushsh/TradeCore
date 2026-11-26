# Architecture

TradeCore is a modular monolith. The API depends on infrastructure, which depends on application and domain. Additional modules and projects are introduced when needed. ASP.NET Core Identity uses separate credential tables linked to the existing domain user. PostgreSQL uses Npgsql and EF Core. Migrations are never applied automatically. Trading and exchange credential encryption are not implemented.

Liveness is at `/health/live`; readiness is at `/health/ready` and checks the configured database. Configure `ConnectionStrings:DefaultConnection` via the API project's .NET User Secrets, with host localhost, port 5432 and database tradecore. The example file contains placeholders only. Liveness does not mean readiness.

The frontend uses Next.js App Router and next-intl. Language preference is stored in an HttpOnly browser cookie and synchronized to the authenticated user's profile. For local authentication, run the API using its HTTPS profile and configure the Next.js server to trust the backend certificate; `TRADECORE_API_URL` can select another trusted HTTPS endpoint. Set `Jwt:SigningKey`, `Jwt:Issuer`, and `Jwt:Audience` through secure configuration (local development uses User Secrets); never commit them. Risk, messaging and paper execution remain later phases. Live trading remains disabled.
