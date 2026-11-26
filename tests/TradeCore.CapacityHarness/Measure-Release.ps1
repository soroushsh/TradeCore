param(
    [string]$OutputDirectory = (Join-Path $env:TEMP ("TradeCoreStage21-" + [guid]::NewGuid().ToString('N')))
)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if (Test-Path -LiteralPath (Join-Path $OutputDirectory 'stage21-release.trx')) {
    throw 'Choose a new result directory; benchmark evidence is never overwritten.'
}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
Push-Location $repo
try {
    & dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-restore `
        --filter 'FullyQualifiedName~CapacityBenchmarkTests|FullyQualifiedName~CapacityPathBenchmarkTests' `
        --logger 'trx;LogFileName=stage21-release.trx' --results-directory $OutputDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Release benchmark tests failed.' }
    [xml]$report = Get-Content -LiteralPath (Join-Path $OutputDirectory 'stage21-release.trx')
    $lines = @($report.TestRun.Results.UnitTestResult | ForEach-Object { $_.Output.StdOut -split '\r?\n' })
    @('kind,bits,samples,min_us,median_us,max_us,variance_ticks_squared,min_allocated_bytes,median_allocated_bytes,max_allocated_bytes,variance_allocated_bytes_squared,aggregate_model_bytes,aggregate_model_work,actual_canonical_evidence_bytes') +
        @($lines | Where-Object { $_ -like 'PATH,*' } | ForEach-Object { $_.Substring(5) }) |
        Set-Content -Encoding utf8 -LiteralPath (Join-Path $OutputDirectory 'stage21-path.csv')
    @('kind,bits,sample,elapsed_stopwatch_ticks,allocated_bytes') +
        @($lines | Where-Object { $_ -like 'SAMPLE,*' } | ForEach-Object { $_.Substring(7) }) |
        Set-Content -Encoding utf8 -LiteralPath (Join-Path $OutputDirectory 'stage21-samples.csv')
    $harness = Join-Path $repo 'tests\TradeCore.CapacityHarness\bin\Release\net10.0\TradeCore.CapacityHarness.dll'
    $rows = [Collections.Generic.List[string]]::new()
    $rows.Add('kind,bits,run,cold_elapsed_us,allocated_bytes,peak_process_working_set_bytes,endpoint_managed_bytes,aggregate_model_bytes')
    foreach ($case in @(@('realistic',512),@('realistic',513),@('adversarial',256),@('adversarial',512),
            @('adversarial',1024),@('adversarial',2048),@('adversarial',4096),@('adversarial',4095))) {
        foreach ($run in 1..3) {
            $probe = @(& dotnet $harness $case[0] $case[1])
            if ($LASTEXITCODE -ne 0) { throw 'Isolated benchmark failed.' }
            $row = $probe | Where-Object { $_ -like 'ISOLATED,*' }
            if (@($row).Count -ne 1) { throw 'Missing isolated measurement.' }
            $fields = $row.Split(',')
            $rows.Add(($fields[1..2] + @($run) + $fields[3..8]) -join ',')
        }
    }
    $rows | Set-Content -Encoding utf8 -LiteralPath (Join-Path $OutputDirectory 'stage21-isolated.csv')
    @(& dotnet --info) | Set-Content -Encoding utf8 -LiteralPath (Join-Path $OutputDirectory 'dotnet-info.txt')
    Get-CimInstance Win32_Processor | Select-Object Name,NumberOfCores,NumberOfLogicalProcessors |
        Format-List | Out-String | Set-Content -Encoding utf8 -LiteralPath (Join-Path $OutputDirectory 'cpu.txt')
    Write-Output "Preserved benchmark evidence: $OutputDirectory"
}
finally { Pop-Location }
