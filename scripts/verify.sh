#!/usr/bin/env bash
# 一键校验：构建 → 全量测试 → 文档注释门禁 → 打包并检查 nupkg 内容 → 展示页截图基线比对。
# 用法：bash scripts/verify.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$ROOT_DIR"

PACK_DIR="${PACK_DIR:-Artifacts/pack}"
MIN_COMPONENT_DLLS=39

step() {
  printf '\n==> [%s/6] %s\n' "$1" "$2"
}

fail() {
  printf 'ERROR: %s\n' "$1" >&2
  exit 1
}

step 1 "dotnet 环境"
dotnet --version

step 2 "还原并构建 Design.sln"
dotnet restore Design.sln --nologo
dotnet build Design.sln --nologo --no-restore

step 3 "全量测试（dotnet test Design.sln）"
dotnet test Design.sln --nologo --no-build

step 4 "文档注释门禁（-p:EnforceDocComments=true）"
dotnet build Design.sln -t:Rebuild -p:EnforceDocComments=true --nologo

step 5 "打包 Av.Design 并检查 nupkg 内容"
rm -rf "$PACK_DIR"
mkdir -p "$PACK_DIR"
dotnet pack Av.Design/Av.Design.csproj -c Release -o "$PACK_DIR" --nologo

NUPKG="$(find "$PACK_DIR" -maxdepth 1 -type f -name 'Av.Design.*.nupkg' -print -quit)"
[ -n "$NUPKG" ] || fail "未在 $PACK_DIR 找到 Av.Design.*.nupkg"
printf 'nupkg: %s\n' "$NUPKG"

CONTENTS="$(unzip -Z1 "$NUPKG")"
DLL_COUNT="$(printf '%s\n' "$CONTENTS" | awk '/^lib\/net10\.0\/Av\.[^\/]+\.dll$/ && $0 != "lib/net10.0/Av.Design.dll" { n++ } END { print n+0 }')"
DOC_COUNT="$(printf '%s\n' "$CONTENTS" | awk '/^documentation\// { n++ } END { print n+0 }')"
SKILL_COUNT="$(printf '%s\n' "$CONTENTS" | awk '/^skill\// { n++ } END { print n+0 }')"

printf '组件 dll: %s 个（期望 >= %s）\n' "$DLL_COUNT" "$MIN_COMPONENT_DLLS"
printf 'documentation/ 文件: %s 个（期望 >= 1）\n' "$DOC_COUNT"
printf 'skill/ 文件: %s 个（期望 >= 1）\n' "$SKILL_COUNT"

[ "$DLL_COUNT" -ge "$MIN_COMPONENT_DLLS" ] || fail "nupkg 中组件 dll 数量不足（$DLL_COUNT < $MIN_COMPONENT_DLLS）"
[ "$DOC_COUNT" -ge 1 ] || fail "nupkg 缺少 documentation/ 内容"
[ "$SKILL_COUNT" -ge 1 ] || fail "nupkg 缺少 skill/ 内容"

step 6 "展示页截图基线比对（Headless，41 页 × 明暗）"
bash scripts/capture-gallery.sh --check

printf '\n校验全部通过。\n'
