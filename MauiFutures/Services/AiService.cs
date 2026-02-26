using System.Text.Json;

namespace MauiFutures.Services;

public class AiService : IAiService
{
    private readonly IHttpService _httpService;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly IBinanceService _binanceService;
    
    private string _apiKey = string.Empty;
    private string _apiEndpoint = "https://api.openai.com/v1";

    public AiService(IHttpService httpService, IBinanceService binanceService)
    {
        _httpService = httpService;
        _binanceService = binanceService;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public void SetApiKey(string apiKey)
    {
        _apiKey = apiKey;
    }

    public void SetApiEndpoint(string endpoint)
    {
        _apiEndpoint = endpoint;
    }

    public async Task<MarketAnalysis> AnalyzeMarketAsync(string symbol, object? marketData)
    {
        var analysis = new MarketAnalysis
        {
            Symbol = symbol,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        try
        {
            var klines = await _binanceService.GetKlinesAsync(symbol, "1h", 100);
            if (klines.Count == 0)
            {
                analysis.Error = "No market data available";
                return analysis;
            }

            analysis.TechnicalIndicators = CalculateTechnicalIndicators(klines);
            analysis.Trend = DetermineTrend(klines);
            analysis.Volatility = CalculateVolatility(klines);
            analysis.Support = FindSupport(klines);
            analysis.Resistance = FindResistance(klines);
            analysis.Signal = GenerateSignal(analysis);
            analysis.Confidence = CalculateConfidence(analysis);
        }
        catch (Exception ex)
        {
            analysis.Error = ex.Message;
        }

        return analysis;
    }

    public async Task<TradingSignal> GetTradingSignalAsync(string symbol, string timeframe = "1h")
    {
        var signal = new TradingSignal
        {
            Symbol = symbol,
            Timeframe = timeframe,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        try
        {
            var klines = await _binanceService.GetKlinesAsync(symbol, timeframe, 200);
            if (klines.Count == 0)
            {
                signal.Error = "No market data available";
                return signal;
            }

            var ticker = await _binanceService.GetTickerPriceAsync(symbol);
            var markPrice = await _binanceService.GetMarkPriceAsync(symbol);

            signal.CurrentPrice = ticker.Price;
            signal.MarkPrice = markPrice.MarkPrice;

            var indicators = CalculateTechnicalIndicators(klines);
            signal.RSI = indicators.RSI;
            signal.MACD = indicators.MACD;
            signal.MACDSignal = indicators.MACDSignal;
            signal.MACDHistogram = indicators.MACDHistogram;
            signal.SMA20 = indicators.SMA20;
            signal.SMA50 = indicators.SMA50;
            signal.EMA12 = indicators.EMA12;
            signal.EMA26 = indicators.EMA26;
            signal.BollingerUpper = indicators.BollingerUpper;
            signal.BollingerMiddle = indicators.BollingerMiddle;
            signal.BollingerLower = indicators.BollingerLower;
            signal.ATR = indicators.ATR;

            signal.Trend = DetermineTrend(klines);
            signal.SignalType = DetermineSignalType(indicators, signal.Trend);
            signal.Strength = CalculateSignalStrength(indicators, signal.Trend);
            signal.EntryPrice = ticker.Price;
            signal.StopLoss = await CalculateStopLossAsync(symbol, signal.SignalType == "BUY" ? "LONG" : "SHORT", ticker.Price);
            signal.TakeProfit1 = await CalculateTakeProfitAsync(symbol, signal.SignalType == "BUY" ? "LONG" : "SHORT", ticker.Price, 1.5m);
            signal.TakeProfit2 = await CalculateTakeProfitAsync(symbol, signal.SignalType == "BUY" ? "LONG" : "SHORT", ticker.Price, 2.0m);
            signal.TakeProfit3 = await CalculateTakeProfitAsync(symbol, signal.SignalType == "BUY" ? "LONG" : "SHORT", ticker.Price, 3.0m);

            signal.Reason = GenerateSignalReason(indicators, signal);
        }
        catch (Exception ex)
        {
            signal.Error = ex.Message;
        }

        return signal;
    }

    public async Task<TradingRecommendation> GetRecommendationAsync(string symbol, MarketAnalysis analysis)
    {
        var recommendation = new TradingRecommendation
        {
            Symbol = symbol,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        try
        {
            var ticker = await _binanceService.GetTickerPriceAsync(symbol);
            var positions = await _binanceService.GetPositionInfoAsync();
            var currentPosition = positions.FirstOrDefault(p => p.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));

            recommendation.CurrentPrice = ticker.Price;
            recommendation.HasOpenPosition = currentPosition != null && currentPosition.PositionAmt != 0;
            
            if (recommendation.HasOpenPosition && currentPosition != null)
            {
                recommendation.PositionSize = Math.Abs(currentPosition.PositionAmt);
                recommendation.PositionSide = currentPosition.PositionAmt > 0 ? "LONG" : "SHORT";
                recommendation.EntryPrice = currentPosition.EntryPrice;
                recommendation.UnrealizedPnL = currentPosition.UnrealizedProfit;
            }

            recommendation.Action = DetermineAction(analysis, recommendation.HasOpenPosition);
            recommendation.Confidence = analysis.Confidence;
            recommendation.RiskLevel = DetermineRiskLevel(analysis);
            recommendation.SuggestedLeverage = SuggestLeverage(analysis, recommendation.RiskLevel);
            recommendation.PositionSizePercent = SuggestPositionSize(analysis, recommendation.RiskLevel);
            recommendation.Notes = GenerateRecommendationNotes(analysis, recommendation);
        }
        catch (Exception ex)
        {
            recommendation.Error = ex.Message;
        }

        return recommendation;
    }

    public async Task<decimal> CalculateStopLossAsync(string symbol, string side, decimal entryPrice)
    {
        try
        {
            var klines = await _binanceService.GetKlinesAsync(symbol, "1h", 50);
            if (klines.Count == 0)
                return side == "LONG" ? entryPrice * 0.98m : entryPrice * 1.02m;

            var atr = CalculateATR(klines, 14);
            var stopLossPercent = atr * 1.5m / entryPrice;

            return side == "LONG" 
                ? Math.Round(entryPrice * (1 - stopLossPercent), 2) 
                : Math.Round(entryPrice * (1 + stopLossPercent), 2);
        }
        catch
        {
            return side == "LONG" ? entryPrice * 0.98m : entryPrice * 1.02m;
        }
    }

    public async Task<decimal> CalculateTakeProfitAsync(string symbol, string side, decimal entryPrice, decimal riskRewardRatio = 2.0m)
    {
        try
        {
            var stopLoss = await CalculateStopLossAsync(symbol, side, entryPrice);
            var riskAmount = Math.Abs(entryPrice - stopLoss);
            var takeProfit = side == "LONG" 
                ? entryPrice + (riskAmount * riskRewardRatio) 
                : entryPrice - (riskAmount * riskRewardRatio);
            
            return Math.Round(takeProfit, 2);
        }
        catch
        {
            return side == "LONG" 
                ? entryPrice * (1 + 0.02m * riskRewardRatio) 
                : entryPrice * (1 - 0.02m * riskRewardRatio);
        }
    }

    #region Technical Analysis Methods

    private TechnicalIndicators CalculateTechnicalIndicators(List<Kline> klines)
    {
        var closes = klines.Select(k => k.Close).ToList();
        var highs = klines.Select(k => k.High).ToList();
        var lows = klines.Select(k => k.Low).ToList();

        return new TechnicalIndicators
        {
            RSI = CalculateRSI(closes, 14),
            SMA20 = CalculateSMA(closes, 20),
            SMA50 = CalculateSMA(closes, 50),
            EMA12 = CalculateEMA(closes, 12),
            EMA26 = CalculateEMA(closes, 26),
            BollingerUpper = CalculateBollingerUpper(closes, 20, 2),
            BollingerMiddle = CalculateSMA(closes, 20),
            BollingerLower = CalculateBollingerLower(closes, 20, 2),
            ATR = CalculateATR(klines, 14)
        };
    }

    private static decimal CalculateRSI(List<decimal> closes, int period)
    {
        if (closes.Count < period + 1) return 50;

        decimal gainSum = 0;
        decimal lossSum = 0;

        for (int i = closes.Count - period; i < closes.Count; i++)
        {
            var change = closes[i] - closes[i - 1];
            if (change > 0) gainSum += change;
            else lossSum += Math.Abs(change);
        }

        var avgGain = gainSum / period;
        var avgLoss = lossSum / period;

        if (avgLoss == 0) return 100;

        var rs = avgGain / avgLoss;
        return 100 - (100 / (1 + rs));
    }

    private static decimal CalculateSMA(List<decimal> values, int period)
    {
        if (values.Count < period) return values.LastOrDefault();

        return values.TakeLast(period).Average();
    }

    private static decimal CalculateEMA(List<decimal> values, int period)
    {
        if (values.Count < period) return values.LastOrDefault();

        var multiplier = 2m / (period + 1);
        var ema = values.Take(period).Average();

        for (int i = period; i < values.Count; i++)
        {
            ema = (values[i] - ema) * multiplier + ema;
        }

        return ema;
    }

    private static decimal CalculateBollingerUpper(List<decimal> values, int period, int stdDev)
    {
        var sma = CalculateSMA(values, period);
        var std = CalculateStandardDeviation(values.TakeLast(period).ToList());
        return sma + (std * stdDev);
    }

    private static decimal CalculateBollingerLower(List<decimal> values, int period, int stdDev)
    {
        var sma = CalculateSMA(values, period);
        var std = CalculateStandardDeviation(values.TakeLast(period).ToList());
        return sma - (std * stdDev);
    }

    private static decimal CalculateStandardDeviation(List<decimal> values)
    {
        if (values.Count == 0) return 0;

        var avg = values.Average();
        var sumSquares = values.Sum(v => (v - avg) * (v - avg));
        return (decimal)Math.Sqrt((double)(sumSquares / values.Count));
    }

    private static decimal CalculateATR(List<Kline> klines, int period)
    {
        if (klines.Count < period + 1) return 0;

        var trueRanges = new List<decimal>();
        for (int i = klines.Count - period; i < klines.Count; i++)
        {
            var high = klines[i].High;
            var low = klines[i].Low;
            var prevClose = klines[i - 1].Close;

            var tr = Math.Max(high - low, Math.Max(Math.Abs(high - prevClose), Math.Abs(low - prevClose)));
            trueRanges.Add(tr);
        }

        return trueRanges.Average();
    }

    private static string DetermineTrend(List<Kline> klines)
    {
        if (klines.Count < 20) return "NEUTRAL";

        var sma20 = CalculateSMA(klines.Select(k => k.Close).ToList(), 20);
        var sma50 = CalculateSMA(klines.Select(k => k.Close).ToList(), 50);
        var currentPrice = klines.Last().Close;

        if (currentPrice > sma20 && sma20 > sma50) return "BULLISH";
        if (currentPrice < sma20 && sma20 < sma50) return "BEARISH";
        return "NEUTRAL";
    }

    private static decimal CalculateVolatility(List<Kline> klines)
    {
        if (klines.Count < 2) return 0;

        var returns = new List<decimal>();
        for (int i = 1; i < klines.Count; i++)
        {
            var returnValue = (klines[i].Close - klines[i - 1].Close) / klines[i - 1].Close;
            returns.Add(returnValue);
        }

        return CalculateStandardDeviation(returns) * (decimal)Math.Sqrt(365);
    }

    private static decimal FindSupport(List<Kline> klines)
    {
        if (klines.Count < 10) return klines.Last().Low;

        return klines.TakeLast(20).Min(k => k.Low);
    }

    private static decimal FindResistance(List<Kline> klines)
    {
        if (klines.Count < 10) return klines.Last().High;

        return klines.TakeLast(20).Max(k => k.High);
    }

    private static string GenerateSignal(MarketAnalysis analysis)
    {
        var rsi = analysis.TechnicalIndicators?.RSI ?? 50;
        var trend = analysis.Trend;

        if (rsi < 30 && trend == "BULLISH") return "STRONG_BUY";
        if (rsi < 35 && trend != "BEARISH") return "BUY";
        if (rsi > 70 && trend == "BEARISH") return "STRONG_SELL";
        if (rsi > 65 && trend != "BULLISH") return "SELL";
        return "HOLD";
    }

    private static decimal CalculateConfidence(MarketAnalysis analysis)
    {
        var confidence = 50m;
        var indicators = analysis.TechnicalIndicators;

        if (indicators == null) return confidence;

        if (analysis.Signal == "STRONG_BUY" || analysis.Signal == "STRONG_SELL")
            confidence += 20;
        else if (analysis.Signal == "BUY" || analysis.Signal == "SELL")
            confidence += 10;

        if (analysis.Trend != "NEUTRAL")
            confidence += 10;

        if (indicators.RSI < 30 || indicators.RSI > 70)
            confidence += 10;

        return Math.Min(95, confidence);
    }

    private static string DetermineSignalType(TechnicalIndicators indicators, string trend)
    {
        if (indicators.RSI < 30 && trend != "BEARISH") return "BUY";
        if (indicators.RSI > 70 && trend != "BULLISH") return "SELL";
        if (indicators.EMA12 > indicators.EMA26 && trend == "BULLISH") return "BUY";
        if (indicators.EMA12 < indicators.EMA26 && trend == "BEARISH") return "SELL";
        return "HOLD";
    }

    private static decimal CalculateSignalStrength(TechnicalIndicators indicators, string trend)
    {
        var strength = 50m;

        if (indicators.RSI < 25 || indicators.RSI > 75)
            strength += 25;
        else if (indicators.RSI < 30 || indicators.RSI > 70)
            strength += 15;

        if (trend == "BULLISH" && indicators.EMA12 > indicators.EMA26)
            strength += 15;
        else if (trend == "BEARISH" && indicators.EMA12 < indicators.EMA26)
            strength += 15;

        return Math.Min(100, strength);
    }

    private static string GenerateSignalReason(TechnicalIndicators indicators, TradingSignal signal)
    {
        var reasons = new List<string>();

        if (signal.SignalType == "BUY")
        {
            if (indicators.RSI < 30) reasons.Add("RSI oversold");
            if (signal.Trend == "BULLISH") reasons.Add("Uptrend confirmed");
            if (indicators.EMA12 > indicators.EMA26) reasons.Add("Bullish EMA crossover");
            if (signal.CurrentPrice < indicators.BollingerLower) reasons.Add("Price below lower Bollinger");
        }
        else if (signal.SignalType == "SELL")
        {
            if (indicators.RSI > 70) reasons.Add("RSI overbought");
            if (signal.Trend == "BEARISH") reasons.Add("Downtrend confirmed");
            if (indicators.EMA12 < indicators.EMA26) reasons.Add("Bearish EMA crossover");
            if (signal.CurrentPrice > indicators.BollingerUpper) reasons.Add("Price above upper Bollinger");
        }
        else
        {
            reasons.Add("No clear signal - waiting for confirmation");
        }

        return string.Join("; ", reasons);
    }

    private static string DetermineAction(MarketAnalysis analysis, bool hasOpenPosition)
    {
        return (analysis.Signal, hasOpenPosition) switch
        {
            ("STRONG_BUY", false) => "OPEN_LONG",
            ("BUY", false) => "CONSIDER_LONG",
            ("STRONG_SELL", false) => "OPEN_SHORT",
            ("SELL", false) => "CONSIDER_SHORT",
            ("STRONG_BUY", true) => "HOLD_LONG",
            ("STRONG_SELL", true) => "HOLD_SHORT",
            ("SELL", true) => "CONSIDER_CLOSE_LONG",
            ("BUY", true) => "CONSIDER_CLOSE_SHORT",
            _ => "WAIT"
        };
    }

    private static string DetermineRiskLevel(MarketAnalysis analysis)
    {
        var volatility = analysis.Volatility;
        var confidence = analysis.Confidence;

        if (volatility > 0.8m || confidence < 60) return "HIGH";
        if (volatility > 0.5m || confidence < 75) return "MEDIUM";
        return "LOW";
    }

    private static int SuggestLeverage(MarketAnalysis analysis, string riskLevel)
    {
        return riskLevel switch
        {
            "LOW" => 10,
            "MEDIUM" => 5,
            "HIGH" => 2,
            _ => 3
        };
    }

    private static decimal SuggestPositionSize(MarketAnalysis analysis, string riskLevel)
    {
        return riskLevel switch
        {
            "LOW" => 10m,
            "MEDIUM" => 5m,
            "HIGH" => 2m,
            _ => 3m
        };
    }

    private static string GenerateRecommendationNotes(MarketAnalysis analysis, TradingRecommendation recommendation)
    {
        var notes = new List<string>
        {
            $"Analysis confidence: {analysis.Confidence}%",
            $"Trend: {analysis.Trend}",
            $"Risk level: {recommendation.RiskLevel}"
        };

        if (recommendation.HasOpenPosition)
        {
            notes.Add($"Current position: {recommendation.PositionSide} {recommendation.PositionSize}");
        }

        return string.Join(". ", notes);
    }

    #endregion
}

#region Data Models

public class MarketAnalysis
{
    public string Symbol { get; set; } = string.Empty;
    public long Timestamp { get; set; }
    public TechnicalIndicators? TechnicalIndicators { get; set; }
    public string Trend { get; set; } = "NEUTRAL";
    public decimal Volatility { get; set; }
    public decimal Support { get; set; }
    public decimal Resistance { get; set; }
    public string Signal { get; set; } = "HOLD";
    public decimal Confidence { get; set; }
    public string? Error { get; set; }
}

public class TechnicalIndicators
{
    public decimal RSI { get; set; }
    public decimal MACD { get; set; }
    public decimal MACDSignal { get; set; }
    public decimal MACDHistogram { get; set; }
    public decimal SMA20 { get; set; }
    public decimal SMA50 { get; set; }
    public decimal EMA12 { get; set; }
    public decimal EMA26 { get; set; }
    public decimal BollingerUpper { get; set; }
    public decimal BollingerMiddle { get; set; }
    public decimal BollingerLower { get; set; }
    public decimal ATR { get; set; }
}

public class TradingSignal
{
    public string Symbol { get; set; } = string.Empty;
    public string Timeframe { get; set; } = "1h";
    public long Timestamp { get; set; }
    public decimal CurrentPrice { get; set; }
    public decimal MarkPrice { get; set; }
    public string SignalType { get; set; } = "HOLD";
    public decimal Strength { get; set; }
    public string Trend { get; set; } = "NEUTRAL";
    public decimal RSI { get; set; }
    public decimal MACD { get; set; }
    public decimal MACDSignal { get; set; }
    public decimal MACDHistogram { get; set; }
    public decimal SMA20 { get; set; }
    public decimal SMA50 { get; set; }
    public decimal EMA12 { get; set; }
    public decimal EMA26 { get; set; }
    public decimal BollingerUpper { get; set; }
    public decimal BollingerMiddle { get; set; }
    public decimal BollingerLower { get; set; }
    public decimal ATR { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal StopLoss { get; set; }
    public decimal TakeProfit1 { get; set; }
    public decimal TakeProfit2 { get; set; }
    public decimal TakeProfit3 { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Error { get; set; }
}

public class TradingRecommendation
{
    public string Symbol { get; set; } = string.Empty;
    public long Timestamp { get; set; }
    public decimal CurrentPrice { get; set; }
    public string Action { get; set; } = "WAIT";
    public bool HasOpenPosition { get; set; }
    public string PositionSide { get; set; } = string.Empty;
    public decimal PositionSize { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal UnrealizedPnL { get; set; }
    public decimal Confidence { get; set; }
    public string RiskLevel { get; set; } = "MEDIUM";
    public int SuggestedLeverage { get; set; } = 5;
    public decimal PositionSizePercent { get; set; } = 5;
    public string Notes { get; set; } = string.Empty;
    public string? Error { get; set; }
}

#endregion
