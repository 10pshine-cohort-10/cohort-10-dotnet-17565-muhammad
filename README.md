# Task Management Tool

Web-based task management application built with ASP.NET Core, Entity Framework Core, SQL Server, and React.

## Stack
- ASP.NET Core Web API (.NET 10)
- Entity Framework Core + SQL Server (`.\SQLEXPRESS`)
- Serilog (async console and daily rolling file logs)
- xUnit + Moq
- SonarQube (`SonarAnalyzer.CSharp`, `eslint-plugin-sonarjs`, `dotnet-sonarscanner`)
- React + Vite

## Structure
- `backend/TaskManagement.API` — Web API, EF Core DbContext, migrations, logging, exception middleware
- `frontend` — React frontend
- `backend/TaskManagement.Tests` — xUnit test project
- `SonarQube.Analysis.xml` & `.editorconfig` — SonarQube C# and JavaScript analysis configuration

## Running Locally

### Database & Initial Admin Provisioning
Restore local .NET tools (`dotnet-ef` and `dotnet-sonarscanner`), update `ConnectionStrings:DefaultConnection` in `backend/TaskManagement.API/appsettings.Development.json` if needed, then apply migrations:
```powershell
dotnet tool restore
dotnet ef database update --project backend/TaskManagement.API
```

Public registration (`POST /api/auth/register`) always creates regular `User` accounts. To provision the initial `Admin` account (or promote an existing user to `Admin`), run the operator CLI command:
```powershell
$env:SEED_ADMIN_EMAIL="admin@example.com"
$env:SEED_ADMIN_NAME="System Administrator"
$env:SEED_ADMIN_PASSWORD="<STRONG_PASSWORD_MIN_8_CHARS>"
dotnet run --project backend/TaskManagement.API -- seed-admin
```

Note: Changing a user's role rotates their `SecurityStamp`, immediately revoking previously issued JWTs so demoted administrators cannot continue calling protected endpoints.

### Backend
Set a local JWT signing key (at least 32 characters) in User Secrets before starting the API:
```powershell
dotnet user-secrets set "Jwt:SecretKey" "<YOUR_32_PLUS_CHAR_SECRET_KEY>" --project backend/TaskManagement.API
dotnet run --project backend/TaskManagement.API
```
- API: `http://localhost:5204`
- Swagger: `http://localhost:5204/swagger`
- Auth endpoints: `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/users/me`
- Admin endpoints: `GET /api/users`, `PATCH /api/users/{id}/role`
- Task endpoints: `GET /api/tasks`, `GET /api/tasks/summary`, `GET /api/tasks/{id}`, `POST /api/tasks`, `PUT /api/tasks/{id}`, `DELETE /api/tasks/{id}`
- Transfer endpoints: `GET /api/tasks/export?format=csv|json`, `POST /api/tasks/import`
- Real-time SignalR hub: `/hubs/tasks`

### Frontend
```powershell
cd frontend
npm install
npm run dev
```
- App: `http://localhost:5173` (preview: `http://localhost:4173`)

### Tests & Lint
```powershell
dotnet test TaskManagement.slnx
cd frontend; npm run lint; npm test
```

### SonarQube Analysis
Start a local SonarQube server bound to `127.0.0.1:9000` with Docker:
```powershell
docker compose -f docker-compose.sonarqube.yml up -d
```
Then create a project token at `http://localhost:9000` and run:
```powershell
dotnet tool restore
dotnet sonarscanner begin /k:"task-management-tool" /s:"$PWD\SonarQube.Analysis.xml" /d:sonar.host.url="http://localhost:9000" /d:sonar.token="<YOUR_TOKEN>"
dotnet build TaskManagement.slnx
dotnet test TaskManagement.slnx --no-build --logger "trx" --collect:"XPlat Code Coverage;Format=opencover" --results-directory ./TestResults
dotnet sonarscanner end /d:sonar.token="<YOUR_TOKEN>"
```
