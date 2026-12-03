using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using panialera.Services;
using SkiaSharp;

namespace Catalog.Exporter;

/// <summary>A row of the desktop app's Products table (only the columns the catalog needs).</summary>
internal sealed record ProductRow(int Id, string Name, string Description, string? Category, string? Code, string? ImageFile);

/// <summary>All the database rows that make up one product card.</summary>
internal sealed record ProductGroup(string Id, string Name, string Type, List<(ProductRow Row, ProductTraits Traits)> Items);

internal static class ProductStore
{
    public static List<ProductRow> ReadAll(string databasePath)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, Mode = SqliteOpenMode.ReadOnly }.ToString();
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Description, Category, Code, ImageFile FROM Products ORDER BY Id";
        using var reader = command.ExecuteReader();
        var rows = new List<ProductRow>();
        while (reader.Read())
        {
            rows.Add(new ProductRow(
                reader.GetInt32(0),
                reader.GetString(1),
                // Without the distributor's packing data ("UxB: 3 | UxD: 1"): the desktop app's rule.
                ProductDescription.Clean(reader.IsDBNull(2) ? null : reader.GetString(2)),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5)));
        }
        return rows;
    }
}

/// <summary>
/// Finds a product's photo: first the one uploaded in the desktop app (<c>&lt;database folder&gt;/imagenes/productos</c>),
/// then a file in the extra photos folder named after the product id (<c>huggies-flex-comfort.png</c>),
/// a database Id (<c>25.jpg</c>) or a product code (<c>0408.png</c>).
/// </summary>
internal sealed class PhotoFinder(string appPhotosDir, string extraPhotosDir)
{
    private static readonly string[] Extensions = [".webp", ".png", ".jpg", ".jpeg"];

    public string? Find(string productId, IEnumerable<ProductRow> rows)
    {
        var list = rows.ToList();
        foreach (var row in list)
        {
            if (!string.IsNullOrWhiteSpace(row.ImageFile) && File.Exists(Path.Combine(appPhotosDir, row.ImageFile)))
                return Path.Combine(appPhotosDir, row.ImageFile);
        }

        var names = new[] { productId }
            .Concat(list.Select(r => r.Id.ToString()))
            .Concat(list.Where(r => !string.IsNullOrWhiteSpace(r.Code)).Select(r => r.Code!));
        foreach (var name in names)
        {
            foreach (var extension in Extensions)
            {
                var path = Path.Combine(extraPhotosDir, name + extension);
                if (File.Exists(path))
                    return path;
            }
        }
        return null;
    }
}

/// <summary>Writes product photos for the web: at most 600 px on the longest side, WebP, transparency kept.</summary>
internal static class PhotoWriter
{
    private const int MaxSide = 600;
    private const int Quality = 85;

    public static string SaveResized(string sourcePath, string outputDir, string name)
    {
        using var original = SKBitmap.Decode(sourcePath)
            ?? throw new InvalidOperationException($"Could not read the image {sourcePath}");
        var scale = Math.Min(1.0, (double)MaxSide / Math.Max(original.Width, original.Height));
        var info = new SKImageInfo(
            Math.Max(1, (int)Math.Round(original.Width * scale)),
            Math.Max(1, (int)Math.Round(original.Height * scale)),
            SKColorType.Rgba8888, SKAlphaType.Premul);
        using var resized = original.Resize(info, new SKSamplingOptions(SKCubicResampler.Mitchell)) ?? original;
        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Webp, Quality);
        var fileName = name + ".webp";
        using var output = File.Create(Path.Combine(outputDir, fileName));
        data.SaveTo(output);
        return fileName;
    }
}

/// <summary>Category order and the Spanish labels shown to customers, keyed by the desktop classifier's types.</summary>
internal static class Categories
{
    private static readonly (string Type, string Label)[] Known =
    [
        ("Pañal bebé", "Pañales de bebé"),
        ("Toallitas húmedas", "Toallitas húmedas"),
        ("Pañal de pileta", "Pañales de pileta"),
        ("Higiene y cuidado", "Higiene y cuidado"),
        ("Accesorios bebé", "Accesorios"),
        ("Ropa", "Ropa"),
        ("Juguetes", "Juguetes"),
        ("Maternidad", "Maternidad"),
        ("Higiene femenina", "Higiene femenina"),
        ("Pañal adulto", "Pañales de adultos"),
        ("Alimentos", "Alimentos"),
        (ProductClassifier.Other, "Otros"),
    ];

    // Categories typed by hand in the desktop app, mapped to the classifier's types.
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PAÑALES BEBES"] = "Pañal bebé",
        ["PAÑALES JUVENILES"] = "Pañal bebé",
        ["PAÑALES DE PILETA"] = "Pañal de pileta",
        ["PAÑALES ADULTOS"] = "Pañal adulto",
        ["TOALLITAS"] = "Toallitas húmedas",
    };

    /// <summary>The category typed in the app wins; otherwise the one the classifier inferred.</summary>
    public static string TypeOf(string? typedCategory, string inferredType) =>
        string.IsNullOrWhiteSpace(typedCategory)
            ? inferredType
            : Aliases.GetValueOrDefault(typedCategory.Trim(), typedCategory.Trim());

    public static int Order(string type)
    {
        var index = Array.FindIndex(Known, k => k.Type == type);
        return index >= 0 ? index : Known.Length - 1;
    }

    public static string Label(string type) => Known.FirstOrDefault(k => k.Type == type).Label ?? Text.TitleCase(type);
}

/// <summary>
/// The brands the catalog's brand filter knows, found by a word of the product name (or its description).
/// Each brand lists the words that identify it, including abbreviations and spellings used in the store's data.
/// </summary>
internal static class Brands
{
    private static readonly (string Name, string[] Words)[] Known =
    [
        ("Huggies", ["HUGGIES", "HUGG"]),
        ("Pampers", ["PAMPERS", "SPLASHERS"]),
        ("Babysec", ["BABYSEC"]),
        ("Duffy", ["DUFFY"]),
        ("Estrella", ["ESTRELLA"]),
        ("Kimbies", ["KIMBIES"]),
        ("Comodín", ["COMODIN"]),
        ("Plenitud", ["PLENITUD"]),
        ("Always", ["ALWAYS", "ALWAIS"]),
        ("Kotex", ["KOTEX"]),
        ("Nosotras", ["NOSOTRAS"]),
        ("Calipso", ["CALIPSO"]),
        ("Doncella", ["DONCELLA"]),
        ("Nursicare", ["NURSICARE"]),
        ("Altomom", ["ALTOMOM"]),
        ("Dispita", ["DISPITA"]),
        ("Babygus", ["BABYGUS"]),
        ("Tiny", ["TINY"]),
        ("Algabo", ["ALGABO"]),
        ("Dove", ["DOVE"]),
        ("Lux", ["LUX"]),
        ("Elite", ["ELITE"]),
        ("Frau", ["FRAU"]),
        ("Porta", ["PORTA"]),
        ("St. Valley", ["VALLEY", "STVALLEY"]),
        ("Woolite", ["WOOLITE"]),
    ];

    public static IReadOnlyList<string> Order => Known.Select(k => k.Name).ToList();

    public static string? Find(IEnumerable<ProductRow> rows)
    {
        var list = rows.ToList();
        return FindIn(list.Select(r => r.Name)) ?? FindIn(list.Select(r => r.Description));
    }

    private static string? FindIn(IEnumerable<string> texts)
    {
        var words = texts.SelectMany(Text.Words).ToHashSet();
        return Known.FirstOrDefault(k => k.Words.Any(words.Contains)).Name;
    }
}

/// <summary>The order of sizes in the size filter: baby diaper sizes first, then adult sizes, then clothing sizes.</summary>
internal static class Sizes
{
    private static readonly string[] Known = ["RN", "P", "P/M", "M", "G", "G-XG", "XG", "XXG", "XXXG", "J", "EG"];

    public static int Order(string size)
    {
        var index = Array.IndexOf(Known, size);
        if (index >= 0)
            return index;
        // Clothing sizes are numbers ("00", "4-5", "6"): after the letters, smallest first.
        var digits = new string(size.TakeWhile(char.IsDigit).ToArray());
        return digits.Length > 0 && int.TryParse(digits, out var number)
            ? 100 + number * 10 + (size.StartsWith("00", StringComparison.Ordinal) ? -10 : 0)
            : 10_000;
    }
}

internal static partial class Text
{
    /// <summary>The words of a text, normalized (upper case, no accents): "St.Valley Hisopos" gives STVALLEY, HISOPOS.</summary>
    public static IEnumerable<string> Words(string text) =>
        ProductClassifier.Normalize(text).Replace(".", "").Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);

    private static readonly char[] WordSeparators = [' ', ',', '-', '/', '(', ')', '|', '&'];

    private static readonly HashSet<string> Acronyms =
        ["RN", "P", "M", "G", "XG", "XXG", "XXXG", "EG", "J", "XL", "XXL", "S", "L", "UN", "ML", "GR", "CC", "LT", "LTS"];
    private static readonly HashSet<string> LowerCaseWords = ["x", "de", "del", "con", "y", "para", "la", "el", "en", "por"];

    /// <summary>URL-friendly id: "Pañal bebé" becomes "panal-bebe".</summary>
    public static string Slug(string text) =>
        NonAlphanumeric().Replace(ProductClassifier.Normalize(text).ToLowerInvariant(), "-").Trim('-');

    /// <summary>"HUGG CLASSIC AHORRO PACK" becomes "Huggies Classic Ahorro Pack"; colour hints like "(VERDE)" are dropped.</summary>
    public static string DisplayName(string name) =>
        TitleCase(HuggAbbreviation().Replace(Parentheses().Replace(name, " "), "HUGGIES"));

    public static string TitleCase(string text)
    {
        var words = Spaces().Replace(text, " ").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word =>
                Acronyms.Contains(word.ToUpperInvariant()) ? word.ToUpperInvariant()
                : LowerCaseWords.Contains(word.ToLowerInvariant()) || char.IsDigit(word[0]) ? word.ToLowerInvariant()
                : char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant())
            .ToList();
        if (words.Count == 0)
            return "";
        words[0] = char.ToUpperInvariant(words[0][0]) + words[0][1..];
        return string.Join(' ', words);
    }

    /// <summary>The store's product code, or null when the row has none.</summary>
    public static string? Code(string? code) => string.IsNullOrWhiteSpace(code) ? null : code.Trim();

    /// <summary>The line shown for each size or presentation in the product detail (in Spanish, for customers).</summary>
    public static string Variant(string description, ProductTraits traits)
    {
        if (traits.Type.StartsWith("Pañal", StringComparison.Ordinal) && traits.Size is { } size)
            return $"Talle {size}" + (traits.PackUnits is { } units ? $" · x {units} un." : "");

        var text = SizePrefix().Replace(Spaces().Replace(description, " ").Trim(), "");
        if (text is "" or "0")
            return "";
        if (text == text.ToUpperInvariant())
            text = TitleCase(text);
        return PackPrefix().Replace(text, "x ");
    }

    [GeneratedRegex(@"[^a-z0-9]+")] private static partial Regex NonAlphanumeric();
    [GeneratedRegex(@"\(.*?\)")] private static partial Regex Parentheses();
    [GeneratedRegex(@"\bHUGG\b", RegexOptions.IgnoreCase)] private static partial Regex HuggAbbreviation();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"^TALLES?\s+", RegexOptions.IgnoreCase)] private static partial Regex SizePrefix();
    [GeneratedRegex(@"^X\s*(?=\d)", RegexOptions.IgnoreCase)] private static partial Regex PackPrefix();
}

internal static class CommandLine
{
    /// <summary>Reads "--name value" pairs.</summary>
    public static Dictionary<string, string> Parse(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i + 1 < args.Length; i++)
        {
            if (args[i].StartsWith("--", StringComparison.Ordinal))
                options[args[i][2..]] = args[++i];
        }
        return options;
    }
}

internal static class Repository
{
    /// <summary>The repository root (the folder with CarinitosCatalog.slnx), so the tool works from any folder.</summary>
    public static string FindRoot()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, "CarinitosCatalog.slnx")))
                    return dir.FullName;
            }
        }
        return Directory.GetCurrentDirectory();
    }
}
