using Test.MCP.People.Capabilities;
using Test.MCP.People.Shared;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

// ============================================================================
//  MCP 服务器（stdio 传输）
//  通过标准输入/输出与客户端通信，典型用法：由宿主进程作为子进程拉起。
//
//  本文件只做「装配」，真正的业务能力都在 Test.MCP.People.Capabilities 里声明，
//  与 HTTP 版本完全复用同一套 PeopleTools / PeopleResources / PeoplePrompts。
// ============================================================================

// 仅注册领域数据源与共享能力，业务代码零改动即可在两种传输间切换。
// 控制台程序不包含 ASP.NET Core 的 WebApplicationBuilder，因此手动构建 DI 容器。
var services = new ServiceCollection();
services.AddSingleton<IPersonRepository, InMemoryPersonRepository>();   // 接口 → 实现，供工具类构造函数注入
services.AddMcpServer()                 // 注册 MCP 服务器
    .WithTools<PeopleTools>()           // Tools：模型可调用的函数，用来「做事」
    .WithTools<WebApiTools>()           // Tools：独立 WebApi（8001）的 REST 能力桥接
    .WithPrompts<PeoplePrompts>()       // Prompts：服务端预置的参数化提示模板，规范「怎么问、怎么答」
    .WithResources<PeopleResources>()   // Resources：以 URI 标识的只读数据源，供应用侧挂载上下文
    .WithStdioServerTransport();        // 传输方式：标准输入输出（stdio）

await using var provider = services.BuildServiceProvider();
var server = provider.GetRequiredService<McpServer>();

// RunAsync 阻塞到 stdin 关闭（宿主退出时自动结束）。
await server.RunAsync();