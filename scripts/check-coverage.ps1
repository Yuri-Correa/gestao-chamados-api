param(
    [double]$MinimumLineRate = 0.90
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root

$resultsDir = Join-Path $root "coverage-results"
if (Test-Path $resultsDir) {
    Remove-Item $resultsDir -Recurse -Force
}

Write-Host "Executando testes com cobertura (meta: $([int]($MinimumLineRate * 100))% linhas elegíveis)..."
dotnet test tests/GestaoChamados.Tests/GestaoChamados.Tests.csproj `
    --collect:"XPlat Code Coverage" `
    --settings coverage.runsettings `
    --results-directory coverage-results `
    --verbosity quiet

$xml = Get-ChildItem $resultsDir -Recurse -Filter "coverage.cobertura.xml" | Select-Object -First 1
if (-not $xml) {
    Write-Error "Arquivo coverage.cobertura.xml não encontrado."
}

[xml]$doc = Get-Content $xml.FullName
$rate = [double]$doc.coverage.'line-rate'
$pct = [math]::Round($rate * 100, 1)
$target = [math]::Round($MinimumLineRate * 100, 1)
$covered = $doc.coverage.'lines-covered'
$valid = $doc.coverage.'lines-valid'

Write-Host ""
Write-Host "Cobertura elegível: $pct% ($covered / $valid linhas)"
Write-Host "Escopo: GestaoChamados.Domain + GestaoChamados.Infrastructure (exc. Seed/Migrations)"

Pop-Location

if ($rate -lt $MinimumLineRate) {
    Write-Host ""
    Write-Host "FALHA: cobertura abaixo de $target% (piso). Push bloqueado." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "OK: piso $target% atendido ($pct%). Meta: 100% linhas passiveis." -ForegroundColor Green
if ($rate -lt 1.0) {
    $gap = [math]::Round((1.0 - $rate) * $valid)
    Write-Host "Faltam ~$gap linhas para 100% (continuar expandindo testes)." -ForegroundColor Yellow
}
exit 0
