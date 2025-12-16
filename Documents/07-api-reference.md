# API Reference

Complete reference for all Narra Unity Plugin classes and interfaces.

---

## NarraDialogueRunner

Main component for running dialogues.

### Properties

```csharp
bool IsRunning { get; }
IReadOnlyDictionary<string, string> Context { get; }
int CurrentLineIndex { get; }
int TotalLinesInHistory { get; }
bool CanGoPrevious { get; }
bool CanGoNext { get; }
TypewriterSpeed CurrentTypewriterSpeed { get; }
NarraMeta Metadata { get; }
```

### Methods

```csharp
// Start
void StartDialogue()
void StartDialogue(Dictionary<string, string> inputContext)

// Control
void Continue()
void Choose(int choiceIndex)
void StopDialogue()

// Navigation
void GoPrevious()
void GoNext()
void Skip()

// Settings
void SetTypewriterSpeed(TypewriterSpeed speed)
void SetVoiceEnabled(bool enabled)
string GetVariable(string key)
void SetVariable(string key, string value)
void SetDialogueAsset(NarraDialogueAsset asset)
void SetUI(INarraDialogueUI ui)
void SetSettings(NarraSettings settings)
```

### Events

```csharp
event Action OnDialogueStarted
event Action<string, string> OnDialogueLine
event Action<string[]> OnChoice
event Action<Dictionary<string, string>> OnVariablesChanged
event Action OnDialogueEnd
event Action OnTypewriterComplete
event Action OnDialogueSkipped
```

---

## INarraDialogueUI

Interface for custom UI implementations.

### Core Display

```csharp
void ShowLine(string speaker, string text, Action onContinue)
void ShowLineWithTypewriter(string speaker, string text, float charDelay,
    Action onTypewriterComplete, Action onSkip, Action onContinue)
void ShowChoices(string[] choices, Action<int> onChoiceSelected)
void Close()
bool IsShowing { get; }
```

### Navigation

```csharp
void SetNavigationState(bool canPrevious, bool canNext, bool canSkip)
void SetPreviousCallback(Action onPrevious)
void SetNextCallback(Action onNext)
void SetSkipCallback(Action onSkip)
```

### Voice

```csharp
void PlayVoice(AudioClip clip, Action onComplete)
void StopVoice()
bool IsVoicePlaying { get; }
```

### Progress

```csharp
void UpdateProgress(int current, int total)
```

---

## NarraDialogueAsset

ScriptableObject holding dialogue data.

### Public Methods

```csharp
NarraDialogueData GetData()
bool Validate()
```

### Editor Properties

```csharp
TextAsset jsonSource  // Source JSON file
```

---

## NarraSettings

Global configuration ScriptableObject.

### Properties

```csharp
TypewriterSpeed DefaultTypewriterSpeed
bool AllowPrevious
bool AllowSkip
bool AllowSkipDialogue
bool VoiceEnabled
bool AutoContinueOnVoiceEnd
string DefaultLanguage
string[] SupportedLanguages
```

### Methods

```csharp
float GetTypewriterDelay(TypewriterSpeed speed)
```

---

## NarraLocalizationManager

Singleton for language management.

### Access

```csharp
NarraLocalizationManager.Instance
```

### Properties

```csharp
string CurrentLanguage { get; }
```

### Methods

```csharp
void Initialize(NarraSettings settings)
void SetLanguage(string languageCode)
bool IsLanguageSupported(string languageCode)
```

### Events

```csharp
event Action<string> OnLanguageChanged
```

---

## NarraVoiceManager

Handles voice playback.

### Properties

```csharp
bool IsPlaying { get; }
```

### Methods

```csharp
void PlayVoice(string clipId, Action onComplete = null)
void StopVoice()
void SetVolume(float volume)
AudioClip GetClip(string clipId)
```

---

## TypewriterSpeed (Enum)

```csharp
public enum TypewriterSpeed
{
    Slow,     // ~0.08s per char
    Normal,   // ~0.04s per char
    Fast,     // ~0.02s per char
    Instant   // No delay
}
```

---

## Data Classes

### NarraDialogueData

```csharp
public class NarraDialogueData
{
    public NarraMeta meta;
    public string entry;          // Entry point node ID
    public List<NarraNode> nodes;
    
    public NarraNode GetNode(string id);
    public NarraNode GetNextNodeInSequence(string currentId);
}
```

### NarraMeta

```csharp
public class NarraMeta
{
    public string title;
    public string author;
    public string version;
    public string description;
}
```

### NarraNode

```csharp
public class NarraNode
{
    public string id;
    public string type;        // dialogue, choice, condition_block, set, etc.
    public string speaker;
    public string text;
    public string next;
    public string voiceClipId;
    public Dictionary<string, string> localized;
    public List<NarraChoice> choices;
    public List<NarraBranch> branches;
    public Dictionary<string, string> setVars;
    
    public string GetLocalizedText(string langCode);
}
```

### NarraChoice

```csharp
public class NarraChoice
{
    public string text;
    public string next;  // Next node ID
}
```

### NarraBranch

```csharp
public class NarraBranch
{
    public NarraCondition condition;
    public string entry;  // Entry node ID for this branch
}
```

### NarraCondition

```csharp
public class NarraCondition
{
    public string left;
    public string op;     // ==, !=, <, >, <=, >=
    public string right;
    
    public bool Evaluate(Dictionary<string, string> context);
}
```

---

## Node Types

| Type | Description |
|------|-------------|
| `start`, `start_dialogue` | Entry point |
| `dialogue` | Dialogue line |
| `choice` | Player choices |
| `condition_block` | Conditional branching |
| `set` | Variable assignment |
| `close_dialogue` | Temporary close |
| `end_dialogue`, `end` | Complete end |
