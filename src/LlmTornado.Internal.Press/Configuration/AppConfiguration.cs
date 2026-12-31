using Newtonsoft.Json;
using System;
using System.IO;

namespace LlmTornado.Internal.Press.Configuration;

public class AppConfiguration
{
    public string Objective { get; set; } = string.Empty;
    [JsonProperty("searchProvider")]
    public string? SearchProvider { get; set; }

    public ApiKeysConfiguration ApiKeys { get; set; } = new();
    public ModelsConfiguration Models { get; set; } = new();
    public OutputConfiguration Output { get; set; } = new();
    public ImageGenerationConfiguration ImageGeneration { get; set; } = new();
    public ReviewLoopConfiguration ReviewLoop { get; set; } = new();
    public ArticleGenerationConfiguration ArticleGeneration { get; set; } = new();
    public TrendAnalysisConfiguration TrendAnalysis { get; set; } = new();
    public TavilyConfiguration Tavily { get; set; } = new();
    public CodebaseAccessConfiguration CodebaseAccess { get; set; } = new();
    public MemeGenerationConfiguration MemeGeneration { get; set; } = new();
    public ImageUploadConfiguration ImageUpload { get; set; } = new();
    public ImageVariationConfiguration ImageVariations { get; set; } = new();
    public PublishingConfiguration Publishing { get; set; } = new();
    public DebugConfiguration Debug { get; set; } = new();

    public static AppConfiguration Load(string configPath = "appCfg.json")
    {
        if (!File.Exists(configPath))
        {
            throw new FileNotFoundException($"Configuration file not found: {configPath}");
        }

        string json = File.ReadAllText(configPath);
        AppConfiguration? config = JsonConvert.DeserializeObject<AppConfiguration>(json);

        if (config == null)
        {
            throw new InvalidOperationException("Failed to deserialize configuration");
        }

        config.Validate();
        return config;
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Objective))
        {
            throw new InvalidOperationException("Objective must be specified in configuration");
        }

        var search = LlmTornado.Internal.Press.Tools.WebSearchTool.Resolve(this, Environment.GetEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(search.Key))
        {
            throw new InvalidOperationException(search.Provider == "keenable"
                ? "Keenable API key is required when Keenable is selected"
                : "Tavily API key is required (or set a Keenable API key)");
        }

        if (string.IsNullOrWhiteSpace(Output.Directory))
        {
            throw new InvalidOperationException("Output directory must be specified");
        }
    }

    public void Save(string configPath = "appCfg.json")
    {
        string json = JsonConvert.SerializeObject(this, Formatting.Indented);
        File.WriteAllText(configPath, json);
    }
}

public class ApiKeysConfiguration
{
    [JsonProperty("openAi")]
    public string OpenAi { get; set; } = string.Empty;

    [JsonProperty("anthropic")]
    public string Anthropic { get; set; } = string.Empty;

    [JsonProperty("keenable")]
    public string Keenable { get; set; } = string.Empty;

    [JsonProperty("tavily")]
    public string Tavily { get; set; } = string.Empty;

    [JsonProperty("google")]
    public string Google { get; set; } = string.Empty;

    [JsonProperty("groq")]
    public string Groq { get; set; } = string.Empty;

    [JsonProperty("devto")]
    public string DevTo { get; set; } = string.Empty;

    [JsonProperty("linkedin")]
    public string LinkedIn { get; set; } = string.Empty;

    [JsonProperty("medium")]
    public MediumApiKeysConfiguration Medium { get; set; } = new();
}

public class ModelsConfiguration
{
    [JsonProperty("ideation")]
    public string Ideation { get; set; } = "gpt-4o-mini";

    [JsonProperty("trendAnalysis")]
    public string TrendAnalysis { get; set; } = "gpt-4o-mini";

    [JsonProperty("research")]
    public string Research { get; set; } = "gpt-4o";

    [JsonProperty("writing")]
    public string Writing { get; set; } = "gpt-4o";

    [JsonProperty("review")]
    public string Review { get; set; } = "gpt-4o";

    [JsonProperty("imagePrompt")]
    public string ImagePrompt { get; set; } = "gpt-4o-mini";

    [JsonProperty("linkedInPost")]
    public string LinkedInPost { get; set; } = "gpt-4o-mini";
}

public class OutputConfiguration
{
    [JsonProperty("directory")]
    public string Directory { get; set; } = "./output/articles";

    [JsonProperty("exportMarkdown")]
    public bool ExportMarkdown { get; set; } = true;

    [JsonProperty("exportJson")]
    public bool ExportJson { get; set; } = true;

    [JsonProperty("includeMetadata")]
    public bool IncludeMetadata { get; set; } = true;
}

public class ImageGenerationConfiguration
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonProperty("model")]
    public string Model { get; set; } = "gpt-image-2";

    [JsonProperty("imageStyleHints")]
    public int ImageStyleHints { get; set; } = 2;
}

public class ReviewLoopConfiguration
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonProperty("maxIterations")]
    public int MaxIterations { get; set; } = 3;

    [JsonProperty("qualityThresholds")]
    public QualityThresholds QualityThresholds { get; set; } = new();

    [JsonProperty("improvementCriteria")]
    public List<string> ImprovementCriteria { get; set; } = [];
}

public class QualityThresholds
{
    [JsonProperty("minWordCount")]
    public int MinWordCount { get; set; } = 800;

    [JsonProperty("minReadabilityScore")]
    public int MinReadabilityScore { get; set; } = 60;

    [JsonProperty("requireSources")]
    public bool RequireSources { get; set; } = true;

    [JsonProperty("minSeoScore")]
    public int MinSeoScore { get; set; } = 70;
}

public class ArticleGenerationConfiguration
{
    [JsonProperty("maxConcurrent")]
    public int MaxConcurrent { get; set; } = 3;

    [JsonProperty("delayBetweenArticles")]
    public int DelayBetweenArticles { get; set; } = 5000;

    [JsonProperty("retryAttempts")]
    public int RetryAttempts { get; set; } = 2;

    [JsonProperty("writingStyleHints")]
    public int WritingStyleHints { get; set; } = 3;
}

public class TrendAnalysisConfiguration
{
    [JsonProperty("maxTopics")]
    public int MaxTopics { get; set; } = 10;

    [JsonProperty("relevanceThreshold")]
    public double RelevanceThreshold { get; set; } = 0.6;

    [JsonProperty("updateFrequency")]
    public string UpdateFrequency { get; set; } = "daily";
}

public class TavilyConfiguration
{
    [JsonProperty("maxResults")]
    public int MaxResults { get; set; } = 5;

    [JsonProperty("searchDepth")]
    public string SearchDepth { get; set; } = "advanced";

    [JsonProperty("includeDomains")]
    public List<string> IncludeDomains { get; set; } = [];

    [JsonProperty("excludeDomains")]
    public List<string> ExcludeDomains { get; set; } = [];
}

public class CodebaseAccessConfiguration
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonProperty("repositoryPath")]
    public string RepositoryPath { get; set; }

    [JsonProperty("allowedTools")]
    public List<string> AllowedTools { get; set; } =
    [
        "read_file",           // Read files with automatic pagination
        "list_directory",      // Browse directory structure
        "search_code",         // Fast ripgrep search (replaces search_files)
        "find_files",          // Find files by name pattern
        "get_file_info",       // Get file metadata
        "search_in_file"       // Search within a specific file (optional, useful for large files)
    ];

    [JsonProperty("maxFilesPerSession")]
    public int MaxFilesPerSession { get; set; } = 10;
    
    [JsonProperty("maxFileLinesInContext")]
    public int MaxFileLinesInContext { get; set; } = 500;
    
    [JsonProperty("randomSampleChunkSize")]
    public int RandomSampleChunkSize { get; set; } = 20;
    
    [JsonProperty("randomSampleChunkCount")]
    public int RandomSampleChunkCount { get; set; } = 10;
}

public class MemeGenerationConfiguration
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; } = false;

    [JsonProperty("force")]
    public bool Force { get; set; } = false;

    [JsonProperty("visionModel")]
    public string VisionModel { get; set; } = "gpt-4o";

    [JsonProperty("memeGenerationModel")]
    public string MemeGenerationModel { get; set; } = "gpt-4o-mini";

    [JsonProperty("maxIterations")]
    public int MaxIterations { get; set; } = 3;

    [JsonProperty("maxMemesPerArticle")]
    public int MaxMemesPerArticle { get; set; } = 3;

    [JsonProperty("outputDirectory")]
    public string OutputDirectory { get; set; } = "./output/memes";

    [JsonProperty("minValidationScore")]
    public double MinValidationScore { get; set; } = 0.7;
}

public class ImageUploadConfiguration
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; } = false;

    [JsonProperty("provider")]
    public string Provider { get; set; } = "freeimage";

    [JsonProperty("apiKey")]
    public string ApiKey { get; set; }
}

public class ImageVariationConfiguration
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonProperty("formats")]
    public List<ImageVariationFormat> Formats { get; set; } =
    [
        new() { Name = "featured-seo", Width = 1000, Height = 420, Description = "Primary site featured image" },
        new() { Name = "og-image", Width = 1200, Height = 630, Description = "Open Graph social sharing" },
        new() { Name = "twitter-card", Width = 1200, Height = 600, Description = "Twitter card" }
    ];
}

public class ImageVariationFormat
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;

    [JsonProperty("width")]
    public int Width { get; set; }

    [JsonProperty("height")]
    public int Height { get; set; }

    [JsonProperty("description")]
    public string? Description { get; set; }
}

public class PublishingConfiguration
{
    [JsonProperty("devto")]
    public PlatformPublishConfig? DevTo { get; set; }
    
    [JsonProperty("linkedin")]
    public LinkedInPublishConfig? LinkedIn { get; set; }
    
    [JsonProperty("medium")]
    public MediumPublishConfig? Medium { get; set; }
}

public class PlatformPublishConfig
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; }
    
    [JsonProperty("autoPublish")]
    public bool AutoPublish { get; set; }
}

public class LinkedInPublishConfig
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; }
    
    [JsonProperty("autoPublish")]
    public bool AutoPublish { get; set; }
    
    [JsonProperty("authorUrn")]
    public string AuthorUrn { get; set; }
}

public class MediumApiKeysConfiguration
{
    [JsonProperty("cookieUid")]
    public string CookieUid { get; set; } = string.Empty;
    
    [JsonProperty("cookieSid")]
    public string CookieSid { get; set; } = string.Empty;
}

public class MediumPublishConfig
{
    [JsonProperty("enabled")]
    public bool Enabled { get; set; }
    
    [JsonProperty("autoPublish")]
    public bool AutoPublish { get; set; }
    
    [JsonProperty("headless")]
    public bool Headless { get; set; } = false;
    
    [JsonProperty("dailyPostLimit")]
    public int DailyPostLimit { get; set; } = 3;
}

public class DebugConfiguration
{
    [JsonProperty("logHttpRequests")]
    public bool LogHttpRequests { get; set; } = false;
}

