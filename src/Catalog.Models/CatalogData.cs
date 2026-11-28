namespace Catalog.Models;

/// <summary>
/// The catalog the website reads from <c>wwwroot/data/catalog.json</c>. It is written by Catalog.Exporter
/// from the desktop app's database. It never carries prices or stock: the site only shows which products
/// exist, and every question goes through WhatsApp.
/// </summary>
public sealed record CatalogData(string GeneratedOn, IReadOnlyList<Category> Categories, IReadOnlyList<Product> Products);

/// <summary>A category shown in the side menu. <see cref="Name"/> is the Spanish label shown to customers.</summary>
public sealed record Category(string Id, string Name, int Count);

/// <summary>
/// One product card. All the sizes or presentations of the same product (for example every diaper size)
/// are grouped into a single card and listed in <see cref="Variants"/>.
/// </summary>
public sealed record Product(string Id, string Name, string CategoryId, string? Photo, IReadOnlyList<string> Variants);
