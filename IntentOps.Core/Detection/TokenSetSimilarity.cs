namespace IntentOps.Core.Detection;

public static class TokenSetSimilarity
{
    public static double Jaccard(IReadOnlyCollection<string> left, IReadOnlyCollection<string> right)
    {
        if (left.Count == 0 || right.Count == 0)
        {
            return 0d;
        }

        HashSet<string> leftSet = left.ToHashSet(StringComparer.Ordinal);
        HashSet<string> rightSet = right.ToHashSet(StringComparer.Ordinal);
        int intersection = leftSet.Intersect(rightSet).Count();
        int union = leftSet.Union(rightSet).Count();
        return union == 0 ? 0d : (double)intersection / union;
    }
}
