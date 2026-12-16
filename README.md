# Test.MCP.People —— MCP 宿主 / 客户端 / 服务器 三层协作演示

一个基于 .NET 10 与官方 [`ModelContextProtocol`](https://www.nuget.org/packages/ModelContextProtocol) SDK 构建的 **MCP（Model Context Protocol）最小可运行示例**。项目用一个「人员信息查询」业务场景，完整演示了 MCP 三层架构——**宿主（Host）**、**客户端（Client）**、**服务器（Server）**——以及 MCP 的三种核心能力：**Tools（工具）**、**Resources（资源）**、**Prompts（提示）**。

同时支持 **stdio** 与 **Streamable HTTP** 两种传输方式，两套服务器复用同一套能力代码，业务代码零改动即可在两种传输间切换。此外还内置了一个**独立 WebAPI 示例项目**（端口 8001，带 Swagger），演示 MCP 服务器如何把下游 REST 服务的能力桥接成 MCP 工具。

---

## 项目定位

| 维度 | 说明 |
| --- | --- |
| 目的 | 演示 MCP 协议的三层协作模型与三类能力，作为理解 MCP 的「最小样例」 |
| 业务 | 人员信息查询：按工号查人、分页搜索、关联画像（跨数据源）、部门统计、慢查询进度 |
| 传输 | stdio（本机子进程）与 Streamable HTTP（远程端点）双模 |
| 特点 | 能力代码复用、业务错误友好转译、进度回传、取消令牌传播、结构化内容（StructuredContent） |

---

## 三层架构

```text
    ┌──────────────────────────────────────────────────────────────┐
    │ Test.MCP.People.Host（宿主）                                 │
    │ 面向最终用户的交互式命令行菜单（真实场景 = AI Agent 运行时）  │
    │ 驱动客户端去发现、调用服务器暴露的能力                        │
    └──────────────────────────────┬───────────────────────────────┘
                                   │ 调用
    ┌──────────────────────────────▼───────────────────────────────┐
    │ Test.MCP.People.Client（客户端 / 中间层）                    │
    │ 封装 stdio / HTTP 两种传输                                   │
    │ 强类型 API：发现工具/资源/提示、调用工具、读取资源、获取提示   │
    │ 把协议对象映射为领域类型（Person、Paged<Person> 等）          │
    └──────────────────────────────┬───────────────────────────────┘
                                   │ MCP 协议（JSON-RPC）
                   ┌───────────────┴───────────────┐
    ┌──────────────▼───────────────┐┌──────────────▼───────────────┐
    │ Test.MCP.People.Stdio.Server ││ Test.MCP.People.Http.Server  │
    │ 传输：stdin / stdout         ││ 传输：Streamable HTTP        │
    │                              ││ 端点：/mcp（7007）           │
    └──────────────┬───────────────┘└──────────────┬───────────────┘
                   └───────────────┬───────────────┘
           ┌───────────────────────▼───────────────────────┐
           │ Test.MCP.People.Capabilities（能力层）        │
           │ PeopleTools / PeopleResources / PeoplePrompts │
           │ （两个 Server 复用）                          │
           └───────────────────────┬───────────────────────┘
           ┌───────────────────────▼───────────────────────┐
           │ Test.MCP.People.Shared（领域层）              │
           │ 领域模型 + 内存仓储 InMemoryPersonRepository  │
           └───────────────────────────────────────────────┘
```

---

## 项目结构

解决方案 `Test.MCP.People.sln` 共含 **8 个项目**：

| 项目 | 类型 | 职责 |
| --- | --- | --- |
| [src/Test.MCP.People.Shared/](src/Test.MCP.People.Shared/) | 类库 | 领域模型（`Person`、`JobLevel`、`PersonProfile` 等）+ 内存仓储 `InMemoryPersonRepository` |
| [src/Test.MCP.People.Client/](src/Test.MCP.People.Client/) | 类库 | MCP 客户端封装 `PeopleMcpClient`，支持 stdio / HTTP 双传输 |
| [src/Test.MCP.People.Capabilities/](src/Test.MCP.People.Capabilities/) | 类库 | MCP 能力定义：Tools / Resources / Prompts（两套服务器复用） |
| [src/Test.MCP.People.Stdio.Server/](src/Test.MCP.People.Stdio.Server/) | 可执行 | stdio 传输的服务器装配 |
| [src/Test.MCP.People.Http.Server/](src/Test.MCP.People.Http.Server/) | ASP.NET Web | Streamable HTTP 传输的服务器装配（`/mcp` + `/health`） |
| [src/Test.MCP.People.WebApi/](src/Test.MCP.People.WebApi/) | ASP.NET Web | 独立 WebAPI 示例（端口 8001，REST + Swagger），被两个 MCP 服务器经 `WebApiTools` 桥接成 MCP 工具 |
| [src/Test.MCP.People.Host/](src/Test.MCP.People.Host/) | 可执行 | 交互式命令行宿主（菜单驱动客户端） |
| [src/Test.MCP.People.Samples.Client/](src/Test.MCP.People.Samples.Client/) | 可执行 | 非交互冒烟客户端（`scripts/smoke.ps1` 的待连端） |

脚本：

| 脚本 | 作用 |
| --- | --- |
| [scripts/run-host.ps1](scripts/run-host.ps1) | 构建 + 启动交互式宿主 Host |
| [scripts/run-http-server.ps1](scripts/run-http-server.ps1) | 单独启动 HTTP 服务器（端口 7007） |
| [scripts/run-webapi.ps1](scripts/run-webapi.ps1) | 单独启动独立 WebAPI（端口 8001，Swagger） |
| [scripts/smoke.ps1](scripts/smoke.ps1) | 端到端冒烟：stdio + HTTP 两条链路一次跑完 |
| [scripts/smoke-semantickernel.ps1](scripts/smoke-semantickernel.ps1) | 单独验证 SK 方式（swagger.json → Plugin）反射出的 4 个工具 |

---

## MCP 能力清单

### Tools（工具 —— 模型的「手」）

| 工具名 | 返回类型 | 说明 |
| --- | --- | --- |
| `get_person_by_id` | `Person`（结构化） | 按工号精确查询；找不到抛 `McpException` 业务错误 |
| `search_people` | `Paged<Person>`（结构化） | 按姓名（模糊）/ 部门（精确）分页搜索 |
| `get_profile` | `PersonProfile`（结构化） | 完整画像，跨「人员」与「职级」两个数据源组装 |
| `department_report` | `string`（纯文本） | 各部门人数统计的文字汇报 |
| `department_headcount` | `Dictionary<string,int>`（结构化） | 各部门人数键值统计 |
| `slow_search` | `string`（纯文本） | 模拟耗时查询，回传 5 次进度事件（演示进度条） |
| `average_age` | `Dictionary<string,object>`（结构化） | 扫描全部员工统计平均年龄（演示取消令牌传播） |
| `ping` | `string`（纯文本） | 健康检查：转发到独立 WebAPI（8001）验证桥接链路可达 |
| `get_current_time` | `string`（纯文本） | 通过独立 WebAPI（8001）获取服务端当前时间 |
| `generate_id` | `Dictionary<string,string>`（结构化） | 通过独立 WebAPI（8001）生成新 ID，返回结构化 JSON |
| `echo` | `string`（纯文本） | 把消息转发给独立 WebAPI（8001）做回显 |

> 结构化内容（`UseStructuredContent = true`）以 JSON 返回给大模型；纯文本方法以文本块返回；进度通过 `IProgress<ProgressNotificationValue>` 回传；取消通过 `CancellationToken` 传播。

`ping` / `get_current_time` / `generate_id` / `echo` 四个工具由 `WebApiTools` 定义：MCP 服务器层把独立的 [Test.MCP.People.WebApi](src/Test.MCP.People.WebApi/)（端口 8001，普通 REST 服务，自带 Swagger）的端点经 `HttpClient` 桥接成 MCP 工具，演示「MCP 服务器作为下游 REST 服务的聚合层」。调用这些工具前需先启动该 WebAPI。

#### 桥接的另一种方式：Semantic Kernel 加载 swagger.json（可选对比实现）

除手写的 `WebApiTools` 外，项目还内置了一条**等价的可选实现** `SemanticKernelOpenApiTools`：用 Semantic Kernel 的 `ImportPluginFromOpenApiAsync` 把 `swagger.json` 反射成一个 Plugin，再经 `McpServerTool.Create(AIFunction)` 桥接成 MCP 工具 —— 正好是你之前贴的 `<Kernel>` + `<WithTools(KernelPluginCollection)>` 方案的落地版。

两种方式互斥（工具名会冲突），由环境变量切换，两套服务器（stdio / HTTP）均支持：

```powershell
# 默认：手写 HttpClient 桥接（工具名 ping / get_current_time / generate_id / echo）
# （什么都不用设）

# 切换：SK 自动反射（工具名被 SK 加了插件名前缀 webapi_*）
$env:MCP_WEBAPI_BRIDGE = 'semantic-kernel'
```

差异一览：

| 维度 | `WebApiTools`（默认） | `SemanticKernelOpenApiTools` |
| --- | --- | --- |
| 工具来源 | 手写 `[McpServerTool]` 方法 + `HttpClient` | `swagger.json` 反射成 Plugin |
| 工具名 | 固定：`ping` / `get_current_time` / … | `webapi_GetApiToolsPing` / …（`插件名_` + HttpMethod + 路径，确定性派生） |
| 新增端点 | 每个端点手写一个方法 | 零改动，重启自动出现 |
| 依赖 | 仅 MCP SDK | 额外 `Microsoft.SemanticKernel` + `Plugins.OpenApi`（实验性 `SKEXP0040`） |
| 启动 | 懒连接（调用时才连下游） | 启动时同步拉取 swagger.json（需先启动 8001） |

冒烟脚本：[scripts/smoke-semantickernel.ps1](scripts/smoke-semantickernel.ps1)（单独验证 SK 模式的 4 个反射工具）。默认的 [scripts/smoke.ps1](scripts/smoke.ps1) 仍走 `WebApiTools`。

### Resources（资源 —— 模型的「眼睛」）

| 资源 URI | MIME 类型 | 说明 |
| --- | --- | --- |
| `people://all` | `application/json` | 全部员工名录（JSON 数组） |
| `people://{id}` | `application/json` | 单个员工（URI 模板，路径段绑定到参数） |
| `people://stats` | `application/json` | 各部门人数统计 |
| `companies://about` | `text/plain` | 公司简介纯文本 |

### Prompts（提示 —— 可复用的「操作手册」）

| 提示名 | 说明 |
| --- | --- |
| `introduce-person` | 单消息提示：生成「一句话介绍某位员工」的话术 |
| `review-profile` | 多消息（few-shot）提示：User + Assistant 预填回复 |

---

## 技术栈与依赖

- **运行时 / SDK**：.NET 10（`global.json` 锁定 `10.0.404`，`rollForward: latestPatch`）
- **MCP SDK**：`ModelContextProtocol` 2.4.1（客户端 / stdio 服务器 / 能力层）
- **ASP.NET 侧**：`ModelContextProtocol.AspNetCore` 2.4.1（HTTP 服务器）
- **Swagger**：`Swashbuckle.AspNetCore` 10.2.3（独立 WebAPI 的 OpenAPI 文档）
- **Semantic Kernel（可选）**：`Microsoft.SemanticKernel` + `Microsoft.SemanticKernel.Plugins.OpenApi` 1.47.0（swagger.json → Plugin 桥接，实验性 `SKEXP0040`）
- **DI**：`Microsoft.Extensions.DependencyInjection` 10.0.2
- **语言特性**：C# `latest`、`Nullable` 启用、`ImplicitUsings` 启用

---

## 环境要求

1. 已安装 **.NET 10 SDK**（`global.json` 锁定版本 `10.0.404`，`rollForward: latestPatch`）。
2. **Windows 环境**（脚本为 PowerShell；bash 下可直接 `dotnet` 跑 DLL）。
3. PowerShell 5.1 或 7 均可——`scripts/` 下脚本已统一为**带 BOM 的 UTF-8** 编码，Windows PowerShell 5.1 也能正确解析中文（推荐 Python/终端里直接用 `powershell -File` 或 `pwsh -File`）。

---

## 快速开始

```bash
# 1. 构建
dotnet build Test.MCP.People.sln -c Release

# 2. 一键端到端冒烟（stdio + HTTP 两链路一次跑完）
pwsh -File scripts/smoke.ps1

# 3. 启动交互式宿主（交互菜单）
pwsh -File scripts/run-host.ps1
```

---

## 详细测试步骤与命令

### 一、构建

```bash
cd Test.MCP.People
dotnet build Test.MCP.People.sln -c Release
```

**预期**：显示「0 个警告、0 个错误」。

---

### 二、方式一：一键脚本（推荐）

#### [1] 构建

```bash
dotnet build Test.MCP.People.sln -c Release
```

#### [2] 交互式宿主（stdio 自动拉起服务器子进程）

```powershell
powershell -File scripts/run-host.ps1
# 菜单输入 1 = stdio，输入 2 = HTTP（需先启动 HTTP 服务器）
```

> 脚本已带 BOM，Windows PowerShell 5.1 下可直接运行；如遇报错改用 `pwsh -File scripts/run-host.ps1`。

#### [3] 启动 HTTP 服务器（单独）

```powershell
powershell -File scripts/run-http-server.ps1
# 监听 http://localhost:7007/mcp
```

#### [4] 启动独立 WebAPI（单独，供桥接工具调用）

```powershell
powershell -File scripts/run-webapi.ps1
# Swagger UI: http://localhost:8001/swagger
# OpenAPI:    http://localhost:8001/swagger/v1/swagger.json
```

> 两个 MCP 服务器（stdio / HTTP）都通过 `WebApiTools` 桥接了这个服务的 REST 能力，
> 所以在宿主菜单里选「6. 独立 WebApi 桥接演示」或跑冒烟前，需保证它已启动。

#### [5] 端到端冒烟（stdio + HTTP 两条链路一次跑完，会自动拉起 WebAPI）

```powershell
pwsh -File scripts/smoke.ps1
# pwsh 安装：winget install --id Microsoft.PowerShell --source winget
```

> **注意**：`scripts/smoke.ps1` 已带 BOM（UTF-8），可在 Windows PowerShell 5.1 下直接运行；仍建议 `pwsh -File scripts/smoke.ps1`。

---

### 三、方式二：手动逐步验证

#### 步骤 1 —— 构建

```bash
cd Test.MCP.People
dotnet build Test.MCP.People.sln -c Release -v q
```

#### 步骤 2 —— stdio 全链路冒烟

```bash
# Samples.Client 默认走 stdio，会自动拉起服务器子进程
dotnet src/Test.MCP.People.Samples.Client/bin/Release/net10.0/Test.MCP.People.Samples.Client.dll
```

**冒烟输出预期末尾**：

```text
[smoke] discovered tools=11 resources=3 prompts=2
...（person / search / profile / headcount / slow_search / resource / prompt / webapi ping / now / echo / generate-id）
SMOKE_OK
```

> 注意：stdio 模式要求服务器 DLL 与 `Test.MCP.People.Samples.Client.dll` 位于同一目录（`scripts/smoke.ps1` 会自动拷贝 `Test.MCP.People.Stdio.Server.dll`、`Test.MCP.People.Capabilities.dll`、`Test.MCP.People.Shared.dll`）。手动运行时若报「找不到 Test.MCP.People.Stdio.Server.dll」，先执行一次拷贝或直接用 `scripts/smoke.ps1`。
>
> 由于工具 `ping` / `get_current_time` / `generate_id` / `echo` 会转发到独立 WebAPI（8001），手动冒烟前需先启动它（见 [4]），否则这些工具会返回「无法连接独立 WebApi」的业务错误。

#### 步骤 3 —— HTTP 全链路冒烟

**终端 A** 前提：启动服务器：

```bash
ASPNETCORE_URLS="http://localhost:7007" dotnet src/Test.MCP.People.Http.Server/bin/Release/net10.0/Test.MCP.People.Http.Server.dll
```

**终端 B** 先探活（/health），再冒烟：

```bash
curl -s http://localhost:7007/health
# 预期：{"status":"ok","server":"Test.MCP.People.Http.Server"}

dotnet src/Test.MCP.People.Samples.Client/bin/Release/net10.0/Test.MCP.People.Samples.Client.dll --http --url=http://localhost:7007/mcp
# 预期末尾：SMOKE_OK
```

---

### 四、冒烟覆盖的能力清单（两条链路均验证）

| # | 能力 | 对应工具 / 资源 / 提示 |
| --- | --- | --- |
| 1 | 能力发现 | `tools/list`、`resources/list`、`prompts/list` |
| 2 | 按工号查询 | `get_person_by_id`（结构化 `Person`） |
| 3 | 业务错误转译 | 查 `X999` → 抛 `McpClientException`（友好展示，不泄漏堆栈） |
| 4 | 分页搜索 | `search_people` |
| 5 | 关联画像 | `get_profile`（跨两个数据源组装） |
| 6 | 结构化统计 | `department_headcount` |
| 7 | 慢查询进度 | `slow_search`（5 次进度事件 + 纯文本结果） |
| 8 | 资源读取 | `people://all` |
| 9 | 提示获取 | `introduce-person` |
| 10 | WebAPI 桥接 | `ping` / `get_current_time` / `echo` / `generate_id`（转发到独立 WebAPI 8001） |

---

## 独立 WebAPI 项目（Test.MCP.People.WebApi）

一个与 MCP 服务器解耦的普通 ASP.NET Core Web 服务，端口 **8001**，支持 **Swagger**：

- Swagger UI：`http://localhost:8001/swagger`
- OpenAPI JSON：`http://localhost:8001/swagger/v1/swagger.json`
- 端点：`GET /api/tools/ping`、`/api/tools/now`、`/api/tools/generate-id`、`/api/tools/echo`

它本身不感知 MCP；两个 MCP 服务器通过 [WebApiTools.cs](src/Test.MCP.People.Capabilities/WebApiTools.cs) 里的 `HttpClient` 把这些端点桥接成 MCP 工具（`ping` / `get_current_time` / `generate_id` / `echo`），从而演示「MCP 服务器作为下游 REST 服务的聚合层」。

启动：`pwsh -File scripts/run-webapi.ps1`（或 `ASPNETCORE_URLS=http://localhost:8001 dotnet run --project src/Test.MCP.People.WebApi`）。

---

## 常见问题

1. **脚本中文乱码 / 解析报错**：`scripts/*.ps1` 已统一为带 BOM 的 UTF-8，Windows PowerShell 5.1 / 7 均可正常解析；如编辑器另存后丢失 BOM，重新补 BOM 或用 `pwsh -File` 运行。
2. **手动跑 stdio 冒烟报「找不到 Test.MCP.People.Stdio.Server.dll」**：确认已 `dotnet build`，并确保服务器 DLL 与 `Test.MCP.People.Samples.Client.dll` 同目录；或直接 `pwsh -File scripts/smoke.ps1`（脚本会自动拷贝）。
3. **HTTP 429 / 连接失败**：确认 HTTP 服务器已启动、`/health` 返回 ok，且客户端 `--url` 与 `MapMcp` 端点一致（`http://localhost:7007/mcp`）。
4. **端口占用**：修改 `ASPNETCORE_URLS` 或 [launchSettings.json](src/Test.MCP.People.Http.Server/Properties/launchSettings.json) 中的 `7007` 端口。
5. **桥接工具报「无法连接独立 WebApi」**：确认独立 WebAPI 已在 8001 端口启动（`pwsh -File scripts/run-webapi.ps1`），并核对 [WebApiTools.cs](src/Test.MCP.People.Capabilities/WebApiTools.cs) 中的 `BaseUrl`。