#Requires -Version 5.1
<#
  ./scripts/smoke.ps1   —— 端到端冒烟：先验证 stdio 全链路，再验证 HTTP 全链路。

  步骤：
    1) 构建解决方案；
    2) 用 Samples.Client 走 stdio（同时拉起服务器子进程 + 客户端）；
    3) 后台启动 Http.Server；
    4) 用 Samples.Client --http 连接并验证；
    5) 清理后台进程。

  成功标志：两段输出末尾均为 "SMOKE_OK"。
#>
$ErrorActionPreference = 'Stop'

# 定位仓库根目录（脚本位于 $repoRoot\scripts），后续相对路径均以此为基准
$repoRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repoRoot

Write-Host "== [1/4] 构建 ==" -ForegroundColor Cyan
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

Write-Host "`n== [2/4] stdio 冒烟 ==" -ForegroundColor Cyan
& dotnet (Join-Path $clientDir 'Test.MCP.People.Samples.Client.dll')
if ($LASTEXITCODE -ne 0) { throw "stdio 冒烟失败" }

Write-Host "`n== [3/4] 启动 HTTP 服务器（端口 7007）==" -ForegroundColor Cyan
$env:ASPNETCORE_URLS = "http://localhost:7007"
$server = Start-Process -FilePath "dotnet" `
    -ArgumentList @('run','--project','src/Test.MCP.People.Http.Server/Test.MCP.People.Http.Server.csproj','-c','Release','--no-build') `
    -PassThru -WindowStyle Hidden
try {
    # 等待监听
    $ready = $false
    for ($i = 0; $i -lt 30; $i++) {
        try {
            $null = Invoke-WebRequest -Uri "http://localhost:7007/health" -UseBasicParsing -TimeoutSec 2
            $ready = $true; break
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $ready) { throw "HTTP 服务器未就绪" }

    Write-Host "`n== [4/4] HTTP 冒烟 ==" -ForegroundColor Cyan
    & dotnet (Join-Path $clientDir 'Test.MCP.People.Samples.Client.dll') --http --url=http://localhost:7007/mcp
    if ($LASTEXITCODE -ne 0) { throw "HTTP 冒烟失败" }
}
finally {
    if ($server -and -not $server.HasExited) { Stop-Process -Id $server.Id -Force }
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
}

Write-Host "`n全部冒烟通过 ✅" -ForegroundColor Green