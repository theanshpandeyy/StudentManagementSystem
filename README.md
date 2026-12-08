# Student Management API

A RESTful Student Management API built using ASP.NET Core .NET 10, C#, ADO.NET, and Microsoft SQL Server.

## Overview

StudentManagementAPI provides endpoints for managing students and their admission records. It demonstrates connected and disconnected ADO.NET data access, SQL transactions, configurable memory caching, and centralized exception handling.

## Technologies Used

- C#
- ASP.NET Core Web API (.NET 10)
- ADO.NET
- Microsoft.Data.SqlClient
- Microsoft SQL Server
- IMemoryCache
- Dependency Injection
- REST API
- ProblemDetails

## Architecture

- Controllers - HTTP request handling
- Services - Business logic and caching
- Repositories - SQL Server data access
- Models - Domain entities
- DTOs - Request and response contracts
- Data - SQL connection factory
- Options - Configuration classes
- Exceptions - Custom exception handling

## Key Features

- Student CRUD operations
- Admission CRUD operations
- Parameterized SQL queries
- Connected data access using SqlDataReader
- Disconnected data access using SqlDataAdapter and DataSet
- DataRelation for parent-child relationships
- Multi-table SQL transactions
- Commit and rollback support
- Configurable IMemoryCache
- Cache invalidation
- Foreign-key and duplicate-email conflict handling
- Centralized ProblemDetails exception handling

## Database

**Database:** StudentManagementDb

**Tables:**
- dbo.Students
- dbo.Admissions

The database schema must be created separately before running the API.

## Getting Started

### Prerequisites

- .NET 10 SDK
- Microsoft SQL Server
- SQL Server Management Studio
- Git

### Installation

1. Clone the repository.

```bash
git clone https://github.com/theanshpandeyy/StudentManagementSystem.git
```

2. Navigate to the project directory.

```bash
cd StudentManagementSystem
```

3. Configure your SQL Server connection string in `appsettings.Development.json`.

4. Make sure `StudentManagementDb` and its required tables exist.

5. Restore dependencies.

```bash
dotnet restore
```

6. Build the project.

```bash
dotnet build
```

7. Run the API.

```bash
dotnet run
```

## API Endpoints

### Students

- GET /api/students
- GET /api/students/{id}
- POST /api/students
- PUT /api/students/{id}
- DELETE /api/students/{id}
- GET /api/students/with-admissions/disconnected
- POST /api/students/enroll
- DELETE /api/students/{id}/cascade

### Admissions

- GET /api/admissions
- GET /api/admissions/{id}
- POST /api/admissions
- PUT /api/admissions/{id}
- DELETE /api/admissions/{id}

## Configuration

Memory caching can be controlled through the CacheSettings section in `appsettings.json`.

Database connection strings should be configured locally and must not be committed to the repository.

## Testing

API endpoints can be tested using:
- StudentManagementAPI.http
- Postman
- HTTP requests

## Author

**Ansh Pandey**

GitHub: [@theanshpandeyy](https://github.com/theanshpandeyy)

## License

This project is available for educational and demonstration purposes.
