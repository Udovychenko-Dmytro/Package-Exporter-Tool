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

        private GUIStyle m_openButtonStyle;
        private GUIStyle m_exportButtonStyle;
        private GUIStyle m_duplicateButtonStyle;
        private GUIStyle m_deleteButtonStyle;
        private Editor   m_cachedEditor;
        
        private readonly List<PackageExportSettings> m_packageExportSettingsList = new List<PackageExportSettings>();

        [MenuItem(PackageExporterConfig.ButtonPath)]
        public static void ShowWindow()
        {
            GetWindow<PackageExporterWindow>("Package Exporter");
        }

        private void OnEnable()
        {
            LoadConfigurations();
        }

        private void OnDisable()
        {
            DestroyEditorCache();
        }

        private void DestroyEditorCache()
        {
            if (m_cachedEditor != null)
            {
                DestroyImmediate(m_cachedEditor);
                m_cachedEditor = null;
            }
        }

        private void CreateButtonStyles()
        {
            m_duplicateButtonStyle = CreateBoldButtonStyle();
            m_exportButtonStyle = CreateBoldButtonStyle();
            m_deleteButtonStyle = CreateBoldButtonStyle();
            m_openButtonStyle = CreateBoldButtonStyle();
        }
        
        private GUIStyle CreateBoldButtonStyle()
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.fontStyle = FontStyle.Bold;
            return style;
        }

        private void OnGUI()
        {
            if (m_openButtonStyle == null)
            {
                CreateButtonStyles();
            }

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
            EditorGUILayout.LabelField("Package Export Configurations", EditorStyles.boldLabel);

            List<PackageExportSettings> settingsToDelete = new List<PackageExportSettings>();
            PackageExportSettings settingsToDuplicate = null;
            Color originalBackgroundColor = GUI.backgroundColor;

            m_listScrollPosition = EditorGUILayout.BeginScrollView(m_listScrollPosition);

            foreach (PackageExportSettings settings in m_packageExportSettingsList)
            {
                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.ObjectField(settings, typeof(PackageExportSettings), false);

                GUI.backgroundColor = PackageExporterConfig.OpenButtonColor;
                if (GUILayout.Button("Open", m_openButtonStyle, GUILayout.Width(PackageExporterConfig.MenuButtonSize)))
                {
                    m_packageExportSettings = settings;
                    m_currentMode = WindowMode.EditMode;
                }
                GUI.backgroundColor = originalBackgroundColor;

                GUI.backgroundColor = PackageExporterConfig.ExportButtonColor;
                if (GUILayout.Button("Export", m_exportButtonStyle, GUILayout.Width(PackageExporterConfig.MenuButtonSize)))
                {
                    PackageExporter.ExportPackageDelayed(settings);
                }
                GUI.backgroundColor = originalBackgroundColor;

                GUI.backgroundColor = PackageExporterConfig.DuplicateButtonColor;
                if (GUILayout.Button("Duplicate", m_duplicateButtonStyle, GUILayout.Width(PackageExporterConfig.MenuButtonSize)))
                {
                    // Defer the mutation until after foreach has finished.
                    settingsToDuplicate = settings;
                }
                GUI.backgroundColor = originalBackgroundColor;

                GUI.backgroundColor = PackageExporterConfig.DeleteButtonColor;
                if (GUILayout.Button("Delete", m_deleteButtonStyle, GUILayout.Width(PackageExporterConfig.MenuButtonSize)))
                {
                    string settingsName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(settings));
                    if (EditorUtility.DisplayDialog("Delete Configuration",
                        $"Are you sure you want to delete '{settingsName}'?\n\nThis action cannot be undone.",
                        "Delete", "Cancel"))
                    {
                        settingsToDelete.Add(settings);
                    }
                }
                GUI.backgroundColor = originalBackgroundColor;

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();

            if (settingsToDuplicate != null)
            {
                DuplicateConfiguration(settingsToDuplicate);
            }

            if (settingsToDelete.Count > 0)
            {
                foreach (PackageExportSettings settings in settingsToDelete)
                {
                    AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(settings));
                }

                // Reload configurations to refresh the list after deletion
                LoadConfigurations();
            }

            if (m_packageExportSettingsList.Count > 0)
            {
                GUI.backgroundColor = PackageExporterConfig.ExportButtonColor;
                if (GUILayout.Button("Export All", m_exportButtonStyle))
                {
                    PackageExporter.ExportAllDelayed(m_packageExportSettingsList);
                }
                GUI.backgroundColor = originalBackgroundColor;
            }

            if (GUILayout.Button("Create New Configuration"))
            {
                CreateNewConfiguration();
            }
        }

        private void DrawEditMode()
        {
            if (GUILayout.Button("Back"))
            {
                m_currentMode = WindowMode.ListViewMode;
                DestroyEditorCache();
                LoadConfigurations();
            }

            EditorGUILayout.Space(5);

            if (m_packageExportSettings == null)
            {
                EditorGUILayout.LabelField("No configuration selected.");
                return;
            }

            string assetName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(m_packageExportSettings));
            // Delayed field: rename once on Enter/focus loss instead of on every keystroke
            string newAssetName = EditorGUILayout.DelayedTextField("Config Name:", assetName);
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
