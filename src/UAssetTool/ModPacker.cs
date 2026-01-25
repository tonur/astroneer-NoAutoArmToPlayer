// PackMod.cs - Pak file creation and installation for NoAutoArmToPlayer
// Contains functions to scaffold output, pack with repak, and install to game

using System.Diagnostics;
using System.Runtime.InteropServices;

static class ModPacker
{
    // Pak encryption key for Astroneer
    const string PAK_ENCRYPTION_KEY = "472631949";
    
    // Mod pak filename
    public const string MOD_PAK_NAME = "NoAutoArmToPlayer_P.pak";

    /// <summary>
    /// Creates the output folder structure for mod content.
    /// Returns the path to the mod-content directory.
    /// </summary>
    public static string ScaffoldOutputFolder(string outputDir)
    {
        string modContentDir = Path.Combine(outputDir, "mod-content");
        
        // Clean previous build
        if (Directory.Exists(modContentDir))
        {
            Directory.Delete(modContentDir, recursive: true);
        }

        // Create directory structure matching game paths
        string itemsDir = Path.Combine(modContentDir, "Astro", "Content", "Items");
        string componentsDir = Path.Combine(modContentDir, "Astro", "Content", "Components_Small");
        
        Directory.CreateDirectory(itemsDir);
        Directory.CreateDirectory(componentsDir);

        return modContentDir;
    }

    /// <summary>
    /// Packs the mod content directory into a .pak file using repak.
    /// </summary>
    public static bool PackMod(string modContentDir, string pakPath)
    {
        Console.WriteLine("Packing mod with repak...");

        // Find repak executable
        string? repakPath = FindRepak();
        if (repakPath == null)
        {
            Console.Error.WriteLine("ERROR: repak not found. Ensure it's in the tools/ directory. Run the build script from scripts/.");
            return false;
        }

        // Run repak
        var startInfo = new ProcessStartInfo
        {
            FileName = repakPath,
            Arguments = $"pack --version V11 --compression Zlib -p {PAK_ENCRYPTION_KEY} \"{modContentDir}\" \"{pakPath}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            Console.Error.WriteLine("ERROR: Failed to start repak");
            return false;
        }

        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            Console.Error.WriteLine($"ERROR: repak failed with exit code {process.ExitCode}");
            if (!string.IsNullOrWhiteSpace(error))
                Console.Error.WriteLine(error);
            return false;
        }

        if (!string.IsNullOrWhiteSpace(output))
            Console.WriteLine(output.Trim());

        Console.WriteLine($"Packed: {pakPath}");
        return true;
    }

    /// <summary>
    /// Finds the repak executable in common locations.
    /// </summary>
    static string? FindRepak()
    {
        // Get the directory where UAssetTool is running from
        string assemblyDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? "";
        
        // Check various locations relative to project structure
        string repakName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "repak.exe" : "repak";
        
        string[] searchPaths =
        [
            Path.Combine(assemblyDir, "..", "..", "..", "..", "..", "tools", repakName),
            Path.Combine(Environment.CurrentDirectory, "tools", repakName),
        ];

        foreach (var path in searchPaths)
        {
            string fullPath = Path.GetFullPath(path);
            if (File.Exists(fullPath))
                return fullPath;
        }

        // Try to find in PATH
        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (pathEnv != null)
        {
            char separator = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ';' : ':';
            foreach (var dir in pathEnv.Split(separator))
            {
                string candidate = Path.Combine(dir, repakName);
                if (File.Exists(candidate))
                    return candidate;
            }
        }

        return null;
    }
}
