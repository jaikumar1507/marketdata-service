using MarketData.Api.Models;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace MarketData.Api.Infrastructure;

public class CandleRepository
{
    private readonly string _connectionString;

    public CandleRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("TimescaleDb")
            ?? throw new InvalidOperationException("TimescaleDb connection string not found");
    }

    public async Task InsertAsync(Candle1m candle)
    {
        const string sql = @"
            INSERT INTO candles_1m (time, symbol, open, high, low, close)
            VALUES (@time, @symbol, @open, @high, @low, @close)
            ON CONFLICT (time, symbol) DO NOTHING;
        ";

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("time", candle.Time);
        cmd.Parameters.AddWithValue("symbol", candle.Symbol.Trim());
        cmd.Parameters.AddWithValue("open", candle.Open);
        cmd.Parameters.AddWithValue("high", candle.High);
        cmd.Parameters.AddWithValue("low", candle.Low);
        cmd.Parameters.AddWithValue("close", candle.Close);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<Candle1m>> GetLastAsync(string symbol, int count)
    {
        const string sql = @"
            SELECT time, symbol, open, high, low, close
            FROM candles_1m
            WHERE TRIM(symbol) ILIKE @symbol
            ORDER BY time DESC
            LIMIT @count;
        ";

        var result = new List<Candle1m>();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("symbol", symbol.Trim());
        cmd.Parameters.AddWithValue("count", count);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new Candle1m
            {
                Time = reader.GetDateTime(0),
                Symbol = reader.GetString(1),
                Open = reader.GetDecimal(2),
                High = reader.GetDecimal(3),
                Low = reader.GetDecimal(4),
                Close = reader.GetDecimal(5)
            });
        }

        return result;
    }

    public async Task<IReadOnlyList<Candle1m>> GetRangeAsync(
        string symbol,
        DateTime from,
        DateTime to)
    {
        const string sql = @"
            SELECT time, symbol, open, high, low, close
            FROM candles_1m
            WHERE TRIM(symbol) ILIKE @symbol
              AND time BETWEEN @from AND @to
            ORDER BY time ASC;
        ";

        var result = new List<Candle1m>();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("symbol", symbol.Trim());
        cmd.Parameters.AddWithValue("from", from);
        cmd.Parameters.AddWithValue("to", to);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new Candle1m
            {
                Time = reader.GetDateTime(0),
                Symbol = reader.GetString(1),
                Open = reader.GetDecimal(2),
                High = reader.GetDecimal(3),
                Low = reader.GetDecimal(4),
                Close = reader.GetDecimal(5)
            });
        }

        return result;
    }
}
