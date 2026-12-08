
# Application Architecture

## 1. Introduction

StudentManagementAPI follows a layered architecture that separates HTTP request handling, business logic, and database operations.

The primary objective of this architecture is to improve:

- Code maintainability
- Separation of concerns
- Reusability
- Testability
- Scalability
- Database abstraction

## 2. High-Level Architecture

```mermaid
flowchart TD
    A[API Client / Thunder Client] --> B[Controllers]
    B --> C[Services]
    C --> D[Repositories]
    D --> E[ADO.NET]
    E --> F[(SQL Server)]

    C --> G[IMemoryCache]
    B --> H[Centralized Exception Handling]
    C --> H
    D --> H
```

## 3. Application Layers

### 3.1 Controller Layer

The Controller Layer handles incoming HTTP requests.

Responsibilities:

- Receive HTTP requests.
- Process route parameters and request bodies.
- Work with request DTOs.
- Call the appropriate service methods.
- Return HTTP status codes and response DTOs.

Controllers do not directly execute SQL queries.

### 3.2 Service Layer

The Service Layer contains application business logic.

Responsibilities:

- Coordinate repository operations.
- Apply business rules.
- Manage caching.
- Invalidate cached data when required.
- Handle application-level workflows.
- Coordinate student and admission operations.

The service layer communicates with repositories through interfaces.

### 3.3 Repository Layer

The Repository Layer handles database communication.

It uses ADO.NET to interact with SQL Server.

Responsibilities:

- Open and manage SQL connections.
- Execute SQL commands.
- Retrieve database records.
- Insert, update, and delete records.
- Execute transactions.
- Handle connected and disconnected data access.
- Map database results into application models and DTOs.

### 3.4 Database Layer

Microsoft SQL Server is used to store application data.

The main entities are:

- Students
- Admissions

Relationships and constraints are maintained through database keys and constraints.

## 4. Data Access with ADO.NET

The project uses ADO.NET instead of Entity Framework Core.

### Connected Architecture

Connected data access is used for database operations that work directly with an active database connection.

Relevant ADO.NET components include:

- SqlConnection
- SqlCommand
- SqlDataReader

### Disconnected Architecture

Disconnected data access allows data to be retrieved and worked with without keeping the database connection open throughout the application's processing.

The project demonstrates:

- SqlDataAdapter
- DataSet
- DataTable

This approach is used for disconnected student and admission snapshot retrieval.

## 5. Transaction Management

SQL transactions are used when multiple database operations must succeed or fail together.

The project demonstrates transactional workflows such as creating a student together with admission information.

Transaction workflow:

```mermaid
flowchart TD
    A[Begin Transaction] --> B[Insert Student]
    B --> C[Insert Admission]
    C --> D{All Operations Successful?}
    D -->|Yes| E[Commit Transaction]
    D -->|No| F[Rollback Transaction]
    E --> G[Return Success]
    F --> H[Return Error]
```

A transaction helps maintain data consistency when multiple related database changes are involved.

## 6. Caching

The application uses IMemoryCache for in-memory caching.

Purpose:

- Reduce repeated database queries.
- Improve response performance for eligible read operations.
- Reuse previously retrieved data.
- Reduce unnecessary database access.

### Cache Invalidation

When relevant data is modified, the corresponding cache entries must be invalidated to prevent stale data from being returned.

Typical operations that require cache invalidation include:

- Creating a student.
- Updating a student.
- Deleting a student.
- Creating an admission.
- Updating an admission.
- Deleting an admission.

The exact invalidation rules depend on the affected cached data.

## 7. Centralized Exception Handling

The application uses centralized exception handling to maintain consistent error responses.

Instead of duplicating error-handling logic in every controller, exceptions are processed through the application's exception-handling component.

The implementation includes:

- Centralized exception mapping.
- Consistent ProblemDetails responses.
- Appropriate HTTP status codes.
- Resource conflict handling.
- Internal server error handling.

Example HTTP error categories:

| Exception Condition | Expected Status |
|---|---|
| Invalid request | 400 |
| Resource not found | 404 |
| Resource conflict | 409 |
| Unexpected server error | 500 |

## 8. Dependency Injection

Dependency Injection is used to provide required services and repository implementations.

This reduces direct dependencies between application layers.

The application uses interfaces for service and repository contracts.

For example:

```text
IStudentRepository
       |
       v
StudentRepository

IStudentService
       |
       v
StudentService
```

The dependency injection registrations are configured in Program.cs.

## 9. Asynchronous Programming

Asynchronous programming is used for database-related operations.

Examples include:

- ExecuteReaderAsync
- ExecuteNonQueryAsync
- OpenAsync

CancellationToken is supported by relevant operations to allow cancellation of ongoing requests.

This helps avoid unnecessarily blocking request-processing threads during I/O operations.

## 10. Request Processing Flow

A typical request follows this sequence:

1. Client sends an HTTP request.
2. Controller receives the request.
3. Request DTO validation is performed.
4. Controller invokes the appropriate service.
5. Service applies business logic.
6. Service calls the repository.
7. Repository executes ADO.NET operations.
8. SQL Server processes the database request.
9. Repository returns the result.
10. Service processes the result.
11. Controller returns the HTTP response.

## 11. Design Benefits

The selected architecture provides:

- Clear separation of responsibilities.
- Easier maintenance and debugging.
- Reduced coupling between layers.
- Reusable database operations.
- Centralized business logic.
- Better support for future enhancements.

## 12. Summary

StudentManagementAPI demonstrates a layered ASP.NET Core Web API architecture using ADO.NET and SQL Server.

It combines repository and service patterns, transaction management, caching, disconnected data access, and centralized exception handling to demonstrate practical backend development concepts.
