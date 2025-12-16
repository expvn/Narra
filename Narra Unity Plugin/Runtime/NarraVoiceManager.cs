using System;
using UnityEngine;

namespace Narra.Runtime
{
    /// <summary>
    /// Interface for loading voice AudioClips.
    /// Implement this to support different loading strategies (Resources, Addressables, etc.)
    /// </summary>
    public interface IVoiceLoadStrategy
    {
        /// <summary>
        /// Synchronously load an AudioClip by ID
        /// </summary>
        /// <param name="voiceClipId">The voice clip identifier</param>
        /// <returns>Loaded AudioClip or null if not found</returns>
        AudioClip Load(string voiceClipId);

        /// <summary>
        /// Asynchronously load an AudioClip by ID
        /// </summary>
        /// <param name="voiceClipId">The voice clip identifier</param>
        /// <param name="onLoaded">Callback with loaded clip (null if not found)</param>
        void LoadAsync(string voiceClipId, Action<AudioClip> onLoaded);
    }

    /// <summary>
    /// Default voice loading strategy using Unity's Resources folder.
    /// Voice clips should be placed in Resources/Voices/ folder.
    /// </summary>
    /// <remarks>
    /// Usage:
    /// - Place audio files in: Assets/Resources/Voices/
    /// - Reference by name: "greeting" for Resources/Voices/greeting.wav
    /// - Or use subdirectories: "npc/oldman/greeting" for Resources/Voices/npc/oldman/greeting.wav
    /// </remarks>
    public class ResourcesVoiceLoadStrategy : IVoiceLoadStrategy
    {
        private readonly string _basePath;

        /// <summary>
        /// Create a Resources-based voice loader
        /// </summary>
        /// <param name="basePath">Base path within Resources folder (default: "Voices")</param>
        public ResourcesVoiceLoadStrategy(string basePath = "Voices")
        {
            _basePath = basePath;
        }

        public AudioClip Load(string voiceClipId)
        {
            if (string.IsNullOrEmpty(voiceClipId)) return null;
            
            string path = string.IsNullOrEmpty(_basePath) 
                ? voiceClipId 
                : $"{_basePath}/{voiceClipId}";
                
            return Resources.Load<AudioClip>(path);
        }

        public void LoadAsync(string voiceClipId, Action<AudioClip> onLoaded)
        {
            if (string.IsNullOrEmpty(voiceClipId))
            {
                onLoaded?.Invoke(null);
                return;
            }

            string path = string.IsNullOrEmpty(_basePath) 
                ? voiceClipId 
                : $"{_basePath}/{voiceClipId}";

            var request = Resources.LoadAsync<AudioClip>(path);
            // Note: In a real implementation, you'd need to handle this with a coroutine
            // For simplicity, we do a sync load here
            onLoaded?.Invoke(Resources.Load<AudioClip>(path));
        }
    }

    /// <summary>
    /// Manages voice playback for Narra dialogues.
    /// Attach to a GameObject with an AudioSource.
    /// </summary>
    /// <remarks>
    /// Features:
    /// - Play voice clips by ID
    /// - Callback when playback completes
    /// - Support for different loading strategies (Resources, Addressables, etc.)
    /// 
    /// Setup:
    /// 1. Add this component to a GameObject
    /// 2. Assign an AudioSource (or one will be created automatically)
    /// 3. Set the load strategy (default: Resources)
    /// </remarks>
    public class NarraVoiceManager : MonoBehaviour
    {
        [Header("Audio")]
        [Tooltip("AudioSource for voice playback. If not set, one will be created.")]
        [SerializeField] private AudioSource audioSource;

        [Header("Settings")]
        [Tooltip("Volume for voice playback (0-1)")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;

        private IVoiceLoadStrategy _loadStrategy;
        private Action _onPlaybackComplete;
        private bool _isWaitingForPlayback;

        /// <summary>
        /// Is voice currently playing?
        /// </summary>
        public bool IsPlaying => audioSource != null && audioSource.isPlaying;

        /// <summary>
        /// Current volume setting
        /// </summary>
        public float Volume
        {
            get => volume;
            set
            {
                volume = Mathf.Clamp01(value);
                if (audioSource != null) audioSource.volume = volume;
            }
        }

        private void Awake()
        {
            // Create AudioSource if not assigned
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }
            audioSource.volume = volume;

            // Default to Resources loading
            _loadStrategy = new ResourcesVoiceLoadStrategy();
        }

        private void Update()
        {
            // Check for playback completion
            if (_isWaitingForPlayback && audioSource != null && !audioSource.isPlaying)
            {
                _isWaitingForPlayback = false;
                var callback = _onPlaybackComplete;
                _onPlaybackComplete = null;
                callback?.Invoke();
            }
        }

        /// <summary>
        /// Set the voice loading strategy
        /// </summary>
        /// <param name="strategy">Loading strategy implementation</param>
        public void SetLoadStrategy(IVoiceLoadStrategy strategy)
        {
            _loadStrategy = strategy ?? new ResourcesVoiceLoadStrategy();
        }

        /// <summary>
        /// Play a voice clip by ID
        /// </summary>
        /// <param name="voiceClipId">ID of the voice clip to play</param>
        /// <param name="onComplete">Callback when playback completes</param>
        public void PlayVoice(string voiceClipId, Action onComplete = null)
        {
            if (string.IsNullOrEmpty(voiceClipId))
            {
                onComplete?.Invoke();
                return;
            }

            var clip = _loadStrategy.Load(voiceClipId);
            if (clip != null)
            {
                PlayClip(clip, onComplete);
            }
            else
            {
                Debug.LogWarning($"[NarraVoiceManager] Voice clip not found: {voiceClipId}");
                onComplete?.Invoke();
            }
        }

        /// <summary>
        /// Play an AudioClip directly
        /// </summary>
        /// <param name="clip">The AudioClip to play</param>
        /// <param name="onComplete">Callback when playback completes</param>
        public void PlayClip(AudioClip clip, Action onComplete = null)
        {
            if (clip == null)
            {
                onComplete?.Invoke();
                return;
            }

            StopVoice();

            audioSource.clip = clip;
            audioSource.volume = volume;
            audioSource.Play();

            _onPlaybackComplete = onComplete;
            _isWaitingForPlayback = true;
        }

        /// <summary>
        /// Stop current voice playback
        /// </summary>
        public void StopVoice()
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            
            _isWaitingForPlayback = false;
            _onPlaybackComplete = null;
        }

        /// <summary>
        /// Pause voice playback
        /// </summary>
        public void PauseVoice()
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Pause();
            }
        }

        /// <summary>
        /// Resume paused voice playback
        /// </summary>
        public void ResumeVoice()
        {
            if (audioSource != null && !audioSource.isPlaying && audioSource.clip != null)
            {
                audioSource.UnPause();
            }
        }
    }
}
