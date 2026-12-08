
# Database Documentation

## 1. Overview

StudentManagementAPI uses Microsoft SQL Server as its relational database.

The database stores student details and their associated admission information.

ADO.NET is used to execute database operations and manage communication between the application and SQL Server.

## 2. Database Information

| Property | Value |
|---|---|
| Database Management System | Microsoft SQL Server |
| Database Name | StudentManagementDb |
| Data Access Technology | ADO.NET |
| Primary Entities | Students, Admissions |
| Query Language | SQL |

Note: Confirm the actual database name in your project configuration.

## 3. Database Entities

### 3.1 Students

The Students table stores student information.

The application uses student-related information such as:

- Student ID
- Full Name
- Email
- Course
- Created Date

The exact SQL column names and data types should match the actual database schema.

### 3.2 Admissions

The Admissions table stores admission information associated with students.

The application supports admission information such as:

- Admission ID
- Student ID
- Admission Date
- Admission Status

Admission statuses supported by the student-with-admission creation workflow include:

- Pending
- Approved
- Rejected

Refer to the actual SQL schema for exact column definitions.

## 4. Entity Relationship

The application connects student records with admission records through student identifiers.

```mermaid
erDiagram
    STUDENTS ||--o{ ADMISSIONS : has

    STUDENTS {
        int StudentId PK
        string FullName
        string Email
        string Course
        datetime CreatedAt
    }

    ADMISSIONS {
        int AdmissionId PK
        int StudentId FK
        date AdmissionDate
        string Status
    }
```

Note: This is a conceptual representation. Verify the actual foreign key configuration and cardinality in SQL Server before treating it as the definitive schema.

## 5. Primary Keys and Foreign Keys

### Primary Keys

Primary keys uniquely identify individual records.

- StudentId identifies a student.
- AdmissionId identifies an admission.

### Foreign Keys

The Admissions table uses StudentId to associate admission records with students.

Foreign key constraints help maintain referential integrity.

## 6. Database Operations

The application performs the following database operations:

### Student Operations

- Retrieve all students.
- Retrieve a student by ID.
- Insert a student.
- Update student details.
- Delete a student.
- Retrieve student and admission information.

### Admission Operations

- Retrieve all admissions.
- Retrieve an admission by ID.
- Insert an admission.
- Update admission information.
- Delete an admission.

### Advanced Operations

- Create a student and admission together using a SQL transaction.
- Perform cascade deletion through an application-level transactional workflow.
- Retrieve disconnected student and admission snapshots.

## 7. Database Connection Configuration

The application requires a valid SQL Server connection string.

A typical connection string for SQL Server Express with Windows Authentication looks like:

```text
Server=localhost\SQLEXPRESS;
Database=StudentManagementDb;
Trusted_Connection=True;
TrustServerCertificate=True;
```

For SQL Server LocalDB, the server configuration may differ.

Use the connection string appropriate for your SQL Server installation.

Do not publish production credentials or passwords.

## 8. Database Setup

### Step 1: Install SQL Server

Install and configure Microsoft SQL Server.

### Step 2: Open SQL Server Management Studio

Connect to your SQL Server instance.

### Step 3: Create the Database

Create the database using the actual database name configured by your application.

```sql
CREATE DATABASE StudentManagementDb;
GO
```

### Step 4: Create the Tables

Execute the SQL table creation scripts from your project's database setup scripts.

Ensure that:

- Primary keys are configured.
- Foreign keys are configured.
- Required columns are created.
- Data types match the application models.
- Unique constraints are applied where required.

### Step 5: Configure the Connection String

Update the connection string in the configuration source used by the application.

### Step 6: Verify the Connection

Run the application and test an API endpoint that retrieves database records.

## 9. Data Integrity

The application uses database constraints and transactional operations to maintain data consistency.

Important considerations:

- Unique student email values, if enforced by the database.
- Valid student references for admission records.
- Appropriate data types and column lengths.
- Transactional operations for related database changes.
- Rollback when a transactional operation fails.

## 10. Database Access Strategy

The application demonstrates two data access approaches.

### Connected Data Access

Uses ADO.NET components such as:

- SqlConnection
- SqlCommand
- SqlDataReader

### Disconnected Data Access

Uses:

- SqlDataAdapter
- DataSet
- DataTable

The disconnected approach is used to retrieve student and admission snapshot information.

## 11. Security Considerations

- Never publish database passwords.
- Use environment-specific connection strings.
- Avoid committing sensitive configuration files.
- Use parameterized SQL commands.
- Apply appropriate SQL Server permissions.
- Avoid exposing internal database errors to API clients.

## 12. Summary

The database layer provides persistent storage for student and admission records.

ADO.NET provides direct control over database connectivity, SQL execution, transactions, and disconnected data retrieval.
