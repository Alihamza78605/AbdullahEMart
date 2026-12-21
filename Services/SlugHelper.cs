using System.Text;
using System.Text.RegularExpressions;

namespace AbdullahEMart.Services;

public static partial class SlugHelper
{
    public static string Generate(string name)
    {
        var slug = name.Trim().ToLowerInvariant();
        slug = NonAlphaNumericRegex().Replace(slug, "-");
        slug = MultipleDashRegex().Replace(slug, "-").Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? "item" : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphaNumericRegex();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultipleDashRegex();
}
