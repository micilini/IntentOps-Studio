using System.Text;
using FluentAssertions;
using IntentOps.Core.Importers;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Importers;

public sealed class CsvConversationImporterTests
{
    [Fact]
    public async Task Imports_minimal_csv_with_required_columns()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, MinimalCsv());
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations.Should().ContainSingle();
        result.Conversations[0].Messages.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handles_quoted_text_with_commas()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, "conversation_id,timestamp,sender,text\nconv_1,2026-05-20T13:40:10Z,customer,\"Hello, support team\"");
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Text.Should().Be("Hello, support team");
    }

    [Fact]
    public async Task Handles_escaped_quotes_inside_quoted_text()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, "conversation_id,timestamp,sender,text\nconv_1,2026-05-20T13:40:10Z,customer,\"He said \"\"hello\"\" today\"");
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Text.Should().Be("He said \"hello\" today");
    }

    [Fact]
    public async Task Handles_multiline_quoted_text()
    {
        using TempDirectoryFixture fixture = new();
        string csv = string.Join('\n',
            "conversation_id,timestamp,sender,text",
            "conv_1,2026-05-20T13:40:10Z,customer,\"Primeira linha",
            "Segunda linha, com vírgula",
            "Terceira linha com \"\"aspas\"\"\"",
            "conv_1,2026-05-20T13:40:12Z,bot,Done");
        string filePath = await WriteCsvAsync(fixture, csv);
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations.Should().ContainSingle();
        result.Conversations[0].Messages.Should().HaveCount(2);
        result.Conversations[0].Messages[0].Text.Should().Be("Primeira linha\nSegunda linha, com vírgula\nTerceira linha com \"aspas\"");
        result.Conversations[0].Messages[1].Text.Should().Be("Done");
    }

    [Fact]
    public async Task Throws_when_multiline_quoted_text_is_not_closed()
    {
        using TempDirectoryFixture fixture = new();
        string csv = string.Join('\n',
            "conversation_id,timestamp,sender,text",
            "conv_1,2026-05-20T13:40:10Z,customer,\"Primeira linha",
            "Segunda linha sem fechamento");
        string filePath = await WriteCsvAsync(fixture, csv);
        CsvConversationImporter importer = new();

        Func<Task> act = () => importer.ImportAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<ImportValidationException>()
            .WithMessage("CSV quoted field was not closed starting at line 2.");
    }

    [Fact]
    public async Task Reads_windows_1252_csv_without_corrupting_accents()
    {
        using TempDirectoryFixture fixture = new();
        string csv = "conversation_id,timestamp,sender,text\nconv_1,2026-05-20T13:40:10Z,customer,\"Ação de proteção digital com ç, ã e õ.\"";
        string filePath = await WriteCsvAsync(fixture, csv, Windows1252Encoding());
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Text.Should().Be("Ação de proteção digital com ç, ã e õ.");
        result.Warnings.Should().Contain(warning => warning.Contains("Windows-1252", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Reads_utf8_bom_csv_without_corrupting_accents()
    {
        using TempDirectoryFixture fixture = new();
        string csv = "conversation_id,timestamp,sender,text\nconv_1,2026-05-20T13:40:10Z,customer,\"Ação de proteção digital com ç, ã e õ.\"";
        string filePath = await WriteCsvAsync(fixture, csv, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Text.Should().Be("Ação de proteção digital com ç, ã e õ.");
        result.Warnings.Should().NotContain(warning => warning.Contains("Windows-1252", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Adds_warning_when_csv_values_look_garbled()
    {
        using TempDirectoryFixture fixture = new();
        string csv = "conversation_id,timestamp,sender,text\nconv_1,2026-05-20T13:40:10Z,customer,\"AÃ§Ã£o de proteÃ§Ã£o digital.\"";
        string filePath = await WriteCsvAsync(fixture, csv);
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Warnings.Should().Contain(warning => warning.Contains("garbled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Ignores_unknown_optional_columns()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, "conversation_id,timestamp,sender,text,unexpected\nconv_1,2026-05-20T13:40:10Z,customer,Hello,value");
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Text.Should().Be("Hello");
    }

    [Fact]
    public async Task Throws_when_required_column_missing()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, "conversation_id,timestamp,sender\nconv_1,2026-05-20T13:40:10Z,customer");
        CsvConversationImporter importer = new();

        Func<Task> act = () => importer.ImportAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<ImportValidationException>();
    }

    [Fact]
    public async Task Throws_when_timestamp_is_invalid()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, "conversation_id,timestamp,sender,text\nconv_1,invalid,customer,Hello");
        CsvConversationImporter importer = new();

        Func<Task> act = () => importer.ImportAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<ImportValidationException>();
    }

    [Fact]
    public async Task Maps_optional_bot_intent_and_confidence()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, "conversation_id,timestamp,sender,text,bot_intent,confidence\nconv_1,2026-05-20T13:40:10Z,bot,Hello,greeting,0.82");
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Metadata!.BotIntent.Should().Be("greeting");
        result.Conversations[0].Messages[0].Metadata!.Confidence.Should().Be(0.82);
    }

    [Fact]
    public async Task Groups_rows_by_conversation_id()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, MinimalCsv() + "\nconv_2,2026-05-20T13:42:10Z,agent,Done,,,,");
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations.Should().HaveCount(2);
        result.Conversations.Single(conversation => conversation.ConversationId == "conv_1").Messages.Should().HaveCount(2);
    }

    [Fact]
    public async Task Maps_unknown_sender_to_unknown()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteCsvAsync(fixture, "conversation_id,timestamp,sender,text\nconv_1,2026-05-20T13:40:10Z,visitor,Hello");
        CsvConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Sender.Should().Be("unknown");
    }

    private static async Task<string> WriteCsvAsync(TempDirectoryFixture fixture, string content, Encoding? encoding = null)
    {
        string filePath = Path.Combine(fixture.RootPath, "conversations.csv");
        await File.WriteAllTextAsync(filePath, content, encoding ?? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return filePath;
    }

    private static Encoding Windows1252Encoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252);
    }

    private static string MinimalCsv()
    {
        return """
            conversation_id,timestamp,sender,text,bot_intent,confidence,human_handoff,resolved
            conv_1,2026-05-20T13:40:10Z,customer,"Oi, quero cancelar minha protecao digital.",,,false,true
            conv_1,2026-05-20T13:40:12Z,bot,"Entendi. Posso te ajudar com o cancelamento.",cancel_subscription,0.87,false,true
            """;
    }
}
