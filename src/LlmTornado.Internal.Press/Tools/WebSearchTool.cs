using LlmTornado.Internal.Press.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace LlmTornado.Internal.Press.Tools;

public class WebSearchTool
{
    private readonly string _apiKey;
    private readonly AppConfiguration _config;
    private readonly TavilySearchTool? _tavily;
    private readonly HttpClient _httpClient;

    public string Provider { get; }

    public WebSearchTool(AppConfiguration config, HttpMessageHandler? handler = null, Func<string, string?>? getenv = null)
    {
        _config = config;
        var selected = Resolve(config, getenv ?? Environment.GetEnvironmentVariable);
        Provider = selected.Provider;
        _apiKey = selected.Key;

        _httpClient = handler == null
            ? new HttpClient { Timeout = TimeSpan.FromSeconds(30) }
            : new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };

        if (Provider == "tavily")
        {
            _tavily = new TavilySearchTool(config.ApiKeys.Tavily, config.Tavily);
        }
    }

    public static (string Provider, string Key) Resolve(AppConfiguration config, Func<string, string?> getenv)
    {
        string requested = (config.SearchProvider ?? string.Empty).Trim().ToLowerInvariant();
        if (requested.Length == 0 || requested == "auto")
        {
            requested = (getenv("WEB_SEARCH_PROVIDER") ?? string.Empty).Trim().ToLowerInvariant();
        }

        string configuredKeenable = (config.ApiKeys.Keenable ?? string.Empty).Trim();
        string envKeenable = (getenv("KEENABLE_API_KEY") ?? string.Empty).Trim();
        string keenable = configuredKeenable.Length > 0 ? configuredKeenable : envKeenable;

        if (requested == "tavily")
        {
            return ("tavily", config.ApiKeys.Tavily);
        }
        if (requested == "keenable")
        {
            return ("keenable", keenable);
        }
        if (requested.Length > 0 && requested != "auto")
        {
            throw new InvalidOperationException($"Unknown web search provider '{requested}'. Use 'keenable', 'tavily', or 'auto'.");
        }

        if (configuredKeenable.Length > 0)
        {
            return ("keenable", configuredKeenable);
        }
        // A Keenable environment key is used before Tavily; set searchProvider to
        // keep Tavily when KEENABLE_API_KEY is present for other applications.
        if (envKeenable.Length > 0)
        {
            return ("keenable", envKeenable);
        }
        return ("tavily", config.ApiKeys.Tavily);
    }

    [Description("Searches the web for current information")]
    public async Task<string> SearchAsync(
        [Description("The search query")] string query,
        [Description("Maximum number of results")] int? maxResults = null)
    {
        if (_tavily != null)
        {
            return await _tavily.SearchAsync(query, maxResults);
        }

        try
        {
            TavilyConfiguration filters = _config.Tavily;
            int count = Math.Clamp(maxResults ?? filters.MaxResults, 1, 50);
            List<string> included = filters.IncludeDomains ?? [];
            List<string> excluded = filters.ExcludeDomains ?? [];

            string searchQuery = query;
            if (included.Count > 0)
            {
                searchQuery += " " + string.Join(" ", included.Select(d => "site:" + d));
            }

            Dictionary<string, object> body = new()
            {
                ["query"] = searchQuery,
                ["mode"] = "realtime",
                ["max_results"] = count,
                ["snippet_max_length"] = Math.Clamp(6000 / count, 180, 10000),
                ["disable_cards"] = true
            };
            if (excluded.Count > 0)
            {
                body["exclude_domains"] = excluded;
            }

            using HttpRequestMessage request = new(HttpMethod.Post, "https://api.keenable.ai/v1/search");
            request.Headers.Add("X-API-Key", _apiKey);
            request.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");

            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();
            string json = await response.Content.ReadAsStringAsync();

            JObject parsed;
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
            {
                parsed = JObject.Load(reader);
            }
            if (parsed["results"] is not JArray results)
            {
                return "Error: Keenable response did not contain a results array";
            }

            StringBuilder sb = new();
            int index = 0;
            foreach (JToken result in results)
            {
                string title = Text(result, "title");
                string url = Text(result, "url");
                string snippet = Text(result, "snippet");

                if (included.Count > 0 && !included.Any(d => MatchesDomain(url, d))) continue;
                if (excluded.Any(d => MatchesDomain(url, d))) continue;

                if (index == 0)
                {
                    sb.AppendLine("**Search Results:**");
                    sb.AppendLine();
                }
                sb.AppendLine($"{++index}. **{title}**");
                sb.AppendLine($"   URL: {url}");
                if (!string.IsNullOrEmpty(snippet))
                {
                    sb.AppendLine($"   Content: {snippet}");
                }
                string published = Text(result, "published_at");
                if (DateTime.TryParse(published, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime date))
                {
                    sb.AppendLine($"   Published: {date:yyyy-MM-dd}");
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"Error performing Keenable search: {ex.Message}";
        }
    }

    private static string Text(JToken result, string name)
    {
        JToken? value = result is JObject obj ? obj[name] : null;
        return value?.Type == JTokenType.String ? value.Value<string>() ?? string.Empty : string.Empty;
    }

    private static bool MatchesDomain(string url, string domain)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return false;
        domain = domain.Trim().TrimStart('.');
        int slash = domain.IndexOf('/');
        string hostFilter = slash >= 0 ? domain[..slash] : domain;
        bool hostMatches = uri.Host.Equals(hostFilter, StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith("." + hostFilter, StringComparison.OrdinalIgnoreCase);
        if (!hostMatches) return false;
        return slash < 0 || uri.AbsolutePath.StartsWith(domain[slash..], StringComparison.Ordinal);
    }
}
