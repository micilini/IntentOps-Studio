namespace IntentOps.Core.Persistence.SqliteMigrations;

internal static class Migration_001_Initial
{
    public const int Version = 1;

    public const string Sql = """
    BEGIN;

    CREATE TABLE schema_version (
        version INTEGER NOT NULL
    );

    CREATE TABLE imports (
        id TEXT PRIMARY KEY,
        source_path TEXT NOT NULL,
        source_format TEXT NOT NULL,
        imported_at TEXT NOT NULL,
        conversation_count INTEGER NOT NULL,
        message_count INTEGER NOT NULL
    );

    CREATE TABLE conversations (
        id TEXT PRIMARY KEY,
        import_id TEXT NOT NULL,
        channel TEXT,
        started_at TEXT,
        ended_at TEXT,
        status TEXT,
        customer_id TEXT,
        outcome_json TEXT
    );

    CREATE TABLE messages (
        id TEXT PRIMARY KEY,
        conversation_id TEXT NOT NULL,
        timestamp TEXT NOT NULL,
        sender TEXT NOT NULL,
        text TEXT NOT NULL,
        bot_intent TEXT,
        confidence REAL,
        is_useful INTEGER NOT NULL DEFAULT 1
    );

    CREATE TABLE samples (
        id TEXT PRIMARY KEY,
        message_id TEXT NOT NULL,
        text TEXT NOT NULL,
        suggested_intent TEXT,
        suggested_confidence REAL,
        suggested_source TEXT,
        confirmed_intent TEXT,
        reviewed_by_human INTEGER NOT NULL DEFAULT 0,
        review_action TEXT,
        reviewed_at TEXT
    );

    CREATE TABLE evaluations (
        id TEXT PRIMARY KEY,
        model_id TEXT NOT NULL,
        created_at TEXT NOT NULL,
        accuracy REAL,
        macro_f1 REAL,
        micro_f1 REAL,
        log_loss REAL,
        confusion_matrix_json TEXT,
        per_intent_metrics_json TEXT
    );

    CREATE INDEX idx_conversations_import_id ON conversations(import_id);
    CREATE INDEX idx_messages_conversation_id ON messages(conversation_id);
    CREATE INDEX idx_messages_is_useful ON messages(is_useful);
    CREATE INDEX idx_samples_message_id ON samples(message_id);
    CREATE INDEX idx_samples_confirmed_intent ON samples(confirmed_intent);
    CREATE INDEX idx_evaluations_created_at ON evaluations(created_at);

    INSERT INTO schema_version (version) VALUES (1);

    COMMIT;
    """;
}
