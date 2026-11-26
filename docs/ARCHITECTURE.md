# Architecture

TradeCore is planned as a modular monolith. The API depends on infrastructure, which depends on application and domain. Additional modules and projects are introduced when needed, not as empty shells. The current model is provisional and has no authentication or trading capability. PostgreSQL uses Npgsql and EF Core. No migration is applied automatically.

Liveness is at `/health/live`; readiness is at `/health/ready` and checks the configured database. Configure `ConnectionStrings:TradeCore` via the API project's .NET User Secrets, with host localhost, port 5432 and database tradecore. The example file contains placeholders only. Liveness does not mean readiness.

The frontend is a Next.js App Router skeleton. Future phases add localization, authorization, risk, messaging and paper execution. Live trading remains disabled until the specified later phase and explicit approval.
