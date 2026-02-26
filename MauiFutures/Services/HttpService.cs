using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace MauiFutures.Services;

public class HttpService : IHttpService
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

    public HttpService()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<HttpResponse> GetAsync(string url, Dictionary<string, string>? headers = null)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            ApplyHeaders(request, headers);
            
            using var response = await _httpClient.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();
            
            return new HttpResponse
            {
                StatusCode = (int)response.StatusCode,
                IsSuccess = response.IsSuccessStatusCode,
                Content = content,
                Headers = GetResponseHeaders(response)
            };
        }
        catch (Exception ex)
        {
            return new HttpResponse
            {
                StatusCode = 0,
                IsSuccess = false,
                Content = $"{{\"error\":\"{ex.Message}\"}}",
                Headers = new Dictionary<string, string>()
            };
        }
    }

    public async Task<HttpResponse> PostAsync(string url, string body, Dictionary<string, string>? headers = null)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            ApplyHeaders(request, headers);
            
            if (!string.IsNullOrEmpty(body))
            {
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }
            
            using var response = await _httpClient.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();
            
            return new HttpResponse
            {
                StatusCode = (int)response.StatusCode,
                IsSuccess = response.IsSuccessStatusCode,
                Content = content,
                Headers = GetResponseHeaders(response)
            };
        }
        catch (Exception ex)
        {
            return new HttpResponse
            {
                StatusCode = 0,
                IsSuccess = false,
                Content = $"{{\"error\":\"{ex.Message}\"}}",
                Headers = new Dictionary<string, string>()
            };
        }
    }

    public async Task<HttpResponse> SendAsync(HttpRequestMessage request)
    {
        try
        {
            using var response = await _httpClient.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();
            
            return new HttpResponse
            {
                StatusCode = (int)response.StatusCode,
                IsSuccess = response.IsSuccessStatusCode,
                Content = content,
                Headers = GetResponseHeaders(response)
            };
        }
        catch (Exception ex)
        {
            return new HttpResponse
            {
                StatusCode = 0,
                IsSuccess = false,
                Content = $"{{\"error\":\"{ex.Message}\"}}",
                Headers = new Dictionary<string, string>()
            };
        }
    }

    public async Task<HttpResponse> GetWithSignatureAsync(string url, string apiKey, string secretKey, Dictionary<string, string>? parameters = null)
    {
        try
        {
            var queryString = BuildQueryString(parameters);
            var signature = GenerateHmacSignature(queryString, secretKey);
            var fullUrl = $"{url}?{queryString}&signature={signature}";
            
            var headers = new Dictionary<string, string>
            {
                ["X-MBX-APIKEY"] = apiKey
            };
            
            return await GetAsync(fullUrl, headers);
        }
        catch (Exception ex)
        {
            return new HttpResponse
            {
                StatusCode = 0,
                IsSuccess = false,
                Content = $"{{\"error\":\"{ex.Message}\"}}",
                Headers = new Dictionary<string, string>()
            };
        }
    }

    public async Task<HttpResponse> PostWithSignatureAsync(string url, string apiKey, string secretKey, Dictionary<string, string>? parameters = null, string? body = null)
    {
        try
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            var allParams = parameters ?? new Dictionary<string, string>();
            allParams["timestamp"] = timestamp;
            
            var queryString = BuildQueryString(allParams);
            var signature = GenerateHmacSignature(queryString, secretKey);
            var fullUrl = $"{url}?{queryString}&signature={signature}";
            
            var headers = new Dictionary<string, string>
            {
                ["X-MBX-APIKEY"] = apiKey,
                ["Content-Type"] = "application/x-www-form-urlencoded"
            };
            
            return await PostAsync(fullUrl, body ?? string.Empty, headers);
        }
        catch (Exception ex)
        {
            return new HttpResponse
            {
                StatusCode = 0,
                IsSuccess = false,
                Content = $"{{\"error\":\"{ex.Message}\"}}",
                Headers = new Dictionary<string, string>()
            };
        }
    }

    public async Task<HttpResponse> DeleteWithSignatureAsync(string url, string apiKey, string secretKey, Dictionary<string, string>? parameters = null)
    {
        try
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            var allParams = parameters ?? new Dictionary<string, string>();
            allParams["timestamp"] = timestamp;
            
            var queryString = BuildQueryStringWithoutTimestamp(allParams);
            var signature = GenerateHmacSignature(queryString, secretKey);
            var fullUrl = $"{url}?{queryString}&signature={signature}";
            
            using var request = new HttpRequestMessage(HttpMethod.Delete, fullUrl);
            request.Headers.TryAddWithoutValidation("X-MBX-APIKEY", apiKey);
            
            return await SendAsync(request);
        }
        catch (Exception ex)
        {
            return new HttpResponse
            {
                StatusCode = 0,
                IsSuccess = false,
                Content = $"{{\"error\":\"{ex.Message}\"}}",
                Headers = new Dictionary<string, string>()
            };
        }
    }

    private static void ApplyHeaders(HttpRequestMessage request, Dictionary<string, string>? headers)
    {
        if (headers == null) return;
        
        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
    }

    private static Dictionary<string, string> GetResponseHeaders(HttpResponseMessage response)
    {
        return response.Headers
            .Concat(response.Content.Headers)
            .ToDictionary(h => h.Key, h => string.Join(",", h.Value));
    }

    private static string BuildQueryString(Dictionary<string, string>? parameters)
    {
        if (parameters == null || parameters.Count == 0)
            return string.Empty;
            
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        var allParams = new Dictionary<string, string>(parameters)
        {
            ["timestamp"] = timestamp
        };
        
        return string.Join("&", allParams
            .Where(p => !string.IsNullOrEmpty(p.Value))
            .Select(p => $"{WebUtility.UrlEncode(p.Key)}={WebUtility.UrlEncode(p.Value)}"));
    }

    private static string BuildQueryStringWithoutTimestamp(Dictionary<string, string>? parameters)
    {
        if (parameters == null || parameters.Count == 0)
            return $"timestamp={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        
        var allParams = new Dictionary<string, string>(parameters)
        {
            ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString()
        };
        
        return string.Join("&", allParams
            .Where(p => !string.IsNullOrEmpty(p.Value))
            .Select(p => $"{WebUtility.UrlEncode(p.Key)}={WebUtility.UrlEncode(p.Value)}"));
    }

    private static string GenerateHmacSignature(string data, string secretKey)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

public class HttpResponse
{
    public int StatusCode { get; set; }
    public bool IsSuccess { get; set; }
    public string Content { get; set; } = string.Empty;
    public Dictionary<string, string> Headers { get; set; } = new();
}
