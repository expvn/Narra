# Events and Callbacks

This guide explains how to integrate dialogue events with your game logic.

## Table of Contents
1. [Available Events](#available-events)
2. [Subscribing to Events](#subscribing-to-events)
3. [Common Use Cases](#common-use-cases)

---

## Available Events

`NarraDialogueRunner` provides the following events:

| Event | Signature | When Fired |
|-------|-----------|------------|
| `OnDialogueStarted` | `Action` | Dialogue begins |
| `OnDialogueLine` | `Action<string, string>` | Line displayed (speaker, text) |
| `OnChoice` | `Action<string[]>` | Choices shown |
| `OnVariablesChanged` | `Action<Dictionary<string, string>>` | `<<set>>` node executed |
| `OnDialogueEnd` | `Action` | Dialogue ends normally |
| `OnTypewriterComplete` | `Action` | Typewriter finishes |
| `OnDialogueSkipped` | `Action` | User skipped dialogue |

---

## Subscribing to Events

```csharp
using UnityEngine;
using Narra.Runtime;
using System.Collections.Generic;

public class DialogueEventHandler : MonoBehaviour
{
    [SerializeField] private NarraDialogueRunner runner;
    
    private void OnEnable()
    {
        runner.OnDialogueStarted += HandleDialogueStart;
        runner.OnDialogueLine += HandleDialogueLine;
        runner.OnChoice += HandleChoices;
        runner.OnVariablesChanged += HandleVariables;
        runner.OnDialogueEnd += HandleDialogueEnd;
    }
    
    private void OnDisable()
    {
        runner.OnDialogueStarted -= HandleDialogueStart;
        runner.OnDialogueLine -= HandleDialogueLine;
        runner.OnChoice -= HandleChoices;
        runner.OnVariablesChanged -= HandleVariables;
        runner.OnDialogueEnd -= HandleDialogueEnd;
    }
    
    private void HandleDialogueStart()
    {
        Debug.Log("Dialogue started!");
        // Disable player movement, etc.
    }
    
    private void HandleDialogueLine(string speaker, string text)
    {
        Debug.Log($"{speaker}: {text}");
        // Trigger animations, camera focus, etc.
    }
    
    private void HandleChoices(string[] choices)
    {
        Debug.Log($"Player has {choices.Length} choices");
    }
    
    private void HandleVariables(Dictionary<string, string> changedVars)
    {
        foreach (var kvp in changedVars)
        {
            Debug.Log($"Variable set: {kvp.Key} = {kvp.Value}");
            
            // React to specific variables
            if (kvp.Key == "quest_accepted" && kvp.Value == "true")
            {
                QuestManager.Instance.StartQuest("help_old_man");
            }
        }
    }
    
    private void HandleDialogueEnd()
    {
        Debug.Log("Dialogue ended!");
        // Re-enable player movement, etc.
    }
}
```

---

## Common Use Cases

### 1. Player Movement Control

```csharp
public class PlayerController : MonoBehaviour
{
    [SerializeField] private NarraDialogueRunner dialogueRunner;
    private bool canMove = true;
    
    private void Start()
    {
        dialogueRunner.OnDialogueStarted += () => canMove = false;
        dialogueRunner.OnDialogueEnd += () => canMove = true;
    }
    
    private void Update()
    {
        if (!canMove) return;
        // Movement code
    }
}
```

### 2. Character Animation

```csharp
public class NPCAnimator : MonoBehaviour
{
    [SerializeField] private NarraDialogueRunner runner;
    [SerializeField] private Animator animator;
    
    private void Start()
    {
        runner.OnDialogueStarted += () => animator.SetBool("isTalking", true);
        runner.OnDialogueEnd += () => animator.SetBool("isTalking", false);
        runner.OnDialogueLine += (speaker, text) => {
            if (speaker == "Angry Guard")
                animator.SetTrigger("angry");
        };
    }
}
```

### 3. Quest Integration

```csharp
public class QuestDialogueHandler : MonoBehaviour
{
    [SerializeField] private NarraDialogueRunner runner;
    
    private void Start()
    {
        runner.OnVariablesChanged += HandleQuestVariables;
    }
    
    private void HandleQuestVariables(Dictionary<string, string> vars)
    {
        if (vars.TryGetValue("give_item", out string itemId))
        {
            Inventory.Instance.AddItem(itemId);
            UIManager.ShowNotification($"Received {itemId}!");
        }
        
        if (vars.TryGetValue("complete_quest", out string questId))
        {
            QuestManager.Instance.CompleteQuest(questId);
        }
    }
}
```

### 4. Camera Control

```csharp
public class DialogueCamera : MonoBehaviour
{
    [SerializeField] private NarraDialogueRunner runner;
    [SerializeField] private CinemachineVirtualCamera dialogueCam;
    
    private void Start()
    {
        runner.OnDialogueStarted += () => dialogueCam.Priority = 20;
        runner.OnDialogueEnd += () => dialogueCam.Priority = 0;
    }
}
```

### 5. Audio/Music

```csharp
public class DialogueAudio : MonoBehaviour
{
    [SerializeField] private NarraDialogueRunner runner;
    [SerializeField] private AudioSource bgMusic;
    
    private float originalVolume;
    
    private void Start()
    {
        originalVolume = bgMusic.volume;
        
        runner.OnDialogueStarted += () => bgMusic.volume = originalVolume * 0.3f;
        runner.OnDialogueEnd += () => bgMusic.volume = originalVolume;
    }
}
```

---

## Next Steps

- [Localization](05-localization.md) - Multi-language support
- [Voice Integration](06-voice-integration.md) - Add voice to dialogues
