# Decisions

- Pin SDK 10.0.404 with latestPatch roll-forward, which cannot select .NET 11.
- Use the existing local PostgreSQL; never provision, delete, or migrate it automatically.
- Defer empty future module projects until their implementation phases.
- Use a manually authored initial migration because the EF CLI is not installed and installing software was not authorized. It is not yet validated against a database and has no model snapshot; resolve before subsequent migrations.
- Use health endpoints for process liveness and database readiness separately.
