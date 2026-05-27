using FluentAssertions;
using IntentOps.Core.Detection;

namespace IntentOps.Core.Tests.Detection;

public sealed class TfIdfVectorizerTests
{
    [Fact]
    public void Fit_builds_correct_vocabulary()
    {
        TfIdfModel model = new TfIdfVectorizer().Fit(["cancelar assinatura", "cobranca duplicada"]);

        model.Vocabulary.Keys.Should().BeEquivalentTo(["cancelar", "assinatura", "cobranca", "duplicada"]);
    }

    [Fact]
    public void Transform_returns_non_empty_vector_for_known_terms()
    {
        TfIdfVectorizer vectorizer = new();
        TfIdfModel model = vectorizer.Fit(["cancelar assinatura"]);

        vectorizer.Transform(model, "quero cancelar").Should().NotBeEmpty();
    }

    [Fact]
    public void Transform_returns_empty_vector_for_unknown_terms()
    {
        TfIdfVectorizer vectorizer = new();
        TfIdfModel model = vectorizer.Fit(["cancelar assinatura"]);

        vectorizer.Transform(model, "cobranca duplicada").Should().BeEmpty();
    }

    [Fact]
    public void CosineSimilarity_returns_one_for_identical_vectors()
    {
        TfIdfVectorizer vectorizer = new();
        TfIdfModel model = vectorizer.Fit(["cancelar assinatura"]);
        IReadOnlyDictionary<string, double> vector = vectorizer.Transform(model, "cancelar assinatura");

        vectorizer.CosineSimilarity(vector, vector).Should().BeApproximately(1d, 0.0001);
    }

    [Fact]
    public void CosineSimilarity_returns_zero_for_empty_vectors()
    {
        new TfIdfVectorizer().CosineSimilarity(
            new Dictionary<string, double>(),
            new Dictionary<string, double>()).Should().Be(0d);
    }
}
