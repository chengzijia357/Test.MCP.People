$ErrorActionPreference = 'Stop'

# 定位仓库根目录（脚本位于 $repoRoot\scripts），后续相对路径均以此为基准
$repoRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repoRoot

Write-Host "== 构建 Test.MCP.People 解决方案 ==" -ForegroundColor Cyan
dotnet build Test.MCP.People.sln -c Release -v q
if ($LASTEXITCODE -ne 0) { throw "构建失败" }
Write-Host "构建成功" -ForegroundColor Green

Write-Host ""
Write-Host "== 启动交互式宿主 Host（stdio 模式，宿主内自动拉起服务器子进程）==" -ForegroundColor Cyan
Write-Host "菜单里也能选 HTTP 模式，但需要先单独启动 Http.Server"
Write-Host ""

dotnet run --project src/Test.MCP.People.Host/Test.MCP.People.Host.csproj -c Release --no-build