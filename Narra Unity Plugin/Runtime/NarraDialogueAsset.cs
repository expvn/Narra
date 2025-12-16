using UnityEngine;
using Narra.Runtime.Data;

namespace Narra.Runtime
{
    /// <summary>
    /// ScriptableObject container for Narra dialogue JSON
    /// Create via: Right-click > Create > Narra > Dialogue Asset
    /// </summary>
    [CreateAssetMenu(fileName = "NarraDialogue", menuName = "Narra/Dialogue Asset")]
    public class NarraDialogueAsset : ScriptableObject
    {
        [Tooltip("The JSON file exported from Narra")]
        public TextAsset jsonAsset;

        private NarraDialogueData _cachedData;
        private bool _isDirty = true;

        /// <summary>
        /// Get the parsed dialogue data from the JSON asset
        /// </summary>
        public NarraDialogueData GetData()
        {
            if (jsonAsset == null)
            {
                Debug.LogWarning($"[NarraDialogueAsset] No JSON asset assigned to {name}");
                return null;
            }

            if (_cachedData == null || _isDirty)
            {
                _cachedData = NarraJsonParser.Parse(jsonAsset.text);
                _isDirty = false;
            }

            return _cachedData;
        }

        /// <summary>
        /// Force reload the JSON data
        /// </summary>
        public void Reload()
        {
            _isDirty = true;
            _cachedData = null;
        }

        private void OnValidate()
        {
            _isDirty = true;
        }

        /// <summary>
        /// Get metadata from the dialogue
        /// </summary>
        public NarraMeta GetMeta()
        {
            var data = GetData();
            return data?.meta;
        }
    }
}
