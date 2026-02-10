using System.Threading.Channels;
using MarketData.Api.Models;

namespace MarketData.Api.Services;

public static class TickChannel
{
    // Single high-speed pipe between TCP and SignalR
    public static readonly Channel<TickData> Channel =
        System.Threading.Channels.Channel.CreateUnbounded<TickData>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });
}
