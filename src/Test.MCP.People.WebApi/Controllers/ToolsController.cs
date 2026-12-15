using Microsoft.AspNetCore.Mvc;

namespace Test.MCP.People.WebApi.Controllers;

/// <summary>
/// 独立 WebAPI 的示例控制器。这些 REST 端点会被 MCP 服务器侧的
/// <c>WebApiTools</c> 通过 HttpClient 桥接成 MCP 工具（见 Capabilities 项目）。
/// </summary>
[ApiController]
[Route("api/tools")]
public class ToolsController : ControllerBase
{
    /// <summary>健康检查：验证桥接链路可达。</summary>
    [HttpGet("ping")]
    public string Ping() => "pong";

    /// <summary>返回服务端当前时间。</summary>
    [HttpGet("now")]
    public string Now() => DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz");

    /// <summary>生成一个新的 ID（小写 hex），作为跨服务结构化数据示例。</summary>
    [HttpGet("generate-id")]
    public object GenerateId() => new { id = Guid.NewGuid().ToString("N") };

    /// <summary>回显传入的消息。</summary>
    [HttpGet("echo")]
    public string Echo(string message) => message;
}