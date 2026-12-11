namespace Test.MCP.People.Shared;

/// <summary>
/// 人员实体。作为 MCP「工具（结构化内容）」「资源（JSON body）」两种能力的统一载荷。
/// </summary>
public sealed record Person(
    string Id,          // 工号，主键
    string Name,        // 姓名
    string Department,  // 部门
    int Age,            // 年龄
    string Email);      // 邮箱

/// <summary>
/// 岗位 / 职级信息，用于演示「关联查询」：一次工具调用内部访问两个数据源并组装结果。
/// </summary>
public sealed record JobLevel(string Id, string Title, int Level, decimal MonthlySalary);

/// <summary>
/// 人员 + 职级的聚合结果，体现 MCP 对业务模型建模的灵活性。
/// </summary>
public sealed record PersonProfile(
    Person Person,
    JobLevel Job,
    IReadOnlyList<string> Tags);

/// <summary>
/// 部门人数统计。
/// </summary>
public sealed record DepartmentStat(string Department, int Headcount, int TotalAge);

/// <summary>
/// 人员查询 / 分页请求模型（同时作为工具入参 schema 的自然映射）。
/// </summary>
public sealed record PersonQuery(string? Name, string? Department, int Page = 1, int PageSize = 10);

/// <summary>
/// 分页结果包装。
/// </summary>
public sealed record Paged<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);