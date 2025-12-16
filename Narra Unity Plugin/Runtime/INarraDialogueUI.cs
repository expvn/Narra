using System;
using UnityEngine;

namespace Narra.Runtime
{
    /// <summary>
    /// Interface for dialogue UI implementations.
    /// Implement this to create custom dialogue UIs that integrate with NarraDialogueRunner.
    /// </summary>
    /// <remarks>
    /// The UI interface provides callbacks for all dialogue interactions:
    /// - Showing dialogue lines (with optional typewriter effect)
    /// - Displaying choices
    /// - Navigation (previous/next/skip)
    /// - Voice playback
    /// 
    /// See Documents/03-implementing-custom-ui.md for implementation guide.
    /// </remarks>
    public interface INarraDialogueUI
    {
        #region Core Display

        /// <summary>
        /// Display a line of dialogue (simple mode without typewriter)
        /// </summary>
        /// <param name="speaker">The speaker's name (can be empty)</param>
        /// <param name="text">The dialogue text</param>
        /// <param name="onContinue">Callback when player wants to continue</param>
        void ShowLine(string speaker, string text, Action onContinue);

        /// <summary>
        /// Display a line of dialogue with typewriter effect
        /// </summary>
        /// <param name="speaker">The speaker's name (can be empty)</param>
        /// <param name="text">The full dialogue text</param>
        /// <param name="charDelay">Delay in seconds between each character</param>
        /// <param name="onTypewriterComplete">Callback when typewriter finishes displaying all text</param>
        /// <param name="onSkip">Callback when player wants to skip typewriter (show full text)</param>
        /// <param name="onContinue">Callback when player wants to continue to next line</param>
        void ShowLineWithTypewriter(string speaker, string text, float charDelay,
            Action onTypewriterComplete, Action onSkip, Action onContinue);

        /// <summary>
        /// Display dialogue choices
        /// </summary>
        /// <param name="choices">Array of choice texts</param>
        /// <param name="onChoiceSelected">Callback with selected index (0-based)</param>
        void ShowChoices(string[] choices, Action<int> onChoiceSelected);

        /// <summary>
        /// Close/hide the dialogue UI
        /// </summary>
        void Close();

        /// <summary>
        /// Check if the UI is currently showing
        /// </summary>
        bool IsShowing { get; }

        #endregion

        #region Navigation

        /// <summary>
        /// Update the navigation button states
        /// </summary>
        /// <param name="canPrevious">Whether the Previous button should be enabled</param>
        /// <param name="canNext">Whether the Next button should be enabled</param>
        /// <param name="canSkip">Whether the Skip button should be enabled</param>
        void SetNavigationState(bool canPrevious, bool canNext, bool canSkip);

        /// <summary>
        /// Set callback for when Previous button is clicked
        /// </summary>
        /// <param name="onPrevious">Callback to invoke</param>
        void SetPreviousCallback(Action onPrevious);

        /// <summary>
        /// Set callback for when Next button is clicked
        /// </summary>
        /// <param name="onNext">Callback to invoke</param>
        void SetNextCallback(Action onNext);

        /// <summary>
        /// Set callback for when Skip button is clicked
        /// </summary>
        /// <param name="onSkip">Callback to invoke</param>
        void SetSkipCallback(Action onSkip);

        #endregion

        #region Voice

        /// <summary>
        /// Play a voice clip
        /// </summary>
        /// <param name="clip">AudioClip to play</param>
        /// <param name="onComplete">Callback when playback completes</param>
        void PlayVoice(AudioClip clip, Action onComplete);

        /// <summary>
        /// Stop voice playback
        /// </summary>
        void StopVoice();

        /// <summary>
        /// Check if voice is currently playing
        /// </summary>
        bool IsVoicePlaying { get; }

        #endregion

        #region Progress Display

        /// <summary>
        /// Update the dialogue progress display (e.g., "3/10")
        /// </summary>
        /// <param name="current">Current line number (1-based)</param>
        /// <param name="total">Total lines in current path</param>
        void UpdateProgress(int current, int total);

        #endregion
    }
}
