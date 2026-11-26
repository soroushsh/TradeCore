using System.Diagnostics;
using System.Reflection;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

public class CapacityProcessRecoveryTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("realistic", 512)]
    [InlineData("adversarial", 512)]
    public async Task IndependentProcessRecoversCommittedImageAndReplaysWithoutConsumption(string kind, int bits)
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
        var configuration = typeof(CapacityProcessRecoveryTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var harness = Path.Combine(root, "tests", "TradeCore.CapacityHarness", "bin", configuration, "net10.0", "TradeCore.CapacityHarness.dll");
        Assert.True(File.Exists(harness), "Full build must include the offline capacity harness.");
        var evidence = Path.Combine(Path.GetTempPath(), "TradeCoreStage21Results", "restart-" + Guid.NewGuid().ToString("N") + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(evidence)!);
        var written = await Run("--write-image");
        var recovered = await Run("--recover-image");
        Assert.Contains("RECOVERY-PROCESS-PASSED", recovered);
        Assert.NotEqual(written.Split('\n').Single(x => x.StartsWith("PROCESS-ID")), recovered.Split('\n').Single(x => x.StartsWith("PROCESS-ID")));
        output.WriteLine("Preserved offline restart evidence: " + evidence);

        async Task<string> Run(string action)
        {
            var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var arg in new[] { harness, kind, bits.ToString(System.Globalization.CultureInfo.InvariantCulture), action, evidence })
                start.ArgumentList.Add(arg);
            using var process = Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
            try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(60)); }
            catch { process.Kill(entireProcessTree: true); throw; }
            var errors = await stderr; var result = await stdout;
            Assert.True(process.ExitCode == 0, errors + result); return result;
        }
    }
}
