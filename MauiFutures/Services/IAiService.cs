namespace MauiFutures.Services;

public interface IAiService
{
    Task<MarketAnalysis> AnalyzeMarketAsync(string symbol, object? marketData);
    Task<TradingSignal> GetTradingSignalAsync(string symbol, string timeframe = "1h");
    Task<TradingRecommendation> GetRecommendationAsync(string symbol, MarketAnalysis analysis);
    Task<decimal> CalculateStopLossAsync(string symbol, string side, decimal entryPrice);
    Task<decimal> CalculateTakeProfitAsync(string symbol, string side, decimal entryPrice, decimal riskRewardRatio = 2.0m);
    void SetApiKey(string apiKey);
    void SetApiEndpoint(string endpoint);
}
