#!/usr/bin/env bash
# Gallery 展示页自动截图基线（Headless，41 页 × 明暗两套）。
# 用法：
#   bash scripts/capture-gallery.sh           采集截图到 Artifacts/showcase 并更新 tools/GalleryShots/baseline.json
#   bash scripts/capture-gallery.sh --check   重新渲染并与基线网格比对（失败退出码 1）
# 可选环境变量：SHOWCASE_SHOTS_CONFIG（默认 Debug）
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$ROOT_DIR"

CONFIG="${SHOWCASE_SHOTS_CONFIG:-Debug}"
BASELINE="tools/GalleryShots/baseline.json"
OUT_DIR="${SHOWCASE_SHOTS_OUT:-Artifacts/showcase}"

dotnet build tools/GalleryShots/GalleryShots.csproj -c "$CONFIG" --nologo

if [ "${1:-}" = "--check" ]; then
  SHOTS_CHECK="$BASELINE" dotnet run --project tools/GalleryShots/GalleryShots.csproj -c "$CONFIG" --no-build -- "$OUT_DIR"
else
  SHOTS_BASELINE="$BASELINE" dotnet run --project tools/GalleryShots/GalleryShots.csproj -c "$CONFIG" --no-build -- "$OUT_DIR"
fi
