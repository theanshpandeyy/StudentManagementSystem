using System.Data;
using Microsoft.Data.SqlClient;
using StudentManagementAPI.Data;
using StudentManagementAPI.Exceptions;
using StudentManagementAPI.Models;

namespace StudentManagementAPI.Repositories;

/// <summary>
/// Pure ADO.NET implementation of <see cref="IAdmissionRepository"/> using connected data access.
/// </summary>
public sealed class AdmissionRepository : IAdmissionRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public AdmissionRepository(ISqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Admission>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT AdmissionId, StudentId, AdmissionDate, Status
            FROM dbo.Admissions
            ORDER BY AdmissionId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        var admissions = new List<Admission>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            admissions.Add(MapAdmission(reader));
        }

        return admissions;
    }

    public async Task<Admission?> GetByIdAsync(int admissionId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT AdmissionId, StudentId, AdmissionDate, Status
            FROM dbo.Admissions
            WHERE AdmissionId = @AdmissionId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AdmissionId", SqlDbType.Int).Value = admissionId;

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? MapAdmission(reader)
            : null;
    }

    public async Task<Admission> CreateAsync(
        int studentId,
        DateOnly? admissionDate = null,
        string? status = null,
        CancellationToken cancellationToken = default)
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

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;

        if (admissionDate.HasValue)
        {
            command.Parameters.Add("@AdmissionDate", SqlDbType.Date).Value = admissionDate.Value.ToDateTime(TimeOnly.MinValue);
        }

        if (normalizedStatus is not null)
        {
            command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = normalizedStatus;
        }

        return await ExecuteWithConstraintGuardAsync(async () =>
        {
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException("Failed to retrieve generated AdmissionId after inserting admission.");
            }

            return MapAdmission(reader);
        }, studentId).ConfigureAwait(false);
    }

    public async Task<Admission?> UpdateAsync(
        int admissionId,
        int studentId,
        DateOnly admissionDate,
        string status,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(status);

        const string sql = """
            UPDATE dbo.Admissions
            SET StudentId = @StudentId,
                AdmissionDate = @AdmissionDate,
                Status = @Status
            OUTPUT INSERTED.AdmissionId, INSERTED.StudentId, INSERTED.AdmissionDate, INSERTED.Status
            WHERE AdmissionId = @AdmissionId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AdmissionId", SqlDbType.Int).Value = admissionId;
        command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;
        command.Parameters.Add("@AdmissionDate", SqlDbType.Date).Value = admissionDate.ToDateTime(TimeOnly.MinValue);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = status.Trim();

        return await ExecuteWithConstraintGuardAsync(async () =>
        {
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);
            return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
                ? MapAdmission(reader)
                : null;
        }, studentId).ConfigureAwait(false);
    }

    public async Task<bool> DeleteAsync(int admissionId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM dbo.Admissions
            WHERE AdmissionId = @AdmissionId;
            """;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AdmissionId", SqlDbType.Int).Value = admissionId;

        var rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return rowsAffected > 0;
    }

    private static async Task<T> ExecuteWithConstraintGuardAsync<T>(Func<Task<T>> operation, int studentId)
    {
        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            if (ex.Message.Contains("CHECK constraint", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("CK_Admissions_Status", StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException(
                    "Admission status must be 'Pending', 'Approved', or 'Rejected'.",
                    ex);
            }

            throw new ConflictException(
                $"Student with ID {studentId} does not exist. An admission must reference an existing student.",
                ex);
        }
    }

    private static Admission MapAdmission(SqlDataReader reader) => new()
    {
        AdmissionId = reader.GetInt32(reader.GetOrdinal("AdmissionId")),
        StudentId = reader.GetInt32(reader.GetOrdinal("StudentId")),
        AdmissionDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("AdmissionDate"))),
        Status = reader.GetString(reader.GetOrdinal("Status"))
    };
}
