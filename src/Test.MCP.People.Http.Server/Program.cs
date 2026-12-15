using Test.MCP.People.Capabilities;
using Test.MCP.People.Shared;

// ============================================================================
//  MCP 服务器（Streamable HTTP 传输）
//  用 ASP.NET Core 托管一个 HTTP 端点，供远程客户端通过 URL 连接。
//  与 stdio 版本共用同一套能力类，仅传输层不同。
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IPersonRepository, InMemoryPersonRepository>();
builder.Services.AddMcpServer()
    .WithTools<PeopleTools>()
    .WithTools<WebApiTools>()
    .WithPrompts<PeoplePrompts>()
    .WithResources<PeopleResources>()
    .WithHttpTransport(static o =>
    {
        // Stateless 模式：每个请求独立处理（最贴近 HTTP 原生语义，也最适合演示）。
        o.Stateless = true;
    });

var app = builder.Build();

// 默认模式映射在 "/mcp"；这里显式指定，客户端要使用同样的地址。
app.MapMcp("/mcp");
app.MapGet("/health", static () => Results.Ok(new { status = "ok", server = "Test.MCP.People.Http.Server" }));

await app.RunAsync();