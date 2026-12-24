using ConstructorBots.Browser;
using ConstructorBots.Experience;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddScoped<FabricationYardSession>();
builder.Services.AddScoped<PlayerGarageSession>(services =>
    new PlayerGarageSession(services.GetRequiredService<FabricationYardSession>()));
builder.Services.AddScoped<PlayerMineDutySession>(services =>
    new PlayerMineDutySession(services.GetRequiredService<FabricationYardSession>()));
builder.Services.AddScoped<LiftBridgeExperienceSession>();
builder.Services.AddScoped<ICorridorRoutePlanStorage, BrowserIndexedDbCorridorRoutePlanStorage>();
await builder.Build().RunAsync();
