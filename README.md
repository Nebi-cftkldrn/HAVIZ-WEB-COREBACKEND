# HAVIZ — Weather Web Application & Core API

An ASP.NET Core weather application that separates a web interface from a backend API for weather observations, forecasts, database-driven calculations and user administration.

## Features

- Current weather, hourly forecasts and three-day forecasts.
- Historical forecasts and recent weather observations.
- Observation ingestion, including batch requests.
- Integration with an external machine-learning forecast service for importing predictions.
- Database functions for perceived temperature and wind direction.
- User registration and login, JWT authentication for the API, and cookie authentication for the web interface.
- Admin-protected user management endpoints.
- API logging, usage views and database health endpoints.
- Swagger API documentation.

## Technology Stack

| Layer | Technology |
| --- | --- |
| Backend | C#, .NET 8, ASP.NET Core Web API |
| Web interface | ASP.NET Core MVC, Razor views |
| Database | MySQL 8, Entity Framework Core, Pomelo |
| Authentication | JWT Bearer, cookies, BCrypt |
| Integration | Typed HttpClient, external forecast service |
| API documentation | Swagger / OpenAPI |

## Architecture

```mermaid
flowchart LR
    B[Web browser] --> UI[WeatherUI / MVC]
    UI -->|HTTP requests / JWT| API[WeatherCoreApi]
    API --> EF[EF Core / Pomelo]
    EF --> DB[(MySQL)]
    API -->|Forecast requests| ML[External ML forecast service]
```

The MVC application uses typed HTTP clients to communicate with the core API. The API handles database access and forecast ingestion. The external forecast model itself is not included in this repository.

## Repository Structure

```text
HAVIZ-WEB-COREBACKEND/
├── WeatherCoreApi/
│   ├── Controllers/
│   ├── Data/
│   ├── Dtos/
│   ├── Models/
│   ├── Services/
│   └── WeatherCoreApi.csproj
├── WeatherUI/
│   ├── Controllers/
│   ├── Models/
│   ├── Services/
│   ├── ViewComponents/
│   ├── Views/
│   ├── wwwroot/
│   └── WeatherUI.csproj
├── WeatherUI.sln
└── LICENSE.txt
```

## Database Design

The Entity Framework context maps locations, weather forecasts, weather observations, users, roles, API logs, jobs and job logs.

Read-only database views provide current weather, hourly and multi-day forecasts, recent observations, masked user and API log records, and daily API usage.

Database functions include `fn_feels_like` and `fn_wind_dir_text`.

## Selected API Endpoints

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/weather/today-hourly` | Hourly forecast |
| GET | `/api/weather/next-3days` | Three-day forecast |
| GET | `/api/weather/past-forecasts` | Historical forecasts |
| GET | `/api/weather/observations/last-3days` | Recent observations |
| POST | `/api/ingest/observations` | Observation ingestion |
| POST | `/api/ingest/observations/batch` | Batch ingestion |
| POST | `/api/weather/ml/pull` | Import external forecasts |
| GET | `/api/views/current-weather` | Current weather view |
| GET | `/api/functions/feels-like` | Perceived temperature calculation |
| GET | `/api/functions/wind-direction` | Wind direction calculation |
| POST | `/api/auth/register` | Register a user |
| POST | `/api/auth/login` | Authenticate a user |
| GET | `/api/admin/users` | Admin-only user list |
| GET | `/api/health/db` | Database connectivity check |

## Local Development

### Prerequisites

- .NET 8 SDK
- MySQL 8 with the compatible HAVIZ database schema, views and functions
- Git
- Optional: Visual Studio
- External forecast service for testing ML forecast imports

Clone and restore:

```bash
git clone https://github.com/Nebi-cftkldrn/HAVIZ-WEB-COREBACKEND.git
cd HAVIZ-WEB-COREBACKEND
dotnet restore WeatherUI.sln
dotnet dev-certs https --trust
```

Configure the API using local environment variables or .NET user secrets. For example, initialize user secrets from the repository root:

```bash
dotnet user-secrets init --project WeatherCoreApi/WeatherCoreApi.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_LOCAL_MYSQL_CONNECTION_STRING" --project WeatherCoreApi/WeatherCoreApi.csproj
dotnet user-secrets set "Jwt:Key" "YOUR_RANDOM_SECRET_AT_LEAST_32_BYTES" --project WeatherCoreApi/WeatherCoreApi.csproj
dotnet user-secrets set "Jwt:Issuer" "HAVIZ" --project WeatherCoreApi/WeatherCoreApi.csproj
dotnet user-secrets set "Jwt:Audience" "HAVIZ" --project WeatherCoreApi/WeatherCoreApi.csproj
```

Set `DefaultLocationId` to an existing location. Configure `MlForecast:BaseUrl` and `MlForecast:Path` for the external forecast integration. Configure the UI's `CoreApi:BaseUrl` to match the API address.

Run the API:

```bash
dotnet run --project WeatherCoreApi/WeatherCoreApi.csproj --launch-profile https
```

Run the MVC application in a second terminal:

```bash
dotnet run --project WeatherUI/WeatherUI.csproj --launch-profile https
```

Default HTTPS addresses from the launch profiles:

- API Swagger: https://localhost:7031/swagger
- Web UI: https://localhost:7258

A compatible database initialization script and the external ML service are required to reproduce the complete system; they are not present in the inspected repository structure.

## Validation and Limitations

Suggested checks include restoring and building the solution, checking database connectivity, retrieving forecast records, verifying login and admin authorization, and testing forecast imports against a configured external service.

No runtime verification or automated test results are claimed in this README.

Before deployment, review all endpoint authorization policies (including ingestion and logging), remove committed connection credentials and JWT keys from configuration, rotate any exposed credentials, and restrict production configuration. Add reproducible database setup documentation, automated tests and verified application screenshots.

## License

See [GNU Affero General Public License v3](LICENSE.txt).
