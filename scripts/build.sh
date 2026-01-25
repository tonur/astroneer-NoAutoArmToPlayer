#!/bin/bash
# NoAutoArmToPlayer Build Script (Linux/macOS)
# One-stop script: handles setup, extraction, and building
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"
TOOLS_DIR="$PROJECT_DIR/tools"
GAME_FILES_DIR="$PROJECT_DIR/game-files"

# Default game paths
GAME_PAKS="${ASTRONEER_PAKS:-$HOME/.steam/steam/steamapps/common/ASTRONEER/Astro/Content/Paks}"

# ============================================================================
# Setup: Download repak and initialize submodules (skip if already done)
# ============================================================================
setup() {
    echo "=== Checking dependencies ==="
    
    # Initialize submodules if needed
    if [ ! -f "$PROJECT_DIR/lib/UAssetAPI/UAssetAPI/UAsset.cs" ]; then
        echo "Initializing git submodules..."
        cd "$PROJECT_DIR"
        git submodule update --init --recursive
    else
        echo "UAssetAPI submodule: OK"
    fi
    
    # Download repak if needed
    mkdir -p "$TOOLS_DIR"
    if [ ! -f "$TOOLS_DIR/repak" ]; then
        echo "Downloading repak..."
        cd "$TOOLS_DIR"
        curl -sL "https://github.com/trumank/repak/releases/latest/download/repak_cli-x86_64-unknown-linux-gnu.tar.xz" -o repak.tar.xz
        tar -xf repak.tar.xz
        # Handle different archive structures
        if [ -d "repak_cli-x86_64-unknown-linux-gnu" ]; then
            mv repak_cli-x86_64-unknown-linux-gnu/repak .
            rm -rf repak_cli-x86_64-unknown-linux-gnu
        fi
        chmod +x repak
        rm -f repak.tar.xz
        echo "repak: installed"
    else
        echo "repak: OK"
    fi
    
    echo ""
}

# ============================================================================
# Extract: Extract game files from pak (skip if already done)
# ============================================================================
extract() {
    echo "=== Checking game files ==="
    
    EXTRACTED_DIR="$GAME_FILES_DIR/pakchunk0-WindowsNoEditor"
    
    # Check if already extracted
    if [ -d "$EXTRACTED_DIR/Astro/Content/Items" ]; then
        echo "Game files: already extracted"
        echo ""
        return 0
    fi
    
    # Validate game path
    if [ ! -d "$GAME_PAKS" ]; then
        echo "ERROR: Game not found at: $GAME_PAKS"
        echo "Set ASTRONEER_PAKS environment variable to your game's Paks directory"
        exit 1
    fi
    
    PAK_FILE="$GAME_PAKS/pakchunk0-WindowsNoEditor.pak"
    if [ ! -f "$PAK_FILE" ]; then
        echo "ERROR: pakchunk0-WindowsNoEditor.pak not found in $GAME_PAKS"
        exit 1
    fi
    
    echo "Extracting game files..."
    echo "From: $PAK_FILE"
    echo "To: $EXTRACTED_DIR"
    echo "This may take a while..."
    
    mkdir -p "$GAME_FILES_DIR"
    "$TOOLS_DIR/repak" unpack --output "$EXTRACTED_DIR" "$PAK_FILE"
    
    echo "Game files: extracted"
    echo ""
}

# ============================================================================
# Build: Compile and run the mod builder
# ============================================================================
build() {
    echo "=== Building NoAutoArmToPlayer Mod ==="
    
    cd "$PROJECT_DIR/src/UAssetTool"
    dotnet build -c Release -v q
    
    # Run the C# tool which handles modification, packing, and optional install
    dotnet run -c Release --no-build -- build-mod \
        "$GAME_FILES_DIR/pakchunk0-WindowsNoEditor" \
        "$PROJECT_DIR/output" \
        --install "$GAME_PAKS"
}

# ============================================================================
# Main
# ============================================================================
setup
extract
build
