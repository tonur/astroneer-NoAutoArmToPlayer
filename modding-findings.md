# Astroneer Modding Findings: Preventing Auto Arm to Player Inventory

## Goal
Prevent Auto Arms (AutoCranes) from inserting items into player inventory slots:
- Backpack slots 1-8
- Backpack Aux slots (shoulder slots)
- Terrain Tool attachment/resource slots

## Key Discovery: Two Slot Systems

Astroneer uses two different systems for defining slots, and they behave differently:

### System A: SlotsComponent.Slots Array (WORKS)

```
BackpackRail.uasset
  └── Export: Slots_GEN_VARIABLE (SlotsComponent)
      └── Slots: ArrayProperty of FSlot structs
          ├── Slot 0: {Name: "Aux Slot Right", bAcceptsInputItems: true, ...}
          └── Slot 1: {Name: "Aux Slot Left", bAcceptsInputItems: true, ...}
```

**How it works:**
- FSlot is a struct with many properties including `bAcceptsInputItems`
- When SlotsComponent spawns a slot from this array, it reads the struct values and applies them to the spawned slot actor
- Setting `bAcceptsInputItems = false` in the struct **WORKS** - Auto Arms ignore these slots

**What uses this system:**
- Backpack Aux slots (shoulder slots) - only 2 slots

### System B: ChildSlotComponent (DOES NOT WORK)

```
BackpackRail.uasset
  └── Export: Item Slot 1_GEN_VARIABLE (ChildSlotComponent)
      └── ChildSlotClass: PowerSlotGeneric_C (import reference)
      └── SlotVisible, Configuration, Transform, etc.
      └── NO bAcceptsInputItems property
```

**How it works:**
- ChildSlotComponent is a custom Astroneer C++ class
- It spawns a child actor of type `ChildSlotClass` (e.g., PowerSlotGeneric_C)
- The spawned actor gets its properties from the C++ class defaults
- There is NO mechanism to pass `bAcceptsInputItems` to the spawned slot
- Unlike UE4's ChildActorComponent, ChildSlotComponent has no `ChildActorTemplate` equivalent

**What uses this system:**
- Backpack Item Slots 1-8 (use PowerSlotGeneric_C)
- Terrain Tool augment slots
- Terrain Tool resource slots (use ResourceSlot_NoEject_C)
- Most other slots in the game

## What We Tried

### 1. Modify SlotsComponent.Slots Array - SUCCESS (Aux Slots Only)
- Used UAssetAPI to set `bAcceptsInputItems = false` in FSlot structs
- Result: **Works perfectly** for Aux slots

### 2. Add bAcceptsInputItems to ChildSlotComponent Exports - FAILED
- Added `bAcceptsInputItems = false` property to ChildSlotComponent exports
- Result: Property is ignored - ChildSlotComponent doesn't read or pass this property

### 3. Modify PowerSlotGeneric CDO (Default__PowerSlotGeneric_C) - FAILED
- Added `bAcceptsInputItems = false` to the blueprint CDO
- Result: Game loads but property is ignored
- Reason: `bAcceptsInputItems` is a C++ property on ItemSlot class, not exposed to blueprints
- The C++ default (true) is used, not the blueprint CDO value

### 4. Modify PowerSlot_Body CDO - CRASHED
- Attempted to modify parent class CDO
- Result: Game crashed on load

### 5. Runtime Lua Mod (UE4SS) - UNTESTED
- Created Lua mod to set `bAcceptsInputItems = false` at runtime
- Likely won't work because property isn't blueprint-exposed

## Slot Class Hierarchy

```
ItemSlot (C++ class)
  └── bAcceptsInputItems: bool = true (C++ default, NOT blueprint-exposed)
  │
  ├── PowerSlot (C++ class)
  │   └── PowerSlot_Body_C (Blueprint)
  │       └── PowerSlotGeneric_C (Blueprint) ← Used by Backpack Item Slots 1-8
  │
  └── ResourceSlot_C (Blueprint)
      └── ResourceSlot_NoEject_C (Blueprint) ← Used by Terrain Tool
```

## Remaining Approaches (Not Yet Attempted)

### Option 1: Convert Item Slots to SlotsComponent.Slots Array
Move the Item Slot definitions from ChildSlotComponent exports to entries in the SlotsComponent.Slots array.

**Pros:**
- Would definitely work (same pattern as Aux slots)

**Cons:**
- Very complex - need to replicate all slot configuration
- High risk of breaking the backpack
- Need to remove ChildSlotComponent exports and add corresponding Slots array entries

### Option 2: Create Custom Slot Blueprint Class
Create a new blueprint class `PowerSlotGeneric_NoInput_C` that inherits from PowerSlotGeneric and somehow overrides bAcceptsInputItems.

**Pros:**
- Would only affect backpack slots, not other slots in game

**Cons:**
- bAcceptsInputItems isn't blueprint-exposed, so can't override it
- Would need to find another mechanism (behavior component?)

### Option 3: Hook Auto Arm Target Selection (Lua/C++)
Find and hook the function that Auto Arms use to find valid drop-off targets, filter out player-owned slots.

**Pros:**
- Surgical fix that doesn't modify slot behavior
- Would work for all player slots

**Cons:**
- Requires finding the right function to hook
- May require C++ modding (more complex than Lua)

### Option 4: Modify Auto Arm Blueprint
Modify AutoCraneMedium_BP to exclude player-owned slots from targeting.

**Pros:**
- Fixes at the source

**Cons:**
- Auto Arm targeting logic may be in C++, not blueprint

## Key Files

| File | Purpose |
|------|---------|
| `BackpackRail.uasset` | Player backpack - contains Aux slots (SlotsComponent) and Item slots (ChildSlotComponent) |
| `PowerSlotGeneric.uasset` | Slot class used by Item Slots 1-8 |
| `ResourceSlot_NoEject.uasset` | Slot class used by Terrain Tool resource slots |
| `SmallDeform.uasset` | Terrain Tool base blueprint |
| `AutoCraneMedium_BP.uasset` | Auto Arm blueprint |

## Technical Details

### FSlot Struct Properties (partial list)
- `Name`: NameProperty - slot display name
- `SlotTemplate`: ObjectProperty - reference to slot class
- `SlotType`: EnumProperty (ESlotType)
- `ConnectorType`: EnumProperty (ESlotConnectorType)
- `Configuration`: EnumProperty (ESlotConfiguration)
- `bAcceptsInputItems`: BoolProperty - **THE KEY PROPERTY**
- `RelativeOffset`: Transform
- Many more...

### ChildSlotComponent Properties
- `ChildSlotClass`: ObjectProperty - class to spawn
- `SlotVisible`: BoolProperty
- `Configuration`: EnumProperty
- `RelativeLocation`, `RelativeRotation`, `RelativeScale3D`: Transform
- `bVisible`: BoolProperty
- **NO bAcceptsInputItems or template mechanism**

## Conclusion

The fundamental problem is that `bAcceptsInputItems` is only configurable through the FSlot struct in SlotsComponent, not through ChildSlotComponent or blueprint CDOs. Since Item Slots 1-8 and Terrain Tool slots use ChildSlotComponent, they cannot be configured to reject Auto Arm input through asset modification alone.

The most viable path forward is either:
1. Complex asset restructuring (move slots to SlotsComponent array)
2. Runtime hooking (intercept Auto Arm targeting logic)
3. Finding an undiscovered property or mechanism in ChildSlotComponent
