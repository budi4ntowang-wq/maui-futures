namespace MauiFutures.Services;

public interface IHttpService
{
    Task<HttpResponse> GetAsync(string url, Dictionary<string, string>? headers = null);
    Task<HttpResponse> PostAsync(string url, string body, Dictionary<string, string>? headers = null);
    Task<HttpResponse> SendAsync(HttpRequestMessage request);
    Task<HttpResponse> GetWithSignatureAsync(string url, string apiKey, string secretKey, Dictionary<string, string>? parameters = null);
    Task<HttpResponse> PostWithSignatureAsync(string url, string apiKey, string secretKey, Dictionary<string, string>? parameters = null, string? body = null);
    Task<HttpResponse> DeleteWithSignatureAsync(string url, string apiKey, string secretKey, Dictionary<string, string>? parameters = null);
}
