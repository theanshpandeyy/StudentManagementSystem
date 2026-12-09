# Student Management System – REST API

A backend application developed with ASP.NET Core Web API (.NET 10), C#, ADO.NET, and SQL Server for handling student information and admission-related operations.

## 1. Project Introduction

The Student Management API provides a structured interface for performing student and admission management tasks through REST endpoints.

The application demonstrates practical backend development concepts, including SQL Server connectivity, connected and disconnected data operations, transactional processing, in-memory caching, dependency injection, and standardized error responses.

## 2. Technology Stack

| Technology | Purpose |
|---|---|
| C# | Application development |
| ASP.NET Core Web API (.NET 10) | API framework |
| ADO.NET | Database operations |
| Microsoft.Data.SqlClient | SQL Server connectivity |
| Microsoft SQL Server | Relational database |
| IMemoryCache | In-memory data caching |
| Dependency Injection | Service management |
| ProblemDetails | Standardized error responses |
| REST | API communication |

## 3. Application Structure

The solution follows a layered architecture to separate responsibilities.

- **Controllers:** Handle incoming HTTP requests and return API responses.
- **Services:** Implement business rules and caching operations.
- **Repositories:** Execute database queries and manage SQL operations.
- **Models:** Define application entities.
- **DTOs:** Specify the structure of incoming and outgoing data.
- **Data:** Provides database connection management.
- **Options:** Contains configuration-related classes.
- **Exceptions:** Handles application-specific errors.

## 4. Functional Capabilities

The API includes the following functionality:

- Create, retrieve, modify, and remove student records.
- Perform CRUD operations on admission records.
- Execute parameterized SQL statements.
- Retrieve records using `SqlDataReader`.
- Implement disconnected data retrieval with `SqlDataAdapter` and `DataSet`.
- Establish parent-child relationships using `DataRelation`.
- Execute operations involving multiple database tables within SQL transactions.
- Support transaction commit and rollback.
- Configure memory caching through `IMemoryCache`.
- Invalidate cached entries when data changes.
- Handle duplicate email and foreign-key conflicts.
- Return structured error information through centralized `ProblemDetails` handling.

## 5. Database Design

**Database Name:** `StudentManagementDb`

**Required Tables:**

| Table | Description |
|---|---|
| `dbo.Students` | Stores student information |
| `dbo.Admissions` | Stores student admission details |

The SQL database and required table definitions must be prepared before starting the application.

## 6. Setup and Execution

### Prerequisites

Install the following tools:

- .NET 10 SDK
- Microsoft SQL Server
- SQL Server Management Studio (SSMS)
- Git

### Step 1: Download the Repository

```bash
git clone https://github.com/theanshpandeyy/StudentManagementSystem.git
```

### Step 2: Open the Project Directory

```bash
cd StudentManagementSystem
```

### Step 3: Set Up Database Connectivity

Update the SQL Server connection string inside:

`appsettings.Development.json`

Use the appropriate local SQL Server instance and database credentials.

### Step 4: Prepare the Database

Create `StudentManagementDb` and ensure both required tables are available.

### Step 5: Restore Packages

```bash
dotnet restore
```

### Step 6: Compile the Application

```bash
dotnet build
```

### Step 7: Start the API

```bash
dotnet run
```

## 7. Available API Routes

### Student Operations

| HTTP Method | Endpoint | Function |
|---|---|---|
| GET | `/api/students` | Retrieve all students |
| GET | `/api/students/{id}` | Retrieve a student by ID |
| POST | `/api/students` | Add a student |
| PUT | `/api/students/{id}` | Modify student information |
| DELETE | `/api/students/{id}` | Remove a student |
| GET | `/api/students/with-admissions/disconnected` | Retrieve student and admission data using disconnected access |
| POST | `/api/students/enroll` | Perform student enrollment |
| DELETE | `/api/students/{id}/cascade` | Delete a student with related records |

### Admission Operations

| HTTP Method | Endpoint | Function |
|---|---|---|
| GET | `/api/admissions` | Retrieve all admissions |
| GET | `/api/admissions/{id}` | Retrieve an admission by ID |
| POST | `/api/admissions` | Create an admission |
| PUT | `/api/admissions/{id}` | Update an admission |
| DELETE | `/api/admissions/{id}` | Delete an admission |

## 8. Application Configuration

The application supports configurable caching through the `CacheSettings` section in `appsettings.json`.

Database connection details should be maintained in local configuration files. Sensitive credentials and connection strings should not be uploaded to a public GitHub repository.

## 9. API Verification

The implemented routes can be tested using:

- `StudentManagementAPI.http`
- Postman
- Standard HTTP clients

These tools can be used to send requests, inspect responses, and verify the behavior of different API
