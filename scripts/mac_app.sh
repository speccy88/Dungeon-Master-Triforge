#!/bin/bash
# Produit un lanceur autonome. Le moteur et les ressources du joueur restent externes.
set -euo pipefail
cd "$(dirname "$0")/.."
name="Dungeon Master.app"
version="$(/usr/libexec/PlistBuddy -c "Print :CFBundleShortVersionString" scripts/Info.plist)"
archive="Dungeon-Master-$version.tfmod"
dest="dist/$version"
mkdir -p .triforge "$dest"
if [ -e "$dest/$name" ]; then
    echo "A launcher already exists in $dest. Move it before rebuilding." >&2
    exit 1
fi
python3 -I -B - <<'PY'
import sys
sys.path.insert(0,'scripts')
from profile import BASE, PACKAGE, verify
verify(BASE/'dist'/PACKAGE)
PY
stage="$(mktemp -d "$PWD/.triforge/mac-XXXXXX")"
app="$stage/$name/Contents"
res="$app/Resources"
icons="$stage/DungeonMaster.iconset"
mkdir -p "$app/MacOS" "$res/dist" "$res/scripts" "$icons"
cp scripts/Info.plist "$app"
cp scripts/profile.py scripts/settings.json "$res/scripts/"
cp "dist/$archive" "$res/dist/"
for side in 16 32 128 256 512; do
    magick Package/icon.png -filter Lanczos -resize "${side}x${side}" -strip "PNG32:$icons/icon_${side}x${side}.png"
    large=$((side*2))
    magick Package/icon.png -filter Lanczos -resize "${large}x${large}" -strip "PNG32:$icons/icon_${side}x${side}@2x.png"
done
iconutil -c icns "$icons" -o "$res/DungeonMaster.icns"
xcrun swiftc -O -target arm64-apple-macosx13.0 -module-cache-path "$PWD/.triforge/swift-cache" scripts/Launcher.swift -o "$app/MacOS/DungeonMaster"
plutil -lint "$app/Info.plist"
codesign --force --sign - "$stage/$name"
codesign --verify --strict --verbose=2 "$stage/$name"
mv "$stage/$name" "$dest/"
