using Test.MCP.People.Capabilities;
using Test.MCP.People.Shared;

// ============================================================================
//  MCP 服务器（Streamable HTTP 传输）
//  用 ASP.NET Core 托管一个 HTTP 端点，供远程客户端通过 URL 连接。
//  与 stdio 版本共用同一套能力类，仅传输层不同。
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IPersonRepository, InMemoryPersonRepository>();
var mcp = builder.Services.AddMcpServer()
    .WithTools<PeopleTools>()
    .WithPrompts<PeoplePrompts>()
    .WithResources<PeopleResources>();

// WebApi（8001）桥接的两种方式二选一：
//   1) 手写 HttpClient 桥接（WebApiTools，默认）——每端点一个方法，命名/描述/错误全可控；
//   2) Semantic Kernel 加载 swagger.json 反射成工具（SemanticKernelOpenApiTools，对比演示）。
// 两者会暴露「同语义」的 ping / now / generate-id / echo，同时启用会工具名冲突，请只保留其一。
if (Environment.GetEnvironmentVariable("MCP_WEBAPI_BRIDGE") == "semantic-kernel")
    mcp.AddSemanticKernelOpenApiTools();   // SK 方式：启动时从 swagger.json 反射（需先启动 8001）
else
    mcp.WithTools<WebApiTools>();          // 默认：手写 HttpClient 桥接

mcp.WithHttpTransport(static o =>
    {
        // Stateless 模式：每个请求独立处理（最贴近 HTTP 原生语义，也最适合演示）。
        o.Stateless = true;
    });

var app = builder.Build();

// 默认模式映射在 "/mcp"；这里显式指定，客户端要使用同样的地址。
app.MapMcp("/mcp");
app.MapGet("/health", static () => Results.Ok(new { status = "ok", server = "Test.MCP.People.Http.Server" }));

await app.RunAsync();