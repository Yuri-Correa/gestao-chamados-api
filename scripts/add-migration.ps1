param(
    [Parameter(Mandatory = $true)]
    [string]$Name
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root

dotnet tool run dotnet-ef migrations add $Name `
    --project src/GestaoChamados.Infrastructure/GestaoChamados.Infrastructure.csproj `
    --startup-project src/GestaoChamados.Api/GestaoChamados.Api.csproj `
    --output-dir Migrations

Pop-Location
