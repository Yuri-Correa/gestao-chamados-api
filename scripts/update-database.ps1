$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root

dotnet tool run dotnet-ef database update `
    --project src/GestaoChamados.Infrastructure/GestaoChamados.Infrastructure.csproj `
    --startup-project src/GestaoChamados.Api/GestaoChamados.Api.csproj

Pop-Location
