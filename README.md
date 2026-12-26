# Task Management Tool

Web-based task management application built with ASP.NET Core, Entity Framework Core, SQL Server, and React.

## Stack
- ASP.NET Core Web API (.NET 10)
- Entity Framework Core + SQL Server (`.\SQLEXPRESS`)
- Serilog (console and daily rolling file logs)
- xUnit + Moq
- SonarQube (`SonarAnalyzer.CSharp`, `eslint-plugin-sonarjs`, `dotnet-sonarscanner`)
- React + Vite

## Structure
- `backend/TaskManagement.API` — Web API, EF Core DbContext, migrations, logging, exception middleware
- `frontend` — React frontend
- `tests/TaskManagement.Tests` — xUnit test project
- `sonar-project.properties` & `.editorconfig` — SonarQube C# and JavaScript analysis configuration

## Running Locally

### Database
Update `ConnectionStrings:DefaultConnection` in `backend/TaskManagement.API/appsettings.Development.json` if needed, then apply migrations:
```powershell
dotnet ef database update --project backend/TaskManagement.API
```

### Backend
```powershell
dotnet run --project backend/TaskManagement.API
```
- API: `http://localhost:5204`
- Swagger: `http://localhost:5204/swagger`

### Frontend
```powershell
cd frontend
npm install
npm run dev
```
- App: `http://localhost:5173`

### Tests & Lint
```powershell
dotnet test TaskManagement.slnx
cd frontend; npm run lint
```

### SonarQube Analysis
Start a local SonarQube server with Docker:
```powershell
docker compose -f docker-compose.sonarqube.yml up -d
```
Then create a project token at `http://localhost:9000` and run:
```powershell
dotnet tool restore
dotnet sonarscanner begin /k:"task-management-tool" /d:sonar.host.url="http://localhost:9000" /d:sonar.token="<YOUR_TOKEN>" /d:sonar.cs.opencover.reportsPaths="**/TestResults/**/coverage.opencover.xml"
dotnet build TaskManagement.slnx
dotnet test TaskManagement.slnx --no-build --collect:"XPlat Code Coverage;Format=opencover" --results-directory ./TestResults
dotnet sonarscanner end /d:sonar.token="<YOUR_TOKEN>"
```
