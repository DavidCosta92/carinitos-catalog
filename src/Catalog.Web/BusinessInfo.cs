namespace Catalog.Web;

/// <summary>
/// The store's public contact details, bound from the "Business" section of <c>wwwroot/appsettings.json</c>.
/// Everything in wwwroot is downloaded by the browser, so this file must only hold public information.
/// </summary>
public sealed class BusinessInfo
{
    public string Name { get; set; } = "";
    public string Tagline { get; set; } = "";

    /// <summary>WhatsApp number in international format without "+" or spaces (Argentina: 549 + area code + number).</summary>
    public string WhatsApp { get; set; } = "";

    public string WhatsAppDisplay { get; set; } = "";
    public string Instagram { get; set; } = "";

    /// <summary>Link to the Google Maps listing. When empty, "Cómo llegar" opens a search for <see cref="MapsSearch"/>.</summary>
    public string MapsUrl { get; set; } = "";

    public string MapsSearch { get; set; } = "";
    public string GeneralMessage { get; set; } = "";

    /// <summary>Message for a product question; "{product}" is replaced by the product name.</summary>
    public string ProductMessage { get; set; } = "";

    public string WhatsAppLink(string? product = null)
    {
        var text = product is null ? GeneralMessage : ProductMessage.Replace("{product}", product);
        return $"https://wa.me/{WhatsApp}?text={Uri.EscapeDataString(text)}";
    }

    public string InstagramLink => $"https://www.instagram.com/{Instagram}/";

    public string MapsLink => string.IsNullOrWhiteSpace(MapsUrl)
        ? $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(MapsSearch)}"
        : MapsUrl;
}
