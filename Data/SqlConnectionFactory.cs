using Microsoft.Data.SqlClient;

namespace StudentManagementAPI.Data;

/// <summary>
/// Abstraction for creating SQL Server ADO.NET connections.
/// </summary>
public interface ISqlConnectionFactory
{
    /// <summary>
    /// Creates a new, unopened <see cref="SqlConnection"/> configured for the target database.
    /// </summary>
    SqlConnection CreateConnection();

    /// <summary>
    /// Creates and asynchronously opens a new <see cref="SqlConnection"/>.
    /// </summary>
    Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Factory that creates <see cref="SqlConnection"/> instances using the configured connection string.
/// </summary>
public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private const string DefaultConnectionName = "DefaultConnection";
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(DefaultConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{DefaultConnectionName}' is missing or empty.");
        }

        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public SqlConnection CreateConnection() => new(_connectionString);

    /// <inheritdoc />
    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
