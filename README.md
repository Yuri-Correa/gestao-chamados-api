# Gestão de Chamados — API

Backend **.NET 8** (Clean Architecture): API REST, domínio, EF Core, PostgreSQL, JWT e testes.

Parte do ecossistema multi-repo:

| Repo | Papel |
|------|-------|
| **gestao-chamados-api** (este) | Backend |
| [gestao-chamados-web](https://github.com/Yuri-Correa/gestao-chamados-web) | Frontend React |
| [gestao-chamados-infra](https://github.com/Yuri-Correa/gestao-chamados-infra) | Docker Compose |

## Estrutura

```
src/
├── GestaoChamados.Api/
├── GestaoChamados.Application/
├── GestaoChamados.Domain/
└── GestaoChamados.Infrastructure/
tests/GestaoChamados.Tests/
```

## Desenvolvimento

```powershell
# Postgres (a partir do repo infra, irmão)
cd ..\gestao-chamados-infra
docker compose up postgres -d

cd ..\gestao-chamados-api
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=gestao_chamados;Username=postgres;Password=postgres"
dotnet run --project src/GestaoChamados.Api
```

Swagger: http://localhost:5000/swagger

## Testes

```powershell
dotnet test tests/GestaoChamados.Tests
```

## Migrations

```powershell
.\scripts\add-migration.ps1 -Name NomeDaMigration
.\scripts\update-database.ps1
```

## Docker

Imagem construída pelo `Dockerfile` na raiz. Orquestração via [gestao-chamados-infra](https://github.com/Yuri-Correa/gestao-chamados-infra).
