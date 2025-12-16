# Getting Started with Narra Unity Plugin

Welcome to Narra! This guide will help you integrate Narra dialogues into your Unity game.

## What is Narra?

Narra is a dialogue scripting system consisting of:
1. **Narra Language** - A DSL for writing game dialogues
2. **VS Code Extension** - For editing `.narra` files with syntax highlighting and autocomplete
3. **Unity Plugin** - For playing dialogues in your game

## Installation

### 1. Install the VS Code Extension

1. Open VS Code
2. Go to Extensions (Ctrl+Shift+X)
3. Search for "Narra Language"
4. Click Install

Or install manually:
```bash
code --install-extension narra-0.7.0.vsix
```

### 2. Add Narra Unity Plugin to Your Project

1. Download the Narra Unity Plugin
2. Copy the `NarraUnityPlugin` folder into your `Assets/Plugins/` directory
3. The folder structure should be:
```
Assets/
  Plugins/
    NarraUnityPlugin/
      Runtime/
      Editor/
```

## Quick Start

### Step 1: Write a Dialogue

Create a new file `shop.narra`:

```narra
---
title: Shop Dialogue
titleId: shop_001

npc:
    merchant:
        vi: Người bán hàng
        en: Merchant

status:
    - not_started
    - completed
---
<<start>>
    <<if status:not_started>>
        <<lang:vi>> Người bán hàng: Chào mừng!
        <<lang:en>> Merchant: Welcome!
        
        <<set>>
            - status = "completed"
        <<break>>
    <<else>>
        <<lang:vi>> Người bán hàng: Hẹn gặp lại!
        <<lang:en>> Merchant: See you!
        <<break>>
    <<endif>>
<<end>>
```

### Step 2: Export to JSON

In VS Code:
1. Open your `.narra` file
2. Right-click → "Narra: Export to JSON"
3. A `.json` file is created next to your `.narra` file

### Step 3: Import to Unity

1. Move the `.json` file to your Unity project (e.g., `Assets/Dialogues/`)
2. Right-click the JSON file → Create → Narra → Dialogue Asset
3. Or create a new `NarraDialogueAsset` and drag the JSON file to it

### Step 4: Set Up the Dialogue Runner

1. Create an empty GameObject
2. Add `NarraDialogueRunner` component
3. Assign your `NarraDialogueAsset`
4. Create or assign a UI that implements `INarraDialogueUI`

### Step 5: Start the Dialogue

```csharp
public class NPCInteraction : MonoBehaviour
{
    public NarraDialogueRunner dialogueRunner;
    
    void OnInteract()
    {
        // Start with context (variables)
        var context = new Dictionary<string, string>
        {
            { "status", "not_started" }
        };
        
        dialogueRunner.StartDialogue(context);
    }
}
```

## Basic Concepts

### Dialogue Assets

`NarraDialogueAsset` is a ScriptableObject that holds parsed dialogue data from JSON.

### Dialogue Runner

`NarraDialogueRunner` executes the dialogue, handling:
- Node navigation
- Condition evaluation
- Variable updates
- Event callbacks

### Dialogue UI

Your UI must implement `INarraDialogueUI` interface. See [Implementing Custom UI](03-implementing-custom-ui.md).

### Localization

Set the current language:
```csharp
NarraLocalizationManager.Instance.SetLanguage("en");
```

The runner automatically shows text in the current language.

## Next Steps

- [Core Components](02-core-components.md) - Detailed component reference
- [Implementing Custom UI](03-implementing-custom-ui.md) - Build your dialogue UI
- [Events and Callbacks](04-events-and-callbacks.md) - Handle dialogue events
- [Localization](05-localization.md) - Multi-language support
- [Voice Integration](06-voice-integration.md) - Add voice clips
