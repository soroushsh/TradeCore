# TradeCore working instructions

Read docs/PROJECT_STATUS.md and docs/ROADMAP.md before beginning work. Continue from the recorded checkpoint and update the status, roadmap, and decisions at each milestone. Do not start a later phase without completing the preceding phase or explicit user direction.

Do not install software, use Docker, Redis or RabbitMQ, execute real trades, or perform destructive database operations without explicit user approval. Never guess or commit secrets. Use .NET User Secrets for local credentials. Use decimal and explicit database precision for financial values; enforce user ownership in queries and application logic. Maintain the independent messaging and signal parsing boundaries. Do not claim unrun checks passed.
