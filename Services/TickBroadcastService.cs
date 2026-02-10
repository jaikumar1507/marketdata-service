using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MarketData.Api.Services;

public class TickBroadcastService : BackgroundService
{
    private readonly ILogger<TickBroadcastService> _logger;

    public TickBroadcastService(ILogger<TickBroadcastService> logger)
    {
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation(
            "[TickBroadcastService] disabled - candles handled separately");

        return Task.CompletedTask;
    }
}
