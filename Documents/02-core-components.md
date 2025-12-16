# Core Components

This document provides detailed information about each core component in the Narra Unity Plugin.

## Table of Contents
1. [NarraDialogueAsset](#narradialogueassset)
2. [NarraDialogueRunner](#narradialoguerunner)
3. [NarraSettings](#narrasettings)
4. [NarraLocalizationManager](#narrlocalizationmanager)
5. [NarraVoiceManager](#narravoicemanager)

---

## NarraDialogueAsset

`ScriptableObject` that holds the parsed dialogue data.

### Location
`Runtime/NarraDialogueAsset.cs`

### Usage

```csharp
// Create via menu: Create → Narra → Dialogue Asset
// Or via script:
var asset = ScriptableObject.CreateInstance<NarraDialogueAsset>();
```

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `jsonSource` | TextAsset | The source JSON file |
| `Metadata` | NarraMeta | Dialogue metadata (title, author, version) |

### Methods

| Method | Return Type | Description |
|--------|-------------|-------------|
| `GetData()` | NarraDialogueData | Returns parsed dialogue data |
| `Validate()` | bool | Validates the JSON structure |

---

## NarraDialogueRunner

The main runtime component that executes dialogues.

### Location
`Runtime/NarraDialogueRunner.cs`

### Inspector Fields

| Field | Type | Description |
|-------|------|-------------|
| `dialogueAsset` | NarraDialogueAsset | The dialogue to run |
| `settings` | NarraSettings | Optional global settings |
| `dialogueUI` | MonoBehaviour | UI implementation (INarraDialogueUI) |
| `voiceManager` | NarraVoiceManager | Optional voice manager |

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `IsRunning` | bool | Whether dialogue is currently active |
| `Context` | IReadOnlyDictionary<string, string> | Current variables |
| `CurrentLineIndex` | int | Current position in history |
| `TotalLinesInHistory` | int | Total visited lines |
| `CanGoPrevious` | bool | Can navigate back |
| `CanGoNext` | bool | Can navigate forward |
| `CurrentTypewriterSpeed` | TypewriterSpeed | Current text speed |
| `Metadata` | NarraMeta | Current dialogue metadata |

### Methods

#### Dialogue Control

```csharp
// Start dialogue
void StartDialogue();
void StartDialogue(Dictionary<string, string> inputContext);

// Select a choice (0-based index)
void Choose(int choiceIndex);

// Continue to next line
void Continue();

// Stop dialogue immediately
void StopDialogue();
```

#### Navigation

```csharp
// Go to previous line (if AllowPrevious is true in settings)
void GoPrevious();

// Go to next line or continue
void GoNext();

// Skip typewriter or skip entire dialogue
void Skip();
```

#### Settings

```csharp
// Set typewriter speed
void SetTypewriterSpeed(TypewriterSpeed speed);

// Enable/disable voice
void SetVoiceEnabled(bool enabled);

// Variable management
string GetVariable(string key);
void SetVariable(string key, string value);

// Runtime assignments
void SetDialogueAsset(NarraDialogueAsset asset);
void SetUI(INarraDialogueUI ui);
void SetSettings(NarraSettings newSettings);
```

---

## NarraSettings

`ScriptableObject` for global dialogue configuration.

### Location
`Runtime/NarraSettings.cs`

### Create
**Create → Narra → Settings**

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `DefaultTypewriterSpeed` | TypewriterSpeed | Normal | Default text speed |
| `TypewriterDelays` | Dictionary | - | Delay per speed level |
| `AllowPrevious` | bool | true | Allow Previous navigation |
| `AllowSkip` | bool | true | Allow Skip button |
| `AllowSkipDialogue` | bool | false | Allow skipping entire dialogue |
| `VoiceEnabled` | bool | true | Enable voice playback |
| `AutoContinueOnVoiceEnd` | bool | false | Auto-continue after voice ends |
| `DefaultLanguage` | string | "en" | Default language code |
| `SupportedLanguages` | string[] | ["en"] | Available languages |

### TypewriterSpeed Enum

| Value | Description |
|-------|-------------|
| `Slow` | Slow text reveal |
| `Normal` | Standard speed |
| `Fast` | Quick text reveal |
| `Instant` | No typewriter effect |

---

## NarraLocalizationManager

Singleton manager for multi-language support.

### Location
`Runtime/NarraLocalizationManager.cs`

### Usage

```csharp
// Get current language
string lang = NarraLocalizationManager.Instance.CurrentLanguage;

// Set language
NarraLocalizationManager.Instance.SetLanguage("vi");

// Check if language is supported
bool supported = NarraLocalizationManager.Instance.IsLanguageSupported("ja");
```

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `CurrentLanguage` | string | Current active language code |

### Events

| Event | Signature | Description |
|-------|-----------|-------------|
| `OnLanguageChanged` | Action<string> | Fired when language changes |

---

## NarraVoiceManager

Handles voice clip playback for dialogues.

### Location
`Runtime/NarraVoiceManager.cs`

### Inspector Fields

| Field | Type | Description |
|-------|------|-------------|
| `voiceClips` | VoiceClipEntry[] | Mapping of clip IDs to AudioClips |
| `audioSource` | AudioSource | Target audio source |

### Usage

```csharp
// Play a voice clip by ID
voiceManager.PlayVoice("line_001", onComplete: () => {
    Debug.Log("Voice finished!");
});

// Stop current playback
voiceManager.StopVoice();

// Check if playing
bool isPlaying = voiceManager.IsPlaying;
```

---

## Component Dependencies

```
┌──────────────────────┐
│  NarraDialogueRunner │
├──────────────────────┤
│ ● dialogueAsset      │──────► NarraDialogueAsset
│ ● settings           │──────► NarraSettings (optional)
│ ● dialogueUI         │──────► INarraDialogueUI (your impl)
│ ● voiceManager       │──────► NarraVoiceManager (optional)
└──────────────────────┘
                │
                ▼
    NarraLocalizationManager (singleton)
```

---

## Next Steps

- [Implementing Custom UI](03-implementing-custom-ui.md) - Create your own dialogue UI
- [Events and Callbacks](04-events-and-callbacks.md) - React to dialogue events
