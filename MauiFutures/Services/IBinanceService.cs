namespace MauiFutures.Services;

public interface IBinanceService
{
    Task<List<Kline>> GetKlinesAsync(string symbol, string interval = "1h", int limit = 500, long? startTime = null, long? endTime = null);
    Task<AccountInfo> GetAccountInfoAsync();
    Task<List<Position>> GetPositionInfoAsync();
    Task<OrderResult> PlaceOrderAsync(string symbol, string side, string type, decimal quantity, decimal? price = null, decimal? stopPrice = null, string? timeInForce = null, bool? reduceOnly = null);
    Task<OrderResult> CancelOrderAsync(string symbol, long orderId);
    Task<ExchangeInfo> GetExchangeInfoAsync();
    Task<TickerPrice> GetTickerPriceAsync(string symbol);
    Task<List<TickerPrice>> GetAllTickerPricesAsync();
    Task<OrderBook> GetOrderBookAsync(string symbol, int limit = 100);
    Task<MarkPrice> GetMarkPriceAsync(string symbol);
    Task<FundingRate> GetFundingRateAsync(string symbol);
    void SetCredentials(string apiKey, string secretKey);
    void UseTestnet(bool useTestnet);
}
