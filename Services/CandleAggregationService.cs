using MarketData.Api.Infrastructure;
using MarketData.Api.Models;
using MarketData.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MarketData.Api.Services;

public class CandleAggregationService : BackgroundService
{
    private readonly ILogger<CandleAggregationService> _logger;
    private readonly CandleRepository _repository;
    private readonly IHubContext<MarketHub> _hub;

    private readonly Dictionary<string, Candle1m> _current = new();

    public CandleAggregationService(
        ILogger<CandleAggregationService> logger,
        CandleRepository repository,
        IHubContext<MarketHub> hub)
    {
        _logger = logger;
        _repository = repository;
        _hub = hub;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var reader = TickChannel.Channel.Reader;

        _logger.LogInformation("[CANDLE] CandleAggregationService started");

        while (await reader.WaitToReadAsync(stoppingToken))
        {
            while (reader.TryRead(out var tick))
            {
                await ProcessTickAsync(tick);
            }
        }
    }

    private async Task ProcessTickAsync(TickData tick)
    {
        var minute = new DateTime(
            tick.Timestamp.Year,
            tick.Timestamp.Month,
            tick.Timestamp.Day,
            tick.Timestamp.Hour,
            tick.Timestamp.Minute,
            0,
            DateTimeKind.Utc);

        if (!_current.TryGetValue(tick.Symbol, out var candle))
        {
            candle = NewCandle(tick, minute);
            _current[tick.Symbol] = candle;

            await PushCandle(candle, false);
            return;
        }

        if (candle.Time == minute)
        {
            candle.High = Math.Max(candle.High, tick.Bid);
            candle.Low = Math.Min(candle.Low, tick.Bid);
            candle.Close = tick.Bid;

            await PushCandle(candle, false);
            return;
        }

        await _repository.InsertAsync(candle);

        await PushCandle(candle, true);

        _logger.LogInformation(
            "[CANDLE SAVED] {Symbol} {Time}",
            candle.Symbol,
            candle.Time);

        var newCandle = NewCandle(tick, minute);
        _current[tick.Symbol] = newCandle;

        await PushCandle(newCandle, false);
    }

    private async Task PushCandle(Candle1m candle, bool isFinal)
    {
        await _hub.Clients
            .Group($"{candle.Symbol}:1m")
            .SendAsync("ReceiveCandle", new
            {
                c = candle.Close,
                h = candle.High,
                l = candle.Low,
                o = candle.Open,
                t = candle.Time,
                ticker = candle.Symbol,
                isFinal
            });
    }

    private static Candle1m NewCandle(TickData t, DateTime time) =>
        new()
        {
            Symbol = t.Symbol,
            Time = time,
            Open = t.Bid,
            High = t.Bid,
            Low = t.Bid,
            Close = t.Bid
        };
}
