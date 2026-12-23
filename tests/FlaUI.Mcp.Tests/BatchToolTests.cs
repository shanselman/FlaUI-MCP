using System.Text.Json;
using PlaywrightWindows.Mcp.Core;
using PlaywrightWindows.Mcp.Tools;
using Xunit;

namespace FlaUI.Mcp.Tests;

public class BatchToolTests
{
    [Theory]
    [InlineData("""{"action":"click"}""")]
    [InlineData("""{"action":"click","ref":"missing"}""")]
    [InlineData("""{"action":"type"}""")]
    [InlineData("""{"action":"type","ref":"missing","text":"test"}""")]
    [InlineData("""{"action":"fill"}""")]
    [InlineData("""{"action":"fill","ref":"missing","value":""}""")]
    [InlineData("""{"action":"snapshot","handle":"missing"}""")]
    [InlineData("""{"action":"unknown"}""")]
    [InlineData("""{"action":"wait","ms":-2}""")]
    public async Task ExecuteAsync_StopsOnFailedActionByDefault(string failedAction)
    {
        using var session = new SessionManager();
        var tool = new BatchTool(session, new ElementRegistry());
        var arguments = JsonSerializer.Deserialize<JsonElement>(
            $$"""{"actions":[{{failedAction}},{"action":"wait","ms":0}]}""");

        var result = await tool.ExecuteAsync(arguments);

        Assert.True(result.IsError);
        Assert.Contains("1. ERROR:", result.Content[0].Text);
        Assert.Contains("Stopped at action 1", result.Content[0].Text);
        Assert.DoesNotContain("2. wait", result.Content[0].Text);
    }

    [Theory]
    [InlineData("""{"action":"click","ref":"missing"}""")]
    [InlineData("""{"action":"wait","ms":-2}""")]
    public async Task ExecuteAsync_ContinuesAfterFailureWhenRequested(string failedAction)
    {
        using var session = new SessionManager();
        var tool = new BatchTool(session, new ElementRegistry());
        var arguments = JsonSerializer.Deserialize<JsonElement>(
            $$"""{"stopOnError":false,"actions":[{{failedAction}},{"action":"wait","ms":0}]}""");

        var result = await tool.ExecuteAsync(arguments);

        Assert.True(result.IsError);
        Assert.Contains("1. ERROR:", result.Content[0].Text);
        Assert.Contains("2. wait: Waited 0ms", result.Content[0].Text);
        Assert.DoesNotContain("Stopped", result.Content[0].Text);
    }

    [Fact]
    public async Task ExecuteAsync_PreservesSuccessfulActionResults()
    {
        using var session = new SessionManager();
        var tool = new BatchTool(session, new ElementRegistry());
        var arguments = JsonSerializer.Deserialize<JsonElement>(
            """{"actions":[{"action":"wait","ms":0},{"action":"wait","ms":0}]}""");

        var result = await tool.ExecuteAsync(arguments);

        Assert.NotEqual(true, result.IsError);
        Assert.Equal("1. wait: Waited 0ms\n2. wait: Waited 0ms", result.Content[0].Text);
    }
}
