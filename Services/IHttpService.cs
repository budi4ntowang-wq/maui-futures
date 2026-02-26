namespace MauiFutures;

public interface IHttpService
{
    Task<string> GetAsync(string url, Dictionary<string, string>? headers = null);
    Task<string> PostAsync(string url, string jsonContent, Dictionary<string, string>? headers = null);
    Task<byte[]> GetByteArrayAsync(string url);
}
