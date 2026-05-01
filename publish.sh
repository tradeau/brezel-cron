#!/usr/bin/env bash
set -euo pipefail

# cross-AOT from Fedora to arm64 (kringel) is a pain - compiler toolchain issues.
# easier to just build on kringel itself (native arm64):
#   ssh kringel 'cd ~/brezel-cron && git pull && bash publish.sh'
#
# local linux-x64 build (for testing the AOT output):
#   bash publish.sh linux-x64

RID="${1:-linux-arm64}"

echo "publishing for $RID ..."
dotnet publish src/Brezel/Brezel.csproj \
    -r "$RID" \
    -c Release \
    --self-contained true \
    -o "dist/$RID"

echo "done: dist/$RID/brezel"
