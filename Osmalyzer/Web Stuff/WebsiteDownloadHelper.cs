using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace Osmalyzer;

public static class WebsiteDownloadHelper
{
    public static bool BrowsingEnabled { get; set; }
    
    
    private static HttpClient? _httpClientInstance;

    
    [MustUseReturnValue]
    public static string Read(string url, bool canUseCache)
    {
        if (!BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");
        
        if (canUseCache)
            if (WebsiteCache.IsCached(url))
                return WebsiteCache.GetCached(url);
            
        HttpClient client = GetHttpClientInstance();
        Uri uri = new Uri(url, UriKind.Absolute);
        using HttpResponseMessage response = client.GetAsync(uri).Result;
        using HttpContent content = response.Content;
        string result = content.ReadAsStringAsync().Result;

        if (canUseCache)
            WebsiteCache.Cache(url, result);

        return result;
    }

    public static void Download(string url, string fileName, Dictionary<string, string>? headers = null)
    {
        if (!BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        HttpClient client = GetHttpClientInstance();

        HttpResponseMessage response = client.SendAsync(CreateGetRequest(url), HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        // Follow one redirect, i.e. Geobarik https://blog.geofabrik.de/index.php/2025/07/24/download-geofabrik-de-to-use-http-redirects-for-latest-files/
        if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
        {
            string redirectUrl = response.Headers.Location?.IsAbsoluteUri == true
                ? response.Headers.Location.ToString()
                : new Uri(new Uri(url), response.Headers.Location!).ToString();
            response.Dispose();
            response = client.SendAsync(CreateGetRequest(redirectUrl), HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        }
        response.EnsureSuccessStatusCode();
        using Stream stream = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
        using FileStream fileStream = new FileStream(fileName, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.CopyTo(fileStream);


        // Headers go on each request, as the client is shared by every download
        HttpRequestMessage CreateGetRequest(string requestUrl)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, requestUrl);

            if (headers != null)
                foreach ((string key, string value) in headers)
                    request.Headers.Add(key, value);

            return request;
        }
    }

    public static void DownloadPostJson(string url, (string, string)[] postFields, string fileName)
    {
        if (!BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        HttpClient client = GetHttpClientInstance();

        FormUrlEncodedContent content = new FormUrlEncodedContent(postFields.Select(f => new KeyValuePair<string, string>(f.Item1, f.Item2)));

        Uri uri = new Uri(url, UriKind.Absolute);
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = content };
        request.Headers.Add("Accept", "application/json"); // todo: dehardcode
        HttpResponseMessage response = client.SendAsync(request).Result;

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException();

        string result = response.Content.ReadAsStringAsync().Result;
        
        File.WriteAllText(fileName, result);
    }

    /// <summary>
    /// Download JSON response of a POST request for the given raw JSON body
    /// </summary>
    public static void DownloadJsonPostJson(string url, string jsonBody, string fileName)
    {
        if (!BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        HttpClient client = GetHttpClientInstance();
        
        StringContent content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        Uri uri = new Uri(url, UriKind.Absolute);
        HttpResponseMessage response = client.PostAsync(uri, content).Result;

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"HTTP request failed with status code {response.StatusCode}");

        string result = response.Content.ReadAsStringAsync().Result;
        
        File.WriteAllText(fileName, result);
    }

    /// <summary>
    /// Download JSON response of a POST request for the given post fields
    /// </summary>
    public static void DownloadPostAsJson(string url, (string, string)[] postFields, string fileName)
    {
        if (!BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        HttpClient client = GetHttpClientInstance();

        FormUrlEncodedContent content = new FormUrlEncodedContent(postFields.Select(f => new KeyValuePair<string, string>(f.Item1, f.Item2)));

        Uri uri = new Uri(url, UriKind.Absolute);
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(content) };
        request.Headers.Add("Accept", "application/json"); // todo: dehardcode
        HttpResponseMessage response = client.SendAsync(request).Result;

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException();

        string result = response.Content.ReadAsStringAsync().Result;
        
        File.WriteAllText(fileName, result);
    }

    public static DateTime? ReadHeaderDate(string url)
    {
        if (!BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        HttpClient client = GetHttpClientInstance();
        Uri uri = new Uri(url, UriKind.Absolute);
        using HttpResponseMessage response = client.SendAsync(new HttpRequestMessage(HttpMethod.Head, uri)).Result;

        if (response.StatusCode != HttpStatusCode.OK)
            throw new HttpRequestException($"HTTP request failed with status code {response.StatusCode}");
        
        DateTimeOffset? lastModifedOffset = response.Content.Headers.LastModified;

        if (lastModifedOffset == null)
            return null;
            
        return lastModifedOffset.Value.UtcDateTime;
    }

    public static string? GetRedirectUrl(string url)
    {
        if (!BrowsingEnabled)
            throw new Exception("Web browsing should only be performed in Download()");

        HttpClient client = GetHttpClientInstance();
        Uri uri = new Uri(url, UriKind.Absolute);
        using HttpResponseMessage response = client.SendAsync(new HttpRequestMessage(HttpMethod.Head, uri)).Result;
        return response.Headers.Location?.AbsolutePath ?? null;
    }
    
    
    [MustUseReturnValue]
    private static HttpClient GetHttpClientInstance()
    {
        if (_httpClientInstance != null)
            return _httpClientInstance;
        
        HttpClientHandler handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All // some servers (citro.lv) gzip their response even when not asked to, which would get saved compressed
        };
        
        _httpClientInstance = new HttpClient(handler);

        _httpClientInstance.DefaultRequestHeaders.Clear();

        _httpClientInstance.DefaultRequestHeaders.Add("User-Agent", "Osmalyzer/1.0 (+https://github.com/OSMLatvija/Osmalyzer)");

        return _httpClientInstance;
    }
}