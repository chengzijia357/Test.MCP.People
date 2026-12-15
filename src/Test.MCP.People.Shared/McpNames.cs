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

        /// <summary>
        /// 由独立 WebAPI（Test.MCP.People.WebApi，端口 8001）暴露的 REST 能力，
        /// 经 ModelContextProtocol 的 OpenAPI 集成桥接成同名 MCP 工具。
        /// 这里的常量用于客户端 / 宿主的强类型引用，避免散落魔法字符串。
        /// </summary>
        public const string WebApiPing = "ping";
        public const string WebApiNow = "get_current_time";
        public const string WebApiGenerateId = "generate_id";
        public const string WebApiEcho = "echo";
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