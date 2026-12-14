# Back-Surveillance

REST API that reconciles Brazilian electronic invoices (NF-e/NFC-e XML) against ERP records (JSON), detects divergences and calculates their impact.

Built by a team of 5 as an academic project for **Certacon Soluções Tributárias**, using data from a fictional 3-store retail chain.

## Stack

C# / .NET 10, ASP.NET Core, Entity Framework Core, SQL Server, JWT authentication, rate limiting, Groq (AI explanations), GitHub Actions, Azure App Service and Azure SQL Database.

## Architecture

A monolithic API. The reconciliation engine matches each invoice item with an ERP item (by EAN, or by product code when there is no valid EAN) and runs every rule on the pair. Items found on only one side are also reported.

Each rule is a class implementing `IConciliacaoRegra` (Strategy pattern): unit value, quantity, NCM, unit of measure, CFOP and product code.

To add a rule, create a class in `Core/Regras` and register it in `Program.cs`. The engine does not change.

## Running locally

Requirements: .NET 10 SDK, SQL Server LocalDB (or another SQL Server) and the EF Core CLI (`dotnet tool install --global dotnet-ef`).

```bash
git clone https://github.com/SurveillanceFacture/Back-Surveillance.git
cd Back-Surveillance/SurveillanceAPI

dotnet user-secrets set "Jwt:Key" "<random key, at least 32 bytes>"
dotnet user-secrets set "Email:Provedor" "log"
dotnet user-secrets set "Seed:AdminEmail" "<admin email>"
dotnet user-secrets set "Seed:AdminSenha" "<admin password>"
# optional: without it, explanations come from templates
dotnet user-secrets set "Groq:ApiKey" "<your key>"

dotnet ef database update --project SurveillanceAPI.csproj
dotnet run --project SurveillanceAPI.csproj --launch-profile https
```

Swagger UI: https://localhost:7017/swagger

If you use another SQL Server, set `ConnectionStrings:DefaultConnection` the same way.

## Tests

From the repository root:

```bash
dotnet test SurveillanceAPI/SurveillanceAPI.slnx
```

## CI/CD

GitHub Actions builds and tests on pushes to `develop` and `main` and on pull requests to `develop`. Pushes to `main` deploy to Azure App Service.

## Contributions: Rafael Nunes

Scrum Master and back-end developer: reconciliation engine and rules, impact calculation, unit tests for the engine and rules, Azure hosting and CI/CD.
