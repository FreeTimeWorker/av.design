# 启动 Av.Design 桌面案例展示（Design.Desktop），用于本地人工复查。
# 用法：powershell -ExecutionPolicy Bypass -File scripts\run-desktop.ps1 [Design.Desktop 参数...]
param(
    [string]$Configuration = "Debug",
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$AppArgs
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$runArgs = @("run", "--project", "Design.Desktop/Design.Desktop.csproj", "-c", $Configuration, "--")
if ($AppArgs) {
    $runArgs += $AppArgs
}

& dotnet @runArgs
exit $LASTEXITCODE
