using FluentAssertions;
using IntentOps.Core.Persistence;
using IntentOps.Core.Persistence.SqliteMigrations;
using IntentOps.Core.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Persistence;

public sealed class SqliteProjectDatabaseTests
{
    private static readonly string[] ExpectedTables =
    [
        "schema_version",
        "imports",
        "conversations",
        "messages",
        "samples",
        "evaluations"
    ];

    private static readonly string[] ExpectedIndexes =
    [
        "idx_messages_conversation_id",
        "idx_conversations_import_id",
        "idx_messages_is_useful",
        "idx_samples_message_id",
        "idx_samples_confirmed_intent",
        "idx_evaluations_created_at"
    ];

    [Fact]
    public async Task EnsureCreatedAsync_creates_database_file()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        SqliteProjectDatabase database = new(dbPath);

        await database.EnsureCreatedAsync(CancellationToken.None);

        File.Exists(dbPath).Should().BeTrue();
    }

    [Fact]
    public async Task EnsureCreatedAsync_creates_all_tables()
    {
        using TempDirectoryFixture fixture = new();
        SqliteProjectDatabase database = new(CreateDatabasePath(fixture));

        await database.EnsureCreatedAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();

        foreach (string tableName in ExpectedTables)
        {
            bool exists = await TableExistsAsync(connection, tableName);
            exists.Should().BeTrue();
        }

        foreach (string indexName in ExpectedIndexes)
        {
            bool exists = await IndexExistsAsync(connection, indexName);
            exists.Should().BeTrue();
        }
    }

    [Fact]
    public async Task MigrateAsync_sets_schema_version_to_latest()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);

        await database.MigrateAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();

        int version = await database.GetSchemaVersionAsync(connection, CancellationToken.None);
        version.Should().Be(2);
    }

    [Fact]
    public async Task MigrateAsync_is_idempotent()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);

        await database.MigrateAsync(CancellationToken.None);
        await database.MigrateAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();

        int version = await database.GetSchemaVersionAsync(connection, CancellationToken.None);
        int versionRows = await CountSchemaVersionRowsAsync(connection);
        version.Should().Be(2);
        versionRows.Should().Be(2);
    }

    [Fact]
    public async Task EnsureCreatedAsync_creates_performance_indexes()
    {
        using TempDirectoryFixture fixture = new();
        SqliteProjectDatabase database = new(CreateDatabasePath(fixture));

        await database.EnsureCreatedAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();

        int indexCount = await CountIndexesAsync(
            connection,
            [
                "idx_conversations_import_id",
                "idx_messages_is_useful",
                "idx_evaluations_created_at"
            ]);

        indexCount.Should().Be(3);
    }

    [Fact]
    public async Task MigrateAsync_adds_performance_indexes_to_existing_v1_database()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);
        await using (SqliteConnection connection = database.OpenConnection())
        {
            await ExecuteNonQueryAsync(connection, Migration_001_Initial.Sql);
            await ExecuteNonQueryAsync(connection, "DROP INDEX idx_conversations_import_id;");
            await ExecuteNonQueryAsync(connection, "DROP INDEX idx_messages_is_useful;");
            await ExecuteNonQueryAsync(connection, "DROP INDEX idx_evaluations_created_at;");
        }

        await database.MigrateAsync(CancellationToken.None);
        await using SqliteConnection migratedConnection = database.OpenConnection();

        int indexCount = await CountIndexesAsync(
            migratedConnection,
            [
                "idx_conversations_import_id",
                "idx_messages_is_useful",
                "idx_evaluations_created_at"
            ]);
        int version = await database.GetSchemaVersionAsync(migratedConnection, CancellationToken.None);

        indexCount.Should().Be(3);
        version.Should().Be(2);
    }

    [Fact]
    public void OpenConnection_returns_open_connection()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);

        using SqliteConnection connection = database.OpenConnection();

        connection.State.Should().Be(System.Data.ConnectionState.Open);
    }

    [Fact]
    public async Task OpenConnection_applies_recommended_sqlite_pragmas()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);

        await using SqliteConnection connection = database.OpenConnection();

        string journalMode = Convert.ToString(await ExecuteScalarAsync(connection, "PRAGMA journal_mode;"))!;
        int synchronous = Convert.ToInt32(await ExecuteScalarAsync(connection, "PRAGMA synchronous;"));
        int busyTimeout = Convert.ToInt32(await ExecuteScalarAsync(connection, "PRAGMA busy_timeout;"));
        int foreignKeys = Convert.ToInt32(await ExecuteScalarAsync(connection, "PRAGMA foreign_keys;"));

        journalMode.Should().Be("wal");
        synchronous.Should().Be(1);
        busyTimeout.Should().Be(5000);
        foreignKeys.Should().Be(1);
    }

    [Fact]
    public async Task OpenConnectionAsync_returns_open_connection()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);

        await using SqliteConnection connection = await database.OpenConnectionAsync(CancellationToken.None);

        connection.State.Should().Be(System.Data.ConnectionState.Open);
    }

    [Fact]
    public async Task OpenConnectionAsync_applies_recommended_sqlite_pragmas()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);

        await using SqliteConnection connection = await database.OpenConnectionAsync(CancellationToken.None);

        string journalMode = Convert.ToString(await ExecuteScalarAsync(connection, "PRAGMA journal_mode;"))!;
        int synchronous = Convert.ToInt32(await ExecuteScalarAsync(connection, "PRAGMA synchronous;"));
        int busyTimeout = Convert.ToInt32(await ExecuteScalarAsync(connection, "PRAGMA busy_timeout;"));
        int foreignKeys = Convert.ToInt32(await ExecuteScalarAsync(connection, "PRAGMA foreign_keys;"));

        journalMode.Should().Be("wal");
        synchronous.Should().Be(1);
        busyTimeout.Should().Be(5000);
        foreignKeys.Should().Be(1);
    }

    [Fact]
    public async Task Encrypted_database_requires_matching_password()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase encryptedDatabase = new(dbPath, "correct-password");

        await using (SqliteConnection connection = await encryptedDatabase.OpenConnectionAsync(CancellationToken.None))
        {
            await ExecuteNonQueryAsync(connection, "CREATE TABLE secure_data (value TEXT NOT NULL);");
            await ExecuteNonQueryAsync(connection, "INSERT INTO secure_data (value) VALUES ('ok');");
        }

        await using (SqliteConnection connection = await new SqliteProjectDatabase(dbPath, "correct-password").OpenConnectionAsync(CancellationToken.None))
        {
            object? value = await ExecuteScalarAsync(connection, "SELECT value FROM secure_data;");
            value.Should().Be("ok");
        }

        Func<Task> act = async () =>
        {
            await using SqliteConnection connection = await new SqliteProjectDatabase(dbPath, "wrong-password").OpenConnectionAsync(CancellationToken.None);
            _ = await ExecuteScalarAsync(connection, "SELECT value FROM secure_data;");
        };

        await act.Should().ThrowAsync<SqliteException>();
    }

    [Fact]
    public async Task Encrypted_database_created_with_password_reopens_with_same_password()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase encryptedDatabase = new(dbPath, "password-a");

        await using (SqliteConnection connection = await encryptedDatabase.OpenConnectionAsync(CancellationToken.None))
        {
            await ExecuteNonQueryAsync(connection, "CREATE TABLE secure_data (value TEXT NOT NULL);");
            await ExecuteNonQueryAsync(connection, "INSERT INTO secure_data (value) VALUES ('ok');");
        }

        await using SqliteConnection reopenedConnection = await new SqliteProjectDatabase(dbPath, "password-a").OpenConnectionAsync(CancellationToken.None);
        object? value = await ExecuteScalarAsync(reopenedConnection, "SELECT value FROM secure_data;");

        value.Should().Be("ok");
    }

    [Fact]
    public async Task Encrypted_database_created_with_password_fails_without_password()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase encryptedDatabase = new(dbPath, "password-a");

        await encryptedDatabase.EnsureCreatedAsync(CancellationToken.None);

        Func<Task> act = async () =>
        {
            await using SqliteConnection connection = await new SqliteProjectDatabase(dbPath).OpenConnectionAsync(CancellationToken.None);
            _ = await ExecuteScalarAsync(connection, "SELECT COUNT(*) FROM sqlite_master;");
        };

        await act.Should().ThrowAsync<SqliteException>();
    }

    [Fact]
    public async Task Plaintext_database_reopens_without_password()
    {
        using TempDirectoryFixture fixture = new();
        string dbPath = CreateDatabasePath(fixture);
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        SqliteProjectDatabase database = new(dbPath);

        await using (SqliteConnection connection = await database.OpenConnectionAsync(CancellationToken.None))
        {
            await ExecuteNonQueryAsync(connection, "CREATE TABLE plain_data (value TEXT NOT NULL);");
            await ExecuteNonQueryAsync(connection, "INSERT INTO plain_data (value) VALUES ('ok');");
        }

        await using SqliteConnection reopenedConnection = await new SqliteProjectDatabase(dbPath).OpenConnectionAsync(CancellationToken.None);
        object? value = await ExecuteScalarAsync(reopenedConnection, "SELECT value FROM plain_data;");

        value.Should().Be("ok");
    }

    [Fact]
    public void Initial_migration_sql_is_transactional()
    {
        string sql = Migration_001_Initial.Sql.TrimStart();

        sql.Should().StartWith("BEGIN;");
        sql.TrimEnd().Should().EndWith("COMMIT;");
    }

    private static string CreateDatabasePath(TempDirectoryFixture fixture)
    {
        return Path.Combine(fixture.RootPath, "project", "intentops.db");
    }

    private static async Task<bool> TableExistsAsync(SqliteConnection connection, string tableName)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        command.Parameters.AddWithValue("$name", tableName);
        object? result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    private static async Task<bool> IndexExistsAsync(SqliteConnection connection, string indexName)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = $name;";
        command.Parameters.AddWithValue("$name", indexName);
        object? result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    private static async Task<int> CountSchemaVersionRowsAsync(SqliteConnection connection)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM schema_version;";
        object? result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private static async Task<int> CountIndexesAsync(SqliteConnection connection, IReadOnlyList<string> indexNames)
    {
        string inClause = string.Join(", ", indexNames.Select((_, index) => $"$name{index}"));
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name IN ({inClause});";
        for (int index = 0; index < indexNames.Count; index++)
        {
            command.Parameters.AddWithValue($"$name{index}", indexNames[index]);
        }

        object? result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private static async Task ExecuteNonQueryAsync(SqliteConnection connection, string commandText)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<object?> ExecuteScalarAsync(SqliteConnection connection, string commandText)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = commandText;
        return await command.ExecuteScalarAsync();
    }
}
