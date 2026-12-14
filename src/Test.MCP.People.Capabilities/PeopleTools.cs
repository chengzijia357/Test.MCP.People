using System.ComponentModel;
using System.Text;
using Test.MCP.People.Shared;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Test.MCP.People.Capabilities;

/// <summary>
/// 将「人员查询」业务能力以 MCP 工具的形式暴露给客户端。
///
/// 设计要点：
///  - <see cref="McpServerToolTypeAttribute"/> 标记本类为工具容器；
///  - 每个 <see cref="McpServerToolAttribute"/> 方法即可通过 tools/list 发现的工具；
///  - 参数上的 <see cref="DescriptionAttribute"/> 会自动进入工具的 JSON Schema，供大模型阅读；
///  - 返回 record 类型 = 面向大模型的「结构化内容」(StructuredContent)；
///  - 返回 string = 纯文本内容；
///  - 抛 <see cref="McpException"/>（业务错误）会被 SDK 转成带提示的错误结果，而不会泄漏内部堆栈。
/// </summary>
[McpServerToolType]
public sealed class PeopleTools
{
    private readonly IPersonRepository _repo;

    // 构造函数注入由 McpServerBuilderExtensions.WithTools 从根容器解析；
    // 也可用 WithTools(instance) 传一个已构造的实例。
    public PeopleTools(IPersonRepository repository) => _repo = repository;

    [McpServerTool(UseStructuredContent = true)]
    [Description("按工号精确查询一个人的基本信息。找不到时返回业务错误。")]
    public Person GetPersonById(
        [Description("员工工号，例如 P1001")] string id)
    {
        return _repo.FindById(id) ?? throw new McpException($"未找到工号为 {id} 的员工");
    }

    [McpServerTool(UseStructuredContent = true)]
    [Description("按姓名（模糊）或部门（精确）分页搜索员工列表。")]
    public Paged<Person> SearchPeople(
        [Description("姓名关键字，可留空")] string? name = null,
        [Description("部门名，可留空")] string? department = null,
        [Description("页码，从 1 开始")] int page = 1,
        [Description("每页条数，1~100")] int pageSize = 10)
    {
        return _repo.Search(new PersonQuery(name, department, page, pageSize));
    }

    [McpServerTool(UseStructuredContent = true)]
    [Description("查询一个人的完整画像：基本信息 + 职级薪资 + 标签。跨两个数据源组装。")]
    public PersonProfile GetProfile([Description("员工工号，例如 P1002")] string id)
    {
        return _repo.Profile(id) ?? throw new McpException($"未找到工号为 {id} 的员工");
    }

    [McpServerTool]
    [Description("返回各部门人数统计的一段文字汇报。")]
    public string DepartmentReport()
    {
        var stats = _repo.DepartmentStats();
        var sb = new StringBuilder("部门人数概况：\n");
        foreach (var s in stats)
            sb.AppendLine($"- {s.Department}：{s.Headcount} 人，平均年龄 {s.TotalAge / (double)Math.Max(1, s.Headcount):0.#}");
        return sb.ToString().TrimEnd();
    }

    [McpServerTool(UseStructuredContent = true)]
    [Description("返回各部门人数键值统计，结构化 JSON。")]
    public Dictionary<string, int> DepartmentHeadcount() =>
        _repo.DepartmentStats().ToDictionary(s => s.Department, s => s.Headcount);

    [McpServerTool]
    [Description("模拟一次耗时查询，并持续向客户端回传进度。")]
    public async Task<string> SlowSearchAsync(
        [Description("关键字")] string keyword,
        IProgress<ProgressNotificationValue> progress,
        CancellationToken cancellationToken)
    {
        var total = 5;
        for (var i = 1; i <= total; i++)
        {
            await Task.Delay(250, cancellationToken);
            progress.Report(new ProgressNotificationValue
            {
                Progress = i * 100f / total,
                Total = 100f,
                Message = $"已扫描 {i}/{total} 个分片",
            });
        }

        var hits = _repo.All().Count(p => p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        return $"关键字「{keyword}」命中 {hits} 人（纯文本结果）。";
    }

    [McpServerTool(UseStructuredContent = true)]
    [Description("扫描全部员工并统计平均年龄。演示取消令牌的传播。")]
    public async Task<Dictionary<string, object>> AverageAgeAsync(
        CancellationToken cancellationToken)
    {
        var people = _repo.All();
        foreach (var _ in people)
            await Task.Delay(40, cancellationToken);
        return new Dictionary<string, object>
        {
            ["count"] = people.Count,
            ["averageAge"] = people.Average(p => p.Age),
        };
    }
}