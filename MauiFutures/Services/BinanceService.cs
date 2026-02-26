using System.Text.Json;

namespace MauiFutures.Services;

public class BinanceService : IBinanceService
{
    private readonly IHttpService _httpService;
    private readonly JsonSerializerOptions _jsonOptions;
    
    private string _baseUrl = "https://fapi.binance.com";
    private string _apiKey = string.Empty;
    private string _secretKey = string.Empty;

    public BinanceService(IHttpService httpService)
    {
        _httpService = httpService;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
        };
    }

    public void SetCredentials(string apiKey, string secretKey)
    {
        _apiKey = apiKey;
        _secretKey = secretKey;
    }

    public void UseTestnet(bool useTestnet)
    {
        _baseUrl = useTestnet 
            ? "https://testnet.binancefuture.com" 
            : "https://fapi.binance.com";
    }

    public async Task<List<Kline>> GetKlinesAsync(string symbol, string interval = "1h", int limit = 500, long? startTime = null, long? endTime = null)
    {
        var parameters = new Dictionary<string, string>
        {
            ["symbol"] = symbol.ToUpperInvariant(),
            ["interval"] = interval,
            ["limit"] = limit.ToString()
        };
        
        if (startTime.HasValue)
            parameters["startTime"] = startTime.Value.ToString();
        if (endTime.HasValue)
            parameters["endTime"] = endTime.Value.ToString();

        var response = await _httpService.GetAsync($"{_baseUrl}/fapi/v1/klines?{BuildQueryString(parameters)}");
        
        if (!response.IsSuccess)
            return new List<Kline>();

        try
        {
            var data = JsonSerializer.Deserialize<JsonElement>(response.Content);
            var klines = new List<Kline>();
            
            foreach (var item in data.EnumerateArray())
            {
                var arr = item.EnumerateArray().ToList();
                klines.Add(new Kline
                {
                    OpenTime = arr[0].GetInt64(),
                    Open = arr[1].GetDecimal(),
                    High = arr[2].GetDecimal(),
                    Low = arr[3].GetDecimal(),
                    Close = arr[4].GetDecimal(),
                    Volume = arr[5].GetDecimal(),
                    CloseTime = arr[6].GetInt64(),
                    QuoteVolume = arr[7].GetDecimal(),
                    Trades = arr[8].GetInt32(),
                    TakerBuyBaseVolume = arr[9].GetDecimal(),
                    TakerBuyQuoteVolume = arr[10].GetDecimal()
                });
            }
            
            return klines;
        }
        catch
        {
            return new List<Kline>();
        }
    }

    public async Task<AccountInfo> GetAccountInfoAsync()
    {
        if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(_secretKey))
            return new AccountInfo { Error = "API credentials not set" };

        var response = await _httpService.GetWithSignatureAsync(
            $"{_baseUrl}/fapi/v2/account", 
            _apiKey, 
            _secretKey);
        
        if (!response.IsSuccess)
            return new AccountInfo { Error = response.Content };

        try
        {
            return JsonSerializer.Deserialize<AccountInfo>(response.Content, _jsonOptions) 
                ?? new AccountInfo();
        }
        catch
        {
            return new AccountInfo { Error = "Failed to parse response" };
        }
    }

    public async Task<List<Position>> GetPositionInfoAsync()
    {
        if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(_secretKey))
            return new List<Position>();

        var response = await _httpService.GetWithSignatureAsync(
            $"{_baseUrl}/fapi/v2/positionRisk", 
            _apiKey, 
            _secretKey);
        
        if (!response.IsSuccess)
            return new List<Position>();

        try
        {
            var data = JsonSerializer.Deserialize<List<Position>>(response.Content, _jsonOptions);
            return data?.Where(p => p.PositionAmt != 0).ToList() ?? new List<Position>();
        }
        catch
        {
            return new List<Position>();
        }
    }

    public async Task<OrderResult> PlaceOrderAsync(string symbol, string side, string type, decimal quantity, decimal? price = null, decimal? stopPrice = null, string? timeInForce = null, bool? reduceOnly = null)
    {
        if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(_secretKey))
            return new OrderResult { Error = "API credentials not set" };

        var parameters = new Dictionary<string, string>
        {
            ["symbol"] = symbol.ToUpperInvariant(),
            ["side"] = side.ToUpperInvariant(),
            ["type"] = type.ToUpperInvariant(),
            ["quantity"] = quantity.ToString()
        };

        if (price.HasValue)
            parameters["price"] = price.Value.ToString();
        if (stopPrice.HasValue)
            parameters["stopPrice"] = stopPrice.Value.ToString();
        if (!string.IsNullOrEmpty(timeInForce))
            parameters["timeInForce"] = timeInForce;
        if (reduceOnly.HasValue && reduceOnly.Value)
            parameters["reduceOnly"] = "true";

        var response = await _httpService.PostWithSignatureAsync(
            $"{_baseUrl}/fapi/v1/order",
            _apiKey,
            _secretKey,
            parameters);
        
        if (!response.IsSuccess)
            return new OrderResult { Error = response.Content };

        try
        {
            return JsonSerializer.Deserialize<OrderResult>(response.Content, _jsonOptions) 
                ?? new OrderResult();
        }
        catch
        {
            return new OrderResult { Error = "Failed to parse response" };
        }
    }

    public async Task<OrderResult> CancelOrderAsync(string symbol, long orderId)
    {
        if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(_secretKey))
            return new OrderResult { Error = "API credentials not set" };

        var parameters = new Dictionary<string, string>
        {
            ["symbol"] = symbol.ToUpperInvariant(),
            ["orderId"] = orderId.ToString()
        };

        var response = await _httpService.DeleteWithSignatureAsync(
            $"{_baseUrl}/fapi/v1/order",
            _apiKey,
            _secretKey,
            parameters);
        
        if (!response.IsSuccess)
            return new OrderResult { Error = response.Content };

        try
        {
            return JsonSerializer.Deserialize<OrderResult>(response.Content, _jsonOptions) 
                ?? new OrderResult();
        }
        catch
        {
            return new OrderResult { Error = "Failed to parse response" };
        }
    }

    public async Task<ExchangeInfo> GetExchangeInfoAsync()
    {
        var response = await _httpService.GetAsync($"{_baseUrl}/fapi/v1/exchangeInfo");
        
        if (!response.IsSuccess)
            return new ExchangeInfo { Error = response.Content };

        try
        {
            return JsonSerializer.Deserialize<ExchangeInfo>(response.Content, _jsonOptions) 
                ?? new ExchangeInfo();
        }
        catch
        {
            return new ExchangeInfo { Error = "Failed to parse response" };
        }
    }

    public async Task<TickerPrice> GetTickerPriceAsync(string symbol)
    {
        var response = await _httpService.GetAsync($"{_baseUrl}/fapi/v1/ticker/price?symbol={symbol.ToUpperInvariant()}");
        
        if (!response.IsSuccess)
            return new TickerPrice { Error = response.Content };

        try
        {
            return JsonSerializer.Deserialize<TickerPrice>(response.Content, _jsonOptions) 
                ?? new TickerPrice();
        }
        catch
        {
            return new TickerPrice { Error = "Failed to parse response" };
        }
    }

    public async Task<List<TickerPrice>> GetAllTickerPricesAsync()
    {
        var response = await _httpService.GetAsync($"{_baseUrl}/fapi/v1/ticker/price");
        
        if (!response.IsSuccess)
            return new List<TickerPrice>();

        try
        {
            return JsonSerializer.Deserialize<List<TickerPrice>>(response.Content, _jsonOptions) 
                ?? new List<TickerPrice>();
        }
        catch
        {
            return new List<TickerPrice>();
        }
    }

    public async Task<OrderBook> GetOrderBookAsync(string symbol, int limit = 100)
    {
        var response = await _httpService.GetAsync($"{_baseUrl}/fapi/v1/depth?symbol={symbol.ToUpperInvariant()}&limit={limit}");
        
        if (!response.IsSuccess)
            return new OrderBook { Error = response.Content };

        try
        {
            return JsonSerializer.Deserialize<OrderBook>(response.Content, _jsonOptions) 
                ?? new OrderBook();
        }
        catch
        {
            return new OrderBook { Error = "Failed to parse response" };
        }
    }

    public async Task<MarkPrice> GetMarkPriceAsync(string symbol)
    {
        var response = await _httpService.GetAsync($"{_baseUrl}/fapi/v1/premiumIndex?symbol={symbol.ToUpperInvariant()}");
        
        if (!response.IsSuccess)
            return new MarkPrice { Error = response.Content };

        try
        {
            return JsonSerializer.Deserialize<MarkPrice>(response.Content, _jsonOptions) 
                ?? new MarkPrice();
        }
        catch
        {
            return new MarkPrice { Error = "Failed to parse response" };
        }
    }

    public async Task<FundingRate> GetFundingRateAsync(string symbol)
    {
        var response = await _httpService.GetAsync($"{_baseUrl}/fapi/v1/fundingRate?symbol={symbol.ToUpperInvariant()}&limit=1");
        
        if (!response.IsSuccess)
            return new FundingRate { Error = response.Content };

        try
        {
            var data = JsonSerializer.Deserialize<List<FundingRate>>(response.Content, _jsonOptions);
            return data?.FirstOrDefault() ?? new FundingRate();
        }
        catch
        {
            return new FundingRate { Error = "Failed to parse response" };
        }
    }

    private static string BuildQueryString(Dictionary<string, string> parameters)
    {
        return string.Join("&", parameters.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));
    }
}

#region Data Models

public class Kline
{
    public long OpenTime { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public decimal Volume { get; set; }
    public long CloseTime { get; set; }
    public decimal QuoteVolume { get; set; }
    public int Trades { get; set; }
    public decimal TakerBuyBaseVolume { get; set; }
    public decimal TakerBuyQuoteVolume { get; set; }
}

public class AccountInfo
{
    public decimal TotalWalletBalance { get; set; }
    public decimal TotalUnrealizedProfit { get; set; }
    public decimal TotalMarginBalance { get; set; }
    public decimal TotalPositionInitialMargin { get; set; }
    public decimal TotalOpenOrderInitialMargin { get; set; }
    public decimal MaxWithdrawAmount { get; set; }
    public List<AssetBalance> Assets { get; set; } = new();
    public List<Position> Positions { get; set; } = new();
    public string? Error { get; set; }
}

public class AssetBalance
{
    public string Asset { get; set; } = string.Empty;
    public decimal WalletBalance { get; set; }
    public decimal UnrealizedProfit { get; set; }
    public decimal MarginBalance { get; set; }
    public decimal MaintenanceMargin { get; set; }
    public decimal InitialMargin { get; set; }
    public decimal AvailableBalance { get; set; }
}

public class Position
{
    public string Symbol { get; set; } = string.Empty;
    public decimal PositionAmt { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal MarkPrice { get; set; }
    public decimal UnrealizedProfit { get; set; }
    public decimal LiquidationPrice { get; set; }
    public decimal Leverage { get; set; }
    public string PositionSide { get; set; } = "BOTH";
    public decimal IsolatedWallet { get; set; }
    public bool Isolated { get; set; }
    public decimal PositionInitialMargin { get; set; }
}

public class OrderResult
{
    public long OrderId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ClientOrderId { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal OrigQty { get; set; }
    public decimal ExecutedQty { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public long UpdateTime { get; set; }
    public string? Error { get; set; }
}

public class ExchangeInfo
{
    public string Timezone { get; set; } = string.Empty;
    public long ServerTime { get; set; }
    public List<SymbolInfo> Symbols { get; set; } = new();
    public string? Error { get; set; }
}

public class SymbolInfo
{
    public string Symbol { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string BaseAsset { get; set; } = string.Empty;
    public string QuoteAsset { get; set; } = string.Empty;
    public int PricePrecision { get; set; }
    public int QuantityPrecision { get; set; }
}

public class TickerPrice
{
    public string Symbol { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public long Time { get; set; }
    public string? Error { get; set; }
}

public class OrderBook
{
    public List<OrderBookEntry> Bids { get; set; } = new();
    public List<OrderBookEntry> Asks { get; set; } = new();
    public long LastUpdateId { get; set; }
    public string? Error { get; set; }
}

public class OrderBookEntry
{
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
}

public class MarkPrice
{
    public string Symbol { get; set; } = string.Empty;
    public decimal MarkPrice { get; set; }
    public decimal IndexPrice { get; set; }
    public decimal EstimatedSettlePrice { get; set; }
    public decimal LastFundingRate { get; set; }
    public long NextFundingTime { get; set; }
    public long Time { get; set; }
    public string? Error { get; set; }
}

public class FundingRate
{
    public string Symbol { get; set; } = string.Empty;
    public decimal FundingRate { get; set; }
    public long FundingTime { get; set; }
    public string? Error { get; set; }
}

#endregion
