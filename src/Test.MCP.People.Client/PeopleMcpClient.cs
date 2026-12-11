using Test.MCP.People.Shared;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Test.MCP.People.Client;

/// <summary>
/// MCP 承载协议类型。客户端面对不同传输只关心这一层抽象。
/// </summary>
public enum TransportKind
{
    Stdio,
    StreamableHttp,
}

/// <summary>
/// 连接配置。宿主层(Presentation)根据用户选择填充，再交给客户端。
/// </summary>
public sealed record McpConnectOptions(
    TransportKind Kind,
    string? ServerCommand = null,      // stdio：服务器可执行文件 + 参数
    IReadOnlyList<string>? ServerArguments = null,
    Uri? Endpoint = null);             // http：MCP 端点地址

/// <summary>
/// 客户端——三层中的「中间层」。职责：
///  1. 建立并维护与 MCP 服务器的连接（兼容 stdio / HTTP 两种传输，通过参数指定）；
///  2. 用强类型 API 封装协议操作（发现工具/资源/提示、调用工具、读取资源、获取提示）；
///  3. 把协议对象映射成共享领域类型（Person、Paged&lt;Person&gt; 等），供宿主直接展示。
///
/// 对宿主而言，它是「可编程的数据能力面板」；对服务器而言，它是「遵守 MCP 协议的访客」。
/// </summary>
public sealed class PeopleMcpClient : IAsyncDisposable
{
    private readonly McpClient _client;
    private readonly TransportKind _kind;

    private PeopleMcpClient(McpClient client, TransportKind kind)
    {
        _client = client;
        _kind = kind;
    }

    /// <summary>客户端实现标识（发送给服务器，服务器侧 logger 能看到）。</summary>
    public Implementation? ServerInfo => _client.ServerInfo;
    public ServerCapabilities? ServerCapabilities => _client.ServerCapabilities;

    // ------------------------------------------------------------------
    // 工厂：按配置选择传输并连接
    // ------------------------------------------------------------------
    public static async Task<PeopleMcpClient> ConnectAsync(
        McpConnectOptions options,
        CancellationToken cancellationToken = default)
    {
        var clientInfo = new Implementation
        {
            Name = "Test.MCP.People.Client",
            Title = "Test.MCP.People 示例客户端",
            Version = "1.0.0",
        };

        return options.Kind switch
        {
            TransportKind.Stdio => await ConnectStdioAsync(options, clientInfo, cancellationToken),
            TransportKind.StreamableHttp => await ConnectHttpAsync(options, clientInfo, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(options.Kind)),
        };
    }

    private static async Task<PeopleMcpClient> ConnectStdioAsync(
        McpConnectOptions options,
        Implementation clientInfo,
        CancellationToken cancellationToken)
    {
        var command = options.ServerCommand ?? throw new ArgumentException("stdio 传输需要 ServerCommand");
        var transportOptions = new StdioClientTransportOptions
        {
            Command = command,
            Arguments = options.ServerArguments?.ToList() ?? new List<string>(),
        };
        // StdioClientTransport 不实现 IDisposable；McpClient 负责释放底层会话。
        var transport = new StdioClientTransport(transportOptions);
        var client = await McpClient.CreateAsync(transport, new McpClientOptions { ClientInfo = clientInfo }, cancellationToken: cancellationToken);
        return new PeopleMcpClient(client, TransportKind.Stdio);
    }

    private static async Task<PeopleMcpClient> ConnectHttpAsync(
        McpConnectOptions options,
        Implementation clientInfo,
        CancellationToken cancellationToken)
    {
        var endpoint = options.Endpoint ?? throw new ArgumentException("Http 传输需要 Endpoint");
        var transportOptions = new HttpClientTransportOptions
        {
            Endpoint = endpoint,
            TransportMode = HttpTransportMode.StreamableHttp,
        };
        // 注意：不要在方法内 `await using` 这个 transport——HttpClientTransport 拥有底层
        // HttpClient，若在此释放，后续所有会话请求都会报 ObjectDisposedException。
        // McpClient 的会话建立后即接管通信；transport 只需保持存活到连接建立完成。
        var transport = new HttpClientTransport(transportOptions);
        var client = await McpClient.CreateAsync(transport, new McpClientOptions { ClientInfo = clientInfo }, cancellationToken: cancellationToken);
        return new PeopleMcpClient(client, TransportKind.StreamableHttp);
    }

    // ------------------------------------------------------------------
    // 工具发现 / 调用
    // ------------------------------------------------------------------
    public async Task<IList<McpClientTool>> ListToolsAsync(CancellationToken cancellationToken = default)
        => await _client.ListToolsAsync(cancellationToken: cancellationToken);

    public async Task<T> CallAsync<T>(
        string toolName,
        IReadOnlyDictionary<string, object?>? arguments = null,
        IProgress<ProgressNotificationValue>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _client.CallToolAsync(toolName, arguments, progress, cancellationToken: cancellationToken);
        if (result.IsError == true)
            throw new McpClientException(toolName, FirstText(result) ?? "服务器返回错误结果");

        // 优先拿结构化内容，其次取文本框，反序列化为 T。
        return Deserialize<T>(result);
    }

    public async Task<string> CallTextAsync(
        string toolName,
        IReadOnlyDictionary<string, object?>? arguments = null,
        IProgress<ProgressNotificationValue>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _client.CallToolAsync(toolName, arguments, progress, cancellationToken: cancellationToken);
        if (result.IsError == true)
            throw new McpClientException(toolName, FirstText(result) ?? "服务器返回错误结果");
        return FirstText(result) ?? string.Empty;
    }

    // ------------------------------------------------------------------
    // 资源
    // ------------------------------------------------------------------
    public async Task<IList<McpClientResource>> ListResourcesAsync(CancellationToken cancellationToken = default)
        => await _client.ListResourcesAsync(cancellationToken: cancellationToken);

    public async Task<IList<McpClientResourceTemplate>> ListResourceTemplatesAsync(CancellationToken cancellationToken = default)
        => await _client.ListResourceTemplatesAsync(cancellationToken: cancellationToken);

    public async Task<string> ReadResourceTextAsync(string uri, CancellationToken cancellationToken = default)
    {
        var result = await _client.ReadResourceAsync(uri, cancellationToken: cancellationToken);
        if (result.Contents is { Count: > 0 } contents && contents[0] is TextResourceContents text)
            return text.Text;
        return string.Empty;
    }

    public async Task<T> ReadResourceAsync<T>(string uri, CancellationToken cancellationToken = default)
    {
        var json = await ReadResourceTextAsync(uri, cancellationToken);
        return System.Text.Json.JsonSerializer.Deserialize<T>(json, JsonOptions)
               ?? throw new McpClientException($"资源 {uri}", "无法反序列化资源内容");
    }

    // ------------------------------------------------------------------
    // 提示
    // ------------------------------------------------------------------
    public async Task<IList<McpClientPrompt>> ListPromptsAsync(CancellationToken cancellationToken = default)
        => await _client.ListPromptsAsync(cancellationToken: cancellationToken);

    public async Task<IReadOnlyList<(Role Role, string Text)>> GetPromptAsync(
        string name,
        IReadOnlyDictionary<string, object?>? arguments = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _client.GetPromptAsync(name, arguments, cancellationToken: cancellationToken);
        var messages = new List<(Role, string)>();
        foreach (var message in result.Messages)
        {
            if (message.Content is TextContentBlock text)
                messages.Add((message.Role, text.Text));
        }
        return messages;
    }

    // ------------------------------------------------------------------
    // 内部辅助
    // ------------------------------------------------------------------
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new(System.Text.Json.JsonSerializerDefaults.Web);

    private static string? FirstText(CallToolResult result)
    {
        foreach (var content in result.Content)
        {
            if (content is TextContentBlock text)
                return text.Text;
        }
        return null;
    }

    private static T Deserialize<T>(CallToolResult result)
    {
        // 结构化内容优先（面向大模型的结构化 JSON）。
        if (result.StructuredContent is { } json)
            return System.Text.Json.JsonSerializer.Deserialize<T>(json.GetRawText(), JsonOptions)!;

        // 否则把第一个文本框当 JSON 解析。
        var text = FirstText(result) ?? string.Empty;
        return System.Text.Json.JsonSerializer.Deserialize<T>(text, JsonOptions)!;
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
    }
}

/// <summary>
/// 客户端侧的「业务/协议」失败，把服务器返回的错误文本带出来，供宿主友好展示。
/// </summary>
public sealed class McpClientException : Exception
{
    public string ToolName { get; }
    public McpClientException(string toolName, string message) : base(message) => ToolName = toolName;
}