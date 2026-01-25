-- NoAutoArmToPlayer Mod
-- Blocks Auto Arm from depositing items into player inventory slots
-- For Astroneer using UE4SS

local ModName = "[NoAutoArmToPlayer]"

print(ModName .. " Lua Extension Initializing...\n")

local DEBUG = true

local function DebugPrint(msg)
    if DEBUG then
        print(ModName .. " " .. msg .. "\n")
    end
end

local function IsValidObject(obj)
    if obj == nil then return false end
    local success, result = pcall(function()
        return obj:IsValid()
    end)
    return success and result
end

local function SafeGetProperty(obj, propName)
    if not IsValidObject(obj) then return nil end
    local success, value = pcall(function()
        return obj[propName]
    end)
    if success then
        return value
    end
    return nil
end

local function SafeSetProperty(obj, propName, value)
    if not IsValidObject(obj) then return false end
    local success = pcall(function()
        obj[propName] = value
    end)
    return success
end

local function GetFullName(obj)
    if not IsValidObject(obj) then return "nil" end
    local name = "unknown"
    pcall(function() name = obj:GetFullName() end)
    return name
end

-- Get the owner chain of an actor to determine if it's player-owned
local function IsPlayerOwned(actor)
    if not IsValidObject(actor) then return false end
    
    local fullName = GetFullName(actor)
    
    -- Check if this is a player-related object by name patterns
    if fullName:find("BackpackRail") or 
       fullName:find("SmallDeform") or 
       fullName:find("Backpack") or
       fullName:find("Character") or
       fullName:find("Player") then
        return true
    end
    
    -- Try to get outer/owner
    local outer = SafeGetProperty(actor, "Outer")
    if IsValidObject(outer) then
        local outerName = GetFullName(outer)
        if outerName:find("BackpackRail") or 
           outerName:find("SmallDeform") or
           outerName:find("Backpack") or
           outerName:find("Character") or
           outerName:find("Player") then
            return true
        end
    end
    
    return false
end

-- Dump all properties on an object's class
local function DumpAllProperties(obj, label)
    if not IsValidObject(obj) then return end
    
    DebugPrint("=== All Properties on " .. label .. " ===")
    
    pcall(function()
        local class = obj:GetClass()
        if class then
            class:ForEachProperty(function(prop)
                local propName = prop:GetFName():ToString()
                local propClass = prop:GetClass():GetFName():ToString()
                DebugPrint("  " .. propName .. " (" .. propClass .. ")")
            end)
        end
    end)
    
    DebugPrint("=== End Properties ===")
end

-- Dump all functions on an object's class
local function DumpAllFunctions(obj, label)
    if not IsValidObject(obj) then return end
    
    DebugPrint("=== All Functions on " .. label .. " ===")
    
    pcall(function()
        local class = obj:GetClass()
        if class then
            class:ForEachFunction(function(func)
                local funcName = func:GetFName():ToString()
                DebugPrint("  " .. funcName)
            end)
        end
    end)
    
    DebugPrint("=== End Functions ===")
end

-- Track terrain tools we've already processed
local processedTerrainTools = {}

-- Try to disable input on terrain tool slots
local function ProcessTerrainToolSlots(terrainTool)
    if not IsValidObject(terrainTool) then return end
    
    local addr = tostring(terrainTool:GetAddress())
    if processedTerrainTools[addr] then return end
    processedTerrainTools[addr] = true
    
    DebugPrint("=== Processing Terrain Tool: " .. GetFullName(terrainTool) .. " ===")
    
    -- Get SlotsComponent
    local slotsComp = SafeGetProperty(terrainTool, "SlotsComponent")
    if not IsValidObject(slotsComp) then 
        DebugPrint("  No SlotsComponent found")
        return 
    end
    
    DebugPrint("  SlotsComponent: " .. GetFullName(slotsComp))
    
    -- Get the Slots array
    local slots = SafeGetProperty(slotsComp, "Slots")
    if slots then
        DebugPrint("  Found Slots array, type: " .. type(slots))
        
        -- Try to iterate and dump structure
        pcall(function()
            -- Check if it's a TArray we can iterate
            local len = slots:GetArrayNum()
            DebugPrint("    Slots array length: " .. tostring(len))
            
            for i = 0, len - 1 do
                local slot = slots:GetArrayElement(i)
                DebugPrint("    Slot[" .. i .. "]: " .. type(slot))
                
                if type(slot) == "userdata" then
                    -- Try to get slot properties
                    local slotName = SafeGetProperty(slot, "Name")
                    DebugPrint("      Name = " .. tostring(slotName))
                    
                    local acceptsInput = SafeGetProperty(slot, "bAcceptsInputItems")
                    DebugPrint("      bAcceptsInputItems = " .. tostring(acceptsInput))
                    
                    -- Try to modify
                    SafeSetProperty(slot, "bAcceptsInputItems", false)
                    local newValue = SafeGetProperty(slot, "bAcceptsInputItems")
                    DebugPrint("      After set: bAcceptsInputItems = " .. tostring(newValue))
                end
            end
        end)
    end
    
    -- Try to get augment slots directly by property name
    local augmentSlotNames = {"AugmentSlot1", "AugmentSlot2", "AugmentSlot3"}
    for _, slotName in ipairs(augmentSlotNames) do
        local slot = SafeGetProperty(terrainTool, slotName)
        if IsValidObject(slot) then
            DebugPrint("  Found " .. slotName .. ": " .. GetFullName(slot))
            
            -- Get class info
            local slotClass = nil
            pcall(function()
                slotClass = slot:GetClass()
            end)
            if slotClass then
                DebugPrint("    Class: " .. slotClass:GetFullName())
            end
            
            -- Try various approaches to block input
            local propsToTry = {
                {"AcceptInputItems", false},
                {"bAcceptsInputItems", false}, 
                {"bCanHoldItem", false},
                {"bItemBlocksConnection", true},
                {"SlotVisible", false},
                {"bVisible", false},
            }
            
            for _, propPair in ipairs(propsToTry) do
                local propName, propValue = propPair[1], propPair[2]
                local oldValue = SafeGetProperty(slot, propName)
                if oldValue ~= nil then
                    DebugPrint("    " .. propName .. " = " .. tostring(oldValue))
                    SafeSetProperty(slot, propName, propValue)
                    local newValue = SafeGetProperty(slot, propName)
                    if newValue ~= oldValue then
                        DebugPrint("    -> " .. propName .. " = " .. tostring(newValue))
                    end
                end
            end
            
            -- Try to get the actual slot indicator/collision component
            local collisionComp = SafeGetProperty(slot, "collision_box")
            if IsValidObject(collisionComp) then
                DebugPrint("    Found collision_box component")
                -- Try to disable collision
                pcall(function()
                    collisionComp:SetCollisionEnabled(0) -- ECollisionEnabled::NoCollision
                end)
            end
            
            -- Try calling functions that might affect slot behavior
            pcall(function()
                -- Try SetSlotHidden if it exists
                if slot.SetSlotHidden then
                    slot:SetSlotHidden(true)
                    DebugPrint("    Called SetSlotHidden(true)")
                end
            end)
            
            pcall(function()
                -- Try SetCanAttach if it exists
                if slot.SetCanAttach then
                    slot:SetCanAttach(false)
                    DebugPrint("    Called SetCanAttach(false)")
                end
            end)
        end
    end
end

-- Explore a native class by path
local function ExploreNativeClass(classPath, label)
    DebugPrint("=== Exploring " .. label .. " ===")
    
    pcall(function()
        local theClass = StaticFindObject(classPath)
        if theClass == nil then
            DebugPrint("Failed to find " .. label)
            return
        end
        
        DebugPrint("Found " .. label .. ": " .. theClass:GetFullName())
        
        -- Dump all properties
        DebugPrint("=== " .. label .. " Properties ===")
        theClass:ForEachProperty(function(prop)
            local propName = prop:GetFName():ToString()
            local propClass = prop:GetClass():GetFName():ToString()
            DebugPrint("  " .. propName .. " (" .. propClass .. ")")
        end)
        
        -- Dump all functions
        DebugPrint("=== " .. label .. " Functions ===")
        theClass:ForEachFunction(function(func)
            local funcName = func:GetFName():ToString()
            DebugPrint("  " .. funcName)
        end)
    end)
end

-- Explore AutoCrane native class
local function ExploreAutoCraneClass()
    ExploreNativeClass("/Script/Astro.AutoCrane", "AutoCrane")
end

-- Explore SlotStatics 
local function ExploreSlotStatics()
    ExploreNativeClass("/Script/Astro.SlotStatics", "SlotStatics")
end

-- Explore ChildSlotComponent
local function ExploreChildSlotComponent()
    ExploreNativeClass("/Script/Astro.ChildSlotComponent", "ChildSlotComponent")
end

-- Explore SlotsComponent
local function ExploreSlotsComponent()
    ExploreNativeClass("/Script/Astro.SlotsComponent", "SlotsComponent")
end

-- Setup hooks
local function SetupHooks()
    DebugPrint("=== Setting up Hooks ===")
    
    local exploredCranes = {}
    local didExploreCraneClass = false
    
    -- Hook HandleOnSetItem to explore and potentially block
    pcall(function()
        RegisterHook("/Script/Astro.AutoCrane:HandleOnSetItem", function(Context, ItemArg)
            local crane = Context:get()
            if not IsValidObject(crane) then return end
            
            -- Explore relevant classes once
            if not didExploreCraneClass then
                didExploreCraneClass = true
                ExploreAutoCraneClass()
                ExploreSlotStatics()
                ExploreChildSlotComponent()
                ExploreSlotsComponent()
            end
            
            local craneAddr = tostring(crane:GetAddress())
            
            -- Only explore each crane once
            if not exploredCranes[craneAddr] then
                exploredCranes[craneAddr] = true
                DebugPrint("=== Crane Pickup Event ===")
                DebugPrint("Crane: " .. GetFullName(crane))
                
                -- Get item being picked up
                local item = nil
                pcall(function()
                    item = ItemArg:get()
                end)
                if IsValidObject(item) then
                    DebugPrint("Item: " .. GetFullName(item))
                end
            end
        end)
        DebugPrint("  HandleOnSetItem hook registered")
    end)
    
    -- Hook HandleOnReleaseItem to detect placement
    pcall(function()
        RegisterHook("/Script/Astro.AutoCrane:HandleOnReleaseItem", function(Context, ItemArg)
            DebugPrint("=== HandleOnReleaseItem ===")
            
            local item = nil
            pcall(function()
                item = ItemArg:get()
            end)
            
            if IsValidObject(item) then
                DebugPrint("Item released: " .. GetFullName(item))
                
                -- Check where the item ended up after a delay
                ExecuteWithDelay(200, function()
                    if not IsValidObject(item) then return end
                    
                    local currentSlot = SafeGetProperty(item, "CurrentSlot")
                    if currentSlot then
                        DebugPrint("Item CurrentSlot after 200ms: " .. tostring(currentSlot))
                        
                        -- Try to get slot owner
                        local slotOwner = SafeGetProperty(currentSlot, "Owner")
                        if IsValidObject(slotOwner) then
                            local ownerName = GetFullName(slotOwner)
                            DebugPrint("Slot Owner: " .. ownerName)
                            
                            if IsPlayerOwned(slotOwner) then
                                DebugPrint("!!! DETECTED DEPOSIT TO PLAYER SLOT !!!")
                            end
                        end
                    end
                end)
            end
        end)
        DebugPrint("  HandleOnReleaseItem hook registered")
    end)
    
    -- Try to hook terrain tool spawning
    pcall(function()
        -- Hook BeginPlay on SmallDeform (terrain tool)
        RegisterHook("/Game/Components_Small/SmallDeform.SmallDeform_C:ReceiveBeginPlay", function(Context)
            local terrainTool = Context:get()
            DebugPrint("=== SmallDeform BeginPlay ===")
            ProcessTerrainToolSlots(terrainTool)
        end)
        DebugPrint("  SmallDeform BeginPlay hook registered")
    end)
    
    -- Try to hook various slot-related functions
    local functionsToTry = {
        "/Script/Astro.SlotStatics:SlotAcceptsItem",
        "/Script/Astro.SlotStatics:SlotArrayQueryBestSlot",
        "/Script/Astro.SlotStatics:MoveItemFromCurrentSlotToSlotArray",
        "/Script/Astro.SlotsComponent:SetSlotItem",
        "/Script/Astro.SlotsComponent:PlaceItemInSlot",
        "/Script/Astro.ChildSlotComponent:SetItem",
        "/Script/Astro.ChildSlotComponent:PlaceItem",
        "/Script/Astro.PhysicalItem:SetNewSlot",
        "/Script/Astro.PhysicalItem:OnPlacedInSlot",
        "/Script/Astro.AutoCrane:OnReleaseItem",
        "/Script/Astro.AutoCrane:OnSetItem",
        "/Script/Astro.AutoCrane:SetResultSlotPrimary",
    }
    
    for _, funcPath in ipairs(functionsToTry) do
        pcall(function()
            RegisterHook(funcPath, function(Context, ...)
                DebugPrint("!!! HOOK FIRED: " .. funcPath .. " !!!")
            end)
            DebugPrint("  Registered hook: " .. funcPath)
        end)
    end
end

-- Initialize
SetupHooks()

print(ModName .. " Loaded - monitoring Auto Arms and Terrain Tools\n")
