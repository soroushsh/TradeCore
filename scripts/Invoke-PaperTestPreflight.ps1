param([Parameter(Mandatory = $true)][string]$PsqlPath)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path -LiteralPath $PsqlPath -PathType Leaf)) { throw 'PostgreSQL client executable is unavailable.' }
Push-Location $repo
$saved = @{}
Get-ChildItem Env: | Where-Object { $_.Name -match '^PG' } | ForEach-Object { $saved[$_.Name] = $_.Value }
try {
    # Do not emit the secret or full connection string to the terminal.
    $entry = dotnet user-secrets list --project src/TradeCore.Api/TradeCore.Api.csproj |
        Where-Object { $_ -like 'ConnectionStrings:PaperTradingMigrator = *' } | Select-Object -First 1
    if (-not $entry) { throw 'Dedicated paper migrator configuration is missing.' }
    $value = $entry.Substring('ConnectionStrings:PaperTradingMigrator = '.Length)
    $builder = [System.Data.Common.DbConnectionStringBuilder]::new()
    try { $builder.set_ConnectionString($value) }
    catch { throw 'Dedicated paper migrator configuration is invalid.' }
    $allowed = @('host','port','database','username','password')
    foreach ($key in $builder.Keys) {
        if ($allowed -notcontains $key.ToLowerInvariant()) { throw 'Unsupported paper migrator connection option; review it before use.' }
    }
    if ($builder['Host'] -ne 'localhost' -or [int]$builder['Port'] -ne 5432 -or
        $builder['Database'] -ne 'tradecore_paper_test' -or $builder['Username'] -ne 'tradecore_paper_test_migrator' -or
        [string]::IsNullOrEmpty([string]$builder['Password'])) { throw 'Unexpected paper test target or migrator identity.' }
    foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $null) }
    [Environment]::SetEnvironmentVariable('PGPASSWORD', [string]$builder['Password'])
    & $PsqlPath -X -w --host=localhost --port=5432 --dbname=tradecore_paper_test --username=tradecore_paper_test_migrator `
        --set=ON_ERROR_STOP=1 --file=docs/PHASE5_TEST_DATABASE_PREFLIGHT.sql
    if ($LASTEXITCODE -ne 0) { throw 'Paper test preflight did not pass.' }
} finally {
    [Environment]::SetEnvironmentVariable('PGPASSWORD', $null)
    foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    Pop-Location
}
