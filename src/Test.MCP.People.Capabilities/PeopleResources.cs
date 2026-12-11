using System.ComponentModel;
using System.Text.Json;
using Test.MCP.People.Shared;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Test.MCP.People.Capabilities;

/// <summary>
/// 以 MCP「资源(Resources)」的形式暴露人员数据。
///
/// 资源用 URI 定位，适合「可刷新的、带 MIME 类型的上下文」，例如给大模型当作背景知识注入。
/// 注意：与工具不同，资源方法的返回类型只允许 String / ResourceContents / ReadResourceResult
/// 等几种（SDK 不会把任意对象自动序列化），因此下面统一用 JSON 字符串返回。
/// </summary>
[McpServerResourceType]
public sealed class PeopleResources
{
    private readonly IPersonRepository _repo;
    public PeopleResources(IPersonRepository repository) => _repo = repository;

    /// <summary>固定资源：公司级人员名录（JSON）。</summary>
    [McpServerResource(Name = "all", UriTemplate = "people://all", MimeType = "application/json")]
    [Description("全部员工的名录，JSON 数组。")]
    public string All() => JsonSerializer.Serialize(_repo.All());

    /// <summary>URI 模板资源：people://{id}，把路径段 id 绑定到方法参数。</summary>
    [McpServerResource(Name = "person-resource", UriTemplate = "people://{id}", MimeType = "application/json")]
    [Description("单个员工的详细信息，URI 中的 {id} 为工号。")]
    public string One(string id)
    {
        var person = _repo.FindById(id) ?? throw new McpException($"未找到工号为 {id} 的员工");
        return JsonSerializer.Serialize(person);
    }

    /// <summary>纯文本资源：公司简介，提供 text/plain 上下文。</summary>
    [McpServerResource(Name = "about", UriTemplate = "companies://about", MimeType = "text/plain")]
    [Description("公司简介的纯文本说明。")]
    public string About() => "Demo 示例集团：一家用 MCP 把人员数据串成上下文的演示公司（Demo）。";

    /// <summary>直接返回字符串 JSON 的资源，展示可完全自定义资源体。</summary>
    [McpServerResource(Name = "stats-resource", UriTemplate = "people://stats", MimeType = "application/json")]
    [Description("各部门人数统计的 JSON 文本。")]
    public string StatsJson() => JsonSerializer.Serialize(_repo.DepartmentStats());
}