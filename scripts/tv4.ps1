[CmdletBinding()]
param(
    [ValidateSet('setup', 'api', 'web', 'test', 'stop')]
    [string]$Action = 'setup',
    [switch]$NativeMySql
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
function Assert-Tv4Command {
    if ($LASTEXITCODE -ne 0) { throw "Command failed with exit code $LASTEXITCODE." }
}
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:TV4_DB = 'demo'
    $env:TV4_RESET_TEST = 'false'
    $file = Join-Path $root '.env.tv4.local'
    if (!$NativeMySql -and $Action -ne 'web') {
        if (!(Test-Path -LiteralPath $file) -and $Action -eq 'setup') {
            @("TV4_PASSWORD=$([guid]::NewGuid().ToString('N'))",
              "TV4_ROOT_PASSWORD=$([guid]::NewGuid().ToString('N'))") | Set-Content -LiteralPath $file -Encoding ascii
        }
        if (!(Test-Path -LiteralPath $file)) { throw 'Run setup first.' }
        $settings = Get-Content -LiteralPath $file -Raw | ConvertFrom-StringData
        $env:TV4_PASSWORD = $settings.TV4_PASSWORD
        $env:TV4_ROOT_PASSWORD = $settings.TV4_ROOT_PASSWORD
    }
    if ($Action -in 'setup','test','api' -and !$env:TV4_PASSWORD) { throw 'Missing TV4_PASSWORD.' }
    switch ($Action) {
        'setup' {
            if (!$NativeMySql) {
                docker compose -f compose.tv4.yaml up -d --wait
                Assert-Tv4Command
            }
            dotnet restore backend/tests/TV4.Tests --locked-mode
            Assert-Tv4Command
            npm --prefix frontend ci
            Assert-Tv4Command
            node frontend/node_modules/@playwright/test/cli.js install chromium --only-shell
            Assert-Tv4Command
        }
        'api' {
            dotnet run --project backend/dev/TV4 --no-restore --no-launch-profile -- --urls=http://127.0.0.1:5084
            Assert-Tv4Command
        }
        'web' {
            npm --prefix frontend run dev:tv4
            Assert-Tv4Command
        }
        'test' {
            dotnet test backend/tests/TV4.Tests --no-restore -c Release --collect:"XPlat Code Coverage" --logger "console;verbosity=detailed"
            Assert-Tv4Command
            foreach ($task in 'lint:tv4','build:tv4','test:tv4','e2e:tv4','build') {
                npm --prefix frontend run $task
                Assert-Tv4Command
            }
        }
        'stop' {
            if (!$NativeMySql) {
                docker compose -f compose.tv4.yaml stop
                Assert-Tv4Command
            }
        }
    }
}
finally { Pop-Location }
