#!/usr/bin/env bash
# 启动 Av.Design 桌面案例展示（Gallery），用于本地人工复查。
# 用法：bash scripts/run-gallery.sh [Gallery 参数...]
# 可选环境变量：GALLERY_CONFIG（默认 Debug）
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$ROOT_DIR"

CONFIG="${GALLERY_CONFIG:-Debug}"

exec dotnet run --project Gallery/AvGallery.csproj -c "$CONFIG" -- "$@"
