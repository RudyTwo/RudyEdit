#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
command -v dotnet >/dev/null || { echo 'Install the .NET 10 SDK first.' >&2; exit 1; }

dotnet run --project "$ROOT/tests/RudyVim.Core.Tests/RudyVim.Core.Tests.csproj" --configuration Release
dotnet publish "$ROOT/src/RudyVim.Desktop/RudyVim.Desktop.csproj" \
  --configuration Release --runtime linux-x64 --self-contained true \
  -p:PublishSingleFile=true -p:PublishTrimmed=false \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  --output "$ROOT/dist/linux-x64"

test -x "$ROOT/dist/linux-x64/RudyVim" || chmod +x "$ROOT/dist/linux-x64/RudyVim"
if command -v makepkg >/dev/null; then
  (cd "$ROOT/packaging/manjaro" && makepkg -f --noconfirm)
  mkdir -p "$ROOT/dist/installers"
  cp "$ROOT/packaging/manjaro"/*.pkg.tar.zst "$ROOT/dist/installers/"
  echo "Manjaro pacman package built in $ROOT/dist/installers"
else
  echo 'makepkg is not available. Run this script on Manjaro to build the pacman installer.'
fi
