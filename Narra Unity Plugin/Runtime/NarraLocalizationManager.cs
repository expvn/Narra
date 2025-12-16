using System;

namespace Narra.Runtime
{
    /// <summary>
    /// Simple singleton manager for Narra localization.
    /// Manages current language selection and provides text lookup.
    /// </summary>
    /// <remarks>
    /// Usage:
    /// - Set language: NarraLocalizationManager.Instance.SetLanguage("en");
    /// - Get current: NarraLocalizationManager.Instance.CurrentLanguage;
    /// - Listen for changes: NarraLocalizationManager.Instance.OnLanguageChanged += HandleLangChange;
    /// </remarks>
    public class NarraLocalizationManager
    {
        private static NarraLocalizationManager _instance;
        
        /// <summary>
        /// Singleton instance of the localization manager
        /// </summary>
        public static NarraLocalizationManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new NarraLocalizationManager();
                }
                return _instance;
            }
        }

        private string _currentLanguage = "vi";

        /// <summary>
        /// Currently selected language code (e.g., "vi", "en", "ja")
        /// </summary>
        public string CurrentLanguage => _currentLanguage;

        /// <summary>
        /// Fired when the language is changed
        /// Parameter: new language code
        /// </summary>
        public event Action<string> OnLanguageChanged;

        private NarraLocalizationManager() { }

        /// <summary>
        /// Set the current language
        /// </summary>
        /// <param name="languageCode">Language code (e.g., "vi", "en")</param>
        public void SetLanguage(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode)) return;
            
            if (_currentLanguage != languageCode)
            {
                _currentLanguage = languageCode;
                OnLanguageChanged?.Invoke(_currentLanguage);
            }
        }

        /// <summary>
        /// Initialize with default language from settings
        /// </summary>
        /// <param name="settings">NarraSettings containing default language</param>
        public void Initialize(NarraSettings settings)
        {
            if (settings != null && !string.IsNullOrEmpty(settings.DefaultLanguage))
            {
                _currentLanguage = settings.DefaultLanguage;
            }
        }

        /// <summary>
        /// Get localized text from a node's localizedText dictionary.
        /// Falls back to the default text if localization not found.
        /// </summary>
        /// <param name="localizedText">Dictionary of language -> text</param>
        /// <param name="defaultText">Fallback text if no localization found</param>
        /// <returns>Localized text or default</returns>
        public string GetLocalizedText(System.Collections.Generic.Dictionary<string, string> localizedText, string defaultText)
        {
            if (localizedText != null && localizedText.TryGetValue(_currentLanguage, out string text))
            {
                return text;
            }
            return defaultText;
        }
    }
}
