# Localization

This guide covers multi-language support in Narra dialogues.

## Table of Contents
1. [Setup](#setup)
2. [Writing Localized Narra Scripts](#writing-localized-narra-scripts)
3. [Narra Script Syntax](#narra-script-syntax)
4. [Runtime Language Switching](#runtime-language-switching)
5. [Best Practices](#best-practices)

---

## Setup

### 1. Create NarraSettings

1. Right-click in Project → **Create → Narra → Settings**
2. Configure supported languages:

```
Default Language: en
Supported Languages:
  - en (English)
  - vi (Vietnamese)
  - ja (Japanese)
```

### 2. Assign to Runner

Drag the NarraSettings asset to your `NarraDialogueRunner` component.

---

## Narra Script Syntax

### Single Language (No tag needed)
```narra
Merchant: Welcome to my shop!
```

### Single Language with Voice
```narra
<<voice:merchant_welcome_01>>
Merchant: Welcome to my shop!
```

### Multi-Language
```narra
<<lang:vi>>
Người bán hàng: Chào mừng đến cửa hàng của ta!

<<lang:en>>
Merchant: Welcome to my shop!
```

### Multi-Language with Voice
```narra
<<lang:vi voice:merchant_vi_01>>
Người bán hàng: Chào mừng đến cửa hàng của ta!

<<lang:en voice:merchant_en_01>>
Merchant: Welcome to my shop!
```

---

## Writing Localized Narra Scripts

### JSON Structure with Localization (v0.6.0+)

The new format includes full localized content with text, speaker, and voice:

```json
{
  "nodes": [
    {
      "id": "line_001",
      "type": "dialogue",
      "speaker": "Merchant",
      "localized": {
        "vi": {
          "text": "Chào mừng đến cửa hàng của ta!",
          "speaker": "Người bán hàng",
          "voice": "merchant_vi_01"
        },
        "en": {
          "text": "Welcome to my shop!",
          "speaker": "Merchant",
          "voice": "merchant_en_01"
        }
      }
    }
  ]
}
```

### Single Language JSON (Backward Compatible)

```json
{
  "nodes": [
    {
      "id": "line_001",
      "type": "dialogue",
      "speaker": "Merchant",
      "text": "Welcome to my shop!",
      "voice": "merchant_welcome_01"
    }
  ]
}
```

### How It Works

1. If `localized` object exists, the system uses it to get language-specific content
2. Each language entry can have its own `text`, `speaker`, and `voice`
3. If current language is not found, falls back to "default" key or single-language fields
4. At runtime, `NarraDialogueRunner` automatically picks the correct content based on current language

---

## Runtime Language Switching

### Using NarraLocalizationManager

```csharp
using Narra.Runtime;
using UnityEngine;

public class LanguageSelector : MonoBehaviour
{
    public void SetEnglish()
    {
        NarraLocalizationManager.Instance.SetLanguage("en");
    }
    
    public void SetVietnamese()
    {
        NarraLocalizationManager.Instance.SetLanguage("vi");
    }
    
    public void SetJapanese()
    {
        NarraLocalizationManager.Instance.SetLanguage("ja");
    }
}
```

### Listening for Language Changes

```csharp
private void Start()
{
    NarraLocalizationManager.Instance.OnLanguageChanged += HandleLanguageChange;
}

private void HandleLanguageChange(string newLanguage)
{
    Debug.Log($"Language changed to: {newLanguage}");
    // Update UI labels, etc.
}
```

### Getting Current Language

```csharp
string current = NarraLocalizationManager.Instance.CurrentLanguage;
bool isSupported = NarraLocalizationManager.Instance.IsLanguageSupported("fr");
```

---

## Best Practices

### 1. Use ISO Language Codes

| Code | Language |
|------|----------|
| en | English |
| vi | Vietnamese |
| ja | Japanese |
| ko | Korean |
| zh-CN | Simplified Chinese |
| zh-TW | Traditional Chinese |
| fr | French |
| de | German |
| es | Spanish |

### 2. Set Default in Settings

Always configure a default language in `NarraSettings` as fallback:

```csharp
// If requested language not found, falls back to default
NarraLocalizationManager.Instance.SetLanguage("fr"); // Not supported
// → Uses DefaultLanguage from settings
```

### 3. Save Language Preference

```csharp
// Save
PlayerPrefs.SetString("language", 
    NarraLocalizationManager.Instance.CurrentLanguage);

// Load on startup
string savedLang = PlayerPrefs.GetString("language", "en");
NarraLocalizationManager.Instance.SetLanguage(savedLang);
```

### 4. Handle Missing Translations

If a translation is missing, the system falls back to the default `text` field:

```json
{
  "text": "Hello!", // Fallback if language not found
  "localized": {
    "vi": "Xin chào!"
    // Missing "ja" → uses "Hello!"
  }
}
```

---

## Next Steps

- [Voice Integration](06-voice-integration.md) - Add voice clips to dialogues
- [API Reference](07-api-reference.md) - Complete API documentation
