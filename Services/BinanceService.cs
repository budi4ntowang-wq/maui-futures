using System.Text.Json;

namespace MauiFutures;

public class BinanceService : IBinanceService
{
    private readonly IHttpService _httpService;
    private const string BaseUrl = "https://api.binance.com/api/v3";

    public BinanceService(IHttpService httpService)
    {
        _httpService = httpService;
    }

    public async Task<MarketData> GetMarketDataAsync(string symbol)
    {
        var url = $"{BaseUrl}/ticker/24hr?symbol={symbol.ToUpperInvariant()}";
        var response = await _httpService.GetAsync(url);
        
        using var document = JsonDocument.Parse(response);
        var root = document.RootElement;
        
        return new MarketData
        {
            Symbol = root.GetProperty("symbol").GetString() ?? symbol,
            Price = decimal.Parse(root.GetProperty("lastPrice").GetString() ?? "0"),
            Change24h = decimal.Parse(root.GetProperty("priceChange").GetString() ?? "0"),
            ChangePercent24h = decimal.Parse(root.GetProperty("priceChangePercent").GetString() ?? "0"),
            Volume24h = decimal.Parse(root.GetProperty("volume").GetString() ?? "0"),
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
    }

    public async Task<List<KlineData>> GetKlinesAsync(string symbol, string interval = "1h", int limit = 100)
    {
        var url = $"{BaseUrl}/klines?symbol={symbol.ToUpperInvariant()}&interval={interval}&limit={limit}";
        var response = await _httpService.GetAsync(url);
        
        var klines = new List<KlineData>();
        using var document = JsonDocument.Parse(response);
        var root = document.RootElement;
        
        foreach (var item in root.EnumerateArray())
        {
            var kline = new KlineData
            {
                OpenTime = item[0].GetInt64(),
                Open = decimal.Parse(item[1].GetString() ?? "0"),
                High = decimal.Parse(item[2].GetString() ?? "0"),
                Low = decimal.Parse(item[3].GetString() ?? "0"),
                Close = decimal.Parse(item[4].GetString() ?? "0"),
                Volume = decimal.Parse(item[5].GetString() ?? "0"),
                CloseTime = item[6].GetInt64()
            };
            klines.Add(kline);
        }
        
        return klines;
    }

    public async Task<TickerData> Get24hrTickerAsync(string symbol)
    {
        var url = $"{BaseUrl}/ticker/24hr?symbol={symbol.ToUpperInvariant()}";
        var response = await _httpService.GetAsync(url);
        
        using var document = JsonDocument.Parse(response);
        var root = document.RootElement;
        
        return new TickerData
        {
            Symbol = root.GetProperty("symbol").GetString() ?? symbol,
            PriceChange = decimal.Parse(root.GetProperty("priceChange").GetString() ?? "0"),
            PriceChangePercent = decimal.Parse(root.GetProperty("priceChangePercent").GetString() ?? "0"),
            WeightedAvgPrice = decimal.Parse(root.GetProperty("weightedAvgPrice").GetString() ?? "0"),
            LastPrice = decimal.Parse(root.GetProperty("lastPrice").GetString() ?? "0"),
            Volume = decimal.Parse(root.GetProperty("volume").GetString() ?? "0"),
            QuoteVolume = decimal.Parse(root.GetProperty("quoteVolume").GetString() ?? "0"),
            OpenTime = root.GetProperty("openTime").GetInt64(),
            CloseTime = root.GetProperty("closeTime").GetInt64()
        };
    }
}
