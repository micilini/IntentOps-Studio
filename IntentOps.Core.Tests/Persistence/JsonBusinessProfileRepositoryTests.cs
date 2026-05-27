using System.Text.Json;
using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Persistence;

public sealed class JsonBusinessProfileRepositoryTests
{
    [Fact]
    public async Task LoadAsync_returns_null_when_file_missing()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);

        BusinessProfile? profile = await repository.LoadAsync("project-a", CancellationToken.None);

        profile.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_then_LoadAsync_roundtrip_preserves_business_fields()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        BusinessProfile saved = CreateProfile();

        await repository.SaveAsync("project-a", saved, CancellationToken.None);
        BusinessProfile? loaded = await repository.LoadAsync("project-a", CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Business.Id.Should().Be("business-a");
        loaded.Business.Name.Should().Be("SecurePhone");
        loaded.Business.Industry.Should().Be("Digital protection");
        loaded.Business.Language.Should().Be("pt-BR");
        loaded.Business.Description.Should().Be("Conversation operations profile");
    }

    [Fact]
    public async Task SaveAsync_then_LoadAsync_roundtrip_preserves_products()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);

        await repository.SaveAsync("project-a", CreateProfile(), CancellationToken.None);
        BusinessProfile? loaded = await repository.LoadAsync("project-a", CancellationToken.None);

        loaded!.Products.Should().ContainSingle();
        loaded.Products[0].Id.Should().Be("protection-plan");
        loaded.Products[0].Name.Should().Be("Protection Plan");
    }

    [Fact]
    public async Task SaveAsync_then_LoadAsync_roundtrip_preserves_glossary()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);

        await repository.SaveAsync("project-a", CreateProfile(), CancellationToken.None);
        BusinessProfile? loaded = await repository.LoadAsync("project-a", CancellationToken.None);

        loaded!.Glossary.Should().ContainSingle();
        loaded.Glossary[0].Term.Should().Be("chargeback");
        loaded.Glossary[0].Meaning.Should().Be("Payment dispute");
    }

    [Fact]
    public async Task SaveAsync_then_LoadAsync_roundtrip_preserves_intents_and_examples()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);

        await repository.SaveAsync("project-a", CreateProfile(), CancellationToken.None);
        BusinessProfile? loaded = await repository.LoadAsync("project-a", CancellationToken.None);

        loaded!.Intents.Should().ContainSingle();
        loaded.Intents[0].Id.Should().Be("cancel_subscription");
        loaded.Intents[0].Examples.Should().Equal("I want to cancel", "Cancel my plan");
    }

    [Fact]
    public async Task SaveAsync_then_LoadAsync_roundtrip_preserves_routing_rules()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);

        await repository.SaveAsync("project-a", CreateProfile(), CancellationToken.None);
        BusinessProfile? loaded = await repository.LoadAsync("project-a", CancellationToken.None);

        loaded!.RoutingRules.Should().ContainSingle();
        loaded.RoutingRules[0].Intent.Should().Be("cancel_subscription");
        loaded.RoutingRules[0].Priority.Should().Be(RoutingPriority.High);
        loaded.RoutingRules[0].RecommendedAction.Should().Be("Route to retention team");
    }

    [Fact]
    public async Task ImportFromFileAsync_throws_when_file_does_not_exist()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "missing.json");

        Func<Task> act = () => repository.ImportFromFileAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<FileNotFoundException>();
    }

    [Fact]
    public async Task ImportFromFileAsync_rejects_files_above_supported_size()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "large-profile.json");
        await using (FileStream stream = File.Create(filePath))
        {
            stream.SetLength(50L * 1024L * 1024L + 1L);
        }

        Func<Task> act = () => repository.ImportFromFileAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidBusinessProfileException>()
            .WithMessage("*too large*50 MB*");
    }

    [Fact]
    public async Task ImportFromFileAsync_throws_when_format_is_wrong()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "profile.json");
        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(CreateProfile(format: "wrong")), CancellationToken.None);

        Func<Task> act = () => repository.ImportFromFileAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidBusinessProfileException>();
    }

    [Fact]
    public async Task ImportFromFileAsync_throws_when_version_is_wrong()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "profile.json");
        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(CreateProfile(version: "2.0")), CancellationToken.None);

        Func<Task> act = () => repository.ImportFromFileAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidBusinessProfileException>();
    }

    [Fact]
    public async Task ImportFromFileAsync_accepts_compatible_major_version()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "profile.json");
        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(CreateProfile(version: "1.1")), CancellationToken.None);

        BusinessProfile profile = await repository.ImportFromFileAsync(filePath, CancellationToken.None);

        profile.Version.Should().Be("1.1");
        profile.Business.Name.Should().Be("SecurePhone");
    }

    [Fact]
    public async Task ImportFromFileAsync_rejects_different_major_version_prefix()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "profile.json");
        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(CreateProfile(version: "10.0")), CancellationToken.None);

        Func<Task> act = () => repository.ImportFromFileAsync(filePath, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidBusinessProfileException>();
    }

    [Fact]
    public async Task ImportFromFileAsync_loads_valid_external_profile()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "profile.json");
        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(CreateProfile()), CancellationToken.None);

        BusinessProfile profile = await repository.ImportFromFileAsync(filePath, CancellationToken.None);

        profile.Business.Name.Should().Be("SecurePhone");
        profile.Intents.Should().ContainSingle();
    }

    [Fact]
    public async Task ImportFromFileAsync_accepts_routing_priority_as_schema_string()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "business-profile.json");
        await File.WriteAllTextAsync(
            filePath,
            $$"""
            {
              "format": "{{SchemaFormats.BusinessProfile}}",
              "version": "{{SchemaFormats.BusinessProfileVersion}}",
              "business": {
                "id": "business-a",
                "name": "SecurePhone",
                "industry": "Digital protection",
                "language": "pt-BR"
              },
              "routingRules": [
                {
                  "intent": "security_incident",
                  "priority": "critical",
                  "recommendedAction": "human_review"
                },
                {
                  "intent": "billing_issue",
                  "priority": "medium",
                  "recommendedAction": "billing_team_review"
                }
              ]
            }
            """,
            CancellationToken.None);

        BusinessProfile profile = await repository.ImportFromFileAsync(filePath, CancellationToken.None);

        profile.RoutingRules.Should().HaveCount(2);
        profile.RoutingRules[0].Priority.Should().Be(RoutingPriority.Critical);
        profile.RoutingRules[1].Priority.Should().Be(RoutingPriority.Medium);
    }

    [Fact]
    public async Task ImportFromFileAsync_accepts_legacy_numeric_routing_priority()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "business-profile.json");
        await File.WriteAllTextAsync(
            filePath,
            $$"""
            {
              "format": "{{SchemaFormats.BusinessProfile}}",
              "version": "{{SchemaFormats.BusinessProfileVersion}}",
              "business": {
                "id": "business-a",
                "name": "SecurePhone",
                "industry": "Digital protection",
                "language": "pt-BR"
              },
              "routingRules": [
                {
                  "intent": "security_incident",
                  "priority": 3,
                  "recommendedAction": "human_review"
                }
              ]
            }
            """,
            CancellationToken.None);

        BusinessProfile profile = await repository.ImportFromFileAsync(filePath, CancellationToken.None);

        profile.RoutingRules.Should().ContainSingle();
        profile.RoutingRules[0].Priority.Should().Be(RoutingPriority.Critical);
    }

    [Fact]
    public async Task ExportToFileAsync_writes_valid_profile_json()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "exports", "business-profile.json");

        await repository.ExportToFileAsync(CreateProfile(), filePath, CancellationToken.None);
        BusinessProfile imported = await repository.ImportFromFileAsync(filePath, CancellationToken.None);

        File.Exists(filePath).Should().BeTrue();
        imported.Format.Should().Be(SchemaFormats.BusinessProfile);
        imported.Version.Should().Be(SchemaFormats.BusinessProfileVersion);
        imported.Business.Name.Should().Be("SecurePhone");
    }

    [Fact]
    public async Task ExportToFileAsync_writes_unicode_characters_without_escape_sequences()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "exports", "business-profile.json");
        BusinessProfile profile = new()
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = "business-a",
                Name = "Açaí São João",
                Industry = "Educação e tecnologia",
                Language = "pt-BR",
                Description = "Atendimento para cobrança, proteção e cartão"
            },
            Products =
            [
                new BusinessProduct
                {
                    Id = "protection-plan",
                    Name = "Proteção",
                    Description = "Plano com suporte para endereço, cartão e proteção"
                }
            ],
            Glossary =
            [
                new GlossaryTerm
                {
                    Term = "cobrança",
                    Meaning = "Solicitação sobre pagamento, cartão ou endereço"
                }
            ],
            Intents =
            [
                new IntentDefinition
                {
                    Id = "cancel_subscription",
                    Name = "Cancelamento",
                    Description = "Cliente quer cancelar",
                    Examples =
                    [
                        "Quero cancelar por cobrança indevida",
                        "Meu cartão não passou"
                    ]
                }
            ]
        };

        await repository.ExportToFileAsync(profile, filePath, CancellationToken.None);
        string json = await File.ReadAllTextAsync(filePath);

        json.Should().Contain("Açaí São João");
        json.Should().Contain("Educação e tecnologia");
        json.Should().Contain("cobrança");
        json.Should().Contain("proteção");
        json.Should().Contain("cartão");
        json.Should().NotContain("\\u00e7");
        json.Should().NotContain("\\u00e3");
        json.Should().NotContain("\\u00e9");
    }

    [Fact]
    public async Task ExportToFileAsync_writes_routing_priority_as_camel_case_string()
    {
        using TempDirectoryFixture fixture = new();
        JsonBusinessProfileRepository repository = CreateRepository(fixture);
        string filePath = Path.Combine(fixture.RootPath, "exports", "business-profile.json");
        BusinessProfile profile = CreateProfile(routingPriority: RoutingPriority.Critical);

        await repository.ExportToFileAsync(profile, filePath, CancellationToken.None);
        string json = await File.ReadAllTextAsync(filePath);

        json.Should().Contain("\"priority\": \"critical\"");
        json.Should().NotContain("\"priority\": 3");
    }

    private static JsonBusinessProfileRepository CreateRepository(TempDirectoryFixture fixture)
    {
        return new JsonBusinessProfileRepository(new LocalAppDataPathProvider(fixture.RootPath));
    }

    private static BusinessProfile CreateProfile(
        string format = SchemaFormats.BusinessProfile,
        string version = SchemaFormats.BusinessProfileVersion,
        RoutingPriority routingPriority = RoutingPriority.High)
    {
        return new BusinessProfile
        {
            Format = format,
            Version = version,
            Business = new BusinessInfo
            {
                Id = "business-a",
                Name = "SecurePhone",
                Industry = "Digital protection",
                Language = "pt-BR",
                Description = "Conversation operations profile"
            },
            Products =
            [
                new BusinessProduct
                {
                    Id = "protection-plan",
                    Name = "Protection Plan",
                    Description = "Fraud and identity protection"
                }
            ],
            Glossary =
            [
                new GlossaryTerm
                {
                    Term = "chargeback",
                    Meaning = "Payment dispute"
                }
            ],
            Intents =
            [
                new IntentDefinition
                {
                    Id = "cancel_subscription",
                    Name = "Cancel subscription",
                    Description = "Customer wants to cancel",
                    Examples = ["I want to cancel", "Cancel my plan"]
                }
            ],
            RoutingRules =
            [
                new RoutingRule
                {
                    Intent = "cancel_subscription",
                    Priority = routingPriority,
                    RecommendedAction = "Route to retention team"
                }
            ]
        };
    }
}
