using System.Text;
using Catalog.Models;

namespace Catalog.Web;

/// <summary>
/// The text search of the catalog. A product matches when every word typed starts one of its words
/// (name, brand, category, sizes, presentations or code), ignoring case and accents:
/// "pañal hug xg" finds the Huggies diapers that come in size XG.
/// </summary>
public sealed class ProductSearch
{
    private readonly Dictionary<string, string[]> wordsByProduct;

    public ProductSearch(CatalogData catalog)
    {
        var categoryNames = catalog.Categories.ToDictionary(c => c.Id, c => c.Name);
        wordsByProduct = catalog.Products.ToDictionary(
            p => p.Id,
            p => Words(string.Join(' ', new[] { p.Name, p.Brand, categoryNames.GetValueOrDefault(p.CategoryId), p.Code }
                    .Concat(p.Sizes.Select(s => "talle " + s))
                    .Concat(p.Variants.SelectMany(v => new[] { v.Label, v.Code }))))
                .Distinct()
                .ToArray());
    }

    public bool Matches(Product product, IReadOnlyList<string> query) =>
        query.Count == 0
        || (wordsByProduct.TryGetValue(product.Id, out var words)
            && query.All(q => words.Any(w => w.StartsWith(q, StringComparison.Ordinal))));

    /// <summary>The words of a text, in lower case and without accents ("Pañales" gives "panales").</summary>
    public static IReadOnlyList<string> Words(string? text)
    {
        var words = new List<string>();
        var current = new StringBuilder();
        foreach (var c in text ?? "")
        {
            var folded = Fold(c);
            if (char.IsLetterOrDigit(folded))
            {
                current.Append(folded);
            }
            else if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }
        if (current.Length > 0)
            words.Add(current.ToString());
        return words;
    }

    // Spanish accents folded by hand: string normalization is not reliable in the browser runtime.
    private static char Fold(char c) => char.ToLowerInvariant(c) switch
    {
        'á' or 'à' or 'ä' or 'â' => 'a',
        'é' or 'è' or 'ë' or 'ê' => 'e',
        'í' or 'ì' or 'ï' or 'î' => 'i',
        'ó' or 'ò' or 'ö' or 'ô' => 'o',
        'ú' or 'ù' or 'ü' or 'û' => 'u',
        'ñ' => 'n',
        var lower => lower,
    };
}
