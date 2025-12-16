# Voice Integration

This guide explains how to add voice clips to your dialogues.

## Table of Contents
1. [Setup](#setup)
2. [Adding Voice Clips](#adding-voice-clips)
3. [Configuration Options](#configuration-options)
4. [Auto-Continue](#auto-continue)

---

## Setup

### 1. Add NarraVoiceManager

1. Create a GameObject with `NarraVoiceManager` component
2. Add an `AudioSource` (or let it create one automatically)
3. Assign to your `NarraDialogueRunner`

### 2. Configure Voice Clips

In the NarraVoiceManager Inspector:

```
Voice Clips:
  [0] ID: "line_001"  →  AudioClip: shop_welcome.wav
  [1] ID: "line_002"  →  AudioClip: shop_help.wav
  [2] ID: "line_003"  →  AudioClip: shop_goodbye.wav
```

---

## Adding Voice Clips

### Narra Script Syntax (v0.6.0+)

**Single language with voice:**
```narra
<<voice:shop_welcome>>
Shopkeeper: Welcome to my shop!
```

**Multi-language with voice:**
```narra
<<lang:vi voice:shop_welcome_vi>>
Chủ cửa hàng: Chào mừng đến cửa hàng của tôi!

<<lang:en voice:shop_welcome_en>>
Shopkeeper: Welcome to my shop!
```

### JSON Structure (Single Language)

```json
{
  "nodes": [
    {
      "id": "line_001",
      "type": "dialogue",
      "speaker": "Shopkeeper",
      "text": "Welcome to my shop!",
      "voice": "shop_welcome"
    }
  ]
}
```

### JSON Structure (Multi-Language with Voice)

```json
{
  "nodes": [
    {
      "id": "line_001",
      "type": "dialogue",
      "speaker": "Shopkeeper",
      "localized": {
        "vi": {
          "text": "Chào mừng đến cửa hàng của tôi!",
          "speaker": "Chủ cửa hàng",
          "voice": "shop_welcome_vi"
        },
        "en": {
          "text": "Welcome to my shop!",
          "speaker": "Shopkeeper",
          "voice": "shop_welcome_en"
        }
      }
    }
  ]
}
```

### Naming Convention

Recommended voice clip ID format:
- `{character}_{lang}_{number}` → `shopkeeper_en_001`
- `{character}_{scene}_{lang}` → `shopkeeper_intro_vi`
- Or match node IDs directly → `line_001`

---

## Configuration Options

### NarraSettings

| Option | Default | Description |
|--------|---------|-------------|
| `VoiceEnabled` | true | Master toggle for voice |
| `AutoContinueOnVoiceEnd` | false | Auto-advance after voice ends |

### Runtime Control

```csharp
// Enable/disable voice globally
runner.SetVoiceEnabled(true);
runner.SetVoiceEnabled(false);

// Check voice state via UI
if (myUI.IsVoicePlaying)
{
    Debug.Log("Voice is playing");
}
```

---

## Auto-Continue

When `AutoContinueOnVoiceEnd` is enabled:

1. Dialogue line appears
2. Voice clip plays
3. When voice ends → automatically continues to next line
4. Player doesn't need to click "Continue"

### Enable in Settings

```
NarraSettings:
  Voice Enabled: ✓
  Auto Continue On Voice End: ✓
```

### Enable via Code

```csharp
settings.AutoContinueOnVoiceEnd = true;
```

### Use Case

Ideal for:
- Cinematic dialogues
- Fully voiced games
- Accessibility features

---

## Advanced Usage

### Custom Voice Manager

```csharp
public class MyVoiceManager : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    private Dictionary<string, AudioClip> clips = new();
    
    public void LoadVoiceBundle(string bundleName)
    {
        // Load from AssetBundle
        var bundle = AssetBundle.LoadFromFile(bundleName);
        foreach (var clip in bundle.LoadAllAssets<AudioClip>())
        {
            clips[clip.name] = clip;
        }
    }
    
    public void PlayVoice(string clipId, Action onComplete)
    {
        if (clips.TryGetValue(clipId, out var clip))
        {
            audioSource.clip = clip;
            audioSource.Play();
            StartCoroutine(WaitForEnd(clip.length, onComplete));
        }
        else
        {
            onComplete?.Invoke();
        }
    }
    
    private IEnumerator WaitForEnd(float duration, Action onComplete)
    {
        yield return new WaitForSeconds(duration);
        onComplete?.Invoke();
    }
}
```

### Localized Voice Clips

For multi-language voice:

```json
{
  "voiceClipId": "line_001",
  "localizedVoice": {
    "en": "line_001_en",
    "ja": "line_001_ja"
  }
}
```

---

## Next Steps

- [API Reference](07-api-reference.md) - Complete API documentation
