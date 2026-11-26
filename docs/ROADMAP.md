# Roadmap

- Phase 0: Completed: tools and authenticated PostgreSQL connectivity verified.
- Phase 1: Completed. Initial model, EF migration and snapshot created and applied to the explicitly approved new tradecore database; build and tests passed. ESLint 9 end-of-life is accepted as non-blocking technical debt.
- Phase 2: Identity and localization implemented; PostgreSQL migration applied. Real-browser authentication verification is DEFERRED until tomorrow by user instruction, not passed.
- Phase 3: Adverse tick-rounding corrected; backend unit and integration tests pass. System safety limits must be configured before preview is available. Execution work remains stopped pending review.
- Phase 4: Independent messaging and in-app delivery implemented and tested.
- Phase 5: Started exchange contracts and order-state-machine scaffolding only; stopped pending review. No paper adapter or live exchange operations are enabled.
- Phase 6: Signal management, pending.
- Phase 7: Execution engine, pending.
- Phase 8: Telegram and frontend, pending.
- Phase 9: Verified live exchange integrations, pending explicit approval for live trading.
- Phase 10: Production readiness, pending.

- Technical debt: Migrate to ESLint 10 once all three bundled plugins declare compatibility; preserve and verify existing lint rules and functionality.
