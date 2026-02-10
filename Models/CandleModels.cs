namespace MarketData.Api.Models;

/// <summary>
/// Represents a single 1-minute OHLC candle
/// </summary>
public class Candle1m
{
    public string Symbol { get; set; } = string.Empty;

    // Start time of the candle (rounded to minute)
    public DateTime Time { get; set; }

    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
}
