// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DmytroUdovychenko.PackageExporterTool
{
    public class PackageExportPreviewWindow : EditorWindow
    {
        // Serialized so the settings reference survives a domain reload
        [SerializeField] private PackageExportSettings m_settings;

        private Vector2 m_scrollPosition;
        private long m_totalSize = 0;
        private bool m_hasFoldersWithoutRecurse = false;
        private bool m_includesLibraryAssets = false;
        private bool m_hasExternalDependencies = false;
        private int m_missingAssetCount = 0;
        private int m_unsupportedAssetCount = 0;

        private readonly List<AssetInfo> m_assetInfoList = new List<AssetInfo>();
        private readonly List<AssetInfo> m_dependencyInfoList = new List<AssetInfo>();

        private class AssetInfo
        {
            public string Path;
            public long Size;
        }

        public static void ShowWindow(PackageExportSettings settings)
        {
            PackageExportPreviewWindow window = GetWindow<PackageExportPreviewWindow>("Export Preview");
            window.m_settings = settings;
            window.CalculateAssetInfo();
            window.minSize = new Vector2(500, 400);
            window.Show();
        }

        private void OnEnable()
        {
            // The settings reference survives a domain reload, the computed lists do not
            if (m_settings != null)
            {
                CalculateAssetInfo();
            }
        }

        private void CalculateAssetInfo()
        {
            m_assetInfoList.Clear();
            m_dependencyInfoList.Clear();
            m_totalSize = 0;
            m_hasFoldersWithoutRecurse = false;
            m_includesLibraryAssets = false;
            m_hasExternalDependencies = false;
            m_missingAssetCount = 0;
            m_unsupportedAssetCount = 0;

            if (m_settings == null || m_settings.AssetsToExport == null)
            {
                return;
            }

            bool recurseFolders = (m_settings.ExportOptions & ExportPackageOptions.Recurse) != 0;
            bool includeDependencies = (m_settings.ExportOptions & ExportPackageOptions.IncludeDependencies) != 0;
            m_includesLibraryAssets =
                (m_settings.ExportOptions & ExportPackageOptions.IncludeLibraryAssets) != 0;

            // Every file already covered by the configured assets,
            // so dependencies are not listed or counted twice
            HashSet<string> coveredFiles = new HashSet<string>();

            foreach (Object asset in m_settings.AssetsToExport)
            {
                if (asset == null)
                {
                    m_missingAssetCount++;
                    continue;
                }

                string assetPath = AssetDatabase.GetAssetPath(asset);

                if (string.IsNullOrEmpty(assetPath))
                {
                    m_missingAssetCount++;
                    continue;
                }

                if (!PackageExporter.IsExportableAssetPath(assetPath))
                {
                    m_unsupportedAssetCount++;
                    continue;
                }

                long size;

                if (AssetDatabase.IsValidFolder(assetPath))
                {
                    if (recurseFolders)
                    {
                        HashSet<string> folderFiles = new HashSet<string>();
                        CollectFilesInFolder(assetPath, folderFiles);
                        size = GetAssetsSize(folderFiles);
                        coveredFiles.UnionWith(folderFiles);
                    }
                    else
                    {
                        // Unity exports folder contents only when the Recurse option is set
                        size = 0;
                        m_hasFoldersWithoutRecurse = true;
                    }
                }
                else
                {
                    size = GetAssetSize(assetPath);
                    coveredFiles.Add(assetPath);
                }

                m_assetInfoList.Add(new AssetInfo
                {
                    Path = assetPath,
                    Size = size
                });
            }

            // Sum the unique exported files rather than the configured rows. This keeps
            // overlapping folders and explicitly listed child assets from being counted twice.
            m_totalSize = GetAssetsSize(coveredFiles);

            if (includeDependencies && coveredFiles.Count > 0)
            {
                CalculateDependencyInfo(coveredFiles);
            }
        }

        private void CalculateDependencyInfo(HashSet<string> coveredFiles)
        {
            string[] coveredFilesArray = new string[coveredFiles.Count];
            coveredFiles.CopyTo(coveredFilesArray);

            string[] dependencyPaths = AssetDatabase.GetDependencies(coveredFilesArray, true);
            System.Array.Sort(dependencyPaths, System.StringComparer.Ordinal);

            foreach (string dependencyPath in dependencyPaths)
            {
                if (coveredFiles.Contains(dependencyPath) || AssetDatabase.IsValidFolder(dependencyPath))
                {
                    continue;
                }

                // Immutable package assets are not included in .unitypackage exports
                if (!PackageExporter.IsExportableAssetPath(dependencyPath))
                {
                    m_hasExternalDependencies = true;
                    continue;
                }

                long size = GetAssetSize(dependencyPath);

                m_dependencyInfoList.Add(new AssetInfo
                {
                    Path = dependencyPath,
                    Size = size
                });

                m_totalSize += size;
            }
        }

        private long GetAssetsSize(IEnumerable<string> assetPaths)
        {
            long totalSize = 0;

            foreach (string assetPath in assetPaths)
            {
                totalSize += GetAssetSize(assetPath);
            }

            return totalSize;
        }

        private void CollectFilesInFolder(string folderPath, HashSet<string> files)
        {
            string[] guids = AssetDatabase.FindAssets("", new string[] { folderPath });

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);

                if (!AssetDatabase.IsValidFolder(assetPath))
                {
                    files.Add(assetPath);
                }
            }
        }

        private long GetAssetSize(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return 0;
            }

            // Get file size
            string fullPath = Path.Combine(PackageExportSettings.GetProjectRootPath(), assetPath);
            if (File.Exists(fullPath))
            {
                FileInfo fileInfo = new FileInfo(fullPath);
                return fileInfo.Length;
            }

            return 0;
        }

        private string FormatSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double size = bytes;
            int order = 0;

            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size = size / 1024;
            }

            return string.Format("{0:0.##} {1}", size, sizes[order]);
        }

        private void OnGUI()
        {
            if (m_settings == null)
            {
                EditorGUILayout.LabelField("No settings selected.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.LabelField("Export Preview Details", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // Export path
            EditorGUILayout.LabelField("Export Path:", EditorStyles.miniBoldLabel);
            EditorGUILayout.SelectableLabel(m_settings.FullPath, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));

            EditorGUILayout.Space(3);

            // Export options
            EditorGUILayout.LabelField("Export Options:", EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField(m_settings.ExportOptions.ToString(), EditorStyles.wordWrappedLabel);

            EditorGUILayout.Space(3);

            // Total size and count
            EditorGUILayout.BeginHorizontal();
            string totalAssetsLabel = $"Total Assets: {m_assetInfoList.Count}";
            if (m_dependencyInfoList.Count > 0)
            {
                totalAssetsLabel += $" (+{m_dependencyInfoList.Count} dependencies)";
            }
            EditorGUILayout.LabelField(totalAssetsLabel, EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField($"Estimated Size: {FormatSize(m_totalSize)}", EditorStyles.miniBoldLabel);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();

            if (m_hasFoldersWithoutRecurse)
            {
                EditorGUILayout.HelpBox("The Recurse option is disabled: contents of the listed folders will not be exported.", MessageType.Warning);
            }

            if (m_missingAssetCount > 0)
            {
                EditorGUILayout.HelpBox(
                    $"{m_missingAssetCount} missing or invalid asset reference(s) are omitted from the preview. Export will be blocked until they are fixed.",
                    MessageType.Error);
            }

            if (m_unsupportedAssetCount > 0)
            {
                EditorGUILayout.HelpBox(
                    $"{m_unsupportedAssetCount} selected asset(s) are outside the project's Assets folder. They are omitted from the preview and cannot be exported to a .unitypackage.",
                    MessageType.Error);
            }

            if (m_hasExternalDependencies)
            {
                EditorGUILayout.HelpBox(
                    "Some dependencies are outside the project's Assets folder and are not included in the displayed size. Unity controls whether generated or package dependencies are embedded during export.",
                    MessageType.Info);
            }

            if (m_includesLibraryAssets)
            {
                EditorGUILayout.HelpBox(
                    "IncludeLibraryAssets is enabled. Unity may add generated Library assets that cannot be measured reliably before export, so the displayed total is an estimate.",
                    MessageType.Info);
            }

            EditorGUILayout.Space(5);

            // Assets list with sizes
            if (m_assetInfoList.Count == 0 && m_dependencyInfoList.Count == 0)
            {
                EditorGUILayout.LabelField("No assets selected", EditorStyles.centeredGreyMiniLabel);
            }
            else
            {
                m_scrollPosition = EditorGUILayout.BeginScrollView(m_scrollPosition);

                if (m_assetInfoList.Count > 0)
                {
                    EditorGUILayout.LabelField("Assets:", EditorStyles.boldLabel);

                    foreach (AssetInfo assetInfo in m_assetInfoList)
                    {
                        DrawAssetRow(assetInfo);
                    }
                }

                if (m_dependencyInfoList.Count > 0)
                {
                    EditorGUILayout.Space(5);
                    EditorGUILayout.LabelField($"Dependencies ({m_dependencyInfoList.Count}):", EditorStyles.boldLabel);

                    foreach (AssetInfo dependencyInfo in m_dependencyInfoList)
                    {
                        DrawAssetRow(dependencyInfo);
                    }
                }

                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.Space(5);

            // Actions
            Color originalBackgroundColor = GUI.backgroundColor;
            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = PackageExporterConfig.PreviewButtonColor;
            if (GUILayout.Button("Refresh", GUILayout.Height(25)))
            {
                CalculateAssetInfo();
            }

            GUI.backgroundColor = PackageExporterConfig.ExportButtonColor;
            if (GUILayout.Button("Export Package", GUILayout.Height(25)))
            {
                PackageExporter.ExportPackageDelayed(m_settings);
            }

            EditorGUILayout.EndHorizontal();
            GUI.backgroundColor = originalBackgroundColor;
        }

        private void DrawAssetRow(AssetInfo assetInfo)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            Texture assetIcon = AssetDatabase.GetCachedIcon(assetInfo.Path);
            GUIContent assetContent = new GUIContent(
                Path.GetFileName(assetInfo.Path),
                assetIcon,
                $"Ping {assetInfo.Path}");

            if (GUILayout.Button(assetContent, EditorStyles.label, GUILayout.Width(200)))
            {
                Object asset = AssetDatabase.LoadMainAssetAtPath(assetInfo.Path);

                if (asset != null)
                {
                    EditorGUIUtility.PingObject(asset);
                }
            }

            EditorGUILayout.LabelField(assetInfo.Path, EditorStyles.miniLabel);

            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField(FormatSize(assetInfo.Size), EditorStyles.miniBoldLabel, GUILayout.Width(80));

            EditorGUILayout.EndHorizontal();
        }
    }
}
