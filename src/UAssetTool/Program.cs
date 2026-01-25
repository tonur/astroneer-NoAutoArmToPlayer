using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.UnrealTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;

class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: UAssetTool <command> [args]");
            Console.WriteLine("Commands:");
            Console.WriteLine("  dump <path>           - Dump asset info");
            Console.WriteLine("  modify <path> <out>   - Modify AutoCrane to disable drop-off to player");
            Console.WriteLine("  disable-input <path> <out> - Set bAcceptsInputItems=false on all slots");
            Console.WriteLine("  disable-terrain-tool <path> <out> - Set AcceptInputItems=false on terrain tool augment slots");
            Console.WriteLine("  roundtrip <path> <out> [--skip-bytecode] - Load and save without modifications (test)");
            return;
        }

        string command = args[0];
        
        if (command == "dump" && args.Length > 1)
        {
            DumpAsset(args[1]);
        }
        else if (command == "modify" && args.Length > 2)
        {
            ModifyAutoCrane(args[1], args[2]);
        }
        else if (command == "disable-input" && args.Length > 2)
        {
            DisableInputItems(args[1], args[2]);
        }
        else if (command == "disable-terrain-tool" && args.Length > 2)
        {
            DisableTerrainToolSlots(args[1], args[2]);
        }
        else if (command == "roundtrip" && args.Length > 2)
        {
            bool skipBytecode = args.Length > 3 && args[3] == "--skip-bytecode";
            RoundtripAsset(args[1], args[2], skipBytecode);
        }
        else if (command == "check-bytecode" && args.Length > 1)
        {
            CheckBytecode(args[1]);
        }
        else if (command == "disable-terrain-tool-no-skip" && args.Length > 2)
        {
            DisableTerrainToolSlotsNoSkip(args[1], args[2]);
        }
        else if (command == "debug-exports" && args.Length > 2)
        {
            DebugExportOffsets(args[1], args[2]);
        }
        else
        {
            Console.WriteLine("Invalid command or missing arguments");
        }
    }

    static void ModifyAutoCrane(string inputPath, string outputPath)
    {
        Console.WriteLine($"Loading: {inputPath}");
        
        var asset = new UAsset(inputPath, EngineVersion.VER_UE4_23);
        Console.WriteLine("Successfully loaded asset");

        bool modified = false;
        
        // Find the "Drop Off Volume_GEN_VARIABLE" export
        for (int i = 0; i < asset.Exports.Count; i++)
        {
            var exp = asset.Exports[i];
            string exportName = exp.ObjectName.ToString();
            
            if (exportName == "Drop Off Volume_GEN_VARIABLE")
            {
                Console.WriteLine($"Found Drop Off Volume at export index {i}");
                
                if (exp is NormalExport normalExp)
                {
                    foreach (var prop in normalExp.Data)
                    {
                        // Set CapsuleRadius to 0
                        if (prop.Name.ToString() == "CapsuleRadius" && prop is FloatPropertyData floatProp)
                        {
                            Console.WriteLine($"  Original CapsuleRadius: {floatProp.Value}");
                            floatProp.Value = 0.0f;
                            Console.WriteLine($"  New CapsuleRadius: {floatProp.Value}");
                            modified = true;
                        }
                        
                        // Set CapsuleHalfHeight to 0
                        if (prop.Name.ToString() == "CapsuleHalfHeight" && prop is FloatPropertyData heightProp)
                        {
                            Console.WriteLine($"  Original CapsuleHalfHeight: {heightProp.Value}");
                            heightProp.Value = 0.0f;
                            Console.WriteLine($"  New CapsuleHalfHeight: {heightProp.Value}");
                            modified = true;
                        }
                    }
                }
            }
        }

        if (modified)
        {
            // Ensure output directory exists
            string? outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }
            
            // Save the modified asset
            asset.Write(outputPath);
            Console.WriteLine($"\nSaved modified asset to: {outputPath}");
            
            // Also need to copy/modify the .uexp file
            string inputUexp = inputPath.Replace(".uasset", ".uexp");
            string outputUexp = outputPath.Replace(".uasset", ".uexp");
            if (File.Exists(inputUexp))
            {
                // The UAsset.Write should handle both files, but let's verify
                if (File.Exists(outputUexp))
                {
                    Console.WriteLine($"Also saved: {outputUexp}");
                }
            }
        }
        else
        {
            Console.WriteLine("No modifications were made - Drop Off Volume not found or no matching properties");
        }
    }

    static void DumpAsset(string uassetPath)
    {
        Console.WriteLine($"Loading: {uassetPath}");
        
        var versions = new[] { 
            EngineVersion.VER_UE4_23,
            EngineVersion.VER_UE4_24,
            EngineVersion.VER_UE4_25,
            EngineVersion.VER_UE4_22,
            EngineVersion.VER_UE4_21
        };

        UAsset? asset = null;
        foreach (var version in versions)
        {
            try
            {
                asset = new UAsset(uassetPath, version);
                Console.WriteLine($"Successfully loaded with engine version: {version}");
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed with {version}: {ex.Message}");
            }
        }

        if (asset == null)
        {
            Console.WriteLine("Failed to load asset with any known engine version");
            return;
        }

        Console.WriteLine($"\n=== Asset Info ===");
        Console.WriteLine($"Package Name: {asset.PackageGuid}");
        Console.WriteLine($"Exports Count: {asset.Exports.Count}");
        Console.WriteLine($"Imports Count: {asset.Imports.Count}");
        Console.WriteLine($"Names Count: {asset.GetNameMapIndexList().Count}");

        Console.WriteLine($"\n=== Names (first 100) ===");
        var names = asset.GetNameMapIndexList();
        for (int i = 0; i < Math.Min(100, names.Count); i++)
        {
            Console.WriteLine($"  [{i}] {names[i]}");
        }

        Console.WriteLine($"\n=== Imports ===");
        for (int i = 0; i < asset.Imports.Count; i++)
        {
            var imp = asset.Imports[i];
            Console.WriteLine($"  [{i}] {imp.ObjectName} (Class: {imp.ClassName}, Package: {imp.OuterIndex})");
        }

        Console.WriteLine($"\n=== Exports ===");
        for (int i = 0; i < asset.Exports.Count; i++)
        {
            var exp = asset.Exports[i];
            Console.WriteLine($"\n  [{i}] {exp.ObjectName}");
            Console.WriteLine($"      Class: {exp.GetExportClassType()}");
            Console.WriteLine($"      Size: {exp.SerialSize} bytes");
            
            if (exp is NormalExport normalExp)
            {
                Console.WriteLine($"      Properties: {normalExp.Data.Count}");
                foreach (var prop in normalExp.Data)
                {
                    PrintProperty(prop, 3);
                }
            }

            if (exp is FunctionExport funcExp)
            {
                Console.WriteLine($"      [FUNCTION] Flags: {funcExp.FunctionFlags}");
            }
        }

        string jsonPath = uassetPath.Replace(".uasset", "_dump.json");
        try
        {
            string json = asset.SerializeJson();
            File.WriteAllText(jsonPath, json);
            Console.WriteLine($"\n=== Saved JSON dump to: {jsonPath} ===");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nFailed to save JSON: {ex.Message}");
        }
    }

    static void DisableInputItems(string inputPath, string outputPath)
    {
        Console.WriteLine($"Loading: {inputPath}");
        
        var asset = new UAsset(inputPath, EngineVersion.VER_UE4_23);
        Console.WriteLine("Successfully loaded asset");

        // Ensure property names are in the name map
        // ChildSlotComponent uses "AcceptInputItems" (no 'b' prefix)
        // FSlot struct uses "bAcceptsInputItems"
        asset.AddNameReference(new FString("bAcceptsInputItems"));
        asset.AddNameReference(new FString("AcceptInputItems"));

        int modifiedCount = 0;
        int addedCount = 0;
        
        // First, find Item Slot exports (ChildSlotComponent instances)
        // These are exports 77-84 for Item Slot 1-8 based on our analysis
        for (int i = 0; i < asset.Exports.Count; i++)
        {
            var exp = asset.Exports[i];
            string exportName = exp.ObjectName.ToString();
            string classType = exp.GetExportClassType()?.ToString() ?? "";
            
            if (exp is NormalExport normalExp)
            {
                // Check if this is a slot ChildSlotComponent that should block Auto Arm input
                // Backpack slots: "Item Slot 1_GEN_VARIABLE" through "Item Slot 8_GEN_VARIABLE"
                // NOTE: Terrain tool (SmallDeform) slots are handled by the Lua mod at runtime
                //       because modifying SmallDeform.uasset causes crashes
                bool isItemSlot = exportName.StartsWith("Item Slot") && exportName.Contains("_GEN_VARIABLE");
                bool isTargetSlot = isItemSlot;
                bool isChildSlotComponent = classType.Contains("ChildSlotComponent");
                
                // Check for existing AcceptInputItems property (ChildSlotComponent uses this name)
                bool hasAcceptInputItems = false;
                foreach (var prop in normalExp.Data)
                {
                    if (prop.Name.ToString() == "AcceptInputItems" && prop is BoolPropertyData boolProp)
                    {
                        hasAcceptInputItems = true;
                        if (boolProp.Value)
                        {
                            Console.WriteLine($"  [{i}] {exportName}: AcceptInputItems = true -> false");
                            boolProp.Value = false;
                            modifiedCount++;
                        }
                        else
                        {
                            Console.WriteLine($"  [{i}] {exportName}: AcceptInputItems already false");
                        }
                    }
                    
                    // Also check for bAcceptsInputItems (FSlot struct uses this)
                    if (prop.Name.ToString() == "bAcceptsInputItems" && prop is BoolPropertyData boolProp2)
                    {
                        if (boolProp2.Value)
                        {
                            Console.WriteLine($"  [{i}] {exportName}: bAcceptsInputItems = true -> false");
                            boolProp2.Value = false;
                            modifiedCount++;
                        }
                    }
                    
                    // Also check inside Slots array (for SlotsComponent)
                    if (prop.Name.ToString() == "Slots" && prop is ArrayPropertyData arrayProp)
                    {
                        modifiedCount += ProcessSlotsArray(asset, exportName, arrayProp);
                    }
                }
                
                // If this is a target slot without AcceptInputItems, add it
                if (isTargetSlot && !hasAcceptInputItems)
                {
                    // Add AcceptInputItems = false (this is the property name ChildSlotComponent uses)
                    var newProp = new BoolPropertyData(FName.FromString(asset, "AcceptInputItems"));
                    newProp.Value = false;
                    normalExp.Data.Add(newProp);
                    Console.WriteLine($"  [{i}] {exportName} (ChildSlotComponent): ADDED AcceptInputItems = false");
                    addedCount++;
                }
            }
        }

        int totalCount = modifiedCount + addedCount;
        if (totalCount > 0)
        {
            // Ensure output directory exists
            string? outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }
            
            asset.Write(outputPath);
            Console.WriteLine($"\nModified {modifiedCount}, Added {addedCount} slot(s)");
            Console.WriteLine($"Saved to: {outputPath}");
            
            string outputUexp = outputPath.Replace(".uasset", ".uexp");
            if (File.Exists(outputUexp))
            {
                Console.WriteLine($"Also saved: {outputUexp}");
            }
        }
        else
        {
            Console.WriteLine("No slots found to modify");
        }
    }

    static int ProcessSlotsArray(UAsset asset, string exportName, ArrayPropertyData arrayProp)
    {
        int count = 0;
        
        if (arrayProp.Value == null) return 0;
        
        foreach (var item in arrayProp.Value)
        {
            if (item is StructPropertyData slotStruct && slotStruct.Value != null)
            {
                string slotName = "Unknown";
                bool hasBAcceptsInputItems = false;
                BoolPropertyData? existingProp = null;
                
                // Find the slot name and bAcceptsInputItems
                foreach (var slotProp in slotStruct.Value)
                {
                    if (slotProp.Name.ToString() == "Name" && slotProp is NamePropertyData nameProp)
                    {
                        slotName = nameProp.Value.ToString();
                    }
                    if (slotProp.Name.ToString() == "bAcceptsInputItems" && slotProp is BoolPropertyData boolProp)
                    {
                        hasBAcceptsInputItems = true;
                        existingProp = boolProp;
                    }
                }
                
                if (hasBAcceptsInputItems && existingProp != null)
                {
                    if (existingProp.Value)
                    {
                        Console.WriteLine($"    Slot '{slotName}': bAcceptsInputItems = true -> false");
                        existingProp.Value = false;
                        count++;
                    }
                }
                else
                {
                    // Add the property if it doesn't exist
                    var newProp = new BoolPropertyData(FName.FromString(asset, "bAcceptsInputItems"));
                    newProp.Value = false;
                    slotStruct.Value.Add(newProp);
                    Console.WriteLine($"    Slot '{slotName}': ADDED bAcceptsInputItems = false");
                    count++;
                }
            }
        }
        
        return count;
    }

    static void PrintProperty(PropertyData prop, int indent)
    {
        string prefix = new string(' ', indent * 2);
        Console.WriteLine($"{prefix}- {prop.Name}: {prop.PropertyType}");
        
        if (prop is StructPropertyData structProp && structProp.Value != null)
        {
            foreach (var inner in structProp.Value)
            {
                PrintProperty(inner, indent + 1);
            }
        }
        else if (prop is ArrayPropertyData arrayProp && arrayProp.Value != null)
        {
            Console.WriteLine($"{prefix}  [Array of {arrayProp.Value.Length} items]");
            for (int i = 0; i < Math.Min(5, arrayProp.Value.Length); i++)
            {
                PrintProperty(arrayProp.Value[i], indent + 1);
            }
            if (arrayProp.Value.Length > 5)
            {
                Console.WriteLine($"{prefix}  ... and {arrayProp.Value.Length - 5} more");
            }
        }
    }

    static void DisableTerrainToolSlots(string inputPath, string outputPath)
    {
        Console.WriteLine($"Loading: {inputPath}");
        Console.WriteLine("NOTE: This modifies SmallDeform (terrain tool) augment slots");
        
        // Use SkipParsingBytecode to preserve raw Kismet bytecode exactly as-is
        // This prevents UAssetAPI from re-serializing bytecode with slight differences
        var asset = new UAsset(inputPath, EngineVersion.VER_UE4_23, null, CustomSerializationFlags.SkipParsingBytecode);
        Console.WriteLine("Successfully loaded asset (with SkipParsingBytecode)");

        // Add property name to name map
        asset.AddNameReference(new FString("AcceptInputItems"));

        int modifiedCount = 0;
        
        // Find augment slot exports (AugmentSlot1_GEN_VARIABLE, etc.)
        for (int i = 0; i < asset.Exports.Count; i++)
        {
            var exp = asset.Exports[i];
            string exportName = exp.ObjectName.ToString();
            
            // Target augment slots only
            bool isAugmentSlot = exportName.StartsWith("AugmentSlot") && exportName.Contains("_GEN_VARIABLE");
            
            if (isAugmentSlot && exp is NormalExport normalExp)
            {
                Console.WriteLine($"Processing [{i}] {exportName}");
                
                // Check if AcceptInputItems already exists
                bool hasAcceptInputItems = false;
                foreach (var prop in normalExp.Data)
                {
                    if (prop.Name.ToString() == "AcceptInputItems")
                    {
                        hasAcceptInputItems = true;
                        if (prop is BoolPropertyData boolProp && boolProp.Value)
                        {
                            Console.WriteLine($"  AcceptInputItems = true -> false");
                            boolProp.Value = false;
                            modifiedCount++;
                        }
                    }
                }
                
                // Add AcceptInputItems = false if it doesn't exist
                if (!hasAcceptInputItems)
                {
                    var newProp = new BoolPropertyData(FName.FromString(asset, "AcceptInputItems"));
                    newProp.Value = false;
                    normalExp.Data.Add(newProp);
                    Console.WriteLine($"  ADDED AcceptInputItems = false");
                    modifiedCount++;
                }
            }
        }

        if (modifiedCount > 0)
        {
            // Ensure output directory exists
            string? outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }
            
            asset.Write(outputPath);
            Console.WriteLine($"\nModified {modifiedCount} augment slot(s)");
            Console.WriteLine($"Saved to: {outputPath}");
            
            string outputUexp = outputPath.Replace(".uasset", ".uexp");
            if (File.Exists(outputUexp))
            {
                Console.WriteLine($"Also saved: {outputUexp}");
            }
        }
        else
        {
            Console.WriteLine("No augment slots found to modify");
        }
    }

    static void RoundtripAsset(string inputPath, string outputPath, bool skipBytecode = false)
    {
        Console.WriteLine($"Loading: {inputPath}");
        
        CustomSerializationFlags flags = skipBytecode ? CustomSerializationFlags.SkipParsingBytecode : CustomSerializationFlags.None;
        var asset = new UAsset(inputPath, EngineVersion.VER_UE4_23, null, flags);
        Console.WriteLine($"Successfully loaded asset (SkipParsingBytecode: {skipBytecode})");
        Console.WriteLine($"  Exports: {asset.Exports.Count}");
        Console.WriteLine($"  Names: {asset.GetNameMapIndexList().Count}");

        // Ensure output directory exists
        string? outputDir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }
        
        // Save without modifications
        asset.Write(outputPath);
        Console.WriteLine($"Saved to: {outputPath}");
        
        string outputUexp = outputPath.Replace(".uasset", ".uexp");
        if (File.Exists(outputUexp))
        {
            Console.WriteLine($"Also saved: {outputUexp}");
        }
        
        // Compare file sizes
        var inputInfo = new FileInfo(inputPath);
        var outputInfo = new FileInfo(outputPath);
        Console.WriteLine($"\nSize comparison:");
        Console.WriteLine($"  Input:  {inputInfo.Length} bytes");
        Console.WriteLine($"  Output: {outputInfo.Length} bytes");
        Console.WriteLine($"  Diff:   {outputInfo.Length - inputInfo.Length} bytes");
        
        string inputUexp = inputPath.Replace(".uasset", ".uexp");
        if (File.Exists(inputUexp) && File.Exists(outputUexp))
        {
            var inputUexpInfo = new FileInfo(inputUexp);
            var outputUexpInfo = new FileInfo(outputUexp);
            Console.WriteLine($"\nUexp size comparison:");
            Console.WriteLine($"  Input:  {inputUexpInfo.Length} bytes");
            Console.WriteLine($"  Output: {outputUexpInfo.Length} bytes");
            Console.WriteLine($"  Diff:   {outputUexpInfo.Length - inputUexpInfo.Length} bytes");
        }
    }

    static void CheckBytecode(string uassetPath)
    {
        Console.WriteLine($"Loading WITH SkipParsingBytecode: {uassetPath}");
        var asset = new UAsset(uassetPath, EngineVersion.VER_UE4_23, null, CustomSerializationFlags.SkipParsingBytecode);
        Console.WriteLine($"Exports: {asset.Exports.Count}");
        
        Console.WriteLine("\nChecking exports with bytecode:");
        for (int i = 0; i < asset.Exports.Count; i++)
        {
            var exp = asset.Exports[i];
            if (exp is StructExport structExp)
            {
                bool hasParsed = structExp.ScriptBytecode != null && structExp.ScriptBytecode.Length > 0;
                bool hasRaw = structExp.ScriptBytecodeRaw != null && structExp.ScriptBytecodeRaw.Length > 0;
                
                if (hasParsed || hasRaw)
                {
                    Console.WriteLine($"  [{i}] {exp.ObjectName}");
                    Console.WriteLine($"      ScriptBytecode: {(hasParsed ? structExp.ScriptBytecode!.Length + " items" : "null/empty")}");
                    Console.WriteLine($"      ScriptBytecodeRaw: {(hasRaw ? structExp.ScriptBytecodeRaw!.Length + " bytes" : "null/empty")}");
                    Console.WriteLine($"      ScriptBytecodeSize: {structExp.ScriptBytecodeSize}");
                }
            }
        }
        
        Console.WriteLine("\nLoading WITHOUT SkipParsingBytecode:");
        var asset2 = new UAsset(uassetPath, EngineVersion.VER_UE4_23);
        
        Console.WriteLine("Checking same exports:");
        for (int i = 0; i < asset2.Exports.Count; i++)
        {
            var exp = asset2.Exports[i];
            if (exp is StructExport structExp)
            {
                bool hasParsed = structExp.ScriptBytecode != null && structExp.ScriptBytecode.Length > 0;
                bool hasRaw = structExp.ScriptBytecodeRaw != null && structExp.ScriptBytecodeRaw.Length > 0;
                
                if (hasParsed || hasRaw)
                {
                    Console.WriteLine($"  [{i}] {exp.ObjectName}");
                    Console.WriteLine($"      ScriptBytecode: {(hasParsed ? structExp.ScriptBytecode!.Length + " items" : "null/empty")}");
                    Console.WriteLine($"      ScriptBytecodeRaw: {(hasRaw ? structExp.ScriptBytecodeRaw!.Length + " bytes" : "null/empty")}");
                }
            }
        }
    }

    static void DisableTerrainToolSlotsNoSkip(string inputPath, string outputPath)
    {
        Console.WriteLine($"Loading WITHOUT SkipParsingBytecode: {inputPath}");
        
        // Load WITHOUT SkipParsingBytecode - this will parse bytecode
        var asset = new UAsset(inputPath, EngineVersion.VER_UE4_23);
        Console.WriteLine("Successfully loaded asset");

        // Add property name to name map
        asset.AddNameReference(new FString("AcceptInputItems"));

        int modifiedCount = 0;
        
        // Find augment slot exports (AugmentSlot1_GEN_VARIABLE, etc.)
        for (int i = 0; i < asset.Exports.Count; i++)
        {
            var exp = asset.Exports[i];
            string exportName = exp.ObjectName.ToString();
            
            // Target augment slots only
            bool isAugmentSlot = exportName.StartsWith("AugmentSlot") && exportName.Contains("_GEN_VARIABLE");
            
            if (isAugmentSlot && exp is NormalExport normalExp)
            {
                Console.WriteLine($"Processing [{i}] {exportName}");
                
                // Add AcceptInputItems = false
                var newProp = new BoolPropertyData(FName.FromString(asset, "AcceptInputItems"));
                newProp.Value = false;
                normalExp.Data.Add(newProp);
                Console.WriteLine($"  ADDED AcceptInputItems = false");
                modifiedCount++;
            }
        }

        if (modifiedCount > 0)
        {
            // Ensure output directory exists
            string? outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }
            
            asset.Write(outputPath);
            Console.WriteLine($"\nModified {modifiedCount} augment slot(s)");
            Console.WriteLine($"Saved to: {outputPath}");
            
            string outputUexp = outputPath.Replace(".uasset", ".uexp");
            if (File.Exists(outputUexp))
            {
                Console.WriteLine($"Also saved: {outputUexp}");
            }
        }
        else
        {
            Console.WriteLine("No augment slots found to modify");
        }
    }

    static void DebugExportOffsets(string originalPath, string modifiedPath)
    {
        Console.WriteLine("=== Comparing export table entries ===");
        Console.WriteLine($"Original: {originalPath}");
        Console.WriteLine($"Modified: {modifiedPath}");
        
        var original = new UAsset(originalPath, EngineVersion.VER_UE4_23, null, CustomSerializationFlags.SkipParsingBytecode);
        var modified = new UAsset(modifiedPath, EngineVersion.VER_UE4_23, null, CustomSerializationFlags.SkipParsingBytecode);
        
        Console.WriteLine($"\nOriginal exports: {original.Exports.Count}");
        Console.WriteLine($"Modified exports: {modified.Exports.Count}");
        
        int diffCount = 0;
        for (int i = 0; i < Math.Min(original.Exports.Count, modified.Exports.Count); i++)
        {
            var origExp = original.Exports[i];
            var modExp = modified.Exports[i];
            
            bool hasDiff = origExp.SerialOffset != modExp.SerialOffset ||
                          origExp.SerialSize != modExp.SerialSize;
            
            if (hasDiff)
            {
                Console.WriteLine($"\n[{i}] {origExp.ObjectName}:");
                Console.WriteLine($"  Offset: {origExp.SerialOffset} -> {modExp.SerialOffset} (diff: {modExp.SerialOffset - origExp.SerialOffset})");
                Console.WriteLine($"  Size:   {origExp.SerialSize} -> {modExp.SerialSize} (diff: {modExp.SerialSize - origExp.SerialSize})");
                diffCount++;
            }
        }
        
        if (diffCount == 0)
        {
            Console.WriteLine("\nNo differences in export offsets/sizes");
        }
        else
        {
            Console.WriteLine($"\nTotal exports with differences: {diffCount}");
        }
    }
}
