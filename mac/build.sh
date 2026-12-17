#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
case "$(uname -m)" in
  arm64) rid=osx-arm64; label=Apple-Silicon ;;
  x86_64) rid=osx-x64; label=Intel ;;
  *) echo "Build on macOS arm64 or x86_64"; exit 1 ;;
esac
tmp="$(mktemp -d)"
app="$tmp/CementPaws.app"
bin="$app/Contents/MacOS"
mkdir -p "$bin" "$app/Contents/Resources" "$tmp/cat.iconset" dist
cp Info.plist "$app/Contents/"
plutil -lint "$app/Contents/Info.plist"
clang -dynamiclib -O2 -fobjc-arc -mmacosx-version-min=13.0 -framework Cocoa -framework CoreAudio -framework CoreGraphics Platform.m -o "$bin/libPawMac.dylib"
dotnet publish CementPaws.csproj -r "$rid" -c Release --self-contained true -o "$tmp/publish" -p:DebugType=None \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false
# Keep managed data inside the host. Contents/MacOS must only contain signed code.
cp "$tmp/publish/CementPaws" "$tmp/publish/"*.dylib "$bin/"
sips -s format png ../src/cat.ico --out "$tmp/icon.png" >/dev/null
for n in 16 32 128 256 512; do
  sips -z "$n" "$n" "$tmp/icon.png" --out "$tmp/cat.iconset/icon_${n}x${n}.png" >/dev/null
  sips -z "$((n*2))" "$((n*2))" "$tmp/icon.png" --out "$tmp/cat.iconset/icon_${n}x${n}@2x.png" >/dev/null
done
iconutil -c icns "$tmp/cat.iconset" -o "$app/Contents/Resources/cat.icns"
for lib in "$bin"/*.dylib; do codesign --force --sign - "$lib"; done
codesign --force --sign - "$app"
codesign --verify --deep --strict "$app"
"$bin/CementPaws" --self-test
if [[ "${CI:-}" == true ]]; then
  "$bin/CementPaws" --launch-check
  echo "App, taskbar modes and preferences window opened and closed"
fi
ditto -c -k --keepParent "$app" "dist/CementPaws-macOS-$label.zip"
shasum -a 256 "dist/CementPaws-macOS-$label.zip"
