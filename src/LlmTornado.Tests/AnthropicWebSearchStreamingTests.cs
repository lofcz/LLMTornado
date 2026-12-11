using System.Text;
using LlmTornado.Chat;
using LlmTornado.Chat.Models;
using LlmTornado.Code.Vendor;

namespace LlmTornado.Tests;

[TestFixture]
public class AnthropicWebSearchStreamingTests
{
    [TestCase("""[{"type":"web_search_result","title":"Example","url":"https://example.org","encrypted_content":"fixture"}]""")]
    [TestCase("[]")]
    [TestCase("""{"type":"web_search_tool_result_error","error_code":"unavailable"}""")]
    public async Task InboundStream_WebSearchResult_DoesNotSuppressFollowingText(string resultContent)
    {
        const string template = """
            event: message_start
            data: {"type":"message_start","message":{"id":"msg_search","type":"message","role":"assistant","model":"claude-sonnet-4-6","content":[],"usage":{"input_tokens":1,"output_tokens":0}}}

            event: content_block_start
            data: {"type":"content_block_start","index":0,"content_block":{"type":"server_tool_use","id":"srvtoolu_search","name":"web_search","input":{"query":"example"}}}

            event: content_block_stop
            data: {"type":"content_block_stop","index":0}

            event: content_block_start
            data: {"type":"content_block_start","index":1,"content_block":{"type":"web_search_tool_result","tool_use_id":"srvtoolu_search","content": SEARCH_CONTENT } }

            event: content_block_stop
            data: {"type":"content_block_stop","index":1}

            event: content_block_start
            data: {"type":"content_block_start","index":2,"content_block":{"type":"text","text":""}}

            event: content_block_delta
            data: {"type":"content_block_delta","index":2,"delta":{"type":"text_delta","text":"Text after search."}}

            event: content_block_stop
            data: {"type":"content_block_stop","index":2}

            event: message_delta
            data: {"type":"message_delta","delta":{"stop_reason":"end_turn"},"usage":{"output_tokens":6}}

            event: message_stop
            data: {"type":"message_stop"}

            """;
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(template.Replace("SEARCH_CONTENT", resultContent, StringComparison.Ordinal)));
        using StreamReader reader = new(stream);
        List<string> content = [];
        await foreach (ChatResult? chunk in new AnthropicEndpointProvider().InboundStream(
                           reader, new ChatRequest { Model = ChatModel.Anthropic.Claude46.Sonnet }, null))
        {
            content.AddRange((chunk?.Choices ?? []).Select(choice => choice.Delta?.Content).OfType<string>());
        }

        Assert.That(content, Does.Contain("Text after search."));
    }
}
