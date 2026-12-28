#!/usr/bin/env bash
# 兼容旧入口：转发到 scripts/run-gallery.sh（Gallery 现为唯一展示工程）。
# 用法：bash scripts/run-desktop.sh [Gallery 参数...]
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec bash "$SCRIPT_DIR/run-gallery.sh" "$@"
