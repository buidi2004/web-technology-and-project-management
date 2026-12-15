param([switch]$UseFakes, [ValidateSet('M2')][string]$Module = 'M2', [switch]$Native)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
if (!(Test-Path .env)) { throw 'Run scripts/setup-dev.ps1 first.' }
$password = ((Get-Content .env | Where-Object { $_ -match '^M2_SQL_SA_PASSWORD=' }) -split '=',2)[1]
if(!$password){throw 'Run scripts/setup-dev.ps1 to create the SQL Server credential.'}
$env:DOTNET_CLI_HOME = Join-Path (Get-Location) '.local/dotnet'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5082'
$env:ConnectionStrings__SqlServer = "Server=127.0.0.1,33433;Database=m2_development;User ID=sa;Password=$password;Encrypt=True;TrustServerCertificate=True"
$env:Students__StorageRoot = Join-Path (Get-Location) '.local/cvs-sqlserver'
$env:Dev__Initialize = 'true'
$env:VITE_ENABLE_DEV_AUTH = 'true'
Write-Output 'Development harness: DevAuth + M1/M4 adapters, real M2 + SQL Server. Never use for release.'
if ($Native) { dotnet run --project host/Students.DevHost.csproj --no-launch-profile } else {
    docker compose --profile dev up -d --wait sqlserver api
    if ($LASTEXITCODE) { throw 'Container startup failed.' }
    Write-Output 'API: http://127.0.0.1:5082. Frontend: set VITE_ENABLE_DEV_AUTH=true, then npm --prefix web run dev.'
}
