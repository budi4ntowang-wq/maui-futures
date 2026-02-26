namespace MauiFutures;

public partial class MainPage : ContentPage
{
    private readonly IHttpService _httpService;
    private readonly IBinanceService _binanceService;
    private readonly IAiService _aiService;

    public MainPage()
    {
        InitializeComponent();
        
        _httpService = new HttpService();
        _binanceService = new BinanceService(_httpService);
        _aiService = new AiService(_httpService);
        
        SetupJSInterop();
    }

    private void SetupJSInterop()
    {
        hybridWebView.Navigated += OnWebViewNavigated;
    }

    private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result == WebNavigationResult.Success)
        {
            InjectJSInterop();
        }
    }

    private void InjectJSInterop()
    {
        var interopScript = @"
            (function() {
                window.dotNetInterop = {
                    invoke: function(methodName, ...args) {
                        return new Promise((resolve, reject) => {
                            try {
                                if (methodName === 'getMarketData') {
                                    // This will be handled by C# invoking JS
                                    resolve({ status: 'pending' });
                                } else if (methodName === 'getAiAnalysis') {
                                    resolve({ status: 'pending' });
                                } else {
                                    resolve({ status: 'unknown method' });
                                }
                            } catch (error) {
                                reject(error);
                            }
                        });
                    }
                };
            })();
        ";
        
        hybridWebView.EvaluateJavaScriptAsync(interopScript);
    }

    public async Task<string> GetMarketDataAsync(string symbol)
    {
        try
        {
            var data = await _binanceService.GetMarketDataAsync(symbol);
            return System.Text.Json.JsonSerializer.Serialize(data);
        }
        catch (Exception ex)
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    public async Task<string> GetAiAnalysisAsync(string marketData)
    {
        try
        {
            var analysis = await _aiService.GetAnalysisAsync(marketData);
            return System.Text.Json.JsonSerializer.Serialize(analysis);
        }
        catch (Exception ex)
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    public async Task SendDataToJavaScript(string data)
    {
        var script = $"window.receiveFromDotNet('{data.Replace("'", "\\'")}')";
        await hybridWebView.EvaluateJavaScriptAsync(script);
    }
}
