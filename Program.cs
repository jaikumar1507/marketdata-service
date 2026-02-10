using MarketData.Api.Services;
using MarketData.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Services
builder.Services.AddSignalR();
builder.Services.AddSingleton<CandleRepository>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<SymbolRegistry>();
builder.Services.AddHostedService<Mt5TcpListener>();
builder.Services.AddHostedService<CandleAggregationService>();
builder.Services.AddHostedService<TickBroadcastService>(); // optional if still used

var app = builder.Build();

app.MapHub<MarketData.Api.Hubs.MarketHub>("/marketHub");

app.MapGet("/", () => "MarketData API running");

app.Run();
