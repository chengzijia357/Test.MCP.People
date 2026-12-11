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
// 手动建一个 DI 容器（在控制台程序里因为不像 ASP.NET Core 自带 WebApplicationBuilder，所以要自己 new。这是 Microsoft.Extensions.DependencyInjection 的东西）
var services = new ServiceCollection();
services.AddSingleton<IPersonRepository, InMemoryPersonRepository>();   // 注册「接口 → 实现」，往容器里注册的东西，会被 MCP 的 Tools 类通过构造函数自动注入
services.AddMcpServer()                 // 注册 MCP 服务器本身，返回一个 builder，下面就可以链式挂载各种能力
    .WithTools<PeopleTools>()           // Tools：模型的“手”。是模型可调用的函数，用来“做事”
    .WithPrompts<PeoplePrompts>()       // Prompts：可复用的“操作手册”。是服务端预置的参数化提示模板，用于规范“怎么问、怎么答”
    .WithResources<PeopleResources>()   // Resources：模型的“眼睛”。是以 URI 标识的只读数据源，供应用侧挂载上下文
    .WithStdioServerTransport();        // 指定传输方式为标准输入输出（stdio）
// MCP 服务器通过 stdin/stdout 和客户端（如 Claude Desktop、Cursor 等）通信——这也是为什么它通常是按行 JSON-RPC 收发。除了 stdio，MCP 也支持 HTTP/SSE

await using var provider = services.BuildServiceProvider();
var server = provider.GetRequiredService<McpServer>();

// RunAsync 阻塞到 stdin 关闭（宿主退出时自动结束），这正是一个「标准 MCP 服务器」的语义。
await server.RunAsync();