using System.Collections.Concurrent;
using MarketData.Api.Models;

namespace MarketData.Api.Services;

public class SymbolRegistry
{
    private readonly ConcurrentDictionary<int, SymbolInfo> _symbols = new();

    public void Register(int id, string name)
    {
        _symbols[id] = new SymbolInfo(id, name);
    }

    public bool TryGet(int id, out SymbolInfo? info)
    {
        return _symbols.TryGetValue(id, out info!);
    }

    public IEnumerable<SymbolInfo> GetAll() => _symbols.Values.OrderBy(s => s.Id);
}
