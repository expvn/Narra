using System;
using System.Collections.Generic;
using UnityEngine;
using Narra.Runtime.Data;

namespace Narra.Runtime
{
    /// <summary>
    /// JSON parser for Narra dialogue format
    /// Handles Unity's JsonUtility limitations with Dictionary
    /// </summary>
    public static class NarraJsonParser
    {
        /// <summary>
        /// Parse JSON string into NarraDialogueData
        /// </summary>
        public static NarraDialogueData Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("[NarraJsonParser] Empty JSON string");
                return null;
            }

            try
            {
                // Use Unity's JsonUtility for basic parsing
                var wrapper = JsonUtility.FromJson<JsonWrapper>(json);
                
                var data = new NarraDialogueData
                {
                    entry = wrapper.entry,
                    meta = wrapper.meta,
                    nodes = new List<NarraNode>()
                };

                // Parse nodes array manually to handle setVars dictionary
                var nodesArray = ParseNodesArray(json);
                if (nodesArray != null)
                {
                    data.nodes = nodesArray;
                }

                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[NarraJsonParser] Failed to parse JSON: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Parse the nodes array from JSON, handling Dictionary fields
        /// </summary>
        private static List<NarraNode> ParseNodesArray(string json)
        {
            var nodes = new List<NarraNode>();

            // Find the nodes array in JSON
            int nodesStart = json.IndexOf("\"nodes\"");
            if (nodesStart < 0) return nodes;

            int arrayStart = json.IndexOf('[', nodesStart);
            if (arrayStart < 0) return nodes;

            // Extract each node object
            int depth = 0;
            int nodeStart = -1;
            
            for (int i = arrayStart; i < json.Length; i++)
            {
                char c = json[i];
                
                if (c == '{')
                {
                    if (depth == 1)
                    {
                        nodeStart = i;
                    }
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 1 && nodeStart >= 0)
                    {
                        string nodeJson = json.Substring(nodeStart, i - nodeStart + 1);
                        var node = ParseNode(nodeJson);
                        if (node != null)
                        {
                            nodes.Add(node);
                        }
                        nodeStart = -1;
                    }
                }
                else if (c == '[' && depth == 0)
                {
                    depth = 1;
                }
                else if (c == ']' && depth == 1)
                {
                    break;
                }
            }

            return nodes;
        }

        /// <summary>
        /// Parse a single node from JSON string
        /// </summary>
        private static NarraNode ParseNode(string nodeJson)
        {
            try
            {
                var node = JsonUtility.FromJson<NarraNode>(nodeJson);
                
                // Handle setVars dictionary manually
                if (node.type == "set" && nodeJson.Contains("\"setVars\""))
                {
                    node.setVars = ParseSetVars(nodeJson);
                }

                // Handle legacy localizedText dictionary manually
                if (nodeJson.Contains("\"localizedText\""))
                {
                    node.localizedText = ParseLocalizedTextLegacy(nodeJson);
                }

                // Handle new localized format with LocalizedLine objects
                if (nodeJson.Contains("\"localized\""))
                {
                    node.localized = ParseLocalized(nodeJson);
                }

                // Handle voice field (may be in JSON but not parsed by JsonUtility)
                if (nodeJson.Contains("\"voice\"") && string.IsNullOrEmpty(node.voice))
                {
                    node.voice = ExtractStringField(nodeJson, "voice");
                }

                // Handle once node - parse inner node
                if (node.type == "once" && nodeJson.Contains("\"node\""))
                {
                    node.key = ExtractStringField(nodeJson, "key");
                    string innerNodeJson = ExtractObjectField(nodeJson, "node");
                    if (!string.IsNullOrEmpty(innerNodeJson))
                    {
                        node.node = ParseNode(innerNodeJson);
                    }
                }

                // Handle operator field (JSON uses "operator", C# needs @operator)
                if (node.branches != null)
                {
                    foreach (var branch in node.branches)
                    {
                        if (branch.condition != null && string.IsNullOrEmpty(branch.condition.@operator))
                        {
                            // Try to extract operator from raw JSON
                            branch.condition.@operator = ExtractOperator(nodeJson, branch.condition.variable);
                        }
                    }
                }

                return node;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NarraJsonParser] Failed to parse node: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Parse setVars dictionary from node JSON
        /// </summary>
        private static Dictionary<string, string> ParseSetVars(string nodeJson)
        {
            var dict = new Dictionary<string, string>();

            int setVarsStart = nodeJson.IndexOf("\"setVars\"");
            if (setVarsStart < 0) return dict;

            int objStart = nodeJson.IndexOf('{', setVarsStart);
            if (objStart < 0) return dict;

            int objEnd = nodeJson.IndexOf('}', objStart);
            if (objEnd < 0) return dict;

            string setVarsJson = nodeJson.Substring(objStart + 1, objEnd - objStart - 1);
            
            // Parse key-value pairs
            var pairs = setVarsJson.Split(',');
            foreach (var pair in pairs)
            {
                var keyValue = pair.Split(':');
                if (keyValue.Length == 2)
                {
                    string key = keyValue[0].Trim().Trim('"');
                    string value = keyValue[1].Trim().Trim('"');
                    if (!string.IsNullOrEmpty(key))
                    {
                        dict[key] = value;
                    }
                }
            }

            return dict;
        }

        /// <summary>
        /// Extract operator value from JSON for a specific condition
        /// </summary>
        private static string ExtractOperator(string json, string variable)
        {
            // Find the variable in the JSON
            int varIndex = json.IndexOf($"\"{variable}\"");
            if (varIndex < 0) return "==";

            // Look for operator field nearby
            int searchStart = varIndex;
            int searchEnd = Math.Min(json.Length, varIndex + 200);
            string searchArea = json.Substring(searchStart, searchEnd - searchStart);

            int opIndex = searchArea.IndexOf("\"operator\"");
            if (opIndex < 0) return "==";

            int colonIndex = searchArea.IndexOf(':', opIndex);
            if (colonIndex < 0) return "==";

            int quoteStart = searchArea.IndexOf('"', colonIndex);
            if (quoteStart < 0) return "==";

            int quoteEnd = searchArea.IndexOf('"', quoteStart + 1);
            if (quoteEnd < 0) return "==";

            return searchArea.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
        }

        /// <summary>
        /// Parse legacy localizedText dictionary from node JSON
        /// </summary>
        private static Dictionary<string, string> ParseLocalizedTextLegacy(string nodeJson)
        {
            var dict = new Dictionary<string, string>();

            int localizedStart = nodeJson.IndexOf("\"localizedText\"");
            if (localizedStart < 0) return dict;

            int objStart = nodeJson.IndexOf('{', localizedStart);
            if (objStart < 0) return dict;

            // Find matching closing brace
            int depth = 1;
            int objEnd = objStart + 1;
            while (objEnd < nodeJson.Length && depth > 0)
            {
                if (nodeJson[objEnd] == '{') depth++;
                else if (nodeJson[objEnd] == '}') depth--;
                objEnd++;
            }

            if (depth != 0) return dict;

            string localizedJson = nodeJson.Substring(objStart + 1, objEnd - objStart - 2);
            
            // Parse key-value pairs
            var pairs = localizedJson.Split(',');
            foreach (var pair in pairs)
            {
                var keyValue = pair.Split(':');
                if (keyValue.Length >= 2)
                {
                    string key = keyValue[0].Trim().Trim('"');
                    string value = keyValue[1].Trim().Trim('"');
                    if (!string.IsNullOrEmpty(key))
                    {
                        dict[key] = value;
                    }
                }
            }

            return dict;
        }

        /// <summary>
        /// Parse new localized format with LocalizedLine objects
        /// </summary>
        private static Dictionary<string, LocalizedLine> ParseLocalized(string nodeJson)
        {
            var dict = new Dictionary<string, LocalizedLine>();

            int localizedStart = nodeJson.IndexOf("\"localized\"");
            if (localizedStart < 0) return dict;

            int objStart = nodeJson.IndexOf('{', localizedStart);
            if (objStart < 0) return dict;

            // Find matching closing brace for the localized object
            int depth = 1;
            int objEnd = objStart + 1;
            while (objEnd < nodeJson.Length && depth > 0)
            {
                if (nodeJson[objEnd] == '{') depth++;
                else if (nodeJson[objEnd] == '}') depth--;
                objEnd++;
            }

            if (depth != 0) return dict;

            string localizedJson = nodeJson.Substring(objStart, objEnd - objStart);
            
            // Parse each language entry
            // Format: { "vi": { "text": "...", "voice": "..." }, "en": { "text": "...", "voice": "..." } }
            int pos = 1; // Skip opening brace
            while (pos < localizedJson.Length)
            {
                // Find language key
                int keyStart = localizedJson.IndexOf('"', pos);
                if (keyStart < 0) break;
                
                int keyEnd = localizedJson.IndexOf('"', keyStart + 1);
                if (keyEnd < 0) break;
                
                string langKey = localizedJson.Substring(keyStart + 1, keyEnd - keyStart - 1);
                
                // Find the object for this language
                int langObjStart = localizedJson.IndexOf('{', keyEnd);
                if (langObjStart < 0) break;
                
                // Find matching closing brace
                int langDepth = 1;
                int langObjEnd = langObjStart + 1;
                while (langObjEnd < localizedJson.Length && langDepth > 0)
                {
                    if (localizedJson[langObjEnd] == '{') langDepth++;
                    else if (localizedJson[langObjEnd] == '}') langDepth--;
                    langObjEnd++;
                }
                
                if (langDepth != 0) break;
                
                string langObjJson = localizedJson.Substring(langObjStart, langObjEnd - langObjStart);
                
                // Parse the LocalizedLine object
                var line = new LocalizedLine();
                line.text = ExtractStringFieldFromSubstring(langObjJson, "text");
                line.speaker = ExtractStringFieldFromSubstring(langObjJson, "speaker");
                line.voice = ExtractStringFieldFromSubstring(langObjJson, "voice");
                
                if (!string.IsNullOrEmpty(langKey))
                {
                    dict[langKey] = line;
                }
                
                pos = langObjEnd;
            }

            return dict;
        }

        /// <summary>
        /// Extract a string field value from JSON
        /// </summary>
        private static string ExtractStringField(string json, string fieldName)
        {
            return ExtractStringFieldFromSubstring(json, fieldName);
        }

        /// <summary>
        /// Extract a string field value from a JSON substring
        /// </summary>
        private static string ExtractStringFieldFromSubstring(string json, string fieldName)
        {
            string searchKey = $"\"{fieldName}\"";
            int keyIndex = json.IndexOf(searchKey);
            if (keyIndex < 0) return null;

            int colonIndex = json.IndexOf(':', keyIndex);
            if (colonIndex < 0) return null;

            // Skip whitespace after colon
            int valueStart = colonIndex + 1;
            while (valueStart < json.Length && char.IsWhiteSpace(json[valueStart]))
            {
                valueStart++;
            }

            if (valueStart >= json.Length) return null;

            // Check if it's a string value
            if (json[valueStart] == '"')
            {
                int valueEnd = json.IndexOf('"', valueStart + 1);
                if (valueEnd < 0) return null;
                return json.Substring(valueStart + 1, valueEnd - valueStart - 1);
            }

            return null;
        }

        /// <summary>
        /// Extract an object field as a JSON string
        /// </summary>
        private static string ExtractObjectField(string json, string fieldName)
        {
            string searchKey = $"\"{fieldName}\"";
            int keyIndex = json.IndexOf(searchKey);
            if (keyIndex < 0) return null;

            int colonIndex = json.IndexOf(':', keyIndex);
            if (colonIndex < 0) return null;

            int objStart = json.IndexOf('{', colonIndex);
            if (objStart < 0) return null;

            // Find matching closing brace
            int depth = 1;
            int objEnd = objStart + 1;
            while (objEnd < json.Length && depth > 0)
            {
                if (json[objEnd] == '{') depth++;
                else if (json[objEnd] == '}') depth--;
                objEnd++;
            }

            if (depth != 0) return null;

            return json.Substring(objStart, objEnd - objStart);
        }

        /// <summary>
        /// Wrapper class for initial JSON parsing
        /// </summary>
        [Serializable]
        private class JsonWrapper
        {
            public string entry;
            public NarraMeta meta;
        }
    }
}
