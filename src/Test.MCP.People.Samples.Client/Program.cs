using Test.MCP.People.Client;
using Test.MCP.People.Shared;
using ModelContextProtocol;

// ============================================================================
//  终极客户端示例（非交互）—— 作为 `scripts/smoke.ps1` 的待连端。
//
//  自动化验证三步核心闭环：
//    1) `--stdio` 同时拉起服务器子进程 + 客户端（等价于“宿主内嵌”，验证全链路）；
//    2) `--http` 连接一个已启动的服务器（验证远程 HTTP 传输）。
// ============================================================================

var mode = args.FirstOrDefault(a => a.StartsWith("--http")) is not null ? TransportKind.StreamableHttp : TransportKind.Stdio;

McpConnectOptions options;

if (mode == TransportKind.Stdio)
{
    // 优先从本项目（Samples.Client）输出目录找服务器 DLL —— scripts/smoke.ps1 会把
    // 最新构建的服务器 / 能力 / 共享 DLL 拷到这里，避免误用到别处的旧副本。
    var serverDll = Path.Combine(AppContext.BaseDirectory, "Test.MCP.People.Stdio.Server.dll");
    if (!File.Exists(serverDll))
    {
        serverDll = Directory.GetFiles(AppContext.BaseDirectory, "Test.MCP.People.Stdio.Server.dll", SearchOption.AllDirectories)
            .OrderBy(p => p.Length).FirstOrDefault() ?? serverDll;
    }
    options = new McpConnectOptions(TransportKind.Stdio, ServerCommand: "dotnet", ServerArguments: new List<string> { serverDll });
    Console.WriteLine($"[smoke] stdio server: {serverDll}");
}
else
{
    var url = args.FirstOrDefault(a => a.StartsWith("--url="))?["--url=".Length..] ?? "http://localhost:7007/mcp";
    options = new McpConnectOptions(TransportKind.StreamableHttp, Endpoint: new Uri(url));
    Console.WriteLine($"[smoke] http endpoint: {url}");
}

await using var client = await PeopleMcpClient.ConnectAsync(options);

// 1. 能力发现：工具 / 资源 / 提示
var tools = await client.ListToolsAsync();
var resources = await client.ListResourcesAsync();
var prompts = await client.ListPromptsAsync();
Console.WriteLine($"[smoke] discovered tools={tools.Count} resources={resources.Count} prompts={prompts.Count}");

// 2. 结构化工具调用
var person = await client.CallAsync<Person>(McpNames.Tools.GetPersonById, new Dictionary<string, object?> { ["id"] = "P1001" });
Console.WriteLine($"[smoke] person: {person.Name}/{person.Department}/{person.Age}");

// 3. 错误路径（业务错误被友好转译）
try
{
    await client.CallAsync<Person>(McpNames.Tools.GetPersonById, new Dictionary<string, object?> { ["id"] = "X999" });
    Console.WriteLine("[smoke] ERROR expected but none thrown");
}
catch (McpClientException e)
{
    Console.WriteLine($"[smoke] business error surfaced: {e.Message}");
}

// 4. 分页搜索 + 关联画像 + 结构化统计
var page = await client.CallAsync<Paged<Person>>(McpNames.Tools.SearchPeople, new Dictionary<string, object?> { ["department"] = "研发部", ["pageSize"] = 5 });
Console.WriteLine($"[smoke] search 研发部 total={page.Total} first={page.Items.FirstOrDefault()?.Name}");
var profile = await client.CallAsync<PersonProfile>(McpNames.Tools.GetProfile, new Dictionary<string, object?> { ["id"] = "P1002" });
Console.WriteLine($"[smoke] profile: {profile.Person.Name} -> {profile.Job.Title}");
var headcount = await client.CallAsync<Dictionary<string, int>>(McpNames.Tools.DepartmentHeadcount);
Console.WriteLine("[smoke] headcount: " + string.Join(",", headcount.Select(kv => $"{kv.Key}={kv.Value}")));

// 5. 进度 + 文本结果
var ticks = 0;
var progress = new Progress<ProgressNotificationValue>(_ => ticks++);
var report = await client.CallTextAsync(McpNames.Tools.SlowSearch, new Dictionary<string, object?> { ["keyword"] = "张" }, progress);
Console.WriteLine($"[smoke] slow_search progress-events={ticks} report={report}");

// 6. 资源读取
var allJson = await client.ReadResourceTextAsync(McpNames.Resources.All);
Console.WriteLine($"[smoke] resource people://all length={allJson.Length}");

// 7. 提示获取
var msgs = await client.GetPromptAsync(McpNames.Prompts.IntroducePerson, new Dictionary<string, object?> { ["id"] = "P1001" });
Console.WriteLine($"[smoke] prompt: {msgs[0].Text}");

// 8. 独立 WebApi（8001）桥接工具
var ping = await client.CallTextAsync(McpNames.Tools.WebApiPing);
Console.WriteLine($"[smoke] webapi ping: {ping}");
var now = await client.CallTextAsync(McpNames.Tools.WebApiNow);
Console.WriteLine($"[smoke] webapi now: {now}");
var echo = await client.CallTextAsync(McpNames.Tools.WebApiEcho, new Dictionary<string, object?> { ["message"] = "smoke" });
Console.WriteLine($"[smoke] webapi echo: {echo}");
var generated = await client.CallAsync<Dictionary<string, string>>(McpNames.Tools.WebApiGenerateId);
Console.WriteLine($"[smoke] webapi generate-id: {string.Join(",", generated.Select(kv => $"{kv.Key}={kv.Value}"))}");

Console.WriteLine("SMOKE_OK");
return 0;