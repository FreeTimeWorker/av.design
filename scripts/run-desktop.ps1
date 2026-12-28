# 兼容旧入口：转发到 scripts/run-gallery.ps1（Gallery 现为唯一展示工程）。
# 用法：powershell -ExecutionPolicy Bypass -File scripts\run-desktop.ps1 [Gallery 参数...]
$ErrorActionPreference = "Stop"
& (Join-Path $PSScriptRoot "run-gallery.ps1") @args
exit $LASTEXITCODE
