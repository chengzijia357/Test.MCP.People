// ============================================================================
//  MCP 宿主（Host）—— 三层协作体系的「最上层」
//
//  职责：面向最终用户，程序化地驱动 MCP 客户端去发现、调用服务器暴露的能力。
//  本示例用交互式命令行菜单作为宿主；真实场景中，宿主往往是一个 AI Agent 运行时。
// ============================================================================

using Test.MCP.People.Host;

using var program = new InteractiveProgram(Console.In, Console.Out);
return await program.RunAsync();