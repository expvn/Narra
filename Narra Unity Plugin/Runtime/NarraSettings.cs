using System;
using UnityEngine;

namespace Narra.Runtime
{
    /// <summary>
    /// Typewriter speed presets for dialogue text display
    /// </summary>
    public enum TypewriterSpeed
    {
        /// <summary>Slow speed - 80ms per character</summary>
        Slow,
        /// <summary>Normal speed - 40ms per character (default)</summary>
        Normal,
        /// <summary>Fast speed - 20ms per character</summary>
        Fast,
        /// <summary>Instant display - no typewriter effect</summary>
        Instant
    }

    /// <summary>
    /// Global settings for Narra Dialogue System.
    /// Create via: Right-click > Create > Narra > Settings
    /// </summary>
    /// <remarks>
    /// This ScriptableObject contains all configurable settings for the dialogue system including:
    /// - Typewriter effect speeds
    /// - Voice playback settings  
    /// - Navigation behavior
    /// - Localization defaults
    /// 
    /// Assign this to NarraDialogueRunner or use it globally via NarraManager.
    /// </remarks>
    [CreateAssetMenu(fileName = "NarraSettings", menuName = "Narra/Settings")]
    public class NarraSettings : ScriptableObject
    {
        [Header("Typewriter Effect")]
        [Tooltip("Default typewriter speed when showing dialogue text")]
        public TypewriterSpeed DefaultTypewriterSpeed = TypewriterSpeed.Normal;

        [Tooltip("Seconds per character for Slow speed")]
        [Range(0.05f, 0.2f)]
        public float SlowSpeed = 0.08f;

        [Tooltip("Seconds per character for Normal speed")]
        [Range(0.02f, 0.1f)]
        public float NormalSpeed = 0.04f;

        [Tooltip("Seconds per character for Fast speed")]
        [Range(0.01f, 0.05f)]
        public float FastSpeed = 0.02f;

        [Header("Voice Settings")]
        [Tooltip("Enable voice playback for dialogue lines")]
        public bool VoiceEnabled = true;

        [Tooltip("Automatically continue to next line when voice finishes playing")]
        public bool AutoContinueOnVoiceEnd = false;

        [Tooltip("Voice volume (0-1)")]
        [Range(0f, 1f)]
        public float VoiceVolume = 1f;

        [Header("Navigation & Interaction")]
        [Tooltip("Allow click/tap to continue to next line")]
        public bool ClickToContinue = true;

        [Tooltip("Allow skipping typewriter effect (shows full text immediately)")]
        public bool AllowSkip = true;

        [Tooltip("Allow navigating to previous dialogue lines")]
        public bool AllowPrevious = true;

        [Tooltip("Allow skipping entire dialogue sections")]
        public bool AllowSkipDialogue = false;

        [Header("Localization")]
        [Tooltip("Default language code (e.g., 'vi', 'en', 'ja')")]
        public string DefaultLanguage = "vi";

        [Tooltip("Available language codes")]
        public string[] AvailableLanguages = new string[] { "vi", "en" };

        /// <summary>
        /// Get the delay in seconds for a typewriter speed setting
        /// </summary>
        /// <param name="speed">The speed setting</param>
        /// <returns>Delay in seconds per character</returns>
        public float GetTypewriterDelay(TypewriterSpeed speed)
        {
            switch (speed)
            {
                case TypewriterSpeed.Slow:
                    return SlowSpeed;
                case TypewriterSpeed.Normal:
                    return NormalSpeed;
                case TypewriterSpeed.Fast:
                    return FastSpeed;
                case TypewriterSpeed.Instant:
                    return 0f;
                default:
                    return NormalSpeed;
            }
        }

        /// <summary>
        /// Get delay for the default typewriter speed
        /// </summary>
        public float GetDefaultTypewriterDelay()
        {
            return GetTypewriterDelay(DefaultTypewriterSpeed);
        }
    }
}
