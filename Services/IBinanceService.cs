namespace MauiFutures;

public interface IBinanceService
{
    Task<MarketData> GetMarketDataAsync(string symbol);
    Task<List<KlineData>> GetKlinesAsync(string symbol, string interval = "1h", int limit = 100);
    Task<TickerData> Get24hrTickerAsync(string symbol);
}

public class MarketData
{
    public string Symbol { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Change24h { get; set; }
    public decimal ChangePercent24h { get; set; }
    public decimal Volume24h { get; set; }
    public long Timestamp { get; set; }
}

public class KlineData
{
    public long OpenTime { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public decimal Volume { get; set; }
    public long CloseTime { get; set; }
}

public class TickerData
{
    public string Symbol { get; set; } = string.Empty;
    public decimal PriceChange { get; set; }
    public decimal PriceChangePercent { get; set; }
    public decimal WeightedAvgPrice { get; set; }
    public decimal LastPrice { get; set; }
    public decimal Volume { get; set; }
    public decimal QuoteVolume { get; set; }
    public long OpenTime { get; set; }
    public long CloseTime { get; set; }
}
