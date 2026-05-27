namespace IntentOps.Core.Persistence.SqliteMigrations;

internal static class Migration_002_AddPerformanceIndexes
{
    public const int Version = 2;

    public const string Sql = """
    CREATE INDEX IF NOT EXISTS idx_conversations_import_id ON conversations(import_id);
    CREATE INDEX IF NOT EXISTS idx_messages_is_useful ON messages(is_useful);
    CREATE INDEX IF NOT EXISTS idx_evaluations_created_at ON evaluations(created_at);

    INSERT INTO schema_version (version) VALUES (2);
    """;
}
