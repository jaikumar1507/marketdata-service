namespace MarketData.Api.Models;

public class CandleResponseDto
{
    public decimal c { get; set; }
    public decimal h { get; set; }
    public decimal l { get; set; }
    public decimal o { get; set; }
    public DateTime t { get; set; }
    public string ticker { get; set; } = string.Empty;
}
