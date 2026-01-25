# NoAutoArmToPlayer

An Astroneer mod that prevents Auto Arms from inserting items into player inventory slots.

## Current Status

**Partially Working:**
- Backpack Aux slots (shoulder slots) - Auto Arms are blocked
- Backpack Item Slots 1-8 - NOT YET BLOCKED (see modding-findings.md)
- Terrain Tool slots - NOT YET BLOCKED

## Requirements

- .NET 10.0 SDK (or modify UAssetTool.csproj for your version)
- Git (for submodules)
- Linux (scripts are bash-based)
- Astroneer (Steam version)

## Quick Start

```bash
# 1. Clone with submodules
git clone --recursive <repo-url>
cd NoAutoArmToPlayer

# 2. Set up dependencies (downloads repak, initializes submodules)
./scripts/setup.sh

# 3. Extract game files (only needed once)
./scripts/extract-game-files.sh

# 4. Build the mod
./scripts/build.sh

# 5. Build and install directly to game
./scripts/build.sh --install
```

## Project Structure

```
NoAutoArmToPlayer/
├── src/
│   └── UAssetTool/          # C# tool for modifying .uasset files
│       ├── Program.cs
│       └── UAssetTool.csproj
├── lib/
│   └── UAssetAPI/           # Git submodule - UAsset parsing library
├── scripts/
│   ├── setup.sh             # Download dependencies & init submodules
│   ├── extract-game-files.sh # Extract game pak files
│   └── build.sh             # Build the mod
├── lua/                     # Lua mod scripts (experimental)
│   └── main.lua
├── tools/                   # Downloaded tools (repak) - gitignored
├── game-files/              # Extracted game files - gitignored
├── output/                  # Built mod files - gitignored
├── modding-findings.md      # Technical findings
└── README.md
```

## How It Works

The mod modifies `BackpackRail.uasset` to set `bAcceptsInputItems = false` on player inventory slots. This property tells Auto Arms whether they can place items into a slot.

### Technical Details

See `modding-findings.md` for detailed technical findings about Astroneer's slot systems.

## Configuration

Set the `ASTRONEER_PAKS` environment variable to customize the game path:

```bash
export ASTRONEER_PAKS="/path/to/ASTRONEER/Astro/Content/Paks"
```

Default: `/mnt/ssd/SteamLibrary/steamapps/common/ASTRONEER/Astro/Content/Paks`

## Dependencies

- [UAssetAPI](https://github.com/atenfyr/UAssetAPI) - included as git submodule
- [repak](https://github.com/trumank/repak) - downloaded by setup script

## License

This is a fan-made mod for Astroneer. Astroneer is developed by System Era Softworks.
