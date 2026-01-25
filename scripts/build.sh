#!/bin/bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"

# Paths
UASSET_TOOL="$PROJECT_DIR/src/UAssetTool"
REPAK="$PROJECT_DIR/tools/repak"
OUTPUT_DIR="$PROJECT_DIR/output"
GAME_FILES="$PROJECT_DIR/game-files"

# Game install path (adjust as needed)
GAME_PAKS="${ASTRONEER_PAKS:-/mnt/ssd/SteamLibrary/steamapps/common/ASTRONEER/Astro/Content/Paks}"

echo "=== NoAutoArmToPlayer Mod Builder ==="
echo ""

# Check dependencies
if [ ! -f "$REPAK" ]; then
    echo "ERROR: repak not found at $REPAK"
    echo "Run: ./scripts/setup.sh to download dependencies"
    exit 1
fi

if [ ! -d "$PROJECT_DIR/lib/UAssetAPI" ]; then
    echo "ERROR: UAssetAPI submodule not initialized"
    echo "Run: ./scripts/setup.sh to initialize submodules"
    exit 1
fi

# Build the C# tool
echo "Building UAssetTool..."
cd "$UASSET_TOOL"
dotnet build -c Release -v q

# Clean and create output directory
echo "Preparing output directory..."
rm -rf "$OUTPUT_DIR/pak-content"
mkdir -p "$OUTPUT_DIR/pak-content/Astro/Content/Items"
mkdir -p "$OUTPUT_DIR/pak-content/Astro/Content/Slots"
mkdir -p "$OUTPUT_DIR/pak-content/Astro/Content/Components_Small"

# Check for source files
BACKPACK_RAIL="$GAME_FILES/pakchunk0-WindowsNoEditor/Astro/Content/Items/BackpackRail.uasset"
if [ ! -f "$BACKPACK_RAIL" ]; then
    echo "ERROR: BackpackRail.uasset not found at $BACKPACK_RAIL"
    echo "Extract game files first using: ./scripts/extract-game-files.sh"
    exit 1
fi

POWER_SLOT_GENERIC="$GAME_FILES/pakchunk0-WindowsNoEditor/Astro/Content/Slots/PowerSlotGeneric.uasset"
if [ ! -f "$POWER_SLOT_GENERIC" ]; then
    echo "ERROR: PowerSlotGeneric.uasset not found at $POWER_SLOT_GENERIC"
    echo "Extract game files first using: ./scripts/extract-game-files.sh"
    exit 1
fi

# Modify BackpackRail (for aux slots)
echo "Modifying BackpackRail.uasset (aux slots)..."
dotnet run -c Release --no-build -- disable-input \
    "$BACKPACK_RAIL" \
    "$OUTPUT_DIR/pak-content/Astro/Content/Items/BackpackRail.uasset"

# Modify PowerSlotGeneric CDO (for item slots 1-8) - testing if CDO override works
echo "Modifying PowerSlotGeneric.uasset (CDO)..."
dotnet run -c Release --no-build -- disable-input \
    "$POWER_SLOT_GENERIC" \
    "$OUTPUT_DIR/pak-content/Astro/Content/Slots/PowerSlotGeneric.uasset"

# Modify SmallDeform (terrain tool) augment slots
SMALL_DEFORM="$GAME_FILES/pakchunk0-WindowsNoEditor/Astro/Content/Components_Small/SmallDeform.uasset"
if [ -f "$SMALL_DEFORM" ]; then
    echo "Modifying SmallDeform.uasset (terrain tool augment slots)..."
    dotnet run -c Release --no-build -- disable-terrain-tool \
        "$SMALL_DEFORM" \
        "$OUTPUT_DIR/pak-content/Astro/Content/Components_Small/SmallDeform.uasset"
else
    echo "WARNING: SmallDeform.uasset not found, skipping terrain tool mod"
fi

# Clean up any non-asset files that might have been generated
echo "Cleaning up non-asset files..."
find "$OUTPUT_DIR/pak-content" -name "*.json" -delete 2>/dev/null || true
find "$OUTPUT_DIR/pak-content" -name "*_dump*" -delete 2>/dev/null || true

# Pack the mod
echo "Packing mod..."
cd "$OUTPUT_DIR/pak-content"
rm -f "$OUTPUT_DIR/NoAutoArmToPlayer_P.pak"
"$REPAK" pack --version V11 --compression Zlib -p 472631949 . "$OUTPUT_DIR/NoAutoArmToPlayer_P.pak"

echo ""
echo "=== Build Complete ==="
echo "Output: $OUTPUT_DIR/NoAutoArmToPlayer_P.pak"
echo ""

# Optionally install
if [ "$1" = "--install" ]; then
    if [ -d "$GAME_PAKS" ]; then
        echo "Installing to game..."
        cp "$OUTPUT_DIR/NoAutoArmToPlayer_P.pak" "$GAME_PAKS/"
        echo "Installed to: $GAME_PAKS/NoAutoArmToPlayer_P.pak"
    else
        echo "WARNING: Game paks directory not found: $GAME_PAKS"
        echo "Set ASTRONEER_PAKS environment variable to your game's Paks directory"
    fi
fi
