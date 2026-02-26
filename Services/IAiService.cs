namespace MauiFutures;

public interface IAiService
{
    Task<AiAnalysis> GetAnalysisAsync(string marketData);
    Task<AiPrediction> GetPredictionAsync(List<KlineData> historicalData);
    Task<string> AskQuestionAsync(string question, string context);
}

public class AiAnalysis
{
    public string Trend { get; set; } = string.Empty;
    public string Sentiment { get; set; } = string.Empty;
    public decimal Confidence { get; set; }
    public List<string> KeyFactors { get; set; } = new();
    public string Summary { get; set; } = string.Empty;
    public long Timestamp { get; set; }
}

public class AiPrediction
{
    public string Direction { get; set; } = string.Empty;
    public decimal TargetPrice { get; set; }
    public decimal Confidence { get; set; }
    public List<string> IndicatorsUsed { get; set; } = new();
    public string Reasoning { get; set; } = string.Empty;
    public long Timestamp { get; set; }
}
