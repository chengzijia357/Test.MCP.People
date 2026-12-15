using System.Runtime.InteropServices;
using System.Text;

namespace Test.MCP.People.Host;

/// <summary>
/// 把 Windows 控制台的输入/输出代码页统一切换到 UTF-8（65001）。
///
/// 中文 Windows 的控制台默认代码页是系统 OEM（GBK/936）。当代 .NET 控制台默认按
/// UTF-8 解码标准输入，但键盘输入仍会被 conhost 按当前控制台代码页（936）编码后
/// 交付给进程，于是“控制台交付的字节（GBK）”与“.NET 解码所用的编码（UTF-8）”
/// 不一致，用户在宿主菜单里敲入的中文就会在 ReadLine 时被误读成乱码（典型症状：
/// 菜单选「6」回显中文显示成一串 ）。菜单/帮助文案是源码里的字符串常量、不经过
/// 键盘路径，所以看起来正常，只有「读进来」的中文会乱。
///
/// 这里调用 SetConsoleCP / SetConsoleOutputCP 把代码页改成 65001，让控制台把输入
/// 按 UTF-8 编码交付、把输出按 UTF-8 渲染，从而与链路上其余部分（终端 / MCP 的
/// JSON-RPC / 独立 WebAPI 的响应）对齐为 UTF-8。非 Windows（Linux/mac）无需处理。
/// </summary>
internal static partial class ConsoleEncoding
{
    private const uint Utf8CodePage = 65001;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetConsoleCP(uint codePage);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetConsoleOutputCP(uint codePage);

    /// <summary>把当前控制台输入/输出代码页切换到 UTF-8，并同步 .NET 侧编码。</summary>
    public static void EnsureUtf8()
    {
        if (!OperatingSystem.IsWindows())
            return;

        // 输入/输出代码页必须一并切换，缺一不可：前者决定键盘字节如何交付，
        // 后者决定输出如何渲染。
        SetConsoleCP(Utf8CodePage);
        SetConsoleOutputCP(Utf8CodePage);

        // 让 Console.In / Console.Out 用 UTF-8 解释字节（需在首次访问 Console 前调用，
        // 因为其底层 Reader/Writer 是惰性创建、创建后不再跟随属性变化）。
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
    }
}