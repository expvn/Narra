using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Narra.Runtime;
using Narra.Runtime.Data;

namespace Narra.Editor
{
    /// <summary>
    /// Custom inspector for NarraDialogueAsset.
    /// Shows metadata, validation options, and dialogue preview.
    /// </summary>
    [CustomEditor(typeof(NarraDialogueAsset))]
    public class NarraDialogueAssetEditor : UnityEditor.Editor
    {
        private NarraDialogueAsset _asset;
        private bool _showMetadata = true;
        private bool _showNodes;
        private bool _showStats = true;

        private void OnEnable()
        {
            _asset = target as NarraDialogueAsset;
        }

        public override void OnInspectorGUI()
        {
            // Draw default inspector
            DrawDefaultInspector();

            EditorGUILayout.Space(10);

            // Action buttons
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Validate JSON", GUILayout.Height(30)))
            {
                ValidateJson();
            }
            
            if (GUILayout.Button("Reload", GUILayout.Height(30)))
            {
                _asset.Reload();
                Repaint();
            }
            
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            // Show metadata if JSON is valid
            if (_asset.jsonAsset != null)
            {
                var data = _asset.GetData();
                if (data != null)
                {
                    DrawStats(data);
                    DrawMetadata(data);
                    DrawNodesPreview(data);
                }
            }
        }

        private void ValidateJson()
        {
            if (_asset.jsonAsset == null)
            {
                EditorUtility.DisplayDialog("Validation Failed", "No JSON asset assigned!", "OK");
                return;
            }

            _asset.Reload();
            var data = _asset.GetData();

            if (data == null)
            {
                EditorUtility.DisplayDialog("Validation Failed", "Failed to parse JSON. Check console for errors.", "OK");
                return;
            }

            // Count nodes by type
            int dialogueCount = 0, choiceCount = 0, conditionCount = 0, setCount = 0;
            int voiceCount = 0, localizedCount = 0;

            foreach (var node in data.nodes)
            {
                switch (node.type)
                {
                    case "dialogue": 
                        dialogueCount++;
                        // Check for voice in new localized format or legacy voiceClipId
                        if (!string.IsNullOrEmpty(node.voice) || !string.IsNullOrEmpty(node.voiceClipId)) 
                            voiceCount++;
                        else if (node.localized != null)
                        {
                            foreach (var loc in node.localized.Values)
                            {
                                if (!string.IsNullOrEmpty(loc.voice)) { voiceCount++; break; }
                            }
                        }
                        // Check for localization (new format first, then legacy)
                        if ((node.localized != null && node.localized.Count > 0) ||
                            (node.localizedText != null && node.localizedText.Count > 0)) 
                            localizedCount++;
                        break;
                    case "once":
                        // Check inner node for once type
                        if (node.node != null && node.node.type == "dialogue")
                        {
                            dialogueCount++;
                            if (node.node.localized != null && node.node.localized.Count > 0)
                            {
                                localizedCount++;
                                foreach (var loc in node.node.localized.Values)
                                {
                                    if (!string.IsNullOrEmpty(loc.voice)) { voiceCount++; break; }
                                }
                            }
                        }
                        break;
                    case "choice": choiceCount++; break;
                    case "condition_block": conditionCount++; break;
                    case "set": setCount++; break;
                }
            }

            string message = $"JSON is valid!\n\n" +
                $"Entry: {data.entry}\n" +
                $"Total Nodes: {data.nodes.Count}\n\n" +
                $"Node Types:\n" +
                $"  • Dialogue: {dialogueCount}\n" +
                $"  • Choice: {choiceCount}\n" +
                $"  • Condition: {conditionCount}\n" +
                $"  • Set: {setCount}\n\n" +
                $"Features:\n" +
                $"  • Lines with Voice: {voiceCount}\n" +
                $"  • Lines with Localization: {localizedCount}";

            EditorUtility.DisplayDialog("Validation Success", message, "OK");
        }

        private void DrawStats(NarraDialogueData data)
        {
            _showStats = EditorGUILayout.Foldout(_showStats, "Statistics", true);

            if (_showStats)
            {
                EditorGUI.indentLevel++;

                // Count nodes
                int dialogueCount = 0, choiceCount = 0;
                foreach (var node in data.nodes)
                {
                    if (node.type == "dialogue") dialogueCount++;
                    else if (node.type == "choice") choiceCount++;
                }

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Nodes: {data.nodes.Count}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Dialogue: {dialogueCount}");
                EditorGUILayout.LabelField($"Choices: {choiceCount}");
                EditorGUILayout.EndHorizontal();

                EditorGUI.indentLevel--;
            }
        }

        private void DrawMetadata(NarraDialogueData data)
        {
            _showMetadata = EditorGUILayout.Foldout(_showMetadata, "Metadata", true);

            if (_showMetadata && data.meta != null)
            {
                EditorGUI.indentLevel++;
                
                EditorGUILayout.LabelField("Title", data.meta.title ?? "(none)");
                EditorGUILayout.LabelField("Title ID", data.meta.titleId ?? "(none)");
                
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Integration", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Quest ID", data.meta.questId ?? "(none)");
                EditorGUILayout.LabelField("NPC ID", data.meta.npcId ?? "(none)");
                EditorGUILayout.LabelField("Scene", data.meta.scene.ToString());
                
                EditorGUI.indentLevel--;
            }
        }

        private void DrawNodesPreview(NarraDialogueData data)
        {
            EditorGUILayout.Space(5);
            _showNodes = EditorGUILayout.Foldout(_showNodes, $"Nodes Preview ({data.nodes?.Count ?? 0})", true);

            if (_showNodes && data.nodes != null)
            {
                EditorGUI.indentLevel++;

                // Show first 10 nodes
                int maxShow = Mathf.Min(10, data.nodes.Count);
                for (int i = 0; i < maxShow; i++)
                {
                    var node = data.nodes[i];
                    DrawNodePreview(node);
                }

                if (data.nodes.Count > 10)
                {
                    EditorGUILayout.HelpBox($"... and {data.nodes.Count - 10} more nodes", MessageType.Info);
                }

                EditorGUI.indentLevel--;
            }
        }

        private void DrawNodePreview(NarraNode node)
        {
            EditorGUILayout.BeginHorizontal();

            // Type badge
            GUIStyle typeStyle = new GUIStyle(EditorStyles.miniLabel);
            typeStyle.fontStyle = FontStyle.Bold;
            
            Color typeColor = GetNodeTypeColor(node.type);
            GUI.color = typeColor;
            EditorGUILayout.LabelField($"[{node.type}]", typeStyle, GUILayout.Width(100));
            GUI.color = Color.white;

            // Content preview
            string preview = GetNodePreview(node);
            EditorGUILayout.LabelField(preview, EditorStyles.miniLabel);

            // Voice indicator - check new localized format and legacy
            bool hasVoice = !string.IsNullOrEmpty(node.voice) || !string.IsNullOrEmpty(node.voiceClipId);
            if (!hasVoice && node.localized != null)
            {
                foreach (var loc in node.localized.Values)
                {
                    if (!string.IsNullOrEmpty(loc.voice)) { hasVoice = true; break; }
                }
            }
            if (hasVoice)
            {
                EditorGUILayout.LabelField("🔊", GUILayout.Width(20));
            }

            // Localization indicator - check new format first, then legacy
            bool hasLocalization = (node.localized != null && node.localized.Count > 0) ||
                                   (node.localizedText != null && node.localizedText.Count > 0);
            if (hasLocalization)
            {
                EditorGUILayout.LabelField("🌐", GUILayout.Width(20));
            }

            EditorGUILayout.EndHorizontal();
        }

        private Color GetNodeTypeColor(string type)
        {
            switch (type)
            {
                case "dialogue": return Color.cyan;
                case "choice": return Color.yellow;
                case "condition_block": return Color.magenta;
                case "set": return Color.green;
                case "start":
                case "start_dialogue": return Color.white;
                case "end":
                case "end_dialogue":
                case "close_dialogue": return Color.red;
                default: return Color.gray;
            }
        }

        private string GetNodePreview(NarraNode node)
        {
            switch (node.type)
            {
                case "dialogue":
                    string dialogueText = node.text;
                    string speaker = node.speaker;
                    // If no direct text, try to get from localized
                    if (string.IsNullOrEmpty(dialogueText) && node.localized != null && node.localized.Count > 0)
                    {
                        // Get first available localized text
                        foreach (var loc in node.localized.Values)
                        {
                            if (!string.IsNullOrEmpty(loc.text))
                            {
                                dialogueText = loc.text;
                                if (!string.IsNullOrEmpty(loc.speaker)) speaker = loc.speaker;
                                break;
                            }
                        }
                        int langCount = node.localized.Count;
                        return $"{speaker}: \"{TruncateText(dialogueText, 35)}\" [{langCount} langs]";
                    }
                    return $"{speaker}: \"{TruncateText(dialogueText, 40)}\"";
                case "once":
                    string oncePreview = $"key:{node.key}";
                    if (node.node != null && node.node.localized != null)
                    {
                        oncePreview += $" [{node.node.localized.Count} langs]";
                    }
                    return oncePreview;
                case "choice":
                    int count = node.choices?.Count ?? 0;
                    return $"{count} choices";
                case "condition_block":
                    int branches = node.branches?.Count ?? 0;
                    return $"{branches} branches";
                case "set":
                    int vars = node.setVars?.Count ?? 0;
                    return $"Set {vars} variables";
                default:
                    return node.id;
            }
        }

        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Length <= maxLength) return text;
            return text.Substring(0, maxLength) + "...";
        }
    }
}
