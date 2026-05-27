using System.Globalization;
using IntentOps.Core.Persistence.SqliteMigrations;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Persistence;

public sealed class SqliteProjectDatabase
{
    private const string SchemaVersionTableName = "schema_version";
    private const string TableExistsSql = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $tableName;";
    private const string SchemaVersionSql = "SELECT version FROM schema_version ORDER BY version DESC LIMIT 1;";
    private const int EmptySchemaVersion = 0;

    private readonly string _dbPath;
    private readonly string _connectionString;
    public SqliteProjectDatabase(string dbPath, string? databasePassword = null)
    {
        SqliteEncryptionBootstrapper.EnsureInitialized();
        _dbPath = dbPath;
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = dbPath,
            Pooling = false
        };

        if (!string.IsNullOrWhiteSpace(databasePassword))
        {
            builder.Password = databasePassword;
        }

        _connectionString = builder.ToString();
    }

    public SqliteConnection OpenConnection()
    {
        SqliteConnection connection = new(_connectionString);
        connection.Open();
        ConfigureConnection(connection);
        return connection;
    }

    public async Task<SqliteConnection> OpenConnectionAsync(CancellationToken ct)
    {
        SqliteConnection connection = new(_connectionString);

        try
        {
            await connection.OpenAsync(ct);
            await ConfigureConnectionAsync(connection, ct);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static void ConfigureConnection(SqliteConnection connection)
    {
        ExecuteConnectionPragma(connection, "PRAGMA journal_mode=WAL;");
        ExecuteConnectionPragma(connection, "PRAGMA synchronous=NORMAL;");
        ExecuteConnectionPragma(connection, "PRAGMA busy_timeout=5000;");
        ExecuteConnectionPragma(connection, "PRAGMA foreign_keys=ON;");
    }

    private static async Task ConfigureConnectionAsync(SqliteConnection connection, CancellationToken ct)
    {
        await ExecuteConnectionPragmaAsync(connection, "PRAGMA journal_mode=WAL;", ct);
        await ExecuteConnectionPragmaAsync(connection, "PRAGMA synchronous=NORMAL;", ct);
        await ExecuteConnectionPragmaAsync(connection, "PRAGMA busy_timeout=5000;", ct);
        await ExecuteConnectionPragmaAsync(connection, "PRAGMA foreign_keys=ON;", ct);
    }

    private static void ExecuteConnectionPragma(SqliteConnection connection, string commandText)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = commandText;
        command.ExecuteNonQuery();
    }

    private static async Task ExecuteConnectionPragmaAsync(
        SqliteConnection connection,
        string commandText,
        CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task EnsureCreatedAsync(CancellationToken ct)
    {
        string? directory = Path.GetDirectoryName(_dbPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await MigrateAsync(ct);
    }

    public async Task MigrateAsync(CancellationToken ct)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(ct);
        int schemaVersion = await GetSchemaVersionAsync(connection, ct);

        if (schemaVersion < Migration_001_Initial.Version)
        {
            await ExecuteMigrationAsync(connection, Migration_001_Initial.Sql, ct);
            schemaVersion = Migration_001_Initial.Version;
        }

        if (schemaVersion < Migration_002_AddPerformanceIndexes.Version)
        {
            await ExecuteMigrationAsync(connection, Migration_002_AddPerformanceIndexes.Sql, ct);
        }
    }

    private static async Task ExecuteMigrationAsync(SqliteConnection connection, string sql, CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> GetSchemaVersionAsync(
        SqliteConnection connection,
        CancellationToken ct)
    {
        bool exists = await TableExistsAsync(connection, SchemaVersionTableName, ct);
        if (!exists)
        {
            return EmptySchemaVersion;
        }

        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = SchemaVersionSql;
        object? result = await command.ExecuteScalarAsync(ct);
        return result is null || result == DBNull.Value
            ? EmptySchemaVersion
            : Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    private static async Task<bool> TableExistsAsync(
        SqliteConnection connection,
        string tableName,
        CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = TableExistsSql;
        command.Parameters.AddWithValue("$tableName", tableName);
        object? result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture) > EmptySchemaVersion;
    }
}
