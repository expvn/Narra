using System;
using System.Collections.Generic;

namespace Narra.Runtime.Data
{
    /// <summary>
    /// Root data structure for Narra dialogue JSON
    /// </summary>
    [Serializable]
    public class NarraDialogueData
    {
        public string entry;
        public NarraMeta meta;
        public List<NarraNode> nodes;

        /// <summary>
        /// Get a node by its ID
        /// </summary>
        public NarraNode GetNode(string id)
        {
            if (nodes == null) return null;
            return nodes.Find(n => n.id == id);
        }

        /// <summary>
        /// Get the index of a node by its ID
        /// </summary>
        public int GetNodeIndex(string id)
        {
            if (nodes == null) return -1;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].id == id) return i;
            }
            return -1;
        }

        /// <summary>
        /// Get the next node in sequence (for implicit linking)
        /// </summary>
        public NarraNode GetNextNodeInSequence(string currentId)
        {
            int index = GetNodeIndex(currentId);
            if (index >= 0 && index < nodes.Count - 1)
            {
                return nodes[index + 1];
            }
            return null;
        }
    }

    /// <summary>
    /// Metadata for the dialogue
    /// </summary>
    [Serializable]
    public class NarraMeta
    {
        public string title;
        public string titleId;
        public string questId;
        public int scene;
        public string npcId;
        public string status;
    }

    /// <summary>
    /// Localized line content with text and optional voice
    /// </summary>
    [Serializable]
    public class LocalizedLine
    {
        public string text;
        public string speaker;
        public string voice;
    }

    /// <summary>
    /// Base node structure - all node types share these fields
    /// </summary>
    [Serializable]
    public class NarraNode
    {
        public string id;
        public string type;
        public string next;

        // Dialogue node fields
        public string speaker;
        public string text;

        // Choice node fields
        public List<NarraChoice> choices;

        // Condition block fields
        public List<NarraBranch> branches;

        // Set node fields
        public Dictionary<string, string> setVars;

        // Voice support (single language mode)
        /// <summary>
        /// ID of the voice clip for this dialogue line.
        /// Used by NarraVoiceManager to load and play audio.
        /// </summary>
        public string voice;
        
        /// <summary>
        /// Legacy support - alias for voice
        /// </summary>
        public string voiceClipId
        {
            get => voice;
            set => voice = value;
        }

        // Multi-language support (new format)
        /// <summary>
        /// Localized content for different languages.
        /// Key: language code (e.g., "vi", "en"), Value: LocalizedLine with text, speaker, voice
        /// </summary>
        public Dictionary<string, LocalizedLine> localized;

        // Legacy localization support
        /// <summary>
        /// [DEPRECATED] Use 'localized' instead.
        /// Localized text for different languages.
        /// Key: language code (e.g., "vi", "en"), Value: translated text
        /// </summary>
        public Dictionary<string, string> localizedText;

        // Once node support
        /// <summary>
        /// Key for <<once>> nodes to track if already played
        /// </summary>
        public string key;
        
        /// <summary>
        /// Inner node for <<once>> type nodes
        /// </summary>
        public NarraNode node;

        /// <summary>
        /// Get localized content for the specified language
        /// </summary>
        /// <param name="languageCode">Language code (e.g., "vi", "en")</param>
        /// <returns>LocalizedLine or null if not found</returns>
        public LocalizedLine GetLocalizedLine(string languageCode)
        {
            if (localized != null && localized.TryGetValue(languageCode, out LocalizedLine line))
            {
                return line;
            }
            // Fallback to "default" language
            if (localized != null && localized.TryGetValue("default", out LocalizedLine defaultLine))
            {
                return defaultLine;
            }
            return null;
        }

        /// <summary>
        /// Get text in the specified language, falling back to default text
        /// </summary>
        /// <param name="languageCode">Language code (e.g., "vi", "en")</param>
        /// <returns>Localized text or default text</returns>
        public string GetLocalizedText(string languageCode)
        {
            // Try new localized format first
            var line = GetLocalizedLine(languageCode);
            if (line != null)
            {
                return line.text;
            }
            
            // Fall back to legacy localizedText
            if (localizedText != null && localizedText.TryGetValue(languageCode, out string locText))
            {
                return locText;
            }
            return text;
        }

        /// <summary>
        /// Get voice clip ID for the specified language
        /// </summary>
        /// <param name="languageCode">Language code (e.g., "vi", "en")</param>
        /// <returns>Voice clip ID or null</returns>
        public string GetLocalizedVoice(string languageCode)
        {
            // Try new localized format first
            var line = GetLocalizedLine(languageCode);
            if (line != null && !string.IsNullOrEmpty(line.voice))
            {
                return line.voice;
            }
            
            // Fall back to single-language voice
            return voice;
        }

        /// <summary>
        /// Get speaker for the specified language (may differ in localized versions)
        /// </summary>
        /// <param name="languageCode">Language code (e.g., "vi", "en")</param>
        /// <returns>Speaker name</returns>
        public string GetLocalizedSpeaker(string languageCode)
        {
            var line = GetLocalizedLine(languageCode);
            if (line != null && !string.IsNullOrEmpty(line.speaker))
            {
                return line.speaker;
            }
            return speaker;
        }
    }

    /// <summary>
    /// A choice option in a choice node
    /// </summary>
    [Serializable]
    public class NarraChoice
    {
        public string text;
        public string next;
    }

    /// <summary>
    /// A branch in a condition_block node
    /// </summary>
    [Serializable]
    public class NarraBranch
    {
        public NarraCondition condition;
        public string entry;
    }

    /// <summary>
    /// A condition for branching
    /// </summary>
    [Serializable]
    public class NarraCondition
    {
        public string variable;
        public string @operator; // Using @ because 'operator' is a C# keyword
        public string value;

        /// <summary>
        /// Evaluate this condition against a context
        /// </summary>
        public bool Evaluate(Dictionary<string, string> context)
        {
            if (context == null || !context.ContainsKey(variable))
                return false;

            string contextValue = context[variable];
            
            switch (@operator)
            {
                case "==":
                    return contextValue == value;
                case "!=":
                    return contextValue != value;
                case ">":
                    if (float.TryParse(contextValue, out float cv1) && float.TryParse(value, out float v1))
                        return cv1 > v1;
                    return string.Compare(contextValue, value) > 0;
                case "<":
                    if (float.TryParse(contextValue, out float cv2) && float.TryParse(value, out float v2))
                        return cv2 < v2;
                    return string.Compare(contextValue, value) < 0;
                case ">=":
                    if (float.TryParse(contextValue, out float cv3) && float.TryParse(value, out float v3))
                        return cv3 >= v3;
                    return string.Compare(contextValue, value) >= 0;
                case "<=":
                    if (float.TryParse(contextValue, out float cv4) && float.TryParse(value, out float v4))
                        return cv4 <= v4;
                    return string.Compare(contextValue, value) <= 0;
                default:
                    return false;
            }
        }
    }
}
