# Narra Unity Plugin

A Unity plugin for playing dialogues written in Narra language.

## Features

- 📝 **JSON Dialogue Import** - Load dialogues exported from VS Code
- 🌍 **Multi-Language Support** - Built-in localization system
- 🔊 **Voice Integration** - Voice clip playback support
- 🎮 **Event System** - Callbacks for UI integration
- ⚡ **Runtime Variable System** - Dynamic dialogue branching
- 📱 **History & Navigation** - Previous/Next dialogue support

## Installation

1. Copy the `NarraUnityPlugin` folder into your `Assets/Plugins/` directory
2. The folder structure should be:
```
Assets/
  Plugins/
    NarraUnityPlugin/
      Runtime/
      Editor/
      Documents/
```

## Quick Start

### 1. Write Dialogue in VS Code

Create a `.narra` file:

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
        <<break>>
    <<endif>>
<<end>>
```

### 2. Export to JSON

Right-click in VS Code → "Narra: Export to JSON"

### 3. Set Up in Unity

```csharp
using Narra.Runtime;
using UnityEngine;

public class NPCDialogue : MonoBehaviour
{
    public NarraDialogueRunner runner;
    
    public void StartTalk()
    {
        var context = new Dictionary<string, string>
        {
            { "status", "not_started" }
        };
        
        runner.StartDialogue(context);
    }
}
```

## JSON Format

The exported JSON structure:

```json
{
  "entry": "start_dialogue",
  "meta": {
    "title": "Scene Title",
    "npc": {
      "merchant": {
        "vi": "Người bán hàng",
        "en": "Merchant"
      }
    },
    "status": ["not_started", "completed"]
  },
  "nodes": [
    {
      "id": "node_id",
      "type": "dialogue",
      "speaker": "Merchant",
      "localized": {
        "vi": { "text": "Chào mừng!", "voice": "clip_vi" },
        "en": { "text": "Welcome!", "voice": "clip_en" }
      }
    }
  ]
}
```

## Localization

### Set Language

```csharp
NarraLocalizationManager.Instance.SetLanguage("en");
```

### Get Current Language

```csharp
string lang = NarraLocalizationManager.Instance.CurrentLanguage;
```

### Listen for Changes

```csharp
NarraLocalizationManager.Instance.OnLanguageChanged += (lang) =>
{
    Debug.Log($"Language changed to: {lang}");
};
```

## Events

```csharp
runner.OnDialogueStarted += () => { /* show UI */ };
runner.OnDialogueLine += (speaker, text) => { /* display line */ };
runner.OnChoice += (choices) => { /* show choices */ };
runner.OnVariablesChanged += (vars) => { /* update game state */ };
runner.OnDialogueEnd += () => { /* hide UI */ };
```

## Once Dialogues

Dialogues marked with `<<once key:xxx>>` play only once:

```csharp
// Check if played
bool played = NarraDialogueRunner.HasOnceBeenPlayed("merchant_intro");

// Reset all once tracking (new game)
NarraDialogueRunner.ResetOnceTracking();
```

## Components

| Component | Description |
|-----------|-------------|
| `NarraDialogueRunner` | Core dialogue execution |
| `NarraDialogueAsset` | ScriptableObject holding dialogue data |
| `NarraVoiceManager` | Voice clip playback |
| `NarraSettings` | Global settings |
| `NarraLocalizationManager` | Language management |

## Documentation

See the `Documents/` folder for detailed guides:

1. [Getting Started](Documents/01-getting-started.md)
2. [Core Components](Documents/02-core-components.md)
3. [Implementing Custom UI](Documents/03-implementing-custom-ui.md)
4. [Events and Callbacks](Documents/04-events-and-callbacks.md)
5. [Localization](Documents/05-localization.md)
6. [Voice Integration](Documents/06-voice-integration.md)
7. [API Reference](Documents/07-api-reference.md)
8. [Once Dialogues](Documents/08-once-dialogues.md)

## Requirements

- Unity 2021.3 or later
- .NET Standard 2.1

## License

MIT
