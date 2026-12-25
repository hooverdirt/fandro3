#!/bin/bash
# Makes Fandro.app for a Mac with Apple Silicon, and a zip to give to others.
# Run it on a Mac, in any folder:   bash build/make-mac-app.sh
#
# The result is in publish/mac. The zip has the version of the project in its name, or the version
# that you give:                     bash build/make-mac-app.sh 3.0.0-test1

set -euo pipefail
cd "$(dirname "$0")/.."

version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/Fandro.App/Fandro.App.csproj)
zip_version=${1:-$version}
output=publish/mac
app="$output/zip/Fandro.app"

rm -rf "$output"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"

dotnet publish src/Fandro.App -c Release -r osx-arm64 --self-contained \
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true -p:DebugType=none -o "$output/program"

cp "$output/program/Fandro" "$app/Contents/MacOS/Fandro"
chmod +x "$app/Contents/MacOS/Fandro"
cp build/mac/fandro.icns "$app/Contents/Resources/fandro.icns"
sed "s/@VERSION@/$version/" build/mac/Info.plist > "$app/Contents/Info.plist"

# "-" is a signature without a name. macOS doesn't start an app without any signature. Only a paid
# Apple developer account takes away the warning after downloading.
codesign --force --sign - "$app"
codesign --verify --strict "$app"

# ditto keeps the program executable inside the zip
cp LICENSE "$output/zip/LICENSE.txt"
ditto -c -k "$output/zip" "$output/Fandro-$zip_version-macos-arm64.zip"

echo "Made $output/Fandro-$zip_version-macos-arm64.zip"
