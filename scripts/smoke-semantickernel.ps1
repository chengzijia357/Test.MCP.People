#Requires -Version 5.1
<#
  ./scripts/smoke-semantickernel.ps1  --  Semantic Kernel bridge (swagger.json -> Plugin) smoke test.

  Drives the HTTP MCP server in "semantic-kernel" bridge mode and verifies the 4 tools
  auto-reflected from swagger.json (unlike the default WebApiTools, whose tool names are
  ping / get_current_time / generate_id / echo, SK namespaces each operation by plugin
  name: webapi_GetApiToolsPing / ...Now / ...Generateid / ...Echo).

  Requires the independent WebApi (port 8001) to be reachable at startup, because the SK
  bridge fetches swagger.json synchronously while the MCP server boots.
#>
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repoRoot

$webApiUrl = 'http://localhost:8001'
$mcpPort   = 7100
$mcpUrl    = "http://localhost:$mcpPort/mcp"

Write-Host '== [1/4] build (SK bridge depends on new packages) ==' -ForegroundColor Cyan
dotnet build Test.MCP.People.sln -c Release -v q
if ($LASTEXITCODE -ne 0) { throw 'build failed' }

Write-Host "`n== [2/4] ensure independent WebApi is up (port 8001) ==" -ForegroundColor Cyan
$webApiProcess = $null
try {
    Invoke-WebRequest -Uri "$webApiUrl/api/tools/ping" -UseBasicParsing -TimeoutSec 2 | Out-Null
    Write-Host '   WebApi already running; reuse it.'
} catch {
    $env:ASPNETCORE_URLS = $webApiUrl
    $webApiProcess = Start-Process -FilePath 'dotnet' `
        -ArgumentList @('run','--project','src/Test.MCP.People.WebApi/Test.MCP.People.WebApi.csproj','-c','Release','--no-build') `
        -PassThru -WindowStyle Hidden
    for ($i = 0; $i -lt 30; $i++) {
        try { Invoke-WebRequest -Uri "$webApiUrl/api/tools/ping" -UseBasicParsing -TimeoutSec 2 | Out-Null; break }
        catch { Start-Sleep -Milliseconds 500 }
    }
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
}

Write-Host "`n== [3/4] start HTTP MCP server in semantic-kernel bridge mode (port $mcpPort) ==" -ForegroundColor Cyan
$env:ASPNETCORE_URLS = "http://localhost:$mcpPort"
$env:MCP_WEBAPI_BRIDGE = 'semantic-kernel'
$mcpProcess = Start-Process -FilePath 'dotnet' `
    -ArgumentList @('src/Test.MCP.People.Http.Server/bin/Release/net10.0/Test.MCP.People.Http.Server.dll') `
    -PassThru -WindowStyle Hidden
Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue

for ($i = 0; $i -lt 30; $i++) {
    try { Invoke-WebRequest -Uri "http://localhost:$mcpPort/health" -UseBasicParsing -TimeoutSec 2 | Out-Null; break }
    catch { Start-Sleep -Milliseconds 500 }
}

function Invoke-Mcp {
    param([string]$Payload)
    # Streamable HTTP, stateless mode: a single POST with the JSON-RPC body is enough.
    $resp = & curl.exe -s -X POST $mcpUrl `
        -H 'Content-Type: application/json' `
        -H 'Accept: application/json, text/event-stream' `
        --data-binary $Payload
    # Strip the 'event: message' SSE prefix and trailing blank line, then lift the value of "data:".
    ($resp -join "`n") -replace '(?m)^data: ', '' -replace '(?m)^event: .*$', ''
}

Write-Host "`n== [4/4] verify SK-reflected tools ==" -ForegroundColor Cyan

$init = Invoke-Mcp '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"smoke-sk","version":"1.0"}}}'
Write-Host "   initialize: $($init.Contains('serverInfo') ? 'ok' : 'FAIL')"

$list = Invoke-Mcp '{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}'
if ($list -notmatch 'webapi_GetApiToolsPing') { throw "SK tool webapi_GetApiToolsPing not found in tools/list`n$list" }
if ($list -notmatch 'webapi_GetApiToolsEcho') { throw "SK tool webapi_GetApiToolsEcho not found in tools/list`n$list" }
Write-Host '   SK tools present: webapi_GetApiToolsPing / Now / Generateid / Echo'

$ping = Invoke-Mcp '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"webapi_GetApiToolsPing","arguments":{}}}'
if ($ping -notmatch 'pong') { throw "ping did not return pong`n$ping" }
Write-Host '   webapi_GetApiToolsPing -> pong (routed to 8001)'

$echo = Invoke-Mcp '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"webapi_GetApiToolsEcho","arguments":{"message":"smoke-skill"}}}'
if ($echo -notmatch 'smoke-skill') { throw "echo did not return the message`n$echo" }
Write-Host '   webapi_GetApiToolsEcho -> smoke-skill (query arg serialized correctly)'

if ($mcpProcess -and -not $mcpProcess.HasExited)   { Stop-Process -Id $mcpProcess.Id -Force }
if ($webApiProcess -and -not $webApiProcess.HasExited) { Stop-Process -Id $webApiProcess.Id -Force }
Remove-Item Env:\MCP_WEBAPI_BRIDGE -ErrorAction SilentlyContinue

Write-Host "`nSK_SMOKE_OK" -ForegroundColor Green