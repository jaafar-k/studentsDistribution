using System.Globalization;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

using Radzen;

using StudentsDistribution.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp =>
{
    var http = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
    // Server localizes API messages from this header. Clients are only created after the culture is set below,
    // and the culture is fixed per app load (switching language reloads the page)
    if (CultureInfo.CurrentUICulture.Name is { Length: > 0 } culture)
        http.DefaultRequestHeaders.AcceptLanguage.Add(new(culture));
    return http;
});

builder.Services.AddScoped<DialogService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddLocalization();

var host = builder.Build();

// The culture must be set before RunAsync so its satellite resource assembly gets loaded (see js/culture.js)
var culture = CultureInfo.GetCultureInfo(await host.Services.GetRequiredService<IJSRuntime>().InvokeAsync<string>("appCulture.get"));
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

await host.RunAsync();
