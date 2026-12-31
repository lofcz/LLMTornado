using LlmTornado.Internal.Press.Configuration;
using LlmTornado.Internal.Press.Tools;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LlmTornado.Tests;

[TestFixture]
[NonParallelizable]
public class PressWebSearchTests
{
    private sealed class Handler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;
        public string Url = "";
        public string Key = "";
        public string Body = "";
        public int Calls;

        public Handler(string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            _body = body;
            _status = status;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Url = request.RequestUri!.ToString();
            Key = request.Headers.TryGetValues("X-API-Key", out var values) ? string.Join(",", values) : "";
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            Assert.That(cancellationToken.CanBeCanceled, Is.True);
            return new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            };
        }
    }

    private static AppConfiguration Config(string keenable, string tavily, string? provider = null)
    {
        return new AppConfiguration
        {
            Objective = "Test",
            SearchProvider = provider,
            ApiKeys = new ApiKeysConfiguration { Keenable = keenable, Tavily = tavily }
        };
    }

    private static Func<string, string?> Env(Dictionary<string, string> values)
    {
        return name => values.TryGetValue(name, out string? value) ? value : null;
    }

    [TestCase("kc", "tc", null, "", "", "keenable", "kc")]
    [TestCase("", "tc", null, "ke", "", "keenable", "ke")]
    [TestCase("kc", "tc", null, "ke", "", "keenable", "kc")]
    [TestCase("", "tc", null, "", "", "tavily", "tc")]
    [TestCase("kc", "tc", "tavily", "", "", "tavily", "tc")]
    [TestCase("", "tc", null, "ke", "tavily", "tavily", "tc")]
    [TestCase("", "tc", "auto", "ke", "tavily", "tavily", "tc")]
    [TestCase("kc", "tc", "keenable", "", "tavily", "keenable", "kc")]
    [TestCase("", "tc", "keenable", "", "", "keenable", "")]
    public void SelectsProvider(string keenable, string tavily, string? provider, string envKeenable, string envProvider, string expected, string expectedKey)
    {
        var selected = WebSearchTool.Resolve(Config(keenable, tavily, provider),
            Env(new() { ["KEENABLE_API_KEY"] = envKeenable, ["WEB_SEARCH_PROVIDER"] = envProvider }));
        Assert.That(selected.Provider, Is.EqualTo(expected));
        Assert.That(selected.Key, Is.EqualTo(expectedKey));
    }

    [Test]
    public async Task KeenableRequestAndResultsPreserveSources()
    {
        var config = Config("kc", "tc");
        config.Tavily.IncludeDomains = ["example.com"];
        config.Tavily.ExcludeDomains = ["blocked.example.com"];
        var handler = new Handler("""
            {"results":[
              {"title":"First title","url":"https://example.com/one","snippet":"First snippet","published_at":"2026-12-01T00:00:00Z"},
              {"title":"Second title","url":"https://docs.example.com/two","snippet":"Second snippet"},
              {"title":"Filtered","url":"https://blocked.example.com/three","snippet":"No"}
            ]}
            """);
        var tool = new WebSearchTool(config, handler, Env(new()));
        string output = await tool.SearchAsync("dotnet news", 5);

        Assert.That(handler.Url, Is.EqualTo("https://api.keenable.ai/v1/search"));
        Assert.That(handler.Key, Is.EqualTo("kc"));
        JObject body = JObject.Parse(handler.Body);
        Assert.That((string?)body["query"], Is.EqualTo("dotnet news site:example.com"));
        Assert.That((string?)body["mode"], Is.EqualTo("realtime"));
        Assert.That((int?)body["max_results"], Is.EqualTo(5));
        Assert.That((int?)body["snippet_max_length"], Is.EqualTo(1200));
        Assert.That((bool?)body["disable_cards"], Is.True);
        Assert.That((string?)body["exclude_domains"]![0], Is.EqualTo("blocked.example.com"));

        foreach (string text in new[] { "First title", "https://example.com/one", "First snippet", "Second title", "https://docs.example.com/two", "2026-12-01" })
        {
            Assert.That(output, Does.Contain(text));
        }
        Assert.That(output, Does.Not.Contain("blocked.example.com"));
    }

    [TestCase(200, "{}", "did not contain a results array")]
    [TestCase(200, "{\"results\":null}", "did not contain a results array")]
    [TestCase(429, "{}", "Error performing Keenable search")]
    public async Task KeenableErrorsAreReported(int status, string body, string expected)
    {
        var handler = new Handler(body, (HttpStatusCode)status);
        var tool = new WebSearchTool(Config("kc", ""), handler, Env(new()));
        string output = await tool.SearchAsync("query");
        Assert.That(output, Does.Contain(expected));
        Assert.That(handler.Calls, Is.EqualTo(1));
    }

    [TestCase("kc", "", null, true)]
    [TestCase("", "tc", null, true)]
    [TestCase("", "", null, false)]
    [TestCase("", "tc", "keenable", false)]
    [TestCase("kc", "", "tavily", false)]
    [TestCase("kc", "tc", "unknown", false)]
    public void ValidatesSelectedProvider(string keenable, string tavily, string? provider, bool valid)
    {
        string? oldKey = Environment.GetEnvironmentVariable("KEENABLE_API_KEY");
        string? oldProvider = Environment.GetEnvironmentVariable("WEB_SEARCH_PROVIDER");
        try
        {
            Environment.SetEnvironmentVariable("KEENABLE_API_KEY", null);
            Environment.SetEnvironmentVariable("WEB_SEARCH_PROVIDER", null);
            var config = Config(keenable, tavily, provider);
            config.Output.Directory = "./output";
            if (valid)
            {
                Assert.DoesNotThrow(() => config.Validate());
            }
            else
            {
                Assert.Throws<InvalidOperationException>(() => config.Validate());
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("KEENABLE_API_KEY", oldKey);
            Environment.SetEnvironmentVariable("WEB_SEARCH_PROVIDER", oldProvider);
        }
    }
}
