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

    // =========================
    // 1️⃣ CLIENT CONNECTED
    // =========================
    public override async Task OnConnectedAsync()
    {
        Console.WriteLine($"[HUB] Client connected: {Context.ConnectionId}");
        await base.OnConnectedAsync();
    }

    // =========================
    // 2️⃣ CLIENT SUBSCRIBE
    // =========================
    public async Task Subscribe(string symbol)
    {
        symbol = symbol.ToUpperInvariant();

        // 🔹 GROUP 1: LIVE TICKS
        await Groups.AddToGroupAsync(Context.ConnectionId, symbol);

        // 🔹 GROUP 2: LIVE 1m CANDLES
        await Groups.AddToGroupAsync(Context.ConnectionId, $"{symbol}:1m");

        Console.WriteLine(
            $"[HUB] {Context.ConnectionId} subscribed to {symbol} (ticks + 1m candles)");

        // 🔥 AUTO-PUSH LAST 5 CANDLES (HISTORY)
        var candles = await _candleRepository.GetLastAsync(symbol, 5);

        await Clients.Caller.SendAsync(
            "ReceiveHistory",
            candles.OrderBy(c => c.Time)
        );
    }

    // =========================
    // 3️⃣ CLIENT DISCONNECT
    // =========================
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Console.WriteLine($"[HUB] Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }
}
