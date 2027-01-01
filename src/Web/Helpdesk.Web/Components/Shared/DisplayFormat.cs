using System.Globalization;

namespace Helpdesk.Web.Components.Shared;

/// <summary>Formats values the way the web app shows them.</summary>
public static class DisplayFormat
{
    /// <summary>A moment in UTC, since a page that runs on the server doesn't know the user's time zone.</summary>
    public static string Time(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}
