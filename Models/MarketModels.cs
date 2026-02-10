namespace MarketData.Api.Models;

public record SymbolInfo(int Id, string Name);

public class TickData
{
    public required string Symbol { get; set; }
    public decimal Bid { get; set; }
    public decimal Ask { get; set; }
    public DateTime Timestamp { get; set; }
}