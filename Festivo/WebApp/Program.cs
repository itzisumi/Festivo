using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Options;
using WebApp;
using WebApp.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
Console.WriteLine($"[WebApp] Running via {new Uri(builder.HostEnvironment.BaseAddress).Scheme.ToUpperInvariant()}");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.Configure<ApiOptions>(builder.Configuration.GetSection("Api"));
builder.Services.AddScoped<TicketApiClient>();
builder.Services.AddScoped<AccessControlApiClient>();
builder.Services.AddScoped<CrowdMonitorApiClient>();

await builder.Build().RunAsync();
