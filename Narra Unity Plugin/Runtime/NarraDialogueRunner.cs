using System;
using System.Collections.Generic;
using UnityEngine;
using Narra.Runtime.Data;

namespace Narra.Runtime
{
    /// <summary>
    /// Core runtime for executing Narra dialogues.
    /// Attach to NPC or trigger GameObjects to run dialogue.
    /// </summary>
    /// <remarks>
    /// Features:
    /// - Dialogue playback with typewriter effect
    /// - Choice selection
    /// - Condition evaluation
    /// - Variable management
    /// - Navigation (Previous/Next/Skip)
    /// - Voice playback integration
    /// - Multi-language support
    /// 
    /// Events:
    /// - OnDialogueStarted: When dialogue begins
    /// - OnDialogueLine: When a line is shown
    /// - OnChoice: When choices are presented
    /// - OnVariablesChanged: When <<set>> node executes
    /// - OnDialogueEnd: When dialogue ends
    /// - OnTypewriterComplete: When typewriter finishes a line
    /// - OnDialogueSkipped: When user skips dialogue
    /// 
    /// Usage:
    /// 1. Attach to GameObject
    /// 2. Assign NarraDialogueAsset
    /// 3. Optionally assign INarraDialogueUI implementation
    /// 4. Call StartDialogue() when player interacts
    /// </remarks>
    public class NarraDialogueRunner : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Dialogue")]
        [Tooltip("The dialogue asset to run")]
        [SerializeField] private NarraDialogueAsset dialogueAsset;

        [Header("Settings")]
        [Tooltip("Optional: Global settings for dialogue behavior")]
        [SerializeField] private NarraSettings settings;

        [Header("UI")]
        [Tooltip("Reference to the dialogue UI (must implement INarraDialogueUI)")]
        [SerializeField] private MonoBehaviour dialogueUI;

        [Header("Voice")]
        [Tooltip("Optional: Voice manager for audio playback")]
        [SerializeField] private NarraVoiceManager voiceManager;

        #endregion

        #region Events

        /// <summary>Fired when dialogue starts</summary>
        public event Action OnDialogueStarted;

        /// <summary>Fired when a dialogue line is shown (speaker, text)</summary>
        public event Action<string, string> OnDialogueLine;

        /// <summary>Fired when choices are shown</summary>
        public event Action<string[]> OnChoice;

        /// <summary>Fired when variables are changed via set node</summary>
        public event Action<Dictionary<string, string>> OnVariablesChanged;

        /// <summary>Fired when dialogue ends</summary>
        public event Action OnDialogueEnd;

        /// <summary>Fired when typewriter effect completes</summary>
        public event Action OnTypewriterComplete;

        /// <summary>Fired when dialogue is skipped</summary>
        public event Action OnDialogueSkipped;

        #endregion

        #region Private Fields

        private NarraDialogueData _data;
        private Dictionary<string, string> _context;
        private NarraNode _currentNode;
        private bool _isRunning;
        private INarraDialogueUI _ui;

        // Dialogue history for navigation
        private List<HistoryEntry> _history = new List<HistoryEntry>();
        private int _historyIndex = -1;

        // Typewriter state
        private TypewriterSpeed _currentTypewriterSpeed = TypewriterSpeed.Normal;
        private bool _isTypewriting;

        // Once tracking - stores keys of dialogues that have been played
        private static HashSet<string> _playedOnceKeys = new HashSet<string>();

        #endregion

        #region Public Properties

        /// <summary>Is the dialogue currently running?</summary>
        public bool IsRunning => _isRunning;

        /// <summary>Current dialogue context/variables (read-only)</summary>
        public IReadOnlyDictionary<string, string> Context => _context;

        /// <summary>Current line index in history (0-based)</summary>
        public int CurrentLineIndex => _historyIndex;

        /// <summary>Total lines visited so far</summary>
        public int TotalLinesInHistory => _history.Count;

        /// <summary>Can navigate to previous line?</summary>
        public bool CanGoPrevious => _historyIndex > 0 && (settings == null || settings.AllowPrevious);

        /// <summary>Can navigate to next line?</summary>
        public bool CanGoNext => _historyIndex < _history.Count - 1;

        /// <summary>Current typewriter speed setting</summary>
        public TypewriterSpeed CurrentTypewriterSpeed => _currentTypewriterSpeed;

        /// <summary>Current dialogue metadata</summary>
        public NarraMeta Metadata => _data?.meta;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Cache UI interface
            if (dialogueUI != null)
            {
                _ui = dialogueUI as INarraDialogueUI;
                if (_ui == null)
                {
                    Debug.LogError($"[NarraDialogueRunner] The assigned UI component does not implement INarraDialogueUI");
                }
            }

            // Initialize with settings
            if (settings != null)
            {
                _currentTypewriterSpeed = settings.DefaultTypewriterSpeed;
                NarraLocalizationManager.Instance.Initialize(settings);
            }
        }

        #endregion

        #region Public Methods - Dialogue Control

        /// <summary>
        /// Start the dialogue with an input context
        /// </summary>
        /// <param name="inputContext">Initial variables (e.g., quest status)</param>
        public void StartDialogue(Dictionary<string, string> inputContext)
        {
            if (dialogueAsset == null)
            {
                Debug.LogError("[NarraDialogueRunner] No dialogue asset assigned!");
                return;
            }

            _data = dialogueAsset.GetData();
            if (_data == null)
            {
                Debug.LogError("[NarraDialogueRunner] Failed to load dialogue data!");
                return;
            }

            // Initialize context
            _context = inputContext != null
                ? new Dictionary<string, string>(inputContext)
                : new Dictionary<string, string>();

            // Clear history
            _history.Clear();
            _historyIndex = -1;

            _isRunning = true;

            // Setup UI callbacks
            SetupUICallbacks();

            // Fire event
            OnDialogueStarted?.Invoke();

            // Start from entry point
            ProcessNode(_data.entry);
        }

        /// <summary>
        /// Start dialogue without context
        /// </summary>
        public void StartDialogue()
        {
            StartDialogue(null);
        }

        /// <summary>
        /// Select a choice by index (0-based)
        /// </summary>
        public void Choose(int choiceIndex)
        {
            if (!_isRunning || _currentNode == null || _currentNode.type != "choice")
            {
                Debug.LogWarning("[NarraDialogueRunner] Cannot choose: no choice node active");
                return;
            }

            if (_currentNode.choices == null || choiceIndex < 0 || choiceIndex >= _currentNode.choices.Count)
            {
                Debug.LogError($"[NarraDialogueRunner] Invalid choice index: {choiceIndex}");
                return;
            }

            var choice = _currentNode.choices[choiceIndex];
            ProcessNode(choice.next);
        }

        /// <summary>
        /// Continue to the next node (for dialogue lines)
        /// </summary>
        public void Continue()
        {
            if (!_isRunning || _currentNode == null)
            {
                Debug.LogWarning("[NarraDialogueRunner] Cannot continue: no dialogue running");
                return;
            }

            // If we're not at the end of history, we're replaying
            if (_historyIndex < _history.Count - 1)
            {
                GoNext();
                return;
            }

            string nextId = GetNextNodeId(_currentNode);
            if (!string.IsNullOrEmpty(nextId))
            {
                ProcessNode(nextId);
            }
            else
            {
                EndDialogue();
            }
        }

        /// <summary>
        /// Stop the dialogue immediately
        /// </summary>
        public void StopDialogue()
        {
            EndDialogue();
        }

        #endregion

        #region Public Methods - Navigation

        /// <summary>
        /// Navigate to the previous dialogue line in history
        /// </summary>
        public void GoPrevious()
        {
            if (!CanGoPrevious) return;

            _historyIndex--;
            ReplayHistoryEntry(_history[_historyIndex]);
        }

        /// <summary>
        /// Navigate to the next dialogue line in history
        /// </summary>
        public void GoNext()
        {
            if (!CanGoNext)
            {
                // At end of history, continue normally
                Continue();
                return;
            }

            _historyIndex++;
            ReplayHistoryEntry(_history[_historyIndex]);
        }

        /// <summary>
        /// Skip the current typewriter effect or skip to end
        /// </summary>
        public void Skip()
        {
            if (_isTypewriting)
            {
                // Skip typewriter - UI handles this
                _isTypewriting = false;
            }
            else if (settings != null && settings.AllowSkipDialogue)
            {
                // Skip entire dialogue
                OnDialogueSkipped?.Invoke();
                EndDialogue();
            }
        }

        #endregion

        #region Public Methods - Settings

        /// <summary>
        /// Set the typewriter speed
        /// </summary>
        public void SetTypewriterSpeed(TypewriterSpeed speed)
        {
            _currentTypewriterSpeed = speed;
        }

        /// <summary>
        /// Enable or disable voice playback
        /// </summary>
        public void SetVoiceEnabled(bool enabled)
        {
            if (settings != null)
            {
                settings.VoiceEnabled = enabled;
            }
        }

        /// <summary>
        /// Get a variable from the current context
        /// </summary>
        public string GetVariable(string key)
        {
            if (_context != null && _context.TryGetValue(key, out string value))
            {
                return value;
            }
            return null;
        }

        /// <summary>
        /// Set a variable in the current context
        /// </summary>
        public void SetVariable(string key, string value)
        {
            if (_context == null)
            {
                _context = new Dictionary<string, string>();
            }
            _context[key] = value;
        }

        /// <summary>
        /// Set the dialogue asset at runtime
        /// </summary>
        public void SetDialogueAsset(NarraDialogueAsset asset)
        {
            dialogueAsset = asset;
        }

        /// <summary>
        /// Set the UI component at runtime
        /// </summary>
        public void SetUI(INarraDialogueUI ui)
        {
            _ui = ui;
            if (_isRunning)
            {
                SetupUICallbacks();
            }
        }

        /// <summary>
        /// Set the settings at runtime
        /// </summary>
        public void SetSettings(NarraSettings newSettings)
        {
            settings = newSettings;
            if (settings != null)
            {
                _currentTypewriterSpeed = settings.DefaultTypewriterSpeed;
            }
        }

        /// <summary>
        /// Reset all "once" tracking - allows once dialogues to play again
        /// Call this when starting a new game or resetting progress
        /// </summary>
        public static void ResetOnceTracking()
        {
            _playedOnceKeys.Clear();
        }

        /// <summary>
        /// Check if a specific "once" dialogue has been played
        /// </summary>
        /// <param name="key">The once key to check</param>
        /// <returns>True if already played</returns>
        public static bool HasOnceBeenPlayed(string key)
        {
            return _playedOnceKeys.Contains(key);
        }

        /// <summary>
        /// Manually mark a "once" dialogue as played
        /// </summary>
        /// <param name="key">The once key to mark</param>
        public static void MarkOnceAsPlayed(string key)
        {
            _playedOnceKeys.Add(key);
        }

        #endregion

        #region Private Methods - Node Processing

        private void ProcessNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                EndDialogue();
                return;
            }

            var node = _data.GetNode(nodeId);
            if (node == null)
            {
                Debug.LogError($"[NarraDialogueRunner] Node not found: {nodeId}");
                EndDialogue();
                return;
            }

            _currentNode = node;

            switch (node.type)
            {
                case "start":
                case "start_dialogue":
                    ProcessStartNode(node);
                    break;

                case "dialogue":
                    ProcessDialogueNode(node);
                    break;

                case "choice":
                    ProcessChoiceNode(node);
                    break;

                case "condition_block":
                    ProcessConditionBlock(node);
                    break;

                case "set":
                    ProcessSetNode(node);
                    break;

                case "once":
                    ProcessOnceNode(node);
                    break;

                case "close_dialogue":
                case "end_dialogue":
                case "end":
                case "end_quest":
                    EndDialogue();
                    break;

                default:
                    Debug.LogWarning($"[NarraDialogueRunner] Unknown node type: {node.type}, skipping");
                    Continue();
                    break;
            }
        }

        private void ProcessStartNode(NarraNode node)
        {
            string nextId = GetNextNodeId(node);
            if (!string.IsNullOrEmpty(nextId))
            {
                ProcessNode(nextId);
            }
            else
            {
                EndDialogue();
            }
        }

        private void ProcessDialogueNode(NarraNode node)
        {
            string langCode = NarraLocalizationManager.Instance.CurrentLanguage;
            
            // Get localized content
            string text;
            string speaker;
            string voiceClipId;

            // Check if node has localized content (new format)
            if (node.localized != null && node.localized.Count > 0)
            {
                var line = node.GetLocalizedLine(langCode);
                if (line != null)
                {
                    text = line.text;
                    speaker = !string.IsNullOrEmpty(line.speaker) ? line.speaker : node.speaker;
                    voiceClipId = line.voice;
                }
                else
                {
                    // Fallback to default values
                    text = node.text;
                    speaker = node.speaker;
                    voiceClipId = node.voice;
                }
            }
            else
            {
                // Single language mode or legacy format
                text = GetLocalizedText(node);
                speaker = node.speaker;
                voiceClipId = node.voice;
            }

            // Add to history
            AddToHistory(node, speaker, text, voiceClipId);

            // Fire event
            OnDialogueLine?.Invoke(speaker, text);

            // Show in UI
            ShowDialogueInUI(speaker, text, voiceClipId);
        }

        private void ProcessOnceNode(NarraNode node)
        {
            // Check if this once node has already been played
            if (!string.IsNullOrEmpty(node.key) && _playedOnceKeys.Contains(node.key))
            {
                // Skip to next node
                string nextId = GetNextNodeId(node);
                if (!string.IsNullOrEmpty(nextId))
                {
                    ProcessNode(nextId);
                }
                else
                {
                    Continue();
                }
                return;
            }

            // Mark as played
            if (!string.IsNullOrEmpty(node.key))
            {
                _playedOnceKeys.Add(node.key);
            }

            // Process the inner node if it exists
            if (node.node != null)
            {
                // Set up the inner node's next to be this node's next for proper flow
                if (string.IsNullOrEmpty(node.node.next))
                {
                    node.node.next = node.next;
                }
                
                _currentNode = node.node;
                
                switch (node.node.type)
                {
                    case "dialogue":
                        ProcessDialogueNode(node.node);
                        break;
                    default:
                        // For other node types, process normally
                        ProcessNode(node.node.id);
                        break;
                }
            }
            else
            {
                // No inner node, continue to next
                Continue();
            }
        }

        private void ProcessChoiceNode(NarraNode node)
        {
            if (node.choices == null || node.choices.Count == 0)
            {
                Debug.LogWarning("[NarraDialogueRunner] Choice node has no choices, continuing");
                Continue();
                return;
            }

            // Extract choice texts (with localization)
            var choiceTexts = new string[node.choices.Count];
            for (int i = 0; i < node.choices.Count; i++)
            {
                choiceTexts[i] = node.choices[i].text;
            }

            // Fire event
            OnChoice?.Invoke(choiceTexts);

            // Show in UI
            if (_ui != null)
            {
                _ui.ShowChoices(choiceTexts, Choose);
            }

            UpdateNavigationState();
        }

        private void ProcessConditionBlock(NarraNode node)
        {
            if (node.branches == null || node.branches.Count == 0)
            {
                Debug.LogWarning("[NarraDialogueRunner] Condition block has no branches, continuing");
                Continue();
                return;
            }

            // Find first matching branch
            foreach (var branch in node.branches)
            {
                if (branch.condition != null && branch.condition.Evaluate(_context))
                {
                    ProcessNode(branch.entry);
                    return;
                }
            }

            // No branch matched
            Debug.LogWarning("[NarraDialogueRunner] No condition matched in condition_block");
            Continue();
        }

        private void ProcessSetNode(NarraNode node)
        {
            if (node.setVars != null && node.setVars.Count > 0)
            {
                // Update context
                foreach (var kvp in node.setVars)
                {
                    _context[kvp.Key] = kvp.Value;
                }

                // Fire event
                OnVariablesChanged?.Invoke(new Dictionary<string, string>(node.setVars));
            }

            // Continue to next node
            string nextId = GetNextNodeId(node);
            if (!string.IsNullOrEmpty(nextId))
            {
                ProcessNode(nextId);
            }
            else
            {
                Continue();
            }
        }

        #endregion

        #region Private Methods - UI

        private void SetupUICallbacks()
        {
            if (_ui == null) return;

            _ui.SetPreviousCallback(GoPrevious);
            _ui.SetNextCallback(GoNext);
            _ui.SetSkipCallback(Skip);
        }

        private void ShowDialogueInUI(string speaker, string text, string voiceClipId)
        {
            if (_ui == null) return;

            float charDelay = settings != null 
                ? settings.GetTypewriterDelay(_currentTypewriterSpeed) 
                : 0.04f;

            bool useTypewriter = _currentTypewriterSpeed != TypewriterSpeed.Instant && charDelay > 0;

            if (useTypewriter)
            {
                _isTypewriting = true;
                _ui.ShowLineWithTypewriter(
                    speaker,
                    text,
                    charDelay,
                    onTypewriterComplete: () =>
                    {
                        _isTypewriting = false;
                        OnTypewriterComplete?.Invoke();
                        PlayVoiceIfEnabled(voiceClipId);
                    },
                    onSkip: () =>
                    {
                        _isTypewriting = false;
                    },
                    onContinue: Continue
                );
            }
            else
            {
                _ui.ShowLine(speaker, text, Continue);
                PlayVoiceIfEnabled(voiceClipId);
            }

            UpdateNavigationState();
        }

        private void UpdateNavigationState()
        {
            if (_ui == null) return;

            bool canSkip = settings == null || settings.AllowSkip;
            _ui.SetNavigationState(CanGoPrevious, CanGoNext, canSkip);
            _ui.UpdateProgress(_historyIndex + 1, _history.Count);
        }

        private void PlayVoiceIfEnabled(string voiceClipId)
        {
            if (string.IsNullOrEmpty(voiceClipId)) return;
            if (settings != null && !settings.VoiceEnabled) return;

            if (voiceManager != null)
            {
                voiceManager.PlayVoice(voiceClipId, () =>
                {
                    if (settings != null && settings.AutoContinueOnVoiceEnd)
                    {
                        Continue();
                    }
                });
            }
        }

        #endregion

        #region Private Methods - History

        private void AddToHistory(NarraNode node, string speaker, string text, string voiceClipId = null)
        {
            // If we're in the middle of history, truncate future entries
            if (_historyIndex < _history.Count - 1)
            {
                _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
            }

            _history.Add(new HistoryEntry
            {
                NodeId = node.id,
                Speaker = speaker,
                Text = text,
                VoiceClipId = voiceClipId ?? node.voice
            });

            _historyIndex = _history.Count - 1;
        }

        private void ReplayHistoryEntry(HistoryEntry entry)
        {
            _currentNode = _data.GetNode(entry.NodeId);

            // Fire event
            OnDialogueLine?.Invoke(entry.Speaker, entry.Text);

            // Show in UI (without typewriter for replays)
            if (_ui != null)
            {
                _ui.ShowLine(entry.Speaker, entry.Text, Continue);
            }

            UpdateNavigationState();
        }

        #endregion

        #region Private Methods - Helpers

        private string GetNextNodeId(NarraNode node)
        {
            // Explicit next
            if (!string.IsNullOrEmpty(node.next))
            {
                return node.next;
            }

            // Implicit: get next node in sequence
            var nextNode = _data.GetNextNodeInSequence(node.id);
            return nextNode?.id;
        }

        private string GetLocalizedText(NarraNode node)
        {
            string langCode = NarraLocalizationManager.Instance.CurrentLanguage;
            return node.GetLocalizedText(langCode);
        }

        private void EndDialogue()
        {
            _isRunning = false;
            _currentNode = null;
            _isTypewriting = false;

            // Stop voice
            if (voiceManager != null)
            {
                voiceManager.StopVoice();
            }

            // Close UI
            if (_ui != null)
            {
                _ui.Close();
            }

            // Fire event
            OnDialogueEnd?.Invoke();
        }

        #endregion

        #region Inner Classes

        /// <summary>
        /// Represents a visited dialogue line in history
        /// </summary>
        private class HistoryEntry
        {
            public string NodeId;
            public string Speaker;
            public string Text;
            public string VoiceClipId;
        }

        #endregion
    }
}
