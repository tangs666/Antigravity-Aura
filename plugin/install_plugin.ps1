$ErrorActionPreference = "Stop"

$PluginSrc = Join-Path $PSScriptRoot "antigravity-aura"
$AuraRoot = Split-Path -Parent $PSScriptRoot
$TargetDir = Join-Path $env:USERPROFILE ".gemini\config\plugins\antigravity-aura"

$PythonCmd = (Get-Command python -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source)
if (-not $PythonCmd) {
    $PythonCmd = "python"
}

Write-Host "正在安装 Antigravity Aura 联动插件到: $TargetDir"
New-Item -ItemType Directory -Force -Path $TargetDir | Out-Null
Copy-Item -Path (Join-Path $PluginSrc "*") -Destination $TargetDir -Recurse -Force

$McpConfig = @{
    mcpServers = @{
        aura = @{
            command = $PythonCmd
            args = @("-u", '${PLUGIN_ROOT}/bin/aura_mcp_server.py')
            env = @{
                ANTIGRAVITY_AURA_DIR = $AuraRoot
            }
        }
    }
} | ConvertTo-Json -Depth 5

$McpPath = Join-Path $TargetDir "mcp_config.json"
[System.IO.File]::WriteAllText($McpPath, $McpConfig, [System.Text.UTF8Encoding]::new($false))

Write-Host "插件安装完成！请重启 Antigravity 或在自定义页面查看 antigravity-aura。"
