$ErrorActionPreference = 'Stop'

# 定位仓库根目录（脚本位于 $repoRoot\scripts），后续相对路径均以此为基准
Set-Location (Split-Path $PSScriptRoot -Parent)

Write-Host "== 启动独立 WebAPI（REST + Swagger，端口 8001）==" -ForegroundColor Cyan
Write-Host "   Swagger UI: http://localhost:8001/swagger"
Write-Host "   OpenAPI:    http://localhost:8001/swagger/v1/swagger.json"
Write-Host "   该服务会被两个 MCP 服务器（stdio / HTTP）经 WebApiTools 桥接成 MCP 工具"
Write-Host ""

$env:ASPNETCORE_URLS = "http://localhost:8001"
dotnet run --project src/Test.MCP.People.WebApi/Test.MCP.People.WebApi.csproj -c Release --no-build