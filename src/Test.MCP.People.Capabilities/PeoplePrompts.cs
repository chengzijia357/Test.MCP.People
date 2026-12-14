using System.ComponentModel;
using Test.MCP.People.Shared;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Test.MCP.People.Capabilities;

/// <summary>
/// 以 MCP「提示(Prompts)」的形式暴露可复用的提示模板。
///
/// 与工具不同，提示是「服务器托管、返回消息内容」的产物，适合固定的话术、审核清单、
/// 系统人设等。这里演示多消息（User/Assistant 多轮）与带参数模板。
/// </summary>
[McpServerPromptType]
public sealed class PeoplePrompts
{
    private readonly IPersonRepository _repo;
    public PeoplePrompts(IPersonRepository repository) => _repo = repository;

    /// <summary>单条用户消息的简单提示。</summary>
    [McpServerPrompt(Name = "introduce-person")]
    [Description("生成「一句话介绍某位员工」的提示词。")]
    public GetPromptResult IntroducePerson(
        [Description("员工工号")] string id)
    {
        var p = _repo.FindById(id) ?? throw new McpException($"未找到工号为 {id} 的员工");
        return new GetPromptResult
        {
            Description = "一句话介绍员工",
            Messages =
            {
                new PromptMessage
                {
                    Role = Role.User,
                    Content = new TextContentBlock
                    {
                        Text = $"请用一句话介绍 {p.Department} {p.Name}（工号 {p.Id}，{p.Age} 岁）。",
                    },
                },
            },
        };
    }

    /// <summary>多轮示例：先系统式用户消息，再预填助手回复，模拟 few-shot。</summary>
    [McpServerPrompt(Name = "review-profile")]
    [Description("示例：如何审阅一份员工画像（few-shot 多消息提示）。")]
    public GetPromptResult ReviewProfile(
        [Description("员工工号")] string id)
    {
        var p = _repo.FindById(id) ?? throw new McpException($"未找到工号为 {id} 的员工");
        return new GetPromptResult
        {
            Description = "审阅画像的 few-shot 提示",
            Messages =
            {
                new PromptMessage
                {
                    Role = Role.User,
                    Content = new TextContentBlock
                    {
                        Text = $"请审阅员工 {p.Name} 的画像，指出潜在风险，并引用数据。",
                    },
                },
                new PromptMessage
                {
                    Role = Role.Assistant,
                    Content = new TextContentBlock
                    {
                        Text = "好的，我将按「薪酬合规、职级匹配、部门建议」三个维度给出审阅意见。",
                    },
                },
            },
        };
    }
}