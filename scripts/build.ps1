# NoAutoArmToPlayer Build Script (Windows)
# One-stop script: handles setup, extraction, and building
$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectDir = Split-Path -Parent $ScriptDir
$ToolsDir = "$ProjectDir\tools"
$GameFilesDir = "$ProjectDir\game-files"

# Default game paths
$GamePaks = if ($env:ASTRONEER_PAKS) { $env:ASTRONEER_PAKS } else { 
    "${env:ProgramFiles(x86)}\Steam\steamapps\common\ASTRONEER\Astro\Content\Paks"
}

# ============================================================================
# Setup: Download repak and initialize submodules (skip if already done)
# ============================================================================
function Setup {
    Write-Host "=== Checking dependencies ==="
    
    # Initialize submodules if needed
    if (-not (Test-Path "$ProjectDir\lib\UAssetAPI\UAssetAPI\UAsset.cs")) {
        Write-Host "Initializing git submodules..."
        Push-Location $ProjectDir
        git submodule update --init --recursive
        Pop-Location
    } else {
        Write-Host "UAssetAPI submodule: OK"
    }
    
    # Download repak if needed
    if (-not (Test-Path $ToolsDir)) {
        New-Item -ItemType Directory -Path $ToolsDir | Out-Null
    }
    
    if (-not (Test-Path "$ToolsDir\repak.exe")) {
        Write-Host "Downloading repak..."
        $repakUrl = "https://github.com/trumank/repak/releases/latest/download/repak_cli-x86_64-pc-windows-msvc.zip"
        $zipPath = "$ToolsDir\repak.zip"
        
        Invoke-WebRequest -Uri $repakUrl -OutFile $zipPath
        Expand-Archive -Path $zipPath -DestinationPath $ToolsDir -Force
        Remove-Item $zipPath
        
        # Move exe to tools root if nested
        $nestedExe = Get-ChildItem -Path $ToolsDir -Recurse -Filter "repak.exe" | Select-Object -First 1
        if ($nestedExe -and $nestedExe.DirectoryName -ne $ToolsDir) {
            Move-Item $nestedExe.FullName "$ToolsDir\repak.exe"
            # Clean up nested directories
            Get-ChildItem -Path $ToolsDir -Directory | Remove-Item -Recurse -Force
        }
        
        Write-Host "repak: installed"
    } else {
        Write-Host "repak: OK"
    }
    
    Write-Host ""
}

# ============================================================================
# Extract: Extract game files from pak (skip if already done)
# ============================================================================
function Extract {
    Write-Host "=== Checking game files ==="
    
    $ExtractedDir = "$GameFilesDir\pakchunk0-WindowsNoEditor"
    
    # Check if already extracted
    if (Test-Path "$ExtractedDir\Astro\Content\Items") {
        Write-Host "Game files: already extracted"
        Write-Host ""
        return
    }
    
    # Validate game path
    if (-not (Test-Path $GamePaks)) {
        Write-Error "ERROR: Game not found at: $GamePaks"
        Write-Host "Set ASTRONEER_PAKS environment variable to your game's Paks directory"
        exit 1
    }
    
    $PakFile = "$GamePaks\pakchunk0-WindowsNoEditor.pak"
    if (-not (Test-Path $PakFile)) {
        Write-Error "ERROR: pakchunk0-WindowsNoEditor.pak not found in $GamePaks"
        exit 1
    }
    
    Write-Host "Extracting game files..."
    Write-Host "From: $PakFile"
    Write-Host "To: $ExtractedDir"
    Write-Host "This may take a while..."
    
    if (-not (Test-Path $GameFilesDir)) {
        New-Item -ItemType Directory -Path $GameFilesDir | Out-Null
    }
    & "$ToolsDir\repak.exe" unpack --output $ExtractedDir $PakFile
    
    Write-Host "Game files: extracted"
    Write-Host ""
}

# ============================================================================
# Build: Compile and run the mod builder
# ============================================================================
function Build {
    Write-Host "=== Building NoAutoArmToPlayer Mod ==="
    
    Push-Location "$ProjectDir\src\UAssetTool"
    dotnet build -c Release -v q
    
    # Run the C# tool which handles modification, packing, and optional install
    dotnet run -c Release --no-build -- build-mod `
        "$GameFilesDir\pakchunk0-WindowsNoEditor" `
        "$ProjectDir\output" `
        --install $GamePaks
    Pop-Location
}

# ============================================================================
# Main
# ============================================================================
Setup
Extract
Build
