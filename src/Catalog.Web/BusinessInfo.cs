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

    /// <summary>The store's street address, as it appears on its Google Business listing.</summary>
    public string Address { get; set; } = "";

    /// <summary>Opening hours of the store, one line per group of days.</summary>
    public List<OpeningHours> Hours { get; set; } = [];

    /// <summary>When deliveries and pickups by appointment are done (for example every day, holidays included).</summary>
    public string DeliveryHours { get; set; } = "";

    public string DeliveryNote { get; set; } = "";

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

    /// <summary>Today's day of the week at the store. Argentina is UTC-3 all year (no daylight saving time).</summary>
    public static DayOfWeek StoreToday => DateTime.UtcNow.AddHours(-3).DayOfWeek;
}

/// <summary>A line of the opening hours: "Lunes a viernes" · "11:00 a 12:30 y 18:00 a 20:00".</summary>
/// <remarks><see cref="DaysOfWeek"/> (0 = Sunday ... 6 = Saturday) is used to highlight today's line.</remarks>
public sealed class OpeningHours
{
    public string Days { get; set; } = "";
    public string Times { get; set; } = "";
    public List<DayOfWeek> DaysOfWeek { get; set; } = [];
}
