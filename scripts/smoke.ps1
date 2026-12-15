#Requires -Version 5.1
<#
  ./scripts/smoke.ps1   —— 端到端冒烟：stdio 全链路 + HTTP 全链路。

  步骤：
    1) 构建解决方案；
    2) 后台启动独立 WebApi（端口 8001，供两个 MCP 服务器经 WebApiTools 桥接）；
    3) 用 Samples.Client 走 stdio（同时拉起服务器子进程 + 客户端）；
    4) 后台启动 Http.Server（端口 7007）；
    5) 用 Samples.Client --http 连接并验证；
    6) 清理后台进程。

  成功标志：两段输出末尾均为 "SMOKE_OK"。
#>
$ErrorActionPreference = 'Stop'

function Wait-Http {
    param([string]$Uri, [string]$FailMessage)
    for ($i = 0; $i -lt 30; $i++) {
        try {
            $null = Invoke-WebRequest -Uri $Uri -UseBasicParsing -TimeoutSec 2
            return
        } catch { Start-Sleep -Milliseconds 500 }
    }
    throw $FailMessage
}

# 定位仓库根目录（脚本位于 $repoRoot\scripts），后续相对路径均以此为基准
$repoRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repoRoot

Write-Host "== [1/6] 构建 ==" -ForegroundColor Cyan
dotnet build Test.MCP.People.sln -c Release -v q
if ($LASTEXITCODE -ne 0) { throw "构建失败" }

# stdio 模式需要服务器 DLL 与 Samples.Client 同目录（由脚本显式拷到输出目录）
$clientDir = Join-Path $repoRoot 'src\Test.MCP.People.Samples.Client\bin\Release\net10.0'
$serverDll = Join-Path $repoRoot 'src\Test.MCP.People.Stdio.Server\bin\Release\net10.0\Test.MCP.People.Stdio.Server.dll'
$capDll    = Join-Path $repoRoot 'src\Test.MCP.People.Capabilities\bin\Release\net10.0\Test.MCP.People.Capabilities.dll'
$sharedDll = Join-Path $repoRoot 'src\Test.MCP.People.Shared\bin\Release\net10.0\Test.MCP.People.Shared.dll'

Copy-Item $serverDll $clientDir -Force
Copy-Item $capDll    $clientDir -Force
Copy-Item $sharedDll $clientDir -Force

$webApi  = $null
$mcpHttp = $null
try {
    Write-Host "`n== [2/6] 启动独立 WebApi（端口 8001）==" -ForegroundColor Cyan
    $env:ASPNETCORE_URLS = "http://localhost:8001"
    $webApi = Start-Process -FilePath "dotnet" `
        -ArgumentList @('run','--project','src/Test.MCP.People.WebApi/Test.MCP.People.WebApi.csproj','-c','Release','--no-build') `
        -PassThru -WindowStyle Hidden
    Wait-Http "http://localhost:8001/api/tools/ping" "WebApi 未就绪"
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue

    Write-Host "`n== [3/6] stdio 冒烟 ==" -ForegroundColor Cyan
    & dotnet (Join-Path $clientDir 'Test.MCP.People.Samples.Client.dll')
    if ($LASTEXITCODE -ne 0) { throw "stdio 冒烟失败" }

    Write-Host "`n== [4/6] 启动 HTTP MCP 服务器（端口 7007）==" -ForegroundColor Cyan
    $env:ASPNETCORE_URLS = "http://localhost:7007"
    $mcpHttp = Start-Process -FilePath "dotnet" `
        -ArgumentList @('run','--project','src/Test.MCP.People.Http.Server/Test.MCP.People.Http.Server.csproj','-c','Release','--no-build') `
        -PassThru -WindowStyle Hidden
    Wait-Http "http://localhost:7007/health" "HTTP 服务器未就绪"
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue

    Write-Host "`n== [5/6] HTTP 冒烟 ==" -ForegroundColor Cyan
    & dotnet (Join-Path $clientDir 'Test.MCP.People.Samples.Client.dll') --http --url=http://localhost:7007/mcp
    if ($LASTEXITCODE -ne 0) { throw "HTTP 冒烟失败" }
}
finally {
    Write-Host "`n== [6/6] 清理 ==" -ForegroundColor Cyan
    if ($mcpHttp -and -not $mcpHttp.HasExited) { Stop-Process -Id $mcpHttp.Id -Force }
    if ($webApi  -and -not $webApi.HasExited)  { Stop-Process -Id $webApi.Id  -Force }
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
}

Write-Host "`n全部冒烟通过 ✅" -ForegroundColor Green