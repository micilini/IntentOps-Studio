using FluentAssertions;
using IntentOps.Core.Importers;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Importers;

public sealed class JsonConversationImporterTests
{
    [Fact]
    public async Task Imports_sample_export_with_two_conversations()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteJsonAsync(fixture, ValidJson());
        JsonConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations.Should().HaveCount(2);
        result.Conversations.Sum(conversation => conversation.Messages.Count).Should().Be(3);
    }

    [Fact]
    public async Task Throws_when_format_field_is_wrong()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteJsonAsync(fixture, ValidJson().Replace("intentops.conversation_export", "wrong.format", StringComparison.Ordinal));
        JsonConversationImporter importer = new();

        Func<Task> act = () => importer.ImportAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<ImportValidationException>();
    }

    [Fact]
    public async Task Throws_when_version_is_incompatible()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteJsonAsync(fixture, ValidJson().Replace("\"version\": \"1.0\"", "\"version\": \"2.0\"", StringComparison.Ordinal));
        JsonConversationImporter importer = new();

        Func<Task> act = () => importer.ImportAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<ImportValidationException>();
    }

    [Fact]
    public async Task Parses_iso_timestamps_correctly()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteJsonAsync(fixture, ValidJson());
        JsonConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].Timestamp.Should().Be(DateTimeOffset.Parse("2026-05-20T13:40:10Z"));
    }

    [Fact]
    public async Task Maps_metadata_fields_correctly()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteJsonAsync(fixture, ValidJson());
        JsonConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[1].Metadata!.BotIntent.Should().Be("cancel_subscription");
        result.Conversations[0].Messages[1].Metadata!.Confidence.Should().Be(0.87);
    }

    [Fact]
    public async Task Ignores_empty_text_message_with_warning()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteJsonAsync(fixture, JsonWithEmptyMessage());
        JsonConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages.Should().ContainSingle();
        result.Warnings.Should().Contain(warning => warning.Contains("Empty message", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Generates_missing_message_id_from_conversation_id_and_index()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = await WriteJsonAsync(fixture, JsonWithBlankMessageId());
        JsonConversationImporter importer = new();

        ImportedConversationBatch result = await importer.ImportAsync(filePath, CancellationToken.None);

        result.Conversations[0].Messages[0].MessageId.Should().Be("conv_0001_msg_0000");
    }

    [Fact]
    public async Task ImportAsync_rejects_json_files_above_supported_size()
    {
        using TempDirectoryFixture fixture = new();
        string filePath = Path.Combine(fixture.RootPath, "conversation-export.json");
        await using (FileStream stream = File.Create(filePath))
        {
            stream.SetLength(100L * 1024L * 1024L + 1L);
        }

        JsonConversationImporter importer = new();

        Func<Task> act = () => importer.ImportAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<ImportValidationException>()
            .WithMessage("*too large*");
    }

    private static async Task<string> WriteJsonAsync(TempDirectoryFixture fixture, string json)
    {
        string filePath = Path.Combine(fixture.RootPath, "conversation-export.json");
        await File.WriteAllTextAsync(filePath, json);
        return filePath;
    }

    private static string ValidJson()
    {
        return """
            {
              "format": "intentops.conversation_export",
              "version": "1.0",
              "source": {
                "platform": "fake-chatbot",
                "workspaceId": "demo-company",
                "exportedAt": "2026-05-24T10:30:00Z"
              },
              "business": {
                "companyName": "SecurePhone Demo",
                "industry": "digital protection",
                "language": "pt-BR"
              },
              "conversations": [
                {
                  "conversationId": "conv_0001",
                  "channel": "whatsapp",
                  "startedAt": "2026-05-20T13:40:00Z",
                  "endedAt": "2026-05-20T13:47:00Z",
                  "status": "resolved",
                  "customer": {
                    "id": "customer_1029"
                  },
                  "messages": [
                    {
                      "messageId": "msg_0001",
                      "timestamp": "2026-05-20T13:40:10Z",
                      "sender": "customer",
                      "text": "Oi, quero cancelar minha protecao digital."
                    },
                    {
                      "messageId": "msg_0002",
                      "timestamp": "2026-05-20T13:40:12Z",
                      "sender": "bot",
                      "text": "Entendi. Posso te ajudar com o cancelamento.",
                      "metadata": {
                        "botIntent": "cancel_subscription",
                        "confidence": 0.87,
                        "fallbackUsed": false
                      }
                    }
                  ],
                  "outcome": {
                    "finalResolution": "cancelled",
                    "humanHandoff": false
                  }
                },
                {
                  "conversationId": "conv_0002",
                  "messages": [
                    {
                      "messageId": "msg_0003",
                      "timestamp": "2026-05-21T09:15:00Z",
                      "sender": "agent",
                      "text": "Atendimento humano concluido."
                    }
                  ]
                }
              ]
            }
            """;
    }

    private static string JsonWithEmptyMessage()
    {
        return """
            {
              "format": "intentops.conversation_export",
              "version": "1.0",
              "source": {
                "platform": "fake-chatbot",
                "workspaceId": "demo-company",
                "exportedAt": "2026-05-24T10:30:00Z"
              },
              "business": {
                "companyName": "SecurePhone Demo",
                "industry": "digital protection",
                "language": "pt-BR"
              },
              "conversations": [
                {
                  "conversationId": "conv_0001",
                  "messages": [
                    {
                      "messageId": "msg_0001",
                      "timestamp": "2026-05-20T13:40:10Z",
                      "sender": "customer",
                      "text": ""
                    },
                    {
                      "messageId": "msg_0002",
                      "timestamp": "2026-05-20T13:40:12Z",
                      "sender": "bot",
                      "text": "Valid message."
                    }
                  ]
                }
              ]
            }
            """;
    }

    private static string JsonWithBlankMessageId()
    {
        return """
            {
              "format": "intentops.conversation_export",
              "version": "1.0",
              "source": {
                "platform": "fake-chatbot",
                "workspaceId": "demo-company",
                "exportedAt": "2026-05-24T10:30:00Z"
              },
              "business": {
                "companyName": "SecurePhone Demo",
                "industry": "digital protection",
                "language": "pt-BR"
              },
              "conversations": [
                {
                  "conversationId": "conv_0001",
                  "messages": [
                    {
                      "messageId": "",
                      "timestamp": "2026-05-20T13:40:10Z",
                      "sender": "customer",
                      "text": "Valid message."
                    }
                  ]
                }
              ]
            }
            """;
    }
}
