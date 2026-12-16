namespace Test.MCP.People.Host;

using Test.MCP.People.Client;
using Test.MCP.People.Shared;
using ModelContextProtocol;

/// <summary>
/// 宿主命令行录音回放状态机，处理交互循环。无外部依赖，便于自动化冒烟。
/// </summary>
public sealed class InteractiveProgram : IDisposable
{
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly CancellationTokenSource _cts = new();

    public InteractiveProgram(TextReader input, TextWriter output)
    {
        _input = input;
        _output = output;
    }

    public void Dispose() => _cts.Dispose();

    private void WriteLine(string? s = "") => _output.WriteLine(s);

    private void Write(string s) => _output.Write(s);

    public async Task<int> RunAsync()
    {
        WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        WriteLine("  Test.MCP.People —— MCP 宿主 · 客户端 · 服务器 三层协作演示");
        WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        WriteLine("  请选择服务器传输方式：");
        WriteLine("   1. stdio   —— 本机标准输入输出（子进程）");
        WriteLine("   2. HTTP    —— 需要先单独启动 Test.MCP.People.Http.Server");
        WriteLine("   q. 退出");
        WriteLine();
        WriteLine("  提示：两种服务器都内置了「独立 WebApi（8001）」桥接工具，");
        WriteLine("        调用前请先单独启动 Test.MCP.People.WebApi（端口 8001）。");
        Write("> ");

        var choice = await _input.ReadLineAsync(_cts.Token);
        if (choice is null || choice.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
        {
            WriteLine("已退出。");
            return 0;
        }

        if (choice.Trim() == "1")
        {
            await RunStdioAsync();
        }
        else if (choice.Trim() == "2")
        {
            await RunHttpAsync();
        }
        else
        {
            WriteLine("未识别的选项。");
        }

        return 0;
    }

    private async Task RunStdioAsync()
    {
        // 定位已编译的 stdio 服务器 DLL（相对本程序运行目录回到仓库 src\Test.MCP.People.Stdio.Server）。
        var serverDll = LocateServerDll("Test.MCP.People.Stdio.Server.dll")
                        ?? throw new InvalidOperationException("找不到 Test.MCP.People.Stdio.Server.dll，请先 `dotnet build`。");

        WriteLine($"[宿主] 拉起 stdio 服务器子进程：{serverDll}");

        await using var client = await PeopleMcpClient.ConnectAsync(new McpConnectOptions(
            TransportKind.Stdio,
            ServerCommand: "dotnet",
            ServerArguments: new List<string> { serverDll }));

        await RunClientLoopAsync(client);
    }

    private async Task RunHttpAsync()
    {
        var url = await PromptOptionalAsync("服务器地址", "http://localhost:7007/mcp"); // Test.MCP.People.Http.Server 项目启动的地址
        var client = await PeopleMcpClient.ConnectAsync(new McpConnectOptions(
            TransportKind.StreamableHttp,
            Endpoint: new Uri(url)));
        await RunClientLoopAsync(client);
    }

    private async Task RunClientLoopAsync(PeopleMcpClient client)
    {
        WriteLine();
        WriteLine($"[客户端] 已连接。服务器：{client.ServerInfo?.Name} {client.ServerInfo?.Version}");

        while (true)
        {
            WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            WriteLine("  菜单（客户端能力面板）");
            WriteLine("   t. 列出工具 / 发现能力");
            WriteLine("   1. 按工号查询人员");
            WriteLine("   2. 模糊搜索人员");
            WriteLine("   3. 查询人员画像（关联）");
            WriteLine("   4. 部门人数统计（文本 / 结构化）");
            WriteLine("   5. 慢查询（观察进度条）");
            WriteLine("   6. 独立 WebApi（8001）桥接演示");
            WriteLine("   r. 读取资源 resources");
            WriteLine("   p. 获取提示 prompts");
            WriteLine("   q. 返回");
            Write("> ");

            var cmd = (await _input.ReadLineAsync(_cts.Token))?.Trim().ToLowerInvariant();
            switch (cmd)
            {
                case "t": await ListToolsAsync(client); break;
                case "1": await GetPersonAsync(client); break;
                case "2": await SearchPeopleAsync(client); break;
                case "3": await GetProfileAsync(client); break;
                case "4": await DepartmentStatsAsync(client); break;
                case "5": await SlowSearchAsync(client); break;
                case "6": await WebApiDemoAsync(client); break;
                case "r": await ReadResourceAsync(client); break;
                case "p": await GetPromptAsync(client); break;
                case "q": return;
                default: WriteLine("未知命令。"); break;
            }
        }
    }

    // ------------------------------------------------------------------
    private async Task ListToolsAsync(PeopleMcpClient client)
    {
        var tools = await client.ListToolsAsync();
        WriteLine($"[客户端] 服务器暴露 {tools.Count} 个工具：");
        foreach (var tool in tools)
            WriteLine($"  • {tool.Name}\n      {tool.Description}");
    }

    private async Task GetPersonAsync(PeopleMcpClient client)
    {
        var id = await PromptAsync("工号（例如 P1001）", "P1001");
        try
        {
            var person = await client.CallAsync<Person>(McpNames.Tools.GetPersonById, new Dictionary<string, object?> { ["id"] = id });
            WriteLine($"[结果] {person.Name} / {person.Department} / {person.Age} 岁 / {person.Email}");
        }
        catch (McpClientException e)
        {
            WriteLine($"[服务器返回错误] {e.Message}");
        }
    }

    private async Task SearchPeopleAsync(PeopleMcpClient client)
    {
        var dept = await PromptOptionalAsync("部门（留空=全部）", "研发部");
        var page = await PromptIntAsync("页码", 1);
        var result = await client.CallAsync<Paged<Person>>(McpNames.Tools.SearchPeople, new Dictionary<string, object?>
        {
            ["department"] = dept,
            ["page"] = page,
            ["pageSize"] = 5,
        });
        WriteLine($"[结果] 共 {result.Total} 人，本页 {result.Items.Count} 条：");
        foreach (var p in result.Items)
            WriteLine($"  {p.Id}  {p.Name,-6} {p.Department}  {p.Age} 岁");
    }

    private async Task GetProfileAsync(PeopleMcpClient client)
    {
        var id = await PromptAsync("工号", "P1002");
        try
        {
            var profile = await client.CallAsync<PersonProfile>(McpNames.Tools.GetProfile, new Dictionary<string, object?> { ["id"] = id });
            WriteLine($"[结果] {profile.Person.Name} —— {profile.Job.Title}（Level {profile.Job.Level}，¥{profile.Job.MonthlySalary}）");
            WriteLine($"        标签：{string.Join("、", profile.Tags)}");
        }
        catch (McpClientException e)
        {
            WriteLine($"[服务器返回错误] {e.Message}");
        }
    }

    private async Task DepartmentStatsAsync(PeopleMcpClient client)
    {
        WriteLine($"[文本汇报] {await client.CallTextAsync(McpNames.Tools.DepartmentReport)}");
        var map = await client.CallAsync<Dictionary<string, int>>(McpNames.Tools.DepartmentHeadcount);
        WriteLine("[结构化统计] " + string.Join("，", map.Select(kv => $"{kv.Key}:{kv.Value}")));
    }

    private async Task SlowSearchAsync(PeopleMcpClient client)
    {
        var keyword = await PromptAsync("关键字", "张");
        var progressBar = new ConsoleProgressBar(_output, 30);
        Write("[进度] ");
        var progress = new Progress<ProgressNotificationValue>(p =>
            progressBar.Report(p.Progress, p.Total, p.Message));
        var text = await client.CallTextAsync(McpNames.Tools.SlowSearch, new Dictionary<string, object?> { ["keyword"] = keyword }, progress);
        WriteLine();
        WriteLine($"[结果] {text}");
    }

    private async Task WebApiDemoAsync(PeopleMcpClient client)
    {
        try
        {
            // 工具名取决于服务器当前用的桥接方式（默认 WebApiTools 或 SK 反射），同名语义：
            //   默认(WebApiTools)：ping / get_current_time / generate_id / echo
            //   SK 反射：webapi_GetApiToolsPing / ...Now / ...Generateid / ...Echo
            var isSk = (await client.ListToolsAsync()).Any(t =>
                t.Name == McpNames.Tools.Sk.Ping);
            var ping = isSk ? McpNames.Tools.Sk.Ping : McpNames.Tools.WebApiPing;
            var now = isSk ? McpNames.Tools.Sk.Now : McpNames.Tools.WebApiNow;
            var generateId = isSk ? McpNames.Tools.Sk.GenerateId : McpNames.Tools.WebApiGenerateId;
            var echo = isSk ? McpNames.Tools.Sk.Echo : McpNames.Tools.WebApiEcho;

            WriteLine($"[WebApi 链路] ping -> {await client.CallTextAsync(ping)}");
            WriteLine($"[WebApi 链路] 当前时间 -> {await client.CallTextAsync(now)}");

            var generated = await client.CallAsync<Dictionary<string, string>>(generateId);
            WriteLine($"[WebApi 链路] 生成 ID -> {string.Join(",", generated.Select(kv => $"{kv.Key}={kv.Value}"))}");

            var message = await PromptAsync("回显消息", "hello-webapi");
            WriteLine($"[WebApi 链路] 回显 -> {await client.CallTextAsync(echo, new Dictionary<string, object?> { ["message"] = message })}");
        }
        catch (McpClientException e)
        {
            WriteLine($"[服务器返回错误] {e.Message}");
        }
    }

    private async Task ReadResourceAsync(PeopleMcpClient client)
    {
        WriteLine("[客户端] 资源模板：");
        foreach (var t in await client.ListResourceTemplatesAsync())
            WriteLine($"  • {t.UriTemplate}  ({t.Description})");
        WriteLine("[客户端] 具体资源：");
        foreach (var r in await client.ListResourcesAsync())
            WriteLine($"  • {r.Uri}");

        var uri = await PromptAsync("读取资源 URI（people://P1001 或 people://all）", McpNames.Resources.All);
        var text = await client.ReadResourceTextAsync(uri);
        WriteLine($"[资源内容] {text}");
    }

    private async Task GetPromptAsync(PeopleMcpClient client)
    {
        WriteLine("[客户端] 可用提示：");
        foreach (var p in await client.ListPromptsAsync())
            WriteLine($"  • {p.Name}  ({p.Description})");

        var name = await PromptAsync("提示名", McpNames.Prompts.IntroducePerson);
        var id = await PromptAsync("工号", "P1001");
        var messages = await client.GetPromptAsync(name, new Dictionary<string, object?> { ["id"] = id });
        foreach (var (role, text) in messages)
            WriteLine($"  [{role}] {text}");
    }

    // ------------------------------------------------------------------
    // 读取统一走异步（ReadLineAsync），避免与菜单里的 ReadLineAsync 混用同步
    // ReadLine 导致输入交错 / 丢失（典型症状：回显消息回退成默认值）。
    private async Task<string> PromptAsync(string label, string fallback)
    {
        Write($"{label}（默认 {fallback}）：");
        var value = await _input.ReadLineAsync(_cts.Token);
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private async Task<int> PromptIntAsync(string label, int fallback)
        => int.TryParse(await PromptAsync(label, fallback.ToString()), out var v) ? v : fallback;

    private async Task<string> PromptOptionalAsync(string label, string fallback)
    {
        Write($"{label}（默认「{fallback}」，输入 - 表示空）：");
        var value = await _input.ReadLineAsync(_cts.Token);
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        return value == "-" ? string.Empty : value;
    }

    private static string? LocateServerDll(string name)
    {
        // 从宿主程序目录向上回溯，覆盖 bin/Release|Debug/net10.0 与源码目录两种情况。
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 12 && dir is not null; i++, dir = dir.Parent)
        {
            var candidates = Directory.GetFiles(dir.FullName, name, SearchOption.AllDirectories);
            if (candidates.Length > 0) return candidates[0];
        }
        return null;
    }
}

/// <summary>
/// 极简控制台进度条（纯文本，无依赖）。
/// </summary>
public sealed class ConsoleProgressBar
{
    private readonly TextWriter _output;
    private readonly int _width;
    private int _lastDrawn;

    public ConsoleProgressBar(TextWriter output, int width)
    {
        _output = output;
        _width = width;
    }

    public void Report(float? progress, float? total, string? message = null)
    {
        var fraction = total is > 0 && progress is not null ? Math.Clamp(progress.Value / total.Value, 0f, 1f) : 0f;
        var filled = (int)Math.Round(fraction * _width);
        var bar = new string('█', filled) + new string('░', Math.Max(0, _width - filled));
        var suffix = message is null ? "" : $"  {message}";
        var line = $"\r[{bar}] {(int)(fraction * 100)}%{suffix}";
        if (line.Length < _lastDrawn)
            line += new string(' ', _lastDrawn - line.Length);
        _lastDrawn = line.Length;
        _output.Write(line);
    }
}