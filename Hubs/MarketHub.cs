using Microsoft.AspNetCore.SignalR;
using MarketData.Api.Infrastructure;

namespace MarketData.Api.Hubs;

public class MarketHub : Hub
{
    private readonly CandleRepository _candleRepository;

    public MarketHub(CandleRepository candleRepository)
    {
        _candleRepository = candleRepository;
    }

    public override async Task OnConnectedAsync()
    {
        Console.WriteLine($"[HUB] Client connected: {Context.ConnectionId}");
        await base.OnConnectedAsync();
    }

    public async Task Subscribe(string symbol)
    {
        symbol = symbol.ToUpperInvariant();

        await Groups.AddToGroupAsync(Context.ConnectionId, symbol);
        await Groups.AddToGroupAsync(Context.ConnectionId, $"{symbol}:1m");

        Console.WriteLine(
            $"[HUB] {Context.ConnectionId} subscribed to {symbol} (live 1m)");
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Console.WriteLine($"[HUB] Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }
}
