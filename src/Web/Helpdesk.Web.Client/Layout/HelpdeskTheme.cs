using MudBlazor;

namespace Helpdesk.Web.Client.Layout;

/// <summary>The colors and shapes of every page, on the server and in the browser.</summary>
public static class HelpdeskTheme
{
    public static MudTheme Theme { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1E5AA8",
            Secondary = "#00897B",
            AppbarBackground = "#1E5AA8",
            Background = "#F5F7FA",
            Surface = "#FFFFFF",
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "6px",
        },
    };
}
