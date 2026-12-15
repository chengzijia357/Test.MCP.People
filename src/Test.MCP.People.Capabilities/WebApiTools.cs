using System.ComponentModel;
using System.Text.Json;
using Test.MCP.People.Shared;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Test.MCP.People.Capabilities;

/// <summary>
/// 把独立 WebAPI（Test.MCP.People.WebApi，端口 8001）的 REST 能力，
/// 桥接成 MCP 工具，供两个服务器复用 —— 与 <see cref="PeopleTools"/> 完全同一套模式。
///
/// 演示的是「MCP 服务器作为下游 REST 服务的聚合层」：模型调用这里的工具，
/// 实际请求被转发到 8001 端口的普通 WebAPI（该服务自己带 Swagger，但不知道 MCP 的存在）。
/// </summary>
[McpServerToolType]
public sealed class WebApiTools
{
    // 独立 WebAPI 的基地址（与 launchSettings.json 中的 8001 端口保持一致）。
    internal const string BaseUrl = "http://localhost:8001";
    private const string Remote = BaseUrl + "/api/tools";

    private static readonly HttpClient Http = new() { BaseAddress = new(BaseUrl) };
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [McpServerTool]
    [Description("调用独立 WebApi（端口 8001）的健康检查，验证桥接链路可达。")]
    public Task<string> Ping(CancellationToken cancellationToken = default)
        => GetTextAsync($"{Remote}/ping", cancellationToken);

    [McpServerTool]
    [Description("通过独立 WebApi（端口 8001）获取服务端当前时间。")]
    public Task<string> GetCurrentTime(CancellationToken cancellationToken = default)
        => GetTextAsync($"{Remote}/now", cancellationToken);

    [McpServerTool(UseStructuredContent = true)]
    [Description("通过独立 WebApi（端口 8001）生成一个新的 ID，返回结构化 JSON。")]
    public async Task<Dictionary<string, string>> GenerateId(CancellationToken cancellationToken = default)
    {
        var json = await GetTextAsync($"{Remote}/generate-id", cancellationToken);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json, Json) ?? new();
    }

    [McpServerTool]
    [Description("把消息转发给独立 WebApi（端口 8001）做回显。")]
    public Task<string> Echo(
        [Description("要回显的消息")] string message,
        CancellationToken cancellationToken = default)
        => GetTextAsync($"{Remote}/echo?message={Uri.EscapeDataString(message)}", cancellationToken);

    // ------------------------------------------------------------------
    private static async Task<string> GetTextAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var result = await Http.GetAsync(url, cancellationToken);
            result.EnsureSuccessStatusCode();
            return await result.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException e)
        {
            // 把网络/连接层面的失败转成 MCP 业务错误，避免把内部堆栈泄漏给模型。
            throw new McpException($"无法连接独立 WebApi（{BaseUrl}），请先启动 Test.MCP.People.WebApi：{e.Message}");
        }
    }
}