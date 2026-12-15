param([switch]$Native)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$config = if(Test-Path .env){Get-Content -LiteralPath .env -Raw}else{''}
$configuredPassword = (($config -split "`r?`n" | Where-Object { $_ -match '^M2_SQL_SA_PASSWORD=' }) -split '=',2)[1]
if (!$configuredPassword -or $configuredPassword -eq 'GENERATE_LOCALLY_WITH_SETUP_SCRIPT') {
    $password = 'M2sql!' + [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    $config = [regex]::Replace($config,'(?m)^M2_SQL_SA_PASSWORD=.*(?:\r?\n|$)','')
    [IO.File]::WriteAllText((Join-Path (Get-Location) '.env'), $config.TrimEnd()+"`nM2_SQL_SA_PASSWORD=$password`n")
}
docker compose up -d --wait
if ($LASTEXITCODE) { throw 'SQL Server startup failed.' }
$env:DOTNET_CLI_HOME = Join-Path (Get-Location) '.local/dotnet'
$runtimeRoot = ((Get-Content .env | Where-Object { $_ -match '^M2_RUNTIME_ROOT=' }) -split '=',2)[1]
$env:npm_config_cache = if($runtimeRoot){Join-Path $runtimeRoot 'npm-cache'}else{Join-Path (Get-Location) '.local/npm-cache'}
if($Native){dotnet restore tests/Students.Tests/Students.Tests.csproj --locked-mode}
else{docker compose --profile test run --rm --no-deps test dotnet restore tests/Students.Tests/Students.Tests.csproj --locked-mode --artifacts-path /artifacts/test-sqlserver}
if ($LASTEXITCODE) { throw 'Backend restore failed.' }
npm --prefix web ci
if ($LASTEXITCODE) { throw 'Frontend install failed.' }
Write-Output 'Ready. Run scripts/run-dev.ps1 in one terminal and npm --prefix web run dev in another.'
