![Personal Travel Plan — ASP.NET Core 10, EF Core 10, SQL Server and NUnit](docs/assets/banner.svg)

**Personal Travel Plan (PTP)** is a REST API for planning journeys. Pick places within a country, set travel dates, and record a budget. Search by name or description and filter by status, country, currency, dates, or amount.

[Quick start](#quick-start) · [API reference](#api-reference) · [Architecture](#architecture) · [Tests](#tests)

## Quick start

Use **PowerShell on Windows** with Git, the .NET 10 SDK, SQL Server Express LocalDB, and either `sqlcmd` or SQL Server Management Studio (SSMS). The [development settings](src/Ptp.Api/appsettings.Development.json) point to the `Ptp` database on `(localdb)\MSSQLLocalDB`.

**1. Clone the repository and apply the migrations.**

```powershell
git clone https://github.com/Caubeamap/Ptp.git
Set-Location Ptp
dotnet tool restore
dotnet restore Ptp.slnx
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project src/Ptp.Data --startup-project src/Ptp.Api
```

**2. Load the sample journeys and start the API.** If you use SSMS, run [SeedData.sql](src/Ptp.Data/Scripts/SeedData.sql) there and skip the `sqlcmd` line. An empty database gets 10 journeys across 5 countries.

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d Ptp -b -i src/Ptp.Data/Scripts/SeedData.sql
dotnet run --project src/Ptp.Api --launch-profile https
```

**3. Try a search.** Open [journeys matching Kyoto](https://localhost:7096/api/journeys?search=Kyoto). The sample journey **Kansai by train** matches because its description mentions Kyoto. If the browser warns about the local certificate, run `dotnet dev-certs https --trust` on your development machine.

## API reference

[HTTP requests](src/Ptp.Api/Ptp.Api.http) · [OpenAPI JSON](https://localhost:7096/openapi/v1.json) (local development)

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/journeys` | Search, sort, and paginate journeys |
| GET | `/api/journeys/{id}` | Get journey details, selected places, and the current version |
| POST | `/api/journeys` | Create a journey |
| PUT | `/api/journeys/{id}` | Replace journey details |
| DELETE | `/api/journeys/{id}` | Delete one planned journey |
| POST | `/api/journeys/bulk-delete` | Delete a selection in one transaction |
| GET | `/api/countries` | List countries |
| GET | `/api/countries/{countryId}/places` | List places in a country |
| GET | `/api/currencies` | List available currencies |

**Paging.** The first page returns up to five journeys, earliest start date first. Try [planned journeys by descending budget](https://localhost:7096/api/journeys?status=Planning&pageSize=10&sortBy=amount&direction=desc) or see [all query parameters](src/Ptp.Business/Dtos/JourneySearchDto.cs).

**Concurrent edits.** Send the latest `rowVersion` in the PUT body or as a URL-encoded DELETE query parameter. Bulk deletion takes an array of objects with `id` and `rowVersion`. Only `Planning` journeys can be deleted. If one item fails, the entire selection is preserved.

**Errors.** Validation failures return `400` with a summary and field errors. A missing journey returns `404`. A stale version or a blocked deletion returns `409`. Messages default to English. Send `Accept-Language: fr` for French.

## Architecture

```mermaid
flowchart LR
    A["Ptp.Api"] --> B["Ptp.Business"] --> C["Ptp.Data"] --> D[("SQL Server")]
```

[Controllers](src/Ptp.Api/Controllers) handle HTTP requests. [Services](src/Ptp.Business/Services) validate changes, map DTOs with AutoMapper, and decide when to save. [Repositories](src/Ptp.Data/Repositories) query SQL Server through EF Core.

<details>
<summary><strong>Explore the five database tables</strong></summary>

```mermaid
erDiagram
    COUNTRY ||--o{ PLACE : contains
    COUNTRY ||--o{ JOURNEY : destination
    CURRENCY |o--o{ JOURNEY : denominates
    JOURNEY ||--o{ JOURNEY_PLACE : includes
    PLACE ||--o{ JOURNEY_PLACE : links
    COUNTRY {
        int Id PK
        string Code UK
        string Name
    }
    CURRENCY {
        int Id PK
        string Code UK
    }
    JOURNEY {
        int Id PK
        int CountryId FK
        int CurrencyId FK "optional"
        string Name
        string Description
        string Status
        date StartDate
        date EndDate "optional"
        int DurationDay "optional"
        int DurationNight "optional"
        decimal Amount "optional"
        rowversion RowVersion
    }
    PLACE {
        int Id PK
        int CountryId FK
        string Name
    }
    JOURNEY_PLACE {
        int JourneyId PK, FK
        int PlaceId PK, FK
    }
```

See [PtpDbContext](src/Ptp.Data/PtpDbContext.cs) for the full schema and delete behavior.

</details>

## Tests

Run the [NUnit suite](tests/Ptp.Tests) from the repository root. The tests use NSubstitute and run without a live database.

```powershell
dotnet test Ptp.slnx
```
