#!/bin/bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"
TOOLS_DIR="$PROJECT_DIR/tools"

echo "=== Setting up dependencies ==="

# Initialize submodules (UAssetAPI)
echo "Initializing git submodules..."
cd "$PROJECT_DIR"
git submodule update --init --recursive

mkdir -p "$TOOLS_DIR"

# Download repak if not present
if [ ! -f "$TOOLS_DIR/repak" ]; then
    echo "Downloading repak..."
    cd "$TOOLS_DIR"
    curl -sL "https://github.com/trumank/repak/releases/latest/download/repak_cli-x86_64-unknown-linux-gnu.tar.xz" -o repak.tar.xz
    tar -xf repak.tar.xz
    mv repak_cli-x86_64-unknown-linux-gnu/repak .
    chmod +x repak
    rm -rf repak_cli-x86_64-unknown-linux-gnu repak.tar.xz
    echo "repak installed"
else
    echo "repak already installed"
fi

echo ""
echo "=== Setup Complete ==="
echo ""
echo "Next steps:"
echo "1. Extract game files: ./scripts/extract-game-files.sh"
echo "2. Build the mod: ./scripts/build.sh"
