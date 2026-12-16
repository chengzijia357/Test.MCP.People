using ModelContextProtocol.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Plugins.OpenApi;

namespace Test.MCP.People.Capabilities;

/// <summary>
/// 「Semantic Kernel」方式的 WebApi 桥接（可选对比实现）。
///
/// 与 <see cref="WebApiTools"/> 的差异只在于「工具是怎么来的」：
///   - WebApiTools 是手写：为每个 REST 端点在 C# 里声明一个 <see cref="McpServerToolAttribute"/> 方法，用 HttpClient 转发；
///   - 这里则是自动：把 swagger.json（OpenAPI 文档）经
///     <c>kernel.ImportPluginFromOpenApiAsync</c> 反射成一个 SK Plugin（每个 operation 变成一个 KernelFunction），
///     再用 <see cref="McpServerTool.Create(Microsoft.Extensions.AI.AIFunction, McpServerToolCreateOptions)"/>
///     把每个 KernelFunction 桥接成 MCP 工具。
///
/// 因此 SK 方式「零手写每个端点」，工具名/参数/描述直接来自 swagger.json（operationId + schema + 描述），
/// 端点一变，重启即自动跟上；代价是引入实验性依赖（SKEXP0040），且命名、错误转译、结构化返回都丢给 SK 决定，
/// 不如 <see cref="WebApiTools"/> 那样可逐项精确控制。
///
/// 用法：本类不直接 <c>new</c>，请调用
/// <see cref="AddSemanticKernelOpenApiTools(Microsoft.Extensions.DependencyInjection.IMcpServerBuilder)"/>
/// 在服务器装配阶段启动时把插件一次加载进 MCP 服务器。
/// </summary>
/// <remarks>
/// 因为要拿「被反射出来的 KernelFunction 集合」在启动时注册到 MCP，而不是一个标记了
/// <see cref="McpServerToolTypeAttribute"/> 的容器类，所以这里采用「工厂扩展方法」而非工具容器的形式。
/// </remarks>
public static class SemanticKernelOpenApiTools
{
    // 与 WebApiTools 一致：独立 WebAPI 的 swagger.json 地址（项目里就是 8001 端口）。
    internal const string SwaggerUri = "http://localhost:8001/swagger/v1/swagger.json";

    /// <summary>
    /// 启动时把 swagger.json 加载成 MCP 工具注册到服务器，然后把 MCP 服务器装配继续交还给调用方。
    /// 供两个服务器（stdio / HTTP）在 <c>AddMcpServer()</c> 之后、配置传输方式之前调用。
    /// </summary>
    /// <remarks>
    /// 注意：这一步在启动时同步拉取 swagger.json（阻塞直到拿到文档），所以要求独立 WebAPI（8001）已先启动。
    /// 这与 <see cref="WebApiTools"/> 的懒连接不同——后者只在真正调用工具时才连下游。
    /// </remarks>
    public static IMcpServerBuilder AddSemanticKernelOpenApiTools(this IMcpServerBuilder builder)
    {
        // 1. 构建一个最小的 SK Kernel——本演示不调用 LLM，Kernel 只承载「Plugin」这个容器。
        var kernel = Kernel.CreateBuilder().Build();

        // 2. 把 swagger.json 反射成 Plugin（每个 operation 变成一个 KernelFunction）。
        //    工具名 = "插件名_" + HttpMethod + 路径 + 方法名，如 GET /api/tools/ping -> webapi_GetApiToolsPing；
        //    参数 / 描述由 swagger.json 的 schema 与 XML 注释决定，不受我们逐点控制。
        //    RestApiOperationResponseFactory 用于把下游真实地址（requestUri）等内部元数据
        //    从返回给模型的结果里剥掉 —— 见 StripResponseMetadata。
#pragma warning disable SKEXP0040 // 实验性 API：仅作对比演示，行为可能随 SK 版本变化
        kernel.ImportPluginFromOpenApiAsync(
            pluginName: "webapi",
            uri: new Uri(SwaggerUri),
            executionParameters: new OpenApiFunctionExecutionParameters
            {
                RestApiOperationResponseFactory = StripResponseMetadata,
            }).GetAwaiter().GetResult();
#pragma warning restore SKEXP0040

        // 3. 把每个 KernelFunction 桥接成 MCP 工具。
        builder.WithTools(kernel);

        return builder;
    }

    /// <summary>
    /// 把 SK 默认的 <see cref="RestApiOperationResponse"/> 重建为只含业务正文的干净结果，
    /// 丢弃 <c>requestUri</c> / <c>requestMethod</c> / <c>headers</c> / <c>requestPayload</c> 等元数据。
    /// 否则这些字段会随返回体一起序列化给模型，把下游真实地址和内部请求细节暴露出去
    /// （这正是 <see cref="WebApiTools"/> 手写桥接天然不会发生、而 SK 反射默认会发生的问题）。
    /// </summary>
    private static async Task<RestApiOperationResponse> StripResponseMetadata(
        RestApiOperationResponseFactoryContext context, CancellationToken cancellationToken)
    {
        // 先让默认工厂把响应体解析成 Content（对象/字符串），我们只取其正文三要素。
        var original = await context.InternalFactory(context, cancellationToken).ConfigureAwait(false);
        return new RestApiOperationResponse(original.Content, original.ContentType, original.ExpectedSchema);
    }

    /// <summary>
    /// 把 <see cref="Kernel.Plugins"/> 里的每个 KernelFunction 转成 MCP 工具。
    /// 与 <see cref="McpServerTool.Create(Microsoft.Extensions.AI.AIFunction, McpServerToolCreateOptions)"/>
    /// 的 AIFunction 重载对接，也就是示例代码里那条手写 shim 的等价物。
    /// </summary>
    private static IMcpServerBuilder WithTools(this IMcpServerBuilder builder, Kernel kernel)
    {
        foreach (KernelFunction function in kernel.Plugins.SelectMany(static plugin => plugin))
        {
            // 捕获每个 function + kernel，在 DI 解析（首个请求）时各构造一个单例 MCP 工具。
            // AsAIFunction 同样属实验性（SKEXP0001），此处一并豁免警告。
#pragma warning disable SKEXP0001
            builder.Services.AddSingleton(_ => McpServerTool.Create(function.AsAIFunction(kernel)));
#pragma warning restore SKEXP0001
        }

        return builder;
    }
}