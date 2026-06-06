# Sobe ambiente local para teste manual
param(
    [switch]$DockerAll
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "== Gestao de Chamados — start local ==" -ForegroundColor Cyan

if ($DockerAll) {
    Write-Host "Stack completa: docker compose up --build" -ForegroundColor Yellow
    Write-Host "  Frontend: http://localhost:8080" -ForegroundColor Green
    Write-Host "  API:      http://localhost:5000/swagger" -ForegroundColor Green
    docker compose up --build
    exit $LASTEXITCODE
}

Write-Host "Postgres (docker)..." -ForegroundColor Yellow
docker compose up postgres -d
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host ""
Write-Host "Em outro terminal:" -ForegroundColor Yellow
Write-Host "  cd frontend && npm install && npm run dev"
Write-Host ""
Write-Host "URLs apos subir API e frontend:" -ForegroundColor Green
Write-Host "  API/Swagger: http://localhost:5000/swagger"
Write-Host "  Frontend:    http://localhost:5173"
Write-Host "  Login:       admin.completo@demo.local / Demo@123"
Write-Host ""
Write-Host "Subindo API (Ctrl+C para parar)..." -ForegroundColor Yellow

$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=gestao_chamados;Username=postgres;Password=postgres"
$env:ASPNETCORE_URLS = "http://localhost:5000"
dotnet run --project src/GestaoChamados.Api
