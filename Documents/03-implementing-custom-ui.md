# Implementing Custom UI

This guide shows you how to create your own dialogue UI by implementing the `INarraDialogueUI` interface.

## Table of Contents
1. [Interface Overview](#interface-overview)
2. [Complete Example](#complete-example)
3. [UI Elements](#ui-elements)
4. [Best Practices](#best-practices)

---

## Interface Overview

The `INarraDialogueUI` interface defines all the methods your UI must implement to work with `NarraDialogueRunner`.

### Location
`Runtime/INarraDialogueUI.cs`

### Interface Members

```csharp
public interface INarraDialogueUI
{
    // Core Display
    void ShowLine(string speaker, string text, Action onContinue);
    void ShowLineWithTypewriter(string speaker, string text, float charDelay,
        Action onTypewriterComplete, Action onSkip, Action onContinue);
    void ShowChoices(string[] choices, Action<int> onChoiceSelected);
    void Close();
    bool IsShowing { get; }
    
    // Navigation
    void SetNavigationState(bool canPrevious, bool canNext, bool canSkip);
    void SetPreviousCallback(Action onPrevious);
    void SetNextCallback(Action onNext);
    void SetSkipCallback(Action onSkip);
    
    // Voice
    void PlayVoice(AudioClip clip, Action onComplete);
    void StopVoice();
    bool IsVoicePlaying { get; }
    
    // Progress
    void UpdateProgress(int current, int total);
}
```

---

## Complete Example

Here's a full implementation that you can use as a starting point:

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Narra.Runtime;

public class MyDialogueUI : MonoBehaviour, INarraDialogueUI
{
    [Header("Main Panel")]
    [SerializeField] private GameObject dialoguePanel;
    
    [Header("Text Display")]
    [SerializeField] private Text speakerText;
    [SerializeField] private Text dialogueText;
    
    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button skipButton;
    
    [Header("Choices")]
    [SerializeField] private Transform choicesContainer;
    [SerializeField] private Button choiceButtonPrefab;
    
    [Header("Progress")]
    [SerializeField] private Text progressText;
    
    [Header("Voice")]
    [SerializeField] private AudioSource audioSource;
    
    // Callbacks
    private Action _onContinue;
    private Action _onPrevious;
    private Action _onNext;
    private Action _onSkip;
    private Action _onSkipTypewriter;
    private Action<int> _onChoiceSelected;
    private Action _onVoiceComplete;
    
    // State
    private List<Button> _spawnedChoices = new List<Button>();
    private Coroutine _typewriterCoroutine;
    private bool _isTypewriting;
    private string _fullText;
    
    // Properties
    public bool IsShowing => dialoguePanel != null && dialoguePanel.activeSelf;
    public bool IsVoicePlaying => audioSource != null && audioSource.isPlaying;
    
    private void Awake()
    {
        // Setup button listeners
        if (continueButton) continueButton.onClick.AddListener(OnContinueClicked);
        if (previousButton) previousButton.onClick.AddListener(OnPreviousClicked);
        if (nextButton) nextButton.onClick.AddListener(OnNextClicked);
        if (skipButton) skipButton.onClick.AddListener(OnSkipClicked);
        
        // Hide initially
        if (dialoguePanel) dialoguePanel.SetActive(false);
    }
    
    #region Core Display
    
    public void ShowLine(string speaker, string text, Action onContinue)
    {
        _onContinue = onContinue;
        StopTypewriter();
        ClearChoices();
        
        dialoguePanel.SetActive(true);
        speakerText.text = speaker ?? "";
        speakerText.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
        dialogueText.text = text;
        continueButton.gameObject.SetActive(true);
    }
    
    public void ShowLineWithTypewriter(string speaker, string text, float charDelay,
        Action onTypewriterComplete, Action onSkip, Action onContinue)
    {
        _onContinue = onContinue;
        _onSkipTypewriter = onSkip;
        _fullText = text;
        
        StopTypewriter();
        ClearChoices();
        
        dialoguePanel.SetActive(true);
        speakerText.text = speaker ?? "";
        speakerText.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
        continueButton.gameObject.SetActive(false); // Show after typewriter completes
        
        _typewriterCoroutine = StartCoroutine(TypewriterRoutine(text, charDelay, () => {
            continueButton.gameObject.SetActive(true);
            onTypewriterComplete?.Invoke();
        }));
    }
    
    private IEnumerator TypewriterRoutine(string text, float delay, Action onComplete)
    {
        _isTypewriting = true;
        dialogueText.text = "";
        
        foreach (char c in text)
        {
            if (!_isTypewriting) break;
            dialogueText.text += c;
            yield return new WaitForSeconds(delay);
        }
        
        dialogueText.text = text; // Ensure full text is shown
        _isTypewriting = false;
        onComplete?.Invoke();
    }
    
    public void ShowChoices(string[] choices, Action<int> onChoiceSelected)
    {
        _onChoiceSelected = onChoiceSelected;
        StopTypewriter();
        ClearChoices();
        
        dialoguePanel.SetActive(true);
        continueButton.gameObject.SetActive(false);
        
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i; // Capture for closure
            var btn = Instantiate(choiceButtonPrefab, choicesContainer);
            btn.GetComponentInChildren<Text>().text = choices[i];
            btn.onClick.AddListener(() => OnChoiceSelected(index));
            btn.gameObject.SetActive(true);
            _spawnedChoices.Add(btn);
        }
    }
    
    public void Close()
    {
        StopTypewriter();
        StopVoice();
        ClearChoices();
        dialoguePanel.SetActive(false);
    }
    
    #endregion
    
    #region Navigation
    
    public void SetNavigationState(bool canPrevious, bool canNext, bool canSkip)
    {
        if (previousButton) previousButton.interactable = canPrevious;
        if (nextButton) nextButton.interactable = canNext;
        if (skipButton)
        {
            skipButton.interactable = canSkip;
            skipButton.gameObject.SetActive(canSkip);
        }
    }
    
    public void SetPreviousCallback(Action onPrevious) => _onPrevious = onPrevious;
    public void SetNextCallback(Action onNext) => _onNext = onNext;
    public void SetSkipCallback(Action onSkip) => _onSkip = onSkip;
    
    #endregion
    
    #region Voice
    
    public void PlayVoice(AudioClip clip, Action onComplete)
    {
        if (audioSource == null || clip == null)
        {
            onComplete?.Invoke();
            return;
        }
        
        audioSource.clip = clip;
        audioSource.Play();
        _onVoiceComplete = onComplete;
        StartCoroutine(WaitForVoice(clip.length, onComplete));
    }
    
    private IEnumerator WaitForVoice(float duration, Action onComplete)
    {
        yield return new WaitForSeconds(duration);
        onComplete?.Invoke();
    }
    
    public void StopVoice()
    {
        if (audioSource) audioSource.Stop();
        _onVoiceComplete = null;
    }
    
    #endregion
    
    #region Progress
    
    public void UpdateProgress(int current, int total)
    {
        if (progressText)
        {
            progressText.text = $"{current}/{total}";
            progressText.gameObject.SetActive(total > 0);
        }
    }
    
    #endregion
    
    #region Helpers
    
    private void StopTypewriter()
    {
        if (_typewriterCoroutine != null)
        {
            StopCoroutine(_typewriterCoroutine);
            _typewriterCoroutine = null;
        }
        _isTypewriting = false;
    }
    
    private void ClearChoices()
    {
        foreach (var btn in _spawnedChoices)
        {
            if (btn) Destroy(btn.gameObject);
        }
        _spawnedChoices.Clear();
    }
    
    private void OnContinueClicked() => _onContinue?.Invoke();
    private void OnPreviousClicked() => _onPrevious?.Invoke();
    private void OnNextClicked() => _onNext?.Invoke();
    
    private void OnSkipClicked()
    {
        if (_isTypewriting)
        {
            StopTypewriter();
            dialogueText.text = _fullText;
            continueButton.gameObject.SetActive(true);
            _onSkipTypewriter?.Invoke();
        }
        else
        {
            _onSkip?.Invoke();
        }
    }
    
    private void OnChoiceSelected(int index)
    {
        var callback = _onChoiceSelected;
        _onChoiceSelected = null;
        ClearChoices();
        callback?.Invoke(index);
    }
    
    #endregion
}
```

---

## UI Elements

### Required UI Hierarchy

```
Canvas
├── DialoguePanel (GameObject with CanvasGroup)
│   ├── SpeakerText (Text)
│   ├── DialogueText (Text)
│   ├── ContinueButton (Button)
│   ├── NavigationPanel
│   │   ├── PreviousButton (Button)
│   │   ├── ProgressText (Text)
│   │   ├── NextButton (Button)
│   │   └── SkipButton (Button)
│   └── ChoicesContainer (VerticalLayoutGroup)
│       └── ChoiceButtonPrefab (Button - in Resources or Project)
└── AudioSource (for voice)
```

### Recommended Components

| Element | Component | Notes |
|---------|-----------|-------|
| DialoguePanel | CanvasGroup | For fade animations |
| ChoicesContainer | VerticalLayoutGroup | For auto-layout |
| ChoiceButtonPrefab | Button + Text | Instantiated at runtime |

---

## Best Practices

### 1. Handle All States

```csharp
// Always check for null before accessing UI elements
if (speakerText != null)
{
    speakerText.text = speaker;
}
```

### 2. Clear Previous States

```csharp
public void ShowLine(...)
{
    StopTypewriter();  // Stop any running typewriter
    ClearChoices();    // Remove choice buttons
    // Then show new content
}
```

### 3. Use Callbacks Correctly

```csharp
// Store the callback, don't invoke immediately
_onContinue = onContinue;

// Clear after invoking to prevent double-calls
private void OnContinueClicked()
{
    var callback = _onContinue;
    _onContinue = null;  // Clear first
    callback?.Invoke();   // Then invoke
}
```

### 4. Support Both Typewriter Modes

The runner may call either `ShowLine` (instant) or `ShowLineWithTypewriter` (animated). Make sure both work correctly:

```csharp
public void ShowLine(string speaker, string text, Action onContinue)
{
    // For instant display, immediately show continue button
    continueButton.gameObject.SetActive(true);
}

public void ShowLineWithTypewriter(...)
{
    // For typewriter, hide until complete
    continueButton.gameObject.SetActive(false);
    // Show in onTypewriterComplete callback
}
```

### 5. Add Animation (Optional)

```csharp
using DG.Tweening; // DOTween recommended

public void ShowLine(...)
{
    dialoguePanel.SetActive(true);
    dialoguePanel.GetComponent<CanvasGroup>().alpha = 0;
    dialoguePanel.GetComponent<CanvasGroup>().DOFade(1, 0.3f);
}

public void Close()
{
    dialoguePanel.GetComponent<CanvasGroup>()
        .DOFade(0, 0.2f)
        .OnComplete(() => dialoguePanel.SetActive(false));
}
```

---

## Next Steps

- [Events and Callbacks](04-events-and-callbacks.md) - React to dialogue events
- [Localization](05-localization.md) - Multi-language support
