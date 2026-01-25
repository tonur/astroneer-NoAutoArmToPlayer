// NoAutoArmToPlayer - UAsset Modification Tool
// Prevents Auto Arms from depositing items into player inventory slots in Astroneer
//
// This tool modifies two game assets:
// 1. BackpackRail.uasset - Blocks deposits to Item Slots 1-8 and Aux (shoulder) slots
// 2. SmallDeform.uasset - Blocks deposits to Terrain Tool augment slots
//
// Usage: dotnet run -- build-mod <game-files-dir> <output-dir> [--install <paks-dir>]

class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            PrintUsage();
            return 1;
        }

        string command = args[0];

        try
        {
            if (command == "build-mod" && args.Length >= 3)
            {
                string gameFilesDir = args[1];
                string outputDir = args[2];
                string? installDir = null;
                
                // Parse --install flag
                for (int i = 3; i < args.Length; i++)
                {
                    if (args[i] == "--install" && i + 1 < args.Length)
                    {
                        installDir = args[i + 1];
                        break;
                    }
                }
                
                return BuildAndInstall(gameFilesDir, outputDir, installDir);
            }
            else
            {
                PrintUsage();
                return 1;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Orchestrates the full build process: modify assets, pack, and optionally install.
    /// </summary>
    static int BuildAndInstall(string gameFilesDir, string outputDir, string? installDir)
    {
        Console.WriteLine("=== Building NoAutoArmToPlayer Mod ===");
        Console.WriteLine();

        // Step 1: Scaffold output folder structure
        string modContentDir = ModPacker.ScaffoldOutputFolder(outputDir);

        // Step 2: Modify game assets
        int modifiedFiles = ModBuilder.BuildMod(gameFilesDir, modContentDir);
        if (modifiedFiles < 0)
        {
            return 1;
        }

        Console.WriteLine();

        // Step 3: Pack the mod using repak
        string pakPath = Path.Combine(outputDir, ModPacker.MOD_PAK_NAME);
        if (!ModPacker.PackMod(modContentDir, pakPath))
        {
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine($"=== Build Complete ===");
        Console.WriteLine($"Output: {pakPath}");

        // Step 4: Install if requested
        if (installDir != null)
        {
            InstallMod(pakPath, installDir);
        }

        return 0;
    }

    static void PrintUsage()
    {
        Console.WriteLine("NoAutoArmToPlayer - UAsset Modification Tool");
        Console.WriteLine();
        Console.WriteLine("Usage: UAssetTool build-mod <game-files-dir> <output-dir> [--install <paks-dir>]");
        Console.WriteLine();
        Console.WriteLine("Arguments:");
        Console.WriteLine("  game-files-dir  Path to extracted game files (pakchunk0-WindowsNoEditor)");
        Console.WriteLine("  output-dir      Path to write modified assets and final pak");
        Console.WriteLine("  --install       Optional: copy pak to game Paks directory after build");
        Console.WriteLine();
        Console.WriteLine("Example:");
        Console.WriteLine("  UAssetTool build-mod ./game-files/pakchunk0-WindowsNoEditor ./output");
        Console.WriteLine("  UAssetTool build-mod ./game-files/pakchunk0-WindowsNoEditor ./output --install /path/to/Paks");
    }

    /// <summary>
    /// Copies the pak file to the game's Paks directory.
    /// </summary>
    static void InstallMod(string pakPath, string paksDir)
    {
        if (!Directory.Exists(paksDir))
        {
            Console.WriteLine($"WARNING: Install directory not found: {paksDir}");
            return;
        }

        string destPath = Path.Combine(paksDir, ModPacker.MOD_PAK_NAME);
        File.Copy(pakPath, destPath, overwrite: true);
        Console.WriteLine($"Installed: {destPath}");
    }
}
