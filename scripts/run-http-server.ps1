$ErrorActionPreference = 'Stop'

# 定位仓库根目录（脚本位于 $repoRoot\scripts），后续相对路径均以此为基准
Set-Location (Split-Path $PSScriptRoot -Parent)

Write-Host "== 单独启动 HTTP MCP 服务器（Streamable HTTP，端口 7007 /mcp）==" -ForegroundColor Cyan
Write-Host "   之后可在宿主 Host 菜单里选择 2（HTTP）连接本服务器，或用 Samples.Client --http"
Write-Host ""

$env:ASPNETCORE_URLS = "http://localhost:7007"
dotnet run --project src/Test.MCP.People.Http.Server/Test.MCP.People.Http.Server.csproj -c Release --no-build