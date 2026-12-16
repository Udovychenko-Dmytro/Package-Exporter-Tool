// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using System.IO;

namespace DmytroUdovychenko.PackageExporterTool
{
    public class PackageExporterWindow : EditorWindow
    {
        private enum WindowMode { ListViewMode, EditMode }

        private WindowMode m_currentMode = WindowMode.ListViewMode;
        private PackageExportSettings m_packageExportSettings;
        private Vector2 m_listScrollPosition;
        private Vector2 m_editScrollPosition;

        private Editor m_cachedEditor;

        private readonly List<PackageExportSettings> m_packageExportSettingsList = new List<PackageExportSettings>();

        [MenuItem(PackageExporterConfig.ButtonPath)]
        public static void ShowWindow()
        {
            GetWindow<PackageExporterWindow>("Package Exporter").minSize = new Vector2(310, 120);
        }

        private void OnEnable()
        {
            LoadConfigurations();
        }

        private void OnDisable()
        {
            DestroyEditorCache();
        }

        private void OnProjectChange()
        {
            if (m_currentMode == WindowMode.ListViewMode)
            {
                LoadConfigurations();
                Repaint();
            }
        }

        private void DestroyEditorCache()
        {
            if (m_cachedEditor != null)
            {
                DestroyImmediate(m_cachedEditor);
                m_cachedEditor = null;
            }
        }

        private void OnGUI()
        {
            switch (m_currentMode)
            {
                case WindowMode.ListViewMode:
                    DrawListViewMode();
                    break;
                case WindowMode.EditMode:
                    DrawEditMode();
                    break;
            }
        }

        private void DrawListViewMode()
        {
            EditorGUILayout.LabelField($"Configurations ({m_packageExportSettingsList.Count})", EditorStyles.boldLabel);

            PackageExportSettings settingsToDelete = null;
            PackageExportSettings settingsToDuplicate = null;
            bool compact = position.width < 470;
            m_listScrollPosition = EditorGUILayout.BeginScrollView(m_listScrollPosition);
            if (m_packageExportSettingsList.Count == 0)
            {
                EditorGUILayout.HelpBox("Create a configuration to save your assets and export options.", MessageType.Info);
            }

            foreach (PackageExportSettings settings in m_packageExportSettingsList)
            {
                if (settings == null) continue;

                string issue = PackageExportGUI.GetExportIssue(settings);
                EditorGUILayout.BeginHorizontal();
                DrawPresetName(settings, issue);
                if (compact)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                }

                if (PackageExportGUI.Button("Open", PackageExporterConfig.OpenButtonColor, GUILayout.Width(56)))
                {
                    m_packageExportSettings = settings;
                    m_editScrollPosition = Vector2.zero;
                    m_currentMode = WindowMode.EditMode;
                }
                using (new EditorGUI.DisabledScope(issue != null))
                {
                    if (PackageExportGUI.Button("Export", PackageExporterConfig.ExportButtonColor, GUILayout.Width(62)))
                    {
                        PackageExporter.ExportPackageDelayed(settings);
                    }
                }
                if (PackageExportGUI.Button("Duplicate", PackageExporterConfig.DuplicateButtonColor,
                    GUILayout.Width(PackageExporterConfig.MenuButtonSize)))
                {
                    settingsToDuplicate = settings;
                }
                if (PackageExportGUI.Button("Delete", PackageExporterConfig.DeleteButtonColor, GUILayout.Width(58)) &&
                    EditorUtility.DisplayDialog("Delete Configuration",
                        $"Delete '{settings.name}'? This removes the preset, but keeps its assets and exported packages.",
                        "Delete", "Cancel"))
                {
                    settingsToDelete = settings;
                }
                EditorGUILayout.EndHorizontal();
                if (compact) GUILayout.Space(4);
            }

            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Create New Configuration", GUILayout.Height(23)))
                {
                    CreateNewConfiguration();
                }
                if (m_packageExportSettingsList.Count > 0 &&
                    PackageExportGUI.Button("Export All", PackageExporterConfig.ExportButtonColor, GUILayout.Height(23)))
                {
                    PackageExporter.ExportAllDelayed(m_packageExportSettingsList);
                }
            }

            if (settingsToDuplicate != null) DuplicateConfiguration(settingsToDuplicate);
            if (settingsToDelete != null)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(settingsToDelete));
                LoadConfigurations();
            }
        }

        private static void DrawPresetName(PackageExportSettings settings, string issue)
        {
            Rect row = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight, GUILayout.MinWidth(0));
            Texture icon = issue == null
                ? AssetDatabase.GetCachedIcon(AssetDatabase.GetAssetPath(settings))
                : EditorGUIUtility.IconContent("console.warnicon.sml").image;
            if (Event.current.type == EventType.Repaint && icon != null)
            {
                GUI.DrawTexture(new Rect(row.x + 2, row.center.y - 8, 16, 16), icon, ScaleMode.ScaleToFit);
            }

            Rect name = row;
            name.xMin += 22;
            if (row.width >= 165)
            {
                name.xMax -= 70;
                int count = settings.AssetsToExport?.Length ?? 0;
                string status = issue == null ? $"{count} {(count == 1 ? "item" : "items")}" :
                    count == 0 ? "Empty" : settings.HasMissingAssets ? "Missing" : "Check setup";
                GUI.Label(new Rect(name.xMax, row.y, 70, row.height), status, EditorStyles.miniLabel);
            }
            GUI.Label(name, PackageExportGUI.Fit(settings.name, EditorStyles.label, name.width), EditorStyles.label);
            EditorGUIUtility.AddCursorRect(row, MouseCursor.Link);
            string path = AssetDatabase.GetAssetPath(settings);
            if (GUI.Button(row, new GUIContent("", issue == null ? path : $"{issue}\n{path}"), GUIStyle.none))
            {
                EditorGUIUtility.PingObject(settings);
            }
        }

        private void DrawEditMode()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Back", GUILayout.Width(62)))
                {
                    m_currentMode = WindowMode.ListViewMode;
                    DestroyEditorCache();
                    LoadConfigurations();
                    return;
                }

                if (m_packageExportSettings == null)
                {
                    DestroyEditorCache();
                    EditorGUILayout.LabelField("No configuration selected.");
                    return;
                }

                GUILayout.Label("Config Name", GUILayout.Width(82));
                string assetName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(m_packageExportSettings));
                string newAssetName = EditorGUILayout.DelayedTextField(assetName, GUILayout.MinWidth(0));
                if (newAssetName != assetName && !string.IsNullOrWhiteSpace(newAssetName))
                {
                    string assetPath = AssetDatabase.GetAssetPath(m_packageExportSettings);
                    string renameError = AssetDatabase.RenameAsset(assetPath, newAssetName);
                    if (string.IsNullOrEmpty(renameError))
                    {
                        AssetDatabase.SaveAssets();
                    }
                    else
                    {
                        Debug.LogError($"PackageExporter: Failed to rename configuration: {renameError}");
                    }
                }
            }

            EditorGUILayout.Space(5);
            m_editScrollPosition = EditorGUILayout.BeginScrollView(m_editScrollPosition);

            EditorGUI.BeginChangeCheck();

            // Create or reuse cached editor
            if (m_cachedEditor == null || m_cachedEditor.target != m_packageExportSettings)
            {
                DestroyEditorCache();
                m_cachedEditor = Editor.CreateEditor(m_packageExportSettings);
            }

            if (m_cachedEditor != null)
            {
                m_cachedEditor.OnInspectorGUI();
            }

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(m_packageExportSettings);
            }

            EditorGUILayout.EndScrollView();
        }

        private void LoadConfigurations()
        {
            m_packageExportSettingsList.Clear();

            // On a fresh install the Configs folder does not exist yet;
            // FindAssets logs an error when given a nonexistent search folder
            if (!AssetDatabase.IsValidFolder(PackageExporterConfig.ConfigFolderPath))
            {
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:PackageExportSettings", new string[] { PackageExporterConfig.ConfigFolderPath });

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                PackageExportSettings settings = AssetDatabase.LoadAssetAtPath<PackageExportSettings>(assetPath);

                if (settings != null)
                {
                    m_packageExportSettingsList.Add(settings);
                }
            }

            m_packageExportSettingsList.Sort((left, right) => string.Compare(
                AssetDatabase.GetAssetPath(left),
                AssetDatabase.GetAssetPath(right),
                System.StringComparison.OrdinalIgnoreCase));
        }

        private void DuplicateConfiguration(PackageExportSettings originalSettings)
        {
            PackageExportSettings newSettings = originalSettings.Duplicate();
            
            EnsureFolderExists(PackageExporterConfig.ConfigFolderPath);
            
            string originalName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(originalSettings));
            string uniqueAssetPath = AssetDatabase.GenerateUniqueAssetPath($"{PackageExporterConfig.ConfigFolderPath}/{originalName}_duplicate.asset");
            newSettings.SetExportFileName(Path.GetFileNameWithoutExtension(uniqueAssetPath));
            
            AssetDatabase.CreateAsset(newSettings, uniqueAssetPath);
            AssetDatabase.SaveAssets();

            LoadConfigurations();
        }

        private void CreateNewConfiguration()
        {
            EnsureFolderExists(PackageExporterConfig.ConfigFolderPath);

            PackageExportSettings newSettings = ScriptableObject.CreateInstance<PackageExportSettings>();
            string uniqueAssetPath = AssetDatabase.GenerateUniqueAssetPath($"{PackageExporterConfig.ConfigFolderPath}/NewPackageExportSettings.asset");
            newSettings.SetExportFileName(Path.GetFileNameWithoutExtension(uniqueAssetPath));

            AssetDatabase.CreateAsset(newSettings, uniqueAssetPath);
            AssetDatabase.SaveAssets();

            m_packageExportSettingsList.Add(newSettings);
        }

        /// <summary>
        /// Ensures that the specified folder exists. If not, it creates the necessary folders.
        /// </summary>
        /// <param name="folderPath">The full path of the folder to ensure.</param>
        private void EnsureFolderExists(string folderPath)
        {
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                // Split the folder path into individual folders
                string[] folders = folderPath.Split('/');
                string currentPath = folders[0];

                for (int i = 1; i < folders.Length; i++)
                {
                    string nextPath = $"{currentPath}/{folders[i]}";
                    if (!AssetDatabase.IsValidFolder(nextPath))
                    {
                        AssetDatabase.CreateFolder(currentPath, folders[i]);
                    }
                    currentPath = nextPath;
                }
            }
        }
    }
}
