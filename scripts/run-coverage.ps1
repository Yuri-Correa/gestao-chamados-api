$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root

dotnet test tests/GestaoChamados.Tests/GestaoChamados.Tests.csproj `
  --collect:"XPlat Code Coverage" `
  --settings coverage.runsettings `
  --results-directory coverage-results

Write-Host "`nRelatório Cobertura: docs/COVERAGE.md"
Pop-Location
