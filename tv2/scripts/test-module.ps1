param([switch]$Native)
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
function CheckExit([string]$step) {if($LASTEXITCODE){throw "$step failed ($LASTEXITCODE)."}}
npm --prefix web run build; CheckExit 'Frontend build'
npm --prefix web run lint; CheckExit 'Frontend lint'
npm --prefix web run test -- --reporter=default --reporter=json --outputFile=../docs/evidence/vitest.json; CheckExit 'Frontend tests'
node scripts/verify-contract.mjs; CheckExit 'Contract/fixture validation'
if($Native){
 if(!$env:M2_TEST_CONNECTION){throw 'Set M2_TEST_CONNECTION for a real SQL Server instance.'}
 dotnet test tests/Students.Tests/Students.Tests.csproj --collect 'XPlat Code Coverage' --settings tests/Students.Tests/coverage.runsettings --logger 'trx;LogFileName=m2-api.trx' --results-directory docs/evidence/sqlserver
}else{ docker compose --profile test run --rm test }
CheckExit 'SQL Server API tests'
