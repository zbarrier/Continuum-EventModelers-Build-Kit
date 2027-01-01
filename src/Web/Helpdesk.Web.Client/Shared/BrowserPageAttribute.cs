using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Helpdesk.Web.Client.Shared;

/// <summary>Runs a page in the browser. The page needs <see cref="ExcludeFromInteractiveRoutingAttribute"/> too.</summary>
/// <remarks>It isn't prerendered, since the server would then run the page too, without the services of the browser's Program.cs.</remarks>
[AttributeUsage(AttributeTargets.Class)]
public sealed class BrowserPageAttribute : RenderModeAttribute
{
    public override IComponentRenderMode Mode { get; } = new InteractiveWebAssemblyRenderMode(prerender: false);
}
