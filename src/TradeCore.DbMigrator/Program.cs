using TradeCore.DbMigrator;

if (args.Length != 1 || args[0] != "preflight")
{
    Console.Error.WriteLine("Only the read-only 'preflight' command is available; migration execution is disabled.");
    return 2;
}

try { return await Preflight.RunAsync(Preflight.CreateConfiguration(), Console.Out); }
catch (Exception ex) { Console.Error.WriteLine(PreflightDiagnostics.Format(PreflightStage.ConfigurationLoading, ex)); return 1; }
