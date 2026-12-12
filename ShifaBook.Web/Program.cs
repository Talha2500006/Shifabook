using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ShifaBook.Shared.UI.Services;
using ShifaBook.Web;
using ShifaBook.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5000";

builder.Services.AddScoped<ITokenStore, BrowserTokenStore>();
builder.Services.AddScoped<ILocalStore, BrowserLocalStore>();
builder.Services.AddShifaBookSharedUi(apiBaseUrl);

await builder.Build().RunAsync();
