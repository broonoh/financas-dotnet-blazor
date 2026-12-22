using Fluxor;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using MinhasFinancas.Web;
using MinhasFinancas.Web.Services;
using MinhasFinancas.Web.Store;
using MudBlazor.Services;
using Photino.Blazor;

var builder = PhotinoBlazorAppBuilder.CreateDefault(args);

var apiBaseUrl = Environment.GetEnvironmentVariable("MINHASFINANCAS_API_URL") ?? "http://localhost:5000/";

// Singleton: veja o comentário equivalente em frontend/MinhasFinancas.Web/Program.cs —
// o IHttpClientFactory resolve o AuthenticatedHttpHandler num escopo de DI isolado.
builder.Services.AddSingleton<AuthStateProvider>();
builder.Services.AddSingleton<AuthenticationStateProvider>(sp => sp.GetRequiredService<AuthStateProvider>());

builder.Services.AddTransient<AuthenticatedHttpHandler>();

builder.Services.AddHttpClient<AuthApiService>(client => client.BaseAddress = new Uri(apiBaseUrl));
builder.Services.AddHttpClient<DashboardApiService>(client => client.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<AuthenticatedHttpHandler>();

builder.Services.AddMudServices();

builder.Services.AddFluxor(options => options.ScanAssemblies(typeof(App).Assembly));

builder.Services.AddAuthorizationCore();

builder.RootComponents.Add<App>("app");

var app = builder.Build();

app.MainWindow
    .SetTitle("Minhas Finanças")
    .SetUseOsDefaultSize(false)
    .SetWidth(1280)
    .SetHeight(800);

app.MainWindow.IconFile = Path.Combine(AppContext.BaseDirectory, "wwwroot", "app-icon.png");

AppDomain.CurrentDomain.UnhandledException += (_, error) =>
    app.MainWindow.ShowMessage("Erro", error.ExceptionObject.ToString() ?? "Erro desconhecido");

app.Run();
