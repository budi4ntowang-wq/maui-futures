using System.Text.Json;

namespace MauiFutures;

public class AiService : IAiService
{
    private readonly IHttpService _httpService;
    private const string DefaultApiUrl = "https://api.openai.com/v1/chat/completions";

    public AiService(IHttpService httpService)
    {
        _httpService = httpService;
    }

    public async Task<AiAnalysis> GetAnalysisAsync(string marketData)
    {
        // Simulated AI analysis - in production, this would call an actual AI API
        await Task.Delay(500); // Simulate API call
        
        var random = new Random();
        var sentiments = new[] { "Bullish", "Bearish", "Neutral" };
        var trends = new[] { "Uptrend", "Downtrend", "Sideways" };
        
        return new AiAnalysis
        {
            Trend = trends[random.Next(trends.Length)],
            Sentiment = sentiments[random.Next(sentiments.Length)],
            Confidence = random.Next(60, 95),
            KeyFactors = new List<string>
            {
                "Volume analysis shows increased activity",
                "Price action indicates momentum shift",
                "Support/Resistance levels tested"
            },
            Summary = $"Market analysis based on current data: {marketData.Substring(0, Math.Min(50, marketData.Length))}...",
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
    }

    public async Task<AiPrediction> GetPredictionAsync(List<KlineData> historicalData)
    {
        await Task.Delay(500); // Simulate API call
        
        var random = new Random();
        var directions = new[] { "Long", "Short", "Neutral" };
        
        if (historicalData.Count == 0)
        {
            return new AiPrediction
            {
                Direction = "Neutral",
                TargetPrice = 0,
                Confidence = 0,
                IndicatorsUsed = new List<string>(),
                Reasoning = "Insufficient data for prediction",
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }
        
        var lastPrice = historicalData.Last().Close;
        var targetPrice = lastPrice * (1 + (random.Next(-10, 11) / 100m));
        
        return new AiPrediction
        {
            Direction = directions[random.Next(directions.Length)],
            TargetPrice = targetPrice,
            Confidence = random.Next(50, 90),
            IndicatorsUsed = new List<string>
            {
                "RSI",
                "MACD",
                "Bollinger Bands",
                "Moving Average"
            },
            Reasoning = "Analysis based on technical indicators and historical price action",
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
    }

    public async Task<string> AskQuestionAsync(string question, string context)
    {
        // In production, this would call OpenAI or similar API
        // Example implementation for OpenAI API:
        /*
        var apiKey = "your-api-key"; // Should be from secure storage
        var requestBody = new
        {
            model = "gpt-4",
            messages = new[]
            {
                new { role = "system", content = "You are a crypto trading assistant." },
                new { role = "user", content = $"Context: {context}\n\nQuestion: {question}" }
            }
        };

        var headers = new Dictionary<string, string>
        {
            { "Authorization", $"Bearer {apiKey}" }
        };

        var response = await _httpService.PostAsync(
            DefaultApiUrl,
            JsonSerializer.Serialize(requestBody),
            headers
        );

        using var document = JsonDocument.Parse(response);
        return document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "No response";
        */

        await Task.Delay(300);
        return $"AI Response to: '{question}'\n\nBased on the provided context, I can help you analyze market conditions. Please ensure you have proper API configuration for real AI responses.";
    }

    public async Task<string> CallOpenAiApiAsync(string apiKey, string prompt, string model = "gpt-4")
    {
        var requestBody = new
        {
            model = model,
            messages = new[]
            {
                new { role = "user", content = prompt }
            },
            temperature = 0.7,
            max_tokens = 500
        };

        var headers = new Dictionary<string, string>
        {
            { "Authorization", $"Bearer {apiKey}" },
            { "Content-Type", "application/json" }
        };

        var response = await _httpService.PostAsync(
            DefaultApiUrl,
            JsonSerializer.Serialize(requestBody),
            headers
        );

        using var document = JsonDocument.Parse(response);
        return document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "No response";
    }
}
