using System.Reflection;
using Microsoft.OpenApi;

// ============================================================================
//  Test.MCP.People.WebApi —— 独立 WebAPI 示例（端口 8001，支持 Swagger）
//
//  这是一个「普通的」ASP.NET Core Minimal API + 控制器混合示例，用来演示：
//    1) MCP 服务器如何把下游 REST API 的能力桥接成 MCP 工具（见 WebApiTools）；
//    2) 与 Test.MCP.People.Http.Server（端口 7007，MCP 端点）职责分离 ——
//       本服务只暴露普通的 REST / Swagger，不含任何 MCP 逻辑。
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

// 控制器 + 端点元数据，供 Swagger 生成 OpenAPI 文档。
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "Test.MCP.People.WebApi",
        Description = "独立 WebAPI 示例：提供会被 MCP 服务器桥接成工具的下游 REST 能力。",
    });

    // 把控制器上的 XML 注释带进 Swagger 描述。
    var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
});

var app = builder.Build();

// Swagger 页面与 OpenAPI JSON，方便浏览器直接可视化调用。
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Test.MCP.People.WebApi v1");
});

app.MapControllers();

// 启动配置：端口 8001 在 Properties/launchSettings.json 或 ASPNETCORE_URLS 中指定。
await app.RunAsync();