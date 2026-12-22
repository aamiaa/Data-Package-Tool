#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

RIDS=("$@")
if [ ${#RIDS[@]} -eq 0 ]; then
  RIDS=(linux-x64 linux-arm64)
fi

DOTNET="${DOTNET:-dotnet}"

for rid in "${RIDS[@]}"; do
  echo "==> Publishing $rid"
  "$DOTNET" publish src-linux/Data-Package-Tool.Linux.csproj \
    -c Release \
    -r "$rid" \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "dist/$rid"
  echo "    -> dist/$rid/Data-Package-Tool-Linux"
done
