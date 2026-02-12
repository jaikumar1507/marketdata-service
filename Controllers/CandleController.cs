using Microsoft.AspNetCore.Mvc;
using MarketData.Api.Infrastructure;
using MarketData.Api.Models;

namespace MarketData.Api.Controllers;

[ApiController]
[Route("api/candles")]
public class CandleController : ControllerBase
{
    private readonly CandleRepository _repository;

    public CandleController(CandleRepository repository)
    {
        _repository = repository;
    }

    // 🔹 Initial load → last 60 candles
    [HttpGet("latest")]
    public async Task<IActionResult> GetLatest([FromQuery] string symbol)
    {
        symbol = symbol.ToUpperInvariant();

        var candles = await _repository.GetLastAsync(symbol, 60);

        var response = candles
            .OrderBy(c => c.Time)
            .Select(c => new CandleResponseDto
            {
                c = c.Close,
                h = c.High,
                l = c.Low,
                o = c.Open,
                t = c.Time,
                ticker = c.Symbol
            });

        return Ok(response);
    }

    // 🔹 Scroll back → date range
    [HttpGet("range")]
    public async Task<IActionResult> GetRange(
        [FromQuery] string symbol,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to)
    {
        symbol = symbol.ToUpperInvariant();

        var candles = await _repository.GetRangeAsync(symbol, from, to);

        var response = candles.Select(c => new CandleResponseDto
        {
            c = c.Close,
            h = c.High,
            l = c.Low,
            o = c.Open,
            t = c.Time,
            ticker = c.Symbol
        });

        return Ok(response);
    }

    [HttpGet("debug")]
    public async Task<IActionResult> Debug()
    {
        var candles = await _repository.GetLastAsync("EURUSD", 5);
        return Ok(new { count = candles.Count });
    }
}
