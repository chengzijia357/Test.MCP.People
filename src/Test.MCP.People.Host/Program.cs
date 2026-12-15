// ============================================================================
//  MCP 宿主（Host）—— 三层协作体系的「最上层」
//
//  职责：面向最终用户，程序化地驱动 MCP 客户端去发现、调用服务器暴露的能力。
//  本示例用交互式命令行菜单作为宿主；真实场景中，宿主往往是一个 AI Agent 运行时。
// ============================================================================

using Test.MCP.People.Host;

// 在访问 Console.In / Console.Out 之前，先把 Windows 控制台的输入/输出代码页切到
// UTF-8（并同步 .NET 侧编码）。仅设置 Console.InputEncoding 不够——conhost 仍然会
// 按系统 OEM 代码页（936/GBK）把键盘输入编码成字节交付给进程，导致 ReadLine 读进
// 来的中文变成乱码（典型症状：菜单选「6」回显中文显示成一串 ）。详见
// ConsoleEncoding.EnsureUtf8。
ConsoleEncoding.EnsureUtf8();

using var program = new InteractiveProgram(Console.In, Console.Out);
return await program.RunAsync();