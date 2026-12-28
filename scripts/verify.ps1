#!/usr/bin/env pwsh
# 一键校验（Windows / PowerShell 7+）：构建 → 全量测试 → 文档注释门禁 → 打包并检查 nupkg 内容。
# 用法：pwsh scripts/verify.ps1
$ErrorActionPreference = 'Stop'

$RootDir = Split-Path -Parent $PSScriptRoot
Set-Location $RootDir

$PackDir = if ($env:PACK_DIR) { $env:PACK_DIR } else { Join-Path $RootDir 'Artifacts/pack' }
$MinComponentDlls = 39

function Invoke-Dotnet {
  param([string[]]$Arguments)
  & dotnet @Arguments
  if ($LASTEXITCODE -ne 0) {
    throw "命令失败（退出码 $LASTEXITCODE）：dotnet $($Arguments -join ' ')"
  }
}

function Write-Step {
  param([string]$Index, [string]$Title)
  Write-Host ''
  Write-Host "==> [$Index/5] $Title"
}

Write-Step 1 'dotnet 环境'
Invoke-Dotnet @('--version')

Write-Step 2 '还原并构建 Design.sln'
Invoke-Dotnet @('restore', 'Design.sln', '--nologo')
Invoke-Dotnet @('build', 'Design.sln', '--nologo', '--no-restore')

Write-Step 3 '全量测试（dotnet test Design.sln）'
Invoke-Dotnet @('test', 'Design.sln', '--nologo', '--no-build')

Write-Step 4 '文档注释门禁（-p:EnforceDocComments=true）'
Invoke-Dotnet @('build', 'Design.sln', '-t:Rebuild', '-p:EnforceDocComments=true', '--nologo')

Write-Step 5 '打包 Av.Design 并检查 nupkg 内容'
if (Test-Path $PackDir) { Remove-Item $PackDir -Recurse -Force }
New-Item -ItemType Directory -Path $PackDir -Force | Out-Null
Invoke-Dotnet @('pack', 'Av.Design/Av.Design.csproj', '-c', 'Release', '-o', $PackDir, '--nologo')

$nupkg = Get-ChildItem -Path $PackDir -Filter 'Av.Design.*.nupkg' |
  Where-Object { $_.Extension -eq '.nupkg' } |
  Select-Object -First 1
if (-not $nupkg) { throw "未在 $PackDir 找到 Av.Design.*.nupkg" }
Write-Host "nupkg: $($nupkg.FullName)"

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($nupkg.FullName)
try {
  $entries = @($zip.Entries | ForEach-Object { $_.FullName -replace '\\', '/' })
}
finally {
  $zip.Dispose()
}

$componentDlls = @($entries | Where-Object {
    $_ -match '^lib/net10\.0/Av\.[^/]+\.dll$' -and $_ -ne 'lib/net10.0/Av.Design.dll'
  })
$docFiles = @($entries | Where-Object { $_ -like 'documentation/*' })
$skillFiles = @($entries | Where-Object { $_ -like 'skill/*' })

Write-Host ("组件 dll: {0} 个（期望 >= {1}）" -f $componentDlls.Count, $MinComponentDlls)
Write-Host ("documentation/ 文件: {0} 个（期望 >= 1）" -f $docFiles.Count)
Write-Host ("skill/ 文件: {0} 个（期望 >= 1）" -f $skillFiles.Count)

if ($componentDlls.Count -lt $MinComponentDlls) {
  throw "nupkg 中组件 dll 数量不足（$($componentDlls.Count) < $MinComponentDlls）"
}
if ($docFiles.Count -lt 1) { throw 'nupkg 缺少 documentation/ 内容' }
if ($skillFiles.Count -lt 1) { throw 'nupkg 缺少 skill/ 内容' }

Write-Host ''
Write-Host '校验全部通过。'
