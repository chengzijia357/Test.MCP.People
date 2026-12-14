namespace Test.MCP.People.Shared;

/// <summary>
/// 人员信息的「领域数据源」。在真实系统中这里会替换为数据库 / 远程服务，
/// 本示例用内存集合模拟，并把查询逻辑集中在一个类里，两个 MCP Server 复用同一份实现。
/// </summary>
public interface IPersonRepository
{
    Person? FindById(string id);
    Paged<Person> Search(PersonQuery query);
    IReadOnlyList<Person> All();
    IReadOnlyList<DepartmentStat> DepartmentStats();
    JobLevel? FindJobById(string id);
    PersonProfile? Profile(string id);
}

/// <summary>
/// 纯内存实现，供 stdio 与 HTTP 两个服务器各自注入。
/// </summary>
/// sealed 意思是：这个类不能被继承（即密封类）
/// 设计意图明确：这个类的设计已经完整，不希望别人通过继承来修改其行为
public sealed class InMemoryPersonRepository : IPersonRepository
{
    private readonly List<Person> _people = new()
    {
        new("P1001", "赵明霞", "研发部", 31, "zhaomx@example.com"),
        new("P1002", "钱建军", "研发部", 36, "qianjj@example.com"),
        new("P1003", "孙丽华", "财务部", 28, "sunlh@example.com"),
        new("P1004", "李国栋", "财务部", 41, "ligd@example.com"),
        new("P1005", "周晓雅", "人事部", 26, "zhouxy@example.com"),
        new("P1006", "吴俊杰", "市场部", 29, "wujj@example.com"),
        new("P1007", "郑雅婷", "市场部", 33, "zhengyt@example.com"),
        new("P1008", "王浩然", "研发部", 24, "wanghr@example.com"),
    };

    private readonly Dictionary<string, JobLevel> _jobs = new()
    {
        ["P1001"] = new("P1001", "高级工程师", 5, 28000m),
        ["P1002"] = new("P1002", "技术专家", 7, 38000m),
        ["P1003"] = new("P1003", "会计主管", 4, 22000m),
        ["P1004"] = new("P1004", "财务经理", 6, 32000m),
        ["P1005"] = new("P1005", "招聘专员", 2, 16000m),
        ["P1006"] = new("P1006", "市场主管", 4, 23000m),
        ["P1007"] = new("P1007", "品牌经理", 5, 27000m),
        ["P1008"] = new("P1008", "初级工程师", 1, 14000m),
    };

    private readonly Dictionary<string, string[]> _tags = new()
    {
        ["P1001"] = new[] { "后端", "Go", "导师" },
        ["P1002"] = new[] { "架构", "K8s", "技术委员会" },
        ["P1008"] = new[] { "前端", "React", "新人" },
    };

    public Person? FindById(string id) => _people.FirstOrDefault(p => p.Id == id);

    public IReadOnlyList<Person> All() => _people.AsReadOnly();

    public Paged<Person> Search(PersonQuery query)
    {
        var name = query.Name?.Trim();
        var dept = query.Department?.Trim();

        IEnumerable<Person> filtered = _people;
        if (!string.IsNullOrWhiteSpace(name))
            filtered = filtered.Where(p => p.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(dept))
            filtered = filtered.Where(p => p.Department.Equals(dept, StringComparison.OrdinalIgnoreCase));

        var list = filtered.ToList();
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new Paged<Person>(items, page, pageSize, list.Count);
    }

    public IReadOnlyList<DepartmentStat> DepartmentStats()
    {
        return _people
            .GroupBy(p => p.Department)
            .Select(g => new DepartmentStat(g.Key, g.Count(), g.Sum(p => p.Age)))
            .OrderByDescending(s => s.Headcount)
            .ToList();
    }

    public JobLevel? FindJobById(string id) => _jobs.GetValueOrDefault(id);

    public PersonProfile? Profile(string id)
    {
        var person = FindById(id);
        if (person is null) return null;

        var job = FindJobById(id)
            ?? throw new InvalidOperationException($"未找到工号 {id} 的职级数据");
        var tags = _tags.GetValueOrDefault(id) ?? Array.Empty<string>();

        return new PersonProfile(person, job, tags);
    }
}