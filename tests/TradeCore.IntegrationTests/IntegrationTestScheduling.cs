// Native-activity acceptance probes install a process-wide Npgsql ActivityListener.
// Test collections must be isolated so another fixture cannot contaminate zero-IO
// observations. Explicit multi-session/concurrent tasks inside tests remain concurrent.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
