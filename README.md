# Task Management Tool

Web-based task management application built with ASP.NET Core, Entity Framework Core, SQL Server, and React.

## Stack
- ASP.NET Core Web API (.NET 10)
- Entity Framework Core + SQL Server (`.\SQLEXPRESS`)
- Serilog (console and daily rolling file logs)
- xUnit + Moq
- React + Vite

## Structure
- `backend/TaskManagement.API` — Web API, EF Core DbContext, migrations, logging, exception middleware
- `frontend` — React frontend
- `tests/TaskManagement.Tests` — xUnit test project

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

### Tests
```powershell
dotnet test TaskManagement.slnx
```
