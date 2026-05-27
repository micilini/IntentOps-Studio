namespace IntentOps.Core.Recommendations;

public sealed class RecommendationIdGenerator
{
    private readonly RecommendationTextAnalyzer analyzer;

    public RecommendationIdGenerator(RecommendationTextAnalyzer analyzer)
    {
        this.analyzer = analyzer;
    }

    public string Generate(string prefix, string value)
    {
        string slug = string.Join("_", analyzer.Tokenize(value));
        return string.IsNullOrWhiteSpace(slug) ? $"rec_{prefix}" : $"rec_{prefix}_{slug}";
    }
}
