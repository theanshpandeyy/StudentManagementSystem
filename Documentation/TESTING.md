
# API Testing Documentation

## 1. Overview

StudentManagementAPI was manually tested using Thunder Client, a Visual Studio Code extension for testing REST APIs.

The objective of testing was to verify that the API endpoints, business logic, database operations, validation, and exception handling work as expected.

## 2. Testing Environment

| Component | Details |
|---|---|
| Testing Tool | Thunder Client |
| Framework | ASP.NET Core Web API |
| Database | Microsoft SQL Server |
| Data Access | ADO.NET |
| Request Format | JSON |
| API Type | RESTful API |
| Testing Method | Manual API Testing |

## 3. Testing Categories

The application was tested across the following areas:

1. Student CRUD operations.
2. Admission CRUD operations.
3. Request validation.
4. Invalid resource handling.
5. Duplicate record handling.
6. Database relationship constraints.
7. Transaction management.
8. Cascade delete operations.
9. Disconnected data retrieval.
10. Caching behavior.
11. Centralized exception handling.

## 4. Student API Testing

### Test Case 1: Retrieve All Students

**Method:** GET

**Purpose:** Verify that the API retrieves all student records.

**Expected Result:**
- HTTP 200 OK.
- Student collection returned successfully.

**Actual Result:** Record the result from Thunder Client.

### Test Case 2: Retrieve Student by ID

**Method:** GET

**Purpose:** Verify retrieval of an individual student.

**Expected Result:**
- HTTP 200 OK for an existing student.
- HTTP 404 Not Found for a nonexistent student.

### Test Case 3: Create Student

**Method:** POST

**Purpose:** Verify insertion of a new student record.

**Expected Result:**
- HTTP 201 Created, if implemented by the endpoint.
- Student record saved successfully.

### Test Case 4: Update Student

**Method:** PUT

**Purpose:** Verify that an existing student can be updated.

**Expected Result:**
- Appropriate successful HTTP response.
- Updated values reflected in subsequent retrieval.

### Test Case 5: Delete Student

**Method:** DELETE

**Purpose:** Verify student deletion.

**Expected Result:**
- HTTP 204 No Content when deletion succeeds.
- HTTP 404 Not Found when the student does not exist.
- HTTP 409 Conflict when deletion is blocked by related data or another resource conflict.

## 5. Admission API Testing

### Test Case 6: Retrieve All Admissions

**Method:** GET

**Purpose:** Verify retrieval of admission records.

**Expected Result:** HTTP 200 OK.

### Test Case 7: Retrieve Admission by ID

**Method:** GET

**Purpose:** Verify individual admission retrieval.

**Expected Result:**
- HTTP 200 OK for an existing admission.
- HTTP 404 Not Found for a nonexistent admission.

### Test Case 8: Create Admission

**Method:** POST

**Purpose:** Verify admission record creation.

**Expected Result:** Appropriate successful HTTP response and database insertion.

### Test Case 9: Update Admission

**Method:** PUT

**Purpose:** Verify that existing admission information can be modified.

**Expected Result:** Appropriate successful HTTP response and updated database record.

### Test Case 10: Delete Admission

**Method:** DELETE

**Purpose:** Verify admission record deletion.

**Expected Result:** Appropriate successful HTTP response.

## 6. Validation Testing

The application was tested with invalid and incomplete request data.

| Scenario | Expected Behavior |
|---|---|
| Missing required name | Validation failure |
| Invalid email | Validation failure, if validated |
| Missing required email | Validation failure |
| Exceeding maximum field length | Validation failure or controlled database error |
| Invalid admission status | Validation failure |
| Invalid request body | HTTP 400 where applicable |

## 7. Duplicate Record Testing

**Purpose:** Verify duplicate student email handling.

Testing procedure:

1. Create a student using a unique email.
2. Submit another student request using the same email.
3. Check the API response.
4. Verify that duplicate data is not inserted.

Expected behavior:

The application should reject duplicate records according to its configured validation and database constraints.

Expected HTTP response: HTTP 409 if mapped as a resource conflict.

## 8. Resource Not Found Testing

Test requests using IDs that do not exist.

Examples:

- Retrieve a nonexistent student.
- Update a nonexistent student.
- Delete a nonexistent student.
- Retrieve a nonexistent admission.

Expected behavior:

The API should return HTTP 404 Not Found where applicable.

## 9. Transaction Testing

The combined student and admission creation workflow was designed to use SQL transactions.

Testing procedure:

1. Submit valid student and admission information.
2. Verify that both records are created.
3. Test a failure scenario during the transactional workflow.
4. Verify that the transaction rolls back.
5. Check that no incomplete records remain.

Expected behavior:

- Successful operations should commit the transaction.
- Failed operations should roll back the transaction.

## 10. Cascade Delete Testing

Testing procedure:

1. Create a student.
2. Associate one or more admissions with the student.
3. Execute the cascade-delete endpoint.
4. Verify that the student and associated admission records are removed.
5. Check database consistency.

Expected behavior:

The transactional cascade-delete operation should remove the associated records according to the implementation.

## 11. Disconnected Data Access Testing

Purpose:

Verify student and admission retrieval using disconnected ADO.NET data access.

Testing procedure:

1. Create student records.
2. Associate admission records.
3. Execute the disconnected retrieval endpoint.
4. Verify that student and admission information is returned.
5. Check that the response uses application DTOs.

Expected behavior:

The API should return structured student and admission data without exposing DataSet or DataTable objects.

## 12. Caching Testing

Purpose:

Verify in-memory caching behavior.

Testing procedure:

1. Execute a cache-enabled GET endpoint.
2. Execute the same request again.
3. Verify cache behavior through the application's implementation and logs, if available.
4. Modify the related data.
5. Retrieve the data again.
6. Verify that stale cached data is not returned.

Expected behavior:

- Repeated eligible read operations can use cached data.
- Relevant write operations should invalidate affected cache entries.

## 13. Exception Handling Testing

The centralized exception handler was tested to verify consistent error responses.

Test scenarios include:

- Resource not found.
- Resource conflict.
- Invalid request.
- Unexpected server-side exception.

Expected behavior:

The API should return an appropriate HTTP status and a structured ProblemDetails response where configured.

## 14. Testing Summary

The testing process covers the major functional and error-handling areas of the application.

| Testing Area | Verification |
|---|---|
| Student CRUD | Verify all operations |
| Admission CRUD | Verify all operations |
| Input Validation | Verify invalid requests |
| Duplicate Handling | Verify uniqueness rules |
| Resource Not Found | Verify 404 handling |
| Transaction Management | Verify commit and rollback |
| Cascade Delete | Verify related record deletion |
| Disconnected Access | Verify structured snapshot response |
| Caching | Verify cache reuse and invalidation |
| Exception Handling | Verify standardized error responses |

Only mark a test as passed after confirming the actual result.

## 15. Testing Tool

Thunder Client was used to send HTTP requests, provide JSON request bodies, inspect API responses, and verify HTTP status codes.

Official extension:

https://www.thunderclient.com/

## 16. Screenshots

Add screenshots of actual API tests to the following folder:

```text
Documentation/screenshots/
```

Suggested screenshots:

- Student retrieval.
- Student creation.
- Student update.
- Student deletion.
- Admission creation.
- Validation error.
- Conflict response.
- Transactional operation.
- Disconnected retrieval.

Example Markdown image:

```markdown
![Student API Test](screenshots/get-students.png)
```

## 17. Conclusion

Manual testing using Thunder Client helped verify the application's main API operations, database interactions, transaction workflows, validation behavior, caching, and exception handling.

This testing process helped ensure that the major implemented features work as expected.
