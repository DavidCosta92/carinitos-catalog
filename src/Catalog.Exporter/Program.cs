// Exports the website catalog from the desktop app's SQLite database.
//
// Usage:
//   dotnet run --project src/Catalog.Exporter -- --database "C:\path\to\panialera.db"
//
// Options:
//   --database   The desktop app's database (table Products). Required. It is opened read-only.
//   --photos     Folder with extra product photos. Default: <repository>/photos.
//   --output     The website's wwwroot folder. Default: <repository>/src/Catalog.Web/wwwroot.
//
// Writes wwwroot/data/catalog.json and the product photos (resized to WebP) to wwwroot/img/products/,
// and lists the products that still have no photo in <photos>/missing.txt.
// Prices and stock are never exported: the website is only a catalog.
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Catalog.Exporter;
using Catalog.Models;
using panialera.Services;

var options = CommandLine.Parse(args);
if (!options.TryGetValue("database", out var databaseArg))
{
    Console.Error.WriteLine("Missing --database. Usage: dotnet run --project src/Catalog.Exporter -- --database \"C:\\path\\to\\panialera.db\"");
    return 1;
}

var root = Repository.FindRoot();
var databasePath = Path.GetFullPath(databaseArg);
var extraPhotosDir = Path.GetFullPath(options.GetValueOrDefault("photos") ?? Path.Combine(root, "photos"));
var wwwroot = Path.GetFullPath(options.GetValueOrDefault("output") ?? Path.Combine(root, "src", "Catalog.Web", "wwwroot"));

if (!File.Exists(databasePath))
{
    Console.Error.WriteLine($"Database not found: {databasePath}");
    return 1;
}

var rows = ProductStore.ReadAll(databasePath);
var photos = new PhotoFinder(Path.Combine(Path.GetDirectoryName(databasePath)!, "imagenes", "productos"), extraPhotosDir);
var spanish = StringComparer.Create(new CultureInfo("es-AR"), ignoreCase: true);

// One card per product family (the same product in every size), as the desktop app's classifier sees it.
var groups = rows
    .Select(row => (Row: row, Traits: ProductClassifier.Classify(row.Name, row.Description, row.Category)))
    .GroupBy(x => ProductClassifier.Family(x.Row.Name))
    .Select(g => new ProductGroup(
        Id: Text.Slug(g.Key),
        Name: Text.DisplayName(g.First().Row.Name),
        Type: Categories.TypeOf(g.First().Row.Category, g.First().Traits.Type),
        Items: g.ToList()))
    .OrderBy(g => Categories.Order(g.Type))
    .ThenBy(g => g.Name, spanish)
    .ToList();

var productPhotosDir = Path.Combine(wwwroot, "img", "products");
if (Directory.Exists(productPhotosDir))
    Directory.Delete(productPhotosDir, recursive: true);
Directory.CreateDirectory(productPhotosDir);

var sizeOrder = ProductClassifier.BabySizeOrder.ToList();
var products = new List<Product>();
var missingPhotos = new List<ProductGroup>();
foreach (var group in groups)
{
    var variants = group.Items
        .OrderBy(x => x.Traits.Size is { } size && sizeOrder.Contains(size) ? sizeOrder.IndexOf(size) : int.MaxValue)
        .ThenBy(x => x.Row.Description, spanish)
        .Select(x => new Variant(Text.Variant(x.Row.Description, x.Traits), Text.Code(x.Row.Code), x.Traits.Size))
        .Where(v => v.Label.Length > 0)
        .DistinctBy(v => v.Label)
        .ToList();

    // A card-level code only when it is unambiguous: every row of the card has the same one.
    var codes = group.Items.Select(x => Text.Code(x.Row.Code)).Distinct().ToList();
    var productCode = codes.Count == 1 ? codes[0] : null;

    var sizes = group.Items
        .Select(x => x.Traits.Size)
        .OfType<string>()
        .Distinct()
        .OrderBy(Sizes.Order)
        .ToList();

    string? photo = null;
    if (photos.Find(group.Id, group.Items.Select(x => x.Row)) is { } source)
    {
        var fileName = PhotoWriter.SaveResized(source, productPhotosDir, group.Id);
        photo = $"img/products/{fileName}";
    }
    else
    {
        missingPhotos.Add(group);
    }

    products.Add(new Product(group.Id, group.Name, Text.Slug(group.Type), photo, variants, productCode,
        Brands.Find(group.Items.Select(x => x.Row)), sizes));
}

var categories = groups
    .GroupBy(g => g.Type)
    .Select(c => new Category(Text.Slug(c.Key), Categories.Label(c.Key), c.Count()))
    .ToList();

// The filters list brands and sizes in a fixed order, and only those the catalog has.
var brandsInUse = Brands.Order.Where(b => products.Any(p => p.Brand == b)).ToList();
var sizesInUse = products.SelectMany(p => p.Sizes).Distinct().OrderBy(Sizes.Order).ToList();

var catalog = new CatalogData(DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), categories, products,
    brandsInUse, sizesInUse);
var dataDir = Path.Combine(wwwroot, "data");
Directory.CreateDirectory(dataDir);
// Accented letters are written as is (not ñ), so the file stays readable in diffs.
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
};
var json = JsonSerializer.Serialize(catalog, jsonOptions);
File.WriteAllText(Path.Combine(dataDir, "catalog.json"), json);

Directory.CreateDirectory(extraPhotosDir);
var missingList = Path.Combine(extraPhotosDir, "missing.txt");
string[] missingHeader = ["Products without a photo. Save the photo in this folder with the file name on the left (.png, .jpg or .webp).", ""];
File.WriteAllLines(missingList,
    missingHeader.Concat(missingPhotos.Select(g => $"{g.Id,-55} {g.Name} ({Categories.Label(g.Type)})")));

Console.WriteLine($"Database: {databasePath}");
Console.WriteLine($"{products.Count} products ({rows.Count} database rows) in {categories.Count} categories.");
Console.WriteLine($"{products.Count(p => p.Brand is not null)} with a known brand ({brandsInUse.Count} brands), sizes: {string.Join(' ', sizesInUse)}.");
Console.WriteLine($"{products.Count - missingPhotos.Count} with a photo, {missingPhotos.Count} without (see {missingList}).");
Console.WriteLine($"Written: {Path.Combine(dataDir, "catalog.json")}");
return 0;
