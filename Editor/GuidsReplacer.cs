using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace KinDzaDza.GuidsReplacing
{
    public class GuidsReplacer : EditorWindow
    {
        private const string ScriptsAssetsFilter = "t:MonoScript";
        private const string ScenesAssetsFilter = "t:Scene";
        private const string PrefabsAssetsFilter = "t:Prefab";
        private const string ScriptableObjectsAssetsFilter = "t:ScriptableObject";
        private const string MetaFileExtension = ".meta";
        private const string MetaFileGuidStringStart = "guid:";
        private const int StandartAnaloguesFilesCount = 1;
        private const int ExpectedGuidLineIndex = 1;

        private string _targetProjectPath = "";
        private List<AssetGuidReplacingData> _assetsGUIDReplacingDatas = new List<AssetGuidReplacingData>();

        [MenuItem("Tools/Replace Guids from target project to current project")]
        private static void Init()
        {
            GuidsReplacer window = GetWindow<GuidsReplacer>("Guids Replacer");
            window.Show();
        }

        //private void OnGUI()
        //{
        //    EditorGUILayout.BeginHorizontal();

        //    _targetProjectPath = EditorGUILayout.TextField("Path to target project Assets folder:", _targetProjectPath);

        //    if (GUILayout.Button("View", GUILayout.Width(60)))
        //    {
        //        _targetProjectPath = EditorUtility.OpenFolderPanel("Select the Assets folder of the target project", "", "");
        //    }

        //    EditorGUILayout.EndHorizontal();

        //    if (GUILayout.Button("Replace Guids from target project to current project", GUILayout.Height(25)))
        //    {
        //        if (string.IsNullOrEmpty(_targetProjectPath))
        //        {
        //            EditorUtility.DisplayDialog("Error", "Select the Assets folder of the target project", "OK");
        //        }
        //        else
        //        {
        //            ReplaceGuids();
        //        }
        //    }
        //}

        private Vector2 _scrollPosition;
        private string _logText = "";
        private bool _isProcessing;

        private void OnGUI()
        {
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };

            EditorGUILayout.LabelField("Guids Replacer", titleStyle, GUILayout.Height(25));
            EditorGUILayout.Space(5);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Target Project", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            _targetProjectPath = EditorGUILayout.TextField("Assets Folder:", _targetProjectPath);

            if (GUILayout.Button("Browse", GUILayout.Width(70)))
            {
                string selectedPath = EditorUtility.OpenFolderPanel("Select the Assets folder of the target project", "", "");

                if (!string.IsNullOrEmpty(selectedPath))
                {
                    _targetProjectPath = selectedPath;
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(5);

            EditorGUI.BeginDisabledGroup(_isProcessing || string.IsNullOrEmpty(_targetProjectPath));

            if (GUILayout.Button("Replace GUIDs", GUILayout.Height(30)))
            {
                ReplaceGuids();
            }

            EditorGUI.EndDisabledGroup();

            if (_isProcessing)
            {
                EditorGUILayout.HelpBox("Processing... Please wait.", MessageType.Info);
            }

            EditorGUILayout.Space(10);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Clear", GUILayout.Width(60)))
            {
                _logText = "";
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginVertical(EditorStyles.textArea);
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(200));

            GUIStyle logStyle = new GUIStyle(EditorStyles.label)
            {
                wordWrap = true,
                richText = true
            };

            EditorGUILayout.LabelField(string.IsNullOrEmpty(_logText) ? "No logs yet..." : _logText, logStyle);

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndVertical();
        }

        private void AddLog(string message, LogType logType = LogType.Log)
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            string colorTag;

            switch (logType)
            {
                case LogType.Warning:
                    colorTag = "yellow";
                    break;
                case LogType.Error:
                    colorTag = "red";
                    break;
                case LogType.Log:
                default:
                    colorTag = "white";
                    break;
            }

            string formattedMessage = $"<color={colorTag}>[{timestamp}] {message}</color>";
            _logText += formattedMessage + "\n";
            _scrollPosition.y = float.MaxValue;

            Repaint();
        }

        private void ReplaceGuids()
        {
            Dictionary<string, string> allScripts = GetAllScriptsGuids();

            string assetAnalogueGuid;
            AssetGuidReplacingData assetGUIDReplacingData;

            foreach (var script in allScripts)
            {
                assetAnalogueGuid = GetAssetAnalogueGuidAtPath(script.Key, _targetProjectPath);

                if (assetAnalogueGuid != string.Empty || assetAnalogueGuid != null)
                {
                    assetGUIDReplacingData = new AssetGuidReplacingData(script.Key, script.Value, assetAnalogueGuid);
                    _assetsGUIDReplacingDatas.Add(assetGUIDReplacingData);
                }
            }

            for (int i = 0; i < _assetsGUIDReplacingDatas.Count; i++)
            {
                ReplaceGuidInAsset(_assetsGUIDReplacingDatas[i]);
            }

            ReplaceGuidsOfAssetsByAssetFilter(ScenesAssetsFilter);
            ReplaceGuidsOfAssetsByAssetFilter(PrefabsAssetsFilter);
            ReplaceGuidsOfAssetsByAssetFilter(ScriptableObjectsAssetsFilter);

            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
        }

        private string GetAssetAnalogueGuidAtPath(string assetPath, string path)
        {
            string assetAnalogueGuid = string.Empty;

            string assetName = Path.GetFileNameWithoutExtension(assetPath);
            string assetExtension = Path.GetExtension(assetPath);
            string[] assetAnalogues = FindAssetsByNameAtPath(assetName, assetExtension, _targetProjectPath);

            if (assetAnalogues.Length == 0)
            {
                //Debug.LogWarning($"Asset {assetName}{assetExtension} have no one analogues at selected target project path: {_targetProjectPath}");
                AddLog($"Asset {assetName}{assetExtension} have no one analogues at selected target project path");
            }
            else
            {
                if (assetAnalogues.Length == StandartAnaloguesFilesCount)
                {
                    //Debug.Log($"Asset {assetName}{assetExtension} have only one analogue at selected target project path: {_targetProjectPath}.");
                    AddLog($"Asset {assetName}{assetExtension} have only one analogue at selected target project path");
                    assetAnalogueGuid = GetGuidByAssetPath(assetAnalogues[0]);
                }
                else if (assetAnalogues.Length > StandartAnaloguesFilesCount)
                {
                    //Debug.LogError($"Asset {assetName}{assetExtension} have several analogues at selected target project path: {_targetProjectPath}.");
                    AddLog($"Asset {assetName}{assetExtension} have several analogues at selected target project path", LogType.Warning);
                    bool isScriptsHaveSameNamespace;

                    for (int i = 0; i < assetAnalogues.Length; i++)
                    {
                        isScriptsHaveSameNamespace = IsScriptsHaveSameNamespace(assetPath, assetAnalogues[i]);

                        if (isScriptsHaveSameNamespace)
                        {
                            assetAnalogueGuid = GetGuidByAssetPath(assetAnalogues[i]);
                        }
                    }
                }
            }

            return assetAnalogueGuid;
        }

        private bool IsScriptsHaveSameNamespace(string firstScriptFilePath, string secondScriptFilePath)
        {
            string firstScriptNamespace = ExtractNamespace(firstScriptFilePath);
            string secondScriptNamespace = ExtractNamespace(secondScriptFilePath);

            return firstScriptNamespace == secondScriptNamespace;
        }

        private string ExtractNamespace(string filePath)
        {
            if (!File.Exists(filePath))
            {
                //Debug.LogError($"Error! There is no file at path: {filePath}");
                AddLog($"Error! There is no file at path: {filePath}", LogType.Error);
                return null;
            }

            string content = File.ReadAllText(filePath);
            Match match = Regex.Match(content, @"namespace\s+([^\s{]+)");

            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }

            return null;
        }

        private Dictionary<string, string> GetAllScriptsGuids()
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            string[] guids = AssetDatabase.FindAssets(ScriptsAssetsFilter);

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                result[path] = guid;
            }

            return result;
        }

        private string[] FindAssetsByNameAtPath(string fileName, string fileExtension, string searchingPath)
        {
            List<string> foundScripts = new List<string>();

            string filePattern = $"{fileName}{fileExtension}";

            foundScripts = Directory.GetFiles(
                searchingPath,
                filePattern,
                SearchOption.AllDirectories
            ).ToList();

            return foundScripts.ToArray();
        }

        private string GetGuidByAssetPath(string assetPath)
        {
            string metaPath = assetPath + MetaFileExtension;

            if (!File.Exists(metaPath))
            {
                //Debug.LogError($"Error! There is no .meta file at path: {metaPath}");
                AddLog($"Error! There is no .meta file at path: {metaPath}", LogType.Error);
                return null;
            }

            return ExtractGuidFromMeta(metaPath);
        }

        private string ExtractGuidFromMeta(string metaPath)
        {
            string[] lines = File.ReadAllLines(metaPath);

            if (lines.Length > ExpectedGuidLineIndex)
            {
                string guidLine = lines[ExpectedGuidLineIndex].Trim();

                if (guidLine.StartsWith(MetaFileGuidStringStart))
                {
                    int guidStartIndex = MetaFileGuidStringStart.Length;
                    return guidLine.Substring(guidStartIndex).Trim();
                }
            }

            return null;
        }

        private void ReplaceGuidInAsset(AssetGuidReplacingData assetGUIDReplacingData)
        {
            string metaPath = assetGUIDReplacingData.AssetPath + MetaFileExtension;

            if (!File.Exists(metaPath))
            {
                //Debug.LogError($"Error! There is no .meta file at path: {metaPath}");
                AddLog($"Error! There is no .meta file at path: {metaPath}", LogType.Error);
                return;
            }

            if (assetGUIDReplacingData.TargetGuid != string.Empty && assetGUIDReplacingData.TargetGuid != null)
            {
                string updatedMetaAssetText = File.ReadAllText(metaPath);
                updatedMetaAssetText = updatedMetaAssetText.Replace(assetGUIDReplacingData.CurrentGuid, assetGUIDReplacingData.TargetGuid);

                File.WriteAllText(metaPath, updatedMetaAssetText);
            }
        }

        private void ReplaceGuidsOfAssetsByAssetFilter(string assetFilter)
        {
            string[] assetsPaths = AssetDatabase.FindAssets(assetFilter);

            string assetPath;

            for (int i = 0; i < assetsPaths.Length; i++)
            {
                assetPath = AssetDatabase.GUIDToAssetPath(assetsPaths[i]);
                ReplaceGuidsInAsset(assetPath, _assetsGUIDReplacingDatas);
            }
        }

        public static void ReplaceGuidsInAsset(string assetPath, IReadOnlyList<AssetGuidReplacingData> assetsGUIDReplacingDatas)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogError($"Error! There is no asset at path: {assetPath}");
                return;
            }

            string updatedAssetText = File.ReadAllText(assetPath);

            for (int i = 0; i < assetsGUIDReplacingDatas.Count; i++)
            {
                if (assetsGUIDReplacingDatas[i].TargetGuid != string.Empty && assetsGUIDReplacingDatas[i].TargetGuid != null)
                {
                    updatedAssetText = updatedAssetText.Replace(assetsGUIDReplacingDatas[i].CurrentGuid, assetsGUIDReplacingDatas[i].TargetGuid);
                }
            }

            File.WriteAllText(assetPath, updatedAssetText);
        }
    }
}