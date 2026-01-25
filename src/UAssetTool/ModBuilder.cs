// BuildMod.cs - Asset modification logic for NoAutoArmToPlayer
// Contains functions to modify BackpackRail and SmallDeform uassets

using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.UnrealTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;

static class ModBuilder
{
    // Astroneer uses UE4.23
    const EngineVersion ASTRONEER_VERSION = EngineVersion.VER_UE4_23;

    /// <summary>
    /// Modifies game assets to block Auto Arm deposits to player inventory slots.
    /// Returns the number of files modified, or -1 on failure.
    /// </summary>
    public static int BuildMod(string gameFilesDir, string modContentDir)
    {
        // Validate input directory
        if (!Directory.Exists(gameFilesDir))
        {
            throw new DirectoryNotFoundException($"Game files directory not found: {gameFilesDir}");
        }

        int modifiedFiles = 0;

        // 1. Modify BackpackRail.uasset (Item Slots 1-8 + Aux Slots)
        string backpackRailPath = Path.Combine(gameFilesDir, "Astro", "Content", "Items", "BackpackRail.uasset");
        if (File.Exists(backpackRailPath))
        {
            Console.WriteLine("[1/2] Processing BackpackRail.uasset...");
            string outputPath = Path.Combine(modContentDir, "Astro", "Content", "Items", "BackpackRail.uasset");
            ModifyBackpackRail(backpackRailPath, outputPath);
            modifiedFiles++;
        }
        else
        {
            Console.WriteLine("[1/2] WARNING: BackpackRail.uasset not found, skipping");
        }

        // 2. Modify SmallDeform.uasset (Terrain Tool Augment Slots)
        string smallDeformPath = Path.Combine(gameFilesDir, "Astro", "Content", "Components_Small", "SmallDeform.uasset");
        if (File.Exists(smallDeformPath))
        {
            Console.WriteLine("[2/2] Processing SmallDeform.uasset...");
            string outputPath = Path.Combine(modContentDir, "Astro", "Content", "Components_Small", "SmallDeform.uasset");
            ModifySmallDeform(smallDeformPath, outputPath);
            modifiedFiles++;
        }
        else
        {
            Console.WriteLine("[2/2] WARNING: SmallDeform.uasset not found, skipping");
        }

        if (modifiedFiles == 0)
        {
            Console.Error.WriteLine("ERROR: No files were modified");
            return -1;
        }

        Console.WriteLine();
        Console.WriteLine($"Modified {modifiedFiles} file(s)");

        return modifiedFiles;
    }

    /// <summary>
    /// Modifies BackpackRail.uasset to block Auto Arm deposits to player inventory slots.
    /// 
    /// BackpackRail contains:
    /// - Item Slots 1-8: ChildSlotComponent exports named "Item Slot N_GEN_VARIABLE"
    /// - Aux Slots: Stored in a Slots array on SlotsComponent with bAcceptsInputItems property
    /// 
    /// For ChildSlotComponent exports, we add AcceptInputItems = false.
    /// For FSlot structs in the Slots array, we set bAcceptsInputItems = false.
    /// </summary>
    static void ModifyBackpackRail(string inputPath, string outputPath)
    {
        // BackpackRail has no Kismet bytecode that causes issues, so we can load normally
        var asset = new UAsset(inputPath, ASTRONEER_VERSION);

        // Ensure property names exist in the name map
        asset.AddNameReference(new FString("AcceptInputItems"));
        asset.AddNameReference(new FString("bAcceptsInputItems"));

        int modifiedCount = 0;

        foreach (var exp in asset.Exports)
        {
            if (exp is not NormalExport normalExp) continue;

            string exportName = exp.ObjectName.ToString();

            // Handle Item Slot ChildSlotComponent exports (slots 1-8)
            if (exportName.StartsWith("Item Slot") && exportName.Contains("_GEN_VARIABLE"))
            {
                if (AddAcceptInputItemsProperty(asset, normalExp))
                {
                    Console.WriteLine($"  + {exportName}: AcceptInputItems = false");
                    modifiedCount++;
                }
            }

            // Handle SlotsComponent with Aux Slots in its Slots array
            if (exportName.Contains("Slots") && exportName.Contains("_GEN_VARIABLE"))
            {
                foreach (var prop in normalExp.Data)
                {
                    if (prop is ArrayPropertyData arrayProp && prop.Name.ToString() == "Slots")
                    {
                        modifiedCount += ProcessSlotsArray(asset, arrayProp);
                    }
                }
            }
        }

        // Save modified asset
        asset.Write(outputPath);
        Console.WriteLine($"  Saved: {modifiedCount} slot(s) modified");
    }

    /// <summary>
    /// Modifies SmallDeform.uasset to block Auto Arm deposits to terrain tool augment slots.
    /// 
    /// CRITICAL: SmallDeform contains Kismet bytecode (Blueprint script) in Function exports.
    /// We MUST use SkipParsingBytecode to preserve the bytecode exactly as-is.
    /// 
    /// Why this matters:
    /// - UAssetAPI parses bytecode into an intermediate representation
    /// - When re-serializing, some bytecode may serialize differently (off-by-one, etc.)
    /// - This causes the game to crash when loading the modified asset
    /// - SkipParsingBytecode keeps bytecode as raw bytes, preserving it exactly
    /// 
    /// The augment slots are ChildSlotComponent exports named "AugmentSlotN_GEN_VARIABLE".
    /// We add AcceptInputItems = false to each one.
    /// 
    /// Adding a new property name to the name map is safe because:
    /// - New names are added at the END of the name map
    /// - Existing bytecode references use name indices 0 to N-1
    /// - Adding name at index N doesn't shift any existing indices
    /// </summary>
    static void ModifySmallDeform(string inputPath, string outputPath)
    {
        // CRITICAL: Use SkipParsingBytecode to preserve Kismet bytecode exactly
        var asset = new UAsset(inputPath, ASTRONEER_VERSION, null, CustomSerializationFlags.SkipParsingBytecode);

        // Add property name to name map (added at end, doesn't affect bytecode)
        asset.AddNameReference(new FString("AcceptInputItems"));

        int modifiedCount = 0;

        foreach (var exp in asset.Exports)
        {
            if (exp is not NormalExport normalExp) continue;

            string exportName = exp.ObjectName.ToString();

            // Target augment slots: AugmentSlot1_GEN_VARIABLE, AugmentSlot2_GEN_VARIABLE, AugmentSlot3_GEN_VARIABLE
            if (exportName.StartsWith("AugmentSlot") && exportName.Contains("_GEN_VARIABLE"))
            {
                if (AddAcceptInputItemsProperty(asset, normalExp))
                {
                    Console.WriteLine($"  + {exportName}: AcceptInputItems = false");
                    modifiedCount++;
                }
            }
        }

        // Save modified asset
        // UAssetAPI automatically recalculates SerialOffset and SerialSize for all exports
        asset.Write(outputPath);
        Console.WriteLine($"  Saved: {modifiedCount} slot(s) modified");
    }

    /// <summary>
    /// Adds AcceptInputItems = false to a ChildSlotComponent export.
    /// This property controls whether the slot accepts items from automated sources like Auto Arms.
    /// Returns true if the property was added or modified.
    /// </summary>
    static bool AddAcceptInputItemsProperty(UAsset asset, NormalExport export)
    {
        // Check if property already exists
        foreach (var prop in export.Data)
        {
            if (prop.Name.ToString() == "AcceptInputItems")
            {
                if (prop is BoolPropertyData boolProp && boolProp.Value)
                {
                    boolProp.Value = false;
                    return true;
                }
                return false; // Already false
            }
        }

        // Add new property
        var newProp = new BoolPropertyData(FName.FromString(asset, "AcceptInputItems"))
        {
            Value = false
        };
        export.Data.Add(newProp);
        return true;
    }

    /// <summary>
    /// Processes the Slots array in a SlotsComponent to set bAcceptsInputItems = false on aux slots.
    /// The Slots array contains FSlot structs with slot configuration including the bAcceptsInputItems field.
    /// </summary>
    static int ProcessSlotsArray(UAsset asset, ArrayPropertyData arrayProp)
    {
        if (arrayProp.Value == null) return 0;

        int count = 0;

        foreach (var item in arrayProp.Value)
        {
            if (item is not StructPropertyData slotStruct || slotStruct.Value == null) continue;

            string slotName = "Unknown";

            // Find slot name for logging
            foreach (var prop in slotStruct.Value)
            {
                if (prop.Name.ToString() == "Name" && prop is NamePropertyData nameProp)
                {
                    slotName = nameProp.Value.ToString();
                    break;
                }
            }

            // Only process Aux slots (skip others)
            if (!slotName.Contains("Aux")) continue;

            // Find and modify bAcceptsInputItems
            bool found = false;
            foreach (var prop in slotStruct.Value)
            {
                if (prop.Name.ToString() == "bAcceptsInputItems" && prop is BoolPropertyData boolProp)
                {
                    if (boolProp.Value)
                    {
                        boolProp.Value = false;
                        Console.WriteLine($"  + Slot '{slotName}': bAcceptsInputItems = false");
                        count++;
                    }
                    found = true;
                    break;
                }
            }

            // Add property if not found
            if (!found)
            {
                var newProp = new BoolPropertyData(FName.FromString(asset, "bAcceptsInputItems"))
                {
                    Value = false
                };
                slotStruct.Value.Add(newProp);
                Console.WriteLine($"  + Slot '{slotName}': bAcceptsInputItems = false (added)");
                count++;
            }
        }

        return count;
    }
}
