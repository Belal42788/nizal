#!/usr/bin/env bash
# One command to rebuild the debug APK. Run from anywhere.
set -e
cd "$(dirname "$0")/.."

DOTNET_ROOT="${DOTNET_ROOT:-$HOME/nizal/toolchain/dotnet}"
GODOT="${GODOT:-$HOME/nizal/toolchain/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64}"
export DOTNET_ROOT
export PATH="$DOTNET_ROOT:$PATH"

echo "== dotnet build =="
dotnet build -c Debug -v quiet --nologo

echo "== export debug apk =="
"$GODOT" --headless --path . --export-debug Android nizal-debug.apk
ls -la nizal-debug.apk
