# Once Dialogues

This guide explains how to use the `<<once>>` feature for dialogues that should only play once.

## Table of Contents
1. [Overview](#overview)
2. [Narra Script Syntax](#narra-script-syntax)
3. [JSON Structure](#json-structure)
4. [Runtime Management](#runtime-management)
5. [Use Cases](#use-cases)

---

## Overview

The `<<once>>` tag marks dialogue lines that should only be displayed once per game session. This is useful for:
- Introduction dialogues
- Tutorial hints
- First-time greetings
- One-time story revelations

---

## Narra Script Syntax

### Basic Once Dialogue
```narra
<<once key:merchant_intro>>
Merchant: Ah, a new customer! Let me show you around.
```

### Once with Multi-Language
```narra
<<once key:merchant_intro>>
<<lang:vi>>
Người bán hàng: Ồ, khách hàng mới! Để ta giới thiệu cho cháu.

<<lang:en>>
Merchant: Ah, a new customer! Let me show you around.
```

### Once with Voice
```narra
<<once key:merchant_intro>>
<<lang:vi voice:merchant_intro_vi>>
Người bán hàng: Ồ, khách hàng mới! Để ta giới thiệu cho cháu.

<<lang:en voice:merchant_intro_en>>
Merchant: Ah, a new customer! Let me show you around.
```

---

## JSON Structure

### Single Language Once Node
```json
{
  "id": "line_001",
  "type": "once",
  "key": "merchant_intro",
  "node": {
    "id": "line_001_inner",
    "type": "dialogue",
    "speaker": "Merchant",
    "text": "Ah, a new customer! Let me show you around.",
    "voice": "merchant_intro_01"
  },
  "next": "line_002"
}
```

### Multi-Language Once Node
```json
{
  "id": "line_001",
  "type": "once",
  "key": "merchant_intro",
  "node": {
    "id": "line_001_inner",
    "type": "dialogue",
    "speaker": "Merchant",
    "localized": {
      "vi": {
        "text": "Ồ, khách hàng mới! Để ta giới thiệu cho cháu.",
        "speaker": "Người bán hàng",
        "voice": "merchant_intro_vi"
      },
      "en": {
        "text": "Ah, a new customer! Let me show you around.",
        "speaker": "Merchant",
        "voice": "merchant_intro_en"
      }
    }
  },
  "next": "line_002"
}
```

---

## Runtime Management

### Checking if Once has been Played
```csharp
using Narra.Runtime;

// Check if a specific once dialogue has been played
bool hasPlayed = NarraDialogueRunner.HasOnceBeenPlayed("merchant_intro");

if (!hasPlayed)
{
    Debug.Log("First time meeting the merchant!");
}
```

### Manually Marking as Played
```csharp
// Mark a once dialogue as played without running dialogue
NarraDialogueRunner.MarkOnceAsPlayed("merchant_intro");
```

### Resetting Once Tracking
```csharp
// Reset all once dialogues (useful for New Game)
NarraDialogueRunner.ResetOnceTracking();
```

### Saving/Loading Once State

The once tracking is stored in static memory by default. For persistent save/load:

```csharp
using System.Collections.Generic;
using UnityEngine;

public class OnceStateManager : MonoBehaviour
{
    private const string SaveKey = "NarraOnceKeys";
    
    public void SaveOnceState()
    {
        // Get all played keys and save them
        // Note: You may need to extend NarraDialogueRunner to expose keys
        PlayerPrefs.SetString(SaveKey, string.Join(",", GetPlayedKeys()));
        PlayerPrefs.Save();
    }
    
    public void LoadOnceState()
    {
        // Reset first
        NarraDialogueRunner.ResetOnceTracking();
        
        // Load saved keys
        string saved = PlayerPrefs.GetString(SaveKey, "");
        if (!string.IsNullOrEmpty(saved))
        {
            foreach (var key in saved.Split(','))
            {
                NarraDialogueRunner.MarkOnceAsPlayed(key);
            }
        }
    }
}
```

---

## Use Cases

### 1. Tutorial Introduction
```narra
<<once key:tutorial_welcome>>
Guide: Welcome, traveler! Let me teach you the basics.

// Regular dialogue continues...
Guide: Ready to explore?
```

### 2. First-Time NPC Greeting
```narra
<<if status:not_started>>
    <<once key:blacksmith_intro>>
    Blacksmith: New face in town, eh? I'm the local blacksmith.
    
    // Regular greeting
    Blacksmith: Need any weapons or armor?
<<endif>>
```

### 3. Story Revelation
```narra
<<once key:secret_revealed>>
<<lang:vi>>
Nhà hiền triết: Cháu chính là người được chọn!

<<lang:en>>
Sage: You are the chosen one!

// Regular dialogue
<<lang:vi>>
Nhà hiền triết: Hãy cẩn thận trên con đường phía trước.

<<lang:en>>
Sage: Be careful on the path ahead.
```

---

## Key Naming Best Practices

| Format | Example | Use Case |
|--------|---------|----------|
| `{npc}_{event}` | `merchant_intro` | NPC first meeting |
| `{location}_{event}` | `village_arrival` | Location events |
| `{quest}_{stage}` | `dragon_quest_start` | Quest dialogues |
| `tutorial_{topic}` | `tutorial_combat` | Tutorial sections |

---

## Next Steps

- [API Reference](07-api-reference.md) - Complete API documentation
- [Localization](05-localization.md) - Multi-language support
- [Voice Integration](06-voice-integration.md) - Voice clip setup

