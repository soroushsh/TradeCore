using TradeCore.DbMigrator;

if (args.Length == 3 && args[0] is "verify-retention-writer" or "apply-retention-writer")
{
    try { return await G02TransactionalMigration.RunAsync(Preflight.CreateConfiguration(), args[1], args[2], Console.Out, args[0].StartsWith("verify-", StringComparison.Ordinal), retentionWriter: true); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}

if (args.Length == 2 && args[0] == "provision-financial-synthetic-service")
{
    try { return await FinancialServiceProvisioning.RunAsync(args[1], Console.Out); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}

if (args.Length == 3 && args[0] is "verify-retention-companions" or "apply-retention-companions")
{
    try { return await G02TransactionalMigration.RunAsync(Preflight.CreateConfiguration(), args[1], args[2], Console.Out, args[0].StartsWith("verify-", StringComparison.Ordinal), retentionCompanions: true); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}

if (args.Length == 3 && args[0] is "verify-financial-member-transaction" or "apply-financial-member-transaction")
{
    try { return await G02TransactionalMigration.RunAsync(Preflight.CreateConfiguration(), args[1], args[2], Console.Out, args[0].StartsWith("verify-", StringComparison.Ordinal)); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}


if (args.Length == 1 && args[0] == "enable-bundled-citext")
{
    try { return await DevelopmentAdministration.EnableBundledCitextAsync(Console.Out); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}
if (args.Length == 3 && args[0] is "apply-financial-foundation" or "apply-financial-closure")
{
    try { return await G02MigrationExecution.RunAsync(Preflight.CreateConfiguration(), args[1], args[2], Console.Out, closure: args[0] == "apply-financial-closure"); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}
if (args.Length == 1 && args[0] == "prepare-financial-schema")
{
    try { return await DevelopmentAdministration.PrepareFinancialSchemaAsync(Console.Out); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}
if (args.Length == 2 && args[0] == "bootstrap-ledger")
{
    try { return await DevelopmentAdministration.BootstrapLedgerAsync(args[1], Console.Out); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}
if (args.Length == 3 && args[0] is "apply-prerequisites" or "apply-paper-schema")
{
    try { return await PrerequisiteMigration.RunAsync(Preflight.CreateConfiguration(), args[1], args[2], Console.Out, paper: args[0] == "apply-paper-schema"); }
    catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.MigrationExecution, ex)); return 1; }
}
if (args.Length != 1 || args[0] != "preflight")
{
    Console.Error.WriteLine("Commands: preflight; bootstrap-ledger <new-evidence-directory>; prepare-financial-schema; apply-prerequisites, apply-paper-schema, apply-financial-foundation or apply-financial-closure <reviewed-sql-path> <new-evidence-directory>. Exact pinned artifacts only.");
    return 2;
}

try { return await Preflight.RunAsync(Preflight.CreateConfiguration(), Console.Out); }
catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.ConfigurationLoading, ex)); return 1; }
