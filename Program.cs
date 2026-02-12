using MarketData.Api.Services;
using MarketData.Api.Infrastructure;
using MarketData.Api.Hubs;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddSignalR();
builder.Services.AddSingleton<CandleRepository>();
builder.Services.AddSingleton<SymbolRegistry>();
builder.Services.AddHostedService<Mt5TcpListener>();
builder.Services.AddHostedService<CandleAggregationService>();
builder.Services.AddHostedService<TickBroadcastService>();
builder.Services.AddControllers();

var app = builder.Build();

// ✅ Enable serving files from wwwroot
app.UseStaticFiles();

// SignalR Hub
app.MapHub<MarketHub>("/marketHub");

// Controllers
app.MapControllers();

// Test root
app.MapGet("/", () => "MarketData API running");

app.Run();
