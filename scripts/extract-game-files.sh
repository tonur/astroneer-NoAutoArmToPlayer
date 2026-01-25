#!/bin/bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"
TOOLS_DIR="$PROJECT_DIR/tools"
GAME_FILES_DIR="$PROJECT_DIR/game-files"

# Game install path (adjust as needed)
GAME_PAKS="${ASTRONEER_PAKS:-/mnt/ssd/SteamLibrary/steamapps/common/ASTRONEER/Astro/Content/Paks}"

echo "=== Extracting Game Files ==="

if [ ! -f "$TOOLS_DIR/repak" ]; then
    echo "ERROR: repak not found. Run ./scripts/setup.sh first"
    exit 1
fi

if [ ! -d "$GAME_PAKS" ]; then
    echo "ERROR: Game paks directory not found: $GAME_PAKS"
    echo "Set ASTRONEER_PAKS environment variable to your game's Paks directory"
    exit 1
fi

PAK_FILE="$GAME_PAKS/pakchunk0-WindowsNoEditor.pak"
if [ ! -f "$PAK_FILE" ]; then
    echo "ERROR: pakchunk0-WindowsNoEditor.pak not found"
    exit 1
fi

mkdir -p "$GAME_FILES_DIR"

echo "Extracting from: $PAK_FILE"
echo "Extracting to: $GAME_FILES_DIR"
echo "This may take a while..."

"$TOOLS_DIR/repak" unpack --output "$GAME_FILES_DIR/pakchunk0-WindowsNoEditor" "$PAK_FILE"

echo ""
echo "=== Extraction Complete ==="
echo "Game files extracted to: $GAME_FILES_DIR/pakchunk0-WindowsNoEditor"
