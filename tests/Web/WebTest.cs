using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using MudBlazor;
using MudBlazor.Extensions;
using MudBlazor.Services;

using NSubstitute;

using Orleans;

namespace Helpdesk.Web.Tests;

/// <summary>What every component test needs: MudBlazor, a cluster client whose grains are fakes, and a fake API.</summary>
public abstract class WebTest : BunitContext
{
    private readonly IClusterClient _clusterClient = Substitute.For<IClusterClient>();

    protected WebTest()
    {
        // MudBlazor calls JavaScript, which doesn't run here.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton(_clusterClient);
        Services.AddSingleton(new HttpClient(Api) { BaseAddress = new Uri("https://localhost/api/") });

        // Selects and menus need it on the page.
        Render<MudPopoverProvider>();
    }

    /// <summary>The API that the browser pages call.</summary>
    protected FakeApi Api { get; } = new();

    /// <summary>The fake of the grain with this key. Calls with the same key give the same fake.</summary>
    protected TGrain Grain<TGrain>(string key) where TGrain : class, IGrainWithStringKey
    {
        var grain = Substitute.For<TGrain>();
        _clusterClient.GetGrain<TGrain>(key).Returns(grain);
        return grain;
    }

    /// <summary>One fake for every key of the grain. <paramref name="usedKeys"/> gets the keys the component asked for.</summary>
    protected TGrain AnyGrain<TGrain>(out List<string> usedKeys) where TGrain : class, IGrainWithStringKey
    {
        var grain = Substitute.For<TGrain>();
        var keys = new List<string>();
        _clusterClient.GetGrain<TGrain>(Arg.Do<string>(keys.Add)).Returns(grain);
        usedKeys = keys;
        return grain;
    }

    /// <summary>The error shown on the text field with this label, or <see langword="null"/>.</summary>
    protected static string? FieldError(IRenderedComponent<IComponent> component, string label)
    {
        var field = component.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == label).Instance;
        return field.GetState(x => x.Error) ? field.GetState(x => x.ErrorText) : null;
    }

    /// <summary>Waits until the component shows <paramref name="text"/>.</summary>
    protected static void AssertShows(IRenderedComponent<IComponent> component, string text)
        => component.WaitForAssertion(() => Assert.Contains(text, component.Markup, StringComparison.Ordinal));
}
