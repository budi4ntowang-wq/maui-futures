using System.Text.Json;

namespace MauiFutures;

public partial class MainPage : ContentPage
{
    private readonly IBinanceService _binanceService;
    private readonly IAiService _aiService;
    private readonly IHttpService _httpService;
    private readonly JsonSerializerOptions _jsonOptions;

    public MainPage(IBinanceService binanceService, IAiService aiService, IHttpService httpService)
    {
        InitializeComponent();
        
        _binanceService = binanceService;
        _aiService = aiService;
        _httpService = httpService;
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
        
        SetupWebView();
    }

    private void SetupWebView()
    {
#if ANDROID
        HybridWebView.HandlerChanged += (s, e) =>
        {
            var handler = HybridWebView.Handler;
            if (handler?.PlatformView is Android.Webkit.WebView androidWebView)
            {
                androidWebView.Settings.JavaScriptEnabled = true;
                androidWebView.Settings.DomStorageEnabled = true;
                androidWebView.Settings.AllowFileAccess = true;
                androidWebView.Settings.AllowContentAccess = true;
                androidWebView.AddJavascriptInterface(new JsBridge(this), "mauiBridge");
            }
        };
#elif IOS
        HybridWebView.HandlerChanged += (s, e) =>
        {
            var handler = HybridWebView.Handler;
            if (handler?.PlatformView is WebKit.WKWebView iosWebView)
            {
                iosWebView.Configuration.Preferences.JavaScriptEnabled = true;
                iosWebView.Configuration.Preferences.JavaScriptCanOpenWindowsAutomatically = true;
            }
        };
#elif WINDOWS
        HybridWebView.HandlerChanged += async (s, e) =>
        {
            var handler = HybridWebView.Handler;
            if (handler?.PlatformView is Microsoft.Web.WebView2.WebView2 winWebView)
            {
                winWebView.CoreWebView2Initialized += async (sender, args) =>
                {
                    if (winWebView.CoreWebView2 != null)
                    {
                        await winWebView.CoreWebView2.AddHostObjectToScriptAsync("mauiBridge", new WinUiBridge(this));
                    }
                };
            }
        };
#endif
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
    }

    private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result == WebNavigationResult.Success)
        {
            InitializeJsInterop();
        }
    }

    private void InitializeJsInterop()
    {
        var js = @"
            if (window.mauiInterop && window.mauiInterop.ready) {
                window.mauiInterop.ready();
            }
        ";
        MainThread.BeginInvokeOnMainThread(() =>
        {
            HybridWebView.EvaluateJavaScriptAsync(js);
        });
    }

    public async Task<string> HandleJsCallAsync(string action, string payload)
    {
        try
        {
            return action switch
            {
                "getKlines" => await GetKlinesAsync(payload),
                "getAccountInfo" => await GetAccountInfoAsync(),
                "getPositions" => await GetPositionsAsync(),
                "placeOrder" => await PlaceOrderAsync(payload),
                "cancelOrder" => await CancelOrderAsync(payload),
                "analyzeMarket" => await AnalyzeMarketAsync(payload),
                "getSignal" => await GetSignalAsync(payload),
                "httpGet" => await HttpGetAsync(payload),
                "httpPost" => await HttpPostAsync(payload),
                _ => JsonSerializer.Serialize(new { error = $"Unknown action: {action}" }, _jsonOptions)
            };
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message }, _jsonOptions);
        }
    }

    private async Task<string> GetKlinesAsync(string payload)
    {
        var request = JsonSerializer.Deserialize<KlineRequest>(payload, _jsonOptions);
        if (request == null) return "{}";
        
        var result = await _binanceService.GetKlinesAsync(
            request.Symbol, 
            request.Interval, 
            request.Limit,
            request.StartTime,
            request.EndTime);
        
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> GetAccountInfoAsync()
    {
        var result = await _binanceService.GetAccountInfoAsync();
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> GetPositionsAsync()
    {
        var result = await _binanceService.GetPositionInfoAsync();
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> PlaceOrderAsync(string payload)
    {
        var request = JsonSerializer.Deserialize<OrderRequest>(payload, _jsonOptions);
        if (request == null) return "{}";
        
        var result = await _binanceService.PlaceOrderAsync(
            request.Symbol,
            request.Side,
            request.Type,
            request.Quantity,
            request.Price,
            request.StopPrice,
            request.TimeInForce,
            request.ReduceOnly);
        
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> CancelOrderAsync(string payload)
    {
        var request = JsonSerializer.Deserialize<CancelOrderRequest>(payload, _jsonOptions);
        if (request == null) return "{}";
        
        var result = await _binanceService.CancelOrderAsync(request.Symbol, request.OrderId);
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> AnalyzeMarketAsync(string payload)
    {
        var request = JsonSerializer.Deserialize<AnalyzeRequest>(payload, _jsonOptions);
        if (request == null) return "{}";
        
        var result = await _aiService.AnalyzeMarketAsync(request.Symbol, request.Data);
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> GetSignalAsync(string payload)
    {
        var request = JsonSerializer.Deserialize<SignalRequest>(payload, _jsonOptions);
        if (request == null) return "{}";
        
        var result = await _aiService.GetTradingSignalAsync(request.Symbol, request.Timeframe);
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> HttpGetAsync(string payload)
    {
        var request = JsonSerializer.Deserialize<HttpRequest>(payload, _jsonOptions);
        if (request == null) return "{}";
        
        var result = await _httpService.GetAsync(request.Url, request.Headers);
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    private async Task<string> HttpPostAsync(string payload)
    {
        var request = JsonSerializer.Deserialize<HttpPostRequest>(payload, _jsonOptions);
        if (request == null) return "{}";
        
        var result = await _httpService.PostAsync(request.Url, request.Body, request.Headers);
        return JsonSerializer.Serialize(result, _jsonOptions);
    }

    public void SendToJs(string eventName, string data)
    {
        var js = $@"
            if (window.mauiInterop && window.mauiInterop.onEvent) {{
                window.mauiInterop.onEvent('{eventName}', {JsonSerializer.Serialize(data)});
            }}
        ";
        MainThread.BeginInvokeOnMainThread(() =>
        {
            HybridWebView.EvaluateJavaScriptAsync(js);
        });
    }
}

#region Request/Response Models

public class KlineRequest
{
    public string Symbol { get; set; } = string.Empty;
    public string Interval { get; set; } = "1h";
    public int Limit { get; set; } = 500;
    public long? StartTime { get; set; }
    public long? EndTime { get; set; }
}

public class OrderRequest
{
    public string Symbol { get; set; } = string.Empty;
    public string Side { get; set; } = "BUY";
    public string Type { get; set; } = "LIMIT";
    public decimal Quantity { get; set; }
    public decimal? Price { get; set; }
    public decimal? StopPrice { get; set; }
    public string? TimeInForce { get; set; }
    public bool? ReduceOnly { get; set; }
}

public class CancelOrderRequest
{
    public string Symbol { get; set; } = string.Empty;
    public long OrderId { get; set; }
}

public class AnalyzeRequest
{
    public string Symbol { get; set; } = string.Empty;
    public object? Data { get; set; }
}

public class SignalRequest
{
    public string Symbol { get; set; } = string.Empty;
    public string Timeframe { get; set; } = "1h";
}

public class HttpRequest
{
    public string Url { get; set; } = string.Empty;
    public Dictionary<string, string>? Headers { get; set; }
}

public class HttpPostRequest
{
    public string Url { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Dictionary<string, string>? Headers { get; set; }
}

#endregion

#region Platform Bridges

#if ANDROID
public class JsBridge : Java.Lang.Object
{
    private readonly MainPage _mainPage;

    public JsBridge(MainPage mainPage)
    {
        _mainPage = mainPage;
    }

    [Android.Webkit.JavascriptInterface]
    [Java.Interop.Export("call")]
    public string Call(string action, string payload)
    {
        return _mainPage.HandleJsCallAsync(action, payload).GetAwaiter().GetResult();
    }
}
#endif

#if WINDOWS
[Microsoft.Maui.ApplicationModel.Communication.JavaScriptInterface]
public class WinUiBridge
{
    private readonly MainPage _mainPage;

    public WinUiBridge(MainPage mainPage)
    {
        _mainPage = mainPage;
    }

    public string Call(string action, string payload)
    {
        return _mainPage.HandleJsCallAsync(action, payload).GetAwaiter().GetResult();
    }
}
#endif

#endregion
