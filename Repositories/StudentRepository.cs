using System.Data;
using Microsoft.Data.SqlClient;
using StudentManagementAPI.Data;
using StudentManagementAPI.DTOs;
using StudentManagementAPI.Exceptions;
using StudentManagementAPI.Models;

namespace StudentManagementAPI.Repositories;

/// <summary>
/// Pure ADO.NET implementation of <see cref="IStudentRepository"/> using connected data access.
/// </summary>
public sealed class StudentRepository : IStudentRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public StudentRepository(ISqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Student>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT StudentId, FullName, Email, Course, CreatedAt
            FROM dbo.Students
            ORDER BY StudentId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        var students = new List<Student>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            students.Add(MapStudent(reader));
        }

        return students;
    }

    public async Task<IReadOnlyList<StudentAdmissionsSnapshotDto>> GetStudentsWithAdmissionsDisconnectedAsync(
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT StudentId, FullName, Email, Course, CreatedAt
            FROM dbo.Students
            ORDER BY StudentId;

            SELECT AdmissionId, StudentId, AdmissionDate, Status
            FROM dbo.Admissions
            ORDER BY AdmissionId;
            """;

        using var dataSet = new DataSet("StudentAdmissionsSnapshot");

        await using (var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false))
        await using (var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken).ConfigureAwait(false))
        await using (var command = new SqlCommand(sql, connection, transaction))
        using (var adapter = new SqlDataAdapter(command))
        {
            adapter.TableMappings.Add("Table", "Students");
            adapter.TableMappings.Add("Table1", "Admissions");

            cancellationToken.ThrowIfCancellationRequested();
            adapter.Fill(dataSet);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            await connection.CloseAsync().ConfigureAwait(false);
        }

        return MapSnapshotFromDataSet(dataSet);
    }

    public async Task<Student?> GetByIdAsync(int studentId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT StudentId, FullName, Email, Course, CreatedAt
            FROM dbo.Students
            WHERE StudentId = @StudentId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? MapStudent(reader)
            : null;
    }

    public async Task<Student> CreateAsync(string fullName, string email, string course, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(course);

        const string sql = """
            INSERT INTO dbo.Students (FullName, Email, Course)
            OUTPUT INSERTED.StudentId, INSERTED.CreatedAt
            VALUES (@FullName, @Email, @Course);
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        AddStudentWriteParameters(command, fullName, email, course);

        return await ExecuteWithUniqueEmailGuardAsync(async () =>
        {
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException("Failed to retrieve generated StudentId after inserting student.");
            }

            return new Student
            {
                StudentId = reader.GetInt32(reader.GetOrdinal("StudentId")),
                FullName = fullName,
                Email = email,
                Course = course,
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
            };
        }, email).ConfigureAwait(false);
    }

    public async Task<(Student Student, Admission Admission)> CreateStudentWithAdmissionAsync(
        string fullName,
        string email,
        string course,
        DateOnly? admissionDate = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(course);

        const string insertStudentSql = """
            INSERT INTO dbo.Students (FullName, Email, Course)
            OUTPUT INSERTED.StudentId, INSERTED.CreatedAt
            VALUES (@FullName, @Email, @Course);
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            Student createdStudent;
            await using (var studentCommand = new SqlCommand(insertStudentSql, connection, transaction))
            {
                AddStudentWriteParameters(studentCommand, fullName, email, course);

                await using var studentReader = await studentCommand
                    .ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken)
                    .ConfigureAwait(false);

                if (!await studentReader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    throw new InvalidOperationException("Failed to retrieve generated StudentId after inserting student.");
                }

                createdStudent = new Student
                {
                    StudentId = studentReader.GetInt32(studentReader.GetOrdinal("StudentId")),
                    FullName = fullName,
                    Email = email,
                    Course = course,
                    CreatedAt = studentReader.GetDateTime(studentReader.GetOrdinal("CreatedAt"))
                };
            }

            Admission createdAdmission;
            await using (var admissionCommand = BuildInsertAdmissionCommand(
                connection,
                transaction,
                createdStudent.StudentId,
                admissionDate,
                status))
            {
                await using var admissionReader = await admissionCommand
                    .ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken)
                    .ConfigureAwait(false);

                if (!await admissionReader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    throw new InvalidOperationException("Failed to retrieve generated AdmissionId after inserting admission.");
                }

                createdAdmission = new Admission
                {
                    AdmissionId = admissionReader.GetInt32(admissionReader.GetOrdinal("AdmissionId")),
                    StudentId = admissionReader.GetInt32(admissionReader.GetOrdinal("StudentId")),
                    AdmissionDate = DateOnly.FromDateTime(admissionReader.GetDateTime(admissionReader.GetOrdinal("AdmissionDate"))),
                    Status = admissionReader.GetString(admissionReader.GetOrdinal("Status"))
                };
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return (createdStudent, createdAdmission);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await RollbackSafelyAsync(transaction).ConfigureAwait(false);
            throw new ConflictException(
                $"A student with email '{email}' already exists.",
                ex);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            await RollbackSafelyAsync(transaction).ConfigureAwait(false);
            if (ex.Message.Contains("CHECK constraint", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("CK_Admissions_Status", StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException(
                    "Admission status must be 'Pending', 'Approved', or 'Rejected'.",
                    ex);
            }

            throw new ConflictException(
                "Unable to create student and admission due to a database constraint conflict.",
                ex);
        }
        catch
        {
            await RollbackSafelyAsync(transaction).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<bool> DeleteStudentCascadeAsync(int studentId, CancellationToken cancellationToken = default)
    {
        const string deleteAdmissionsSql = """
            DELETE FROM dbo.Admissions
            WHERE StudentId = @StudentId;
            """;

        const string deleteStudentSql = """
            DELETE FROM dbo.Students
            WHERE StudentId = @StudentId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using (var admissionsCommand = new SqlCommand(deleteAdmissionsSql, connection, transaction))
            {
                admissionsCommand.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;
                await admissionsCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            int deletedStudents;
            await using (var studentCommand = new SqlCommand(deleteStudentSql, connection, transaction))
            {
                studentCommand.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;
                deletedStudents = await studentCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            if (deletedStudents == 0)
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
                return false;
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch
        {
            await RollbackSafelyAsync(transaction).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<Student?> UpdateAsync(int studentId, string fullName, string email, string course, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(course);

        const string sql = """
            UPDATE dbo.Students
            SET FullName = @FullName,
                Email = @Email,
                Course = @Course
            OUTPUT INSERTED.StudentId, INSERTED.FullName, INSERTED.Email, INSERTED.Course, INSERTED.CreatedAt
            WHERE StudentId = @StudentId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;
        AddStudentWriteParameters(command, fullName, email, course);

        return await ExecuteWithUniqueEmailGuardAsync(async () =>
        {
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);
            return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
                ? MapStudent(reader)
                : null;
        }, email).ConfigureAwait(false);
    }

    public async Task<bool> DeleteAsync(int studentId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM dbo.Students
            WHERE StudentId = @StudentId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;

        try
        {
            var rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return rowsAffected > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new ConflictException(
                $"Student with ID {studentId} cannot be deleted because existing admission records reference this student.",
                ex);
        }
    }

    private static SqlCommand BuildInsertAdmissionCommand(
        SqlConnection connection,
        SqlTransaction transaction,
        int studentId,
        DateOnly? admissionDate,
        string? status)
    {
        var columns = new List<string> { "StudentId" };
        var values = new List<string> { "@StudentId" };

        if (admissionDate.HasValue)
        {
            columns.Add("AdmissionDate");
            values.Add("@AdmissionDate");
        }

        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        if (normalizedStatus is not null)
        {
            columns.Add("Status");
            values.Add("@Status");
        }

        var sql = $"""
            INSERT INTO dbo.Admissions ({string.Join(", ", columns)})
            OUTPUT INSERTED.AdmissionId, INSERTED.StudentId, INSERTED.AdmissionDate, INSERTED.Status
            VALUES ({string.Join(", ", values)});
            """;

        var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;

        if (admissionDate.HasValue)
        {
            command.Parameters.Add("@AdmissionDate", SqlDbType.Date).Value = admissionDate.Value.ToDateTime(TimeOnly.MinValue);
        }

        if (normalizedStatus is not null)
        {
            command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = normalizedStatus;
        }

        return command;
    }

    private static async Task RollbackSafelyAsync(SqlTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Preserve the original exception if the transaction or connection already terminated.
        }
    }

    private static async Task<T> ExecuteWithUniqueEmailGuardAsync<T>(Func<Task<T>> operation, string email)
    {
        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new ConflictException(
                $"A student with email '{email}' already exists.",
                ex);
        }
    }

    private static void AddStudentWriteParameters(SqlCommand command, string fullName, string email, string course)
    {
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = fullName;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = email;
        command.Parameters.Add("@Course", SqlDbType.NVarChar, 100).Value = course;
    }

    private static IReadOnlyList<StudentAdmissionsSnapshotDto> MapSnapshotFromDataSet(DataSet dataSet)
    {
        var studentsTable = dataSet.Tables["Students"]
            ?? throw new InvalidOperationException("Students DataTable was not populated.");
        var admissionsTable = dataSet.Tables["Admissions"]
            ?? throw new InvalidOperationException("Admissions DataTable was not populated.");

        var parentColumn = studentsTable.Columns["StudentId"]
            ?? throw new InvalidOperationException("Students.StudentId column was not found.");
        var childColumn = admissionsTable.Columns["StudentId"]
            ?? throw new InvalidOperationException("Admissions.StudentId column was not found.");

        var relation = new DataRelation(
            "StudentAdmissions",
            parentColumn,
            childColumn,
            createConstraints: false);
        dataSet.Relations.Add(relation);

        var snapshots = new List<StudentAdmissionsSnapshotDto>(studentsTable.Rows.Count);
        foreach (DataRow studentRow in studentsTable.Rows)
        {
            var childRows = studentRow.GetChildRows(relation);
            var admissions = new List<AdmissionResponse>(childRows.Length);

            foreach (var admissionRow in childRows)
            {
                admissions.Add(new AdmissionResponse(
                    AdmissionId: admissionRow.Field<int>("AdmissionId"),
                    StudentId: admissionRow.Field<int>("StudentId"),
                    AdmissionDate: DateOnly.FromDateTime(admissionRow.Field<DateTime>("AdmissionDate")),
                    Status: admissionRow.Field<string>("Status") ?? string.Empty));
            }

            snapshots.Add(new StudentAdmissionsSnapshotDto(
                StudentId: studentRow.Field<int>("StudentId"),
                FullName: studentRow.Field<string>("FullName") ?? string.Empty,
                Email: studentRow.Field<string>("Email") ?? string.Empty,
                Course: studentRow.Field<string>("Course") ?? string.Empty,
                CreatedAt: studentRow.Field<DateTime>("CreatedAt"),
                Admissions: admissions));
        }

        return snapshots;
    }

    private static Student MapStudent(SqlDataReader reader) => new()
    {
        StudentId = reader.GetInt32(reader.GetOrdinal("StudentId")),
        FullName = reader.GetString(reader.GetOrdinal("FullName")),
        Email = reader.GetString(reader.GetOrdinal("Email")),
        Course = reader.GetString(reader.GetOrdinal("Course")),
        CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
    };
}
