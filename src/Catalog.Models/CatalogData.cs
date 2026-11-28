namespace Catalog.Models;

/// <summary>
/// The catalog the website reads from <c>wwwroot/data/catalog.json</c>. It is written by Catalog.Exporter
/// from the desktop app's database. It never carries prices or stock: the site only shows which products
/// exist, and every question goes through WhatsApp.
/// </summary>
/// <param name="Brands">Every brand in the catalog, in the order the brand filter lists them.</param>
/// <param name="Sizes">Every size in the catalog, in the order the size filter lists them (RN, P, M, G...).</param>
public sealed record CatalogData(
    string GeneratedOn,
    IReadOnlyList<Category> Categories,
    IReadOnlyList<Product> Products,
    IReadOnlyList<string> Brands,
    IReadOnlyList<string> Sizes);

/// <summary>A category shown in the side menu. <see cref="Name"/> is the Spanish label shown to customers.</summary>
public sealed record Category(string Id, string Name, int Count);

/// <summary>
/// One product card. All the sizes or presentations of the same product (for example every diaper size)
/// are grouped into a single card and listed in <see cref="Variants"/>.
/// </summary>
/// <param name="Code">
/// The store's product code when the whole card has a single one (one row, or every row with the same code).
/// Sent in the WhatsApp message so the store knows exactly which item is being asked about.
/// </param>
/// <param name="Brand">The brand (Huggies, Babysec...), or null when the name does not say it.</param>
/// <param name="Sizes">The sizes the product comes in ("G", "XG", "6"...), used by the size filter.</param>
public sealed record Product(
    string Id,
    string Name,
    string CategoryId,
    string? Photo,
    IReadOnlyList<Variant> Variants,
    string? Code,
    string? Brand,
    IReadOnlyList<string> Sizes);

/// <summary>A size or presentation of a product, with the store's code for it when there is one.</summary>
/// <param name="Size">The size of this variant ("G"), so a size chosen in the filter is preselected in the detail.</param>
public sealed record Variant(string Label, string? Code, string? Size);
