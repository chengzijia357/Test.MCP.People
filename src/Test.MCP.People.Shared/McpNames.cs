namespace Test.MCP.People.Shared;

/// <summary>
/// MCP 工具名 / 资源 URI / 提示名的集中常量。
/// 服务器端由 [McpServerTool] 等方法名按 Pascal→snake 约定生成，
/// 客户端与宿主侧统一引用这里的常量，避免各层散落魔法字符串导致重命名时静默断连。
/// </summary>
public static class McpNames
{
    public static class Tools
    {
        public const string GetPersonById = "get_person_by_id";
        public const string SearchPeople = "search_people";
        public const string GetProfile = "get_profile";
        public const string DepartmentReport = "department_report";
        public const string DepartmentHeadcount = "department_headcount";
        public const string SlowSearch = "slow_search";
        public const string AverageAge = "average_age";
    }

    public static class Resources
    {
        public const string All = "people://all";
        public const string Stats = "people://stats";
        public const string About = "companies://about";
    }

    public static class Prompts
    {
        public const string IntroducePerson = "introduce-person";
        public const string ReviewProfile = "review-profile";
    }
}