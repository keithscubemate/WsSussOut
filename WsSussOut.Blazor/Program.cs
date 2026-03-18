using ControlLayer;
using WsSussOut.Blazor.Components;
using WsSussOut.Blazor.Hubs;
using WsSussOut.Blazor.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Services ─────────────────────────────────────────────────────────────────

// Blazor
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// API
builder.Services.AddControllers();
builder.Services.AddSignalR();

// Shared machine singleton — Blazor components, hub, controller, and bridge all
// use the same instance. No network hop for Blazor; hub exists for external clients.
builder.Services.AddSingleton<SimulatedMachine>();
builder.Services.AddHostedService<ControlBridgeService>();

// HttpClient for the polling panel — calls the same server's own REST API.
// This is intentionally going through HTTP to demonstrate the polling approach,
// even though the data is available directly via injection.
builder.Services.AddHttpClient("MachineApi", client =>
{
    client.BaseAddress = new Uri("http://localhost:5002");
});

// CORS for external clients (React dev server)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",
                "https://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ── App ───────────────────────────────────────────────────────────────────────

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseCors();
app.UseAntiforgery();

// API routes
app.MapControllers();
app.MapHub<MachineHub>("/hubs/machine");

// Blazor
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
