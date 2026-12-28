#!/usr/bin/env bash
# 启动 Av.Design 桌面案例展示（Design.Desktop），用于本地人工复查。
# 用法：bash scripts/run-desktop.sh [Design.Desktop 参数...]
# 可选环境变量：DESIGN_DESKTOP_CONFIG（默认 Debug）
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$ROOT_DIR"

CONFIG="${DESIGN_DESKTOP_CONFIG:-Debug}"

exec dotnet run --project Design.Desktop/Design.Desktop.csproj -c "$CONFIG" -- "$@"
