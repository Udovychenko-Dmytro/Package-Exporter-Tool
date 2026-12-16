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
        private long m_totalSize;
        private int m_sourceFileCount;
        private GUIStyle m_sizeStyle;
        private GUIStyle m_locationStyle;
        private GUIStyle m_captionStyle;

        internal const float RowHeight = 22f;
        internal const float IconSize = 16f;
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
            bool alreadyOpen = HasOpenInstances<PackageExportPreviewWindow>();
            PackageExportPreviewWindow window = GetWindow<PackageExportPreviewWindow>("Export Preview");
            window.m_settings = settings;
            window.CalculateAssetInfo();
            window.m_scrollPosition = Vector2.zero;
            window.minSize = new Vector2(330, 140);
            if (!alreadyOpen && !window.docked)
            {
                int rows = window.m_assetInfoList.Count + window.m_dependencyInfoList.Count;
                if (window.m_dependencyInfoList.Count > 0) rows++;
                if (window.m_hasExternalDependencies || window.m_hasFoldersWithoutRecurse ||
                    window.m_includesLibraryAssets || window.m_missingAssetCount + window.m_unsupportedAssetCount > 0) rows += 2;
                Rect bounds = window.position;
                bounds.size = new Vector2(560, 120 + (RowHeight + EditorGUIUtility.standardVerticalSpacing) * Mathf.Clamp(rows, 1, 14));
                window.position = bounds;
            }
            window.Show();
        }

        private void OnEnable()
        {
            // The settings reference survives a domain reload, the computed lists do not
            wantsMouseMove = true;
            if (m_settings != null)
            {
                CalculateAssetInfo();
            }
        }

        private void CalculateAssetInfo()
        {
            m_assetInfoList.Clear();
            m_dependencyInfoList.Clear();
            m_sourceFileCount = 0;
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
            m_sourceFileCount = coveredFiles.Count;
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
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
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

            if (Event.current.type == EventType.MouseMove) Repaint();
            m_sizeStyle ??= new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleRight };
            m_captionStyle ??= new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleLeft };
            m_locationStyle ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleLeft };
            string issue = PackageExportGUI.GetExportIssue(m_settings);
            m_scrollPosition = EditorGUILayout.BeginScrollView(m_scrollPosition);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                int files = m_sourceFileCount + m_dependencyInfoList.Count;
                var summary = new GUIContent($"{files} {(files == 1 ? "file" : "files")}  ·  Estimated Size: {FormatSize(m_totalSize)}",
                    "Unique source files, including dependencies. Archive size may differ.");
                Rect header = EditorGUILayout.GetControlRect();
                float width = m_sizeStyle.CalcSize(summary).x + 4;
                Rect name = header;
                name.xMax = Mathf.Max(header.x, header.xMax - width - 4);
                GUI.Label(name, new GUIContent(PackageExportGUI.Fit(m_settings.name, EditorStyles.boldLabel, name.width),
                    m_settings.name), EditorStyles.boldLabel);
                GUI.Label(header, summary, m_sizeStyle);

                Rect path = EditorGUILayout.GetControlRect();
                GUI.Label(new Rect(path.x, path.y, 80, path.height), "Export Path", m_captionStyle);
                path.xMin += 80;
                PackageExportGUI.DrawPath(path, m_settings.FullPath);

                string options = m_settings.ExportOptions.ToString();
                if (m_settings.ProtectExistingPackage) options += "  ·  Protect Existing Package";
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Options", m_captionStyle, GUILayout.Width(76));
                    EditorGUILayout.LabelField(options, EditorStyles.wordWrappedLabel);
                }
            }

            if (m_missingAssetCount > 0 && !m_settings.HasMissingAssets)
            {
                issue = "A reference has changed or is invalid. Refresh the preview to check it.";
            }
            if (issue != null)
            {
                EditorGUILayout.HelpBox(issue, MessageType.Warning);
            }

            if (m_hasFoldersWithoutRecurse)
            {
                EditorGUILayout.HelpBox("The Recurse option is disabled: contents of the listed folders will not be exported.", MessageType.Warning);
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

            DrawSection("Assets", m_assetInfoList);
            DrawSection("Dependencies", m_dependencyInfoList);
            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (PackageExportGUI.Button("Refresh", PackageExporterConfig.PreviewButtonColor, GUILayout.Height(23)))
                {
                    CalculateAssetInfo();
                    Repaint();
                }
                using (new EditorGUI.DisabledScope(issue != null || m_missingAssetCount > 0 ||
                                                  m_unsupportedAssetCount > 0 || m_assetInfoList.Count == 0))
                {
                    if (PackageExportGUI.Button("Export Package", PackageExporterConfig.ExportButtonColor, GUILayout.Height(23)))
                    {
                        PackageExporter.ExportPackageDelayed(m_settings);
                    }
                }
            }
        }

        // Fixed geometry keeps cached textures (including large folder icons) out of IMGUI's layout.
        internal readonly struct AssetRowLayout
        {
            public readonly Rect Icon;
            public readonly Rect Name;
            public readonly Rect Location;
            public readonly Rect Size;

            public AssetRowLayout(Rect row)
            {
                Icon = new Rect(row.x + 6, row.center.y - IconSize / 2, IconSize, IconSize);
                Size = new Rect(row.xMax - 78, row.y, 72, row.height);
                float available = Mathf.Max(0, Size.x - Icon.xMax - 12);
                float nameWidth = available < 235 ? available : Mathf.Min(240, available * 0.43f);
                Name = new Rect(Icon.xMax + 6, row.y, nameWidth, row.height);
                Location = new Rect(Name.xMax + 6, row.y, Mathf.Max(0, available - nameWidth - 6), row.height);
            }
        }

        private void DrawSection(string title, List<AssetInfo> assets)
        {
            if (assets.Count == 0) return;

            Rect header = EditorGUILayout.GetControlRect(false, RowHeight);
            var columns = new AssetRowLayout(header);
            GUI.Label(new Rect(header.x + 4, header.y, columns.Name.xMax - header.x - 4, header.height),
                $"{title} ({assets.Count})", EditorStyles.boldLabel);
            if (columns.Location.width > 0) GUI.Label(columns.Location, "Location", m_captionStyle);
            GUI.Label(columns.Size, "Size", m_sizeStyle);

            for (int i = 0; i < assets.Count; i++)
            {
                DrawAssetRow(assets[i], i);
            }
        }

        private void DrawAssetRow(AssetInfo assetInfo, int index)
        {
            Rect row = EditorGUILayout.GetControlRect(false, RowHeight);
            var columns = new AssetRowLayout(row);
            if (Event.current.type == EventType.Repaint)
            {
                bool hover = row.Contains(Event.current.mousePosition);
                if (hover || index % 2 == 0)
                {
                    Color tint = EditorGUIUtility.isProSkin ? Color.white : Color.black;
                    tint.a = hover ? 0.12f : 0.055f;
                    EditorGUI.DrawRect(row, tint);
                }
                Texture icon = AssetDatabase.GetCachedIcon(assetInfo.Path);
                if (icon != null) GUI.DrawTexture(columns.Icon, icon, ScaleMode.ScaleToFit);
            }

            GUI.Label(columns.Name, PackageExportGUI.Fit(Path.GetFileName(assetInfo.Path), EditorStyles.label, columns.Name.width));
            if (columns.Location.width > 0)
            {
                string location = Path.GetDirectoryName(assetInfo.Path)?.Replace('\\', '/') ?? "";
                GUI.Label(columns.Location, PackageExportGUI.Fit(location, m_locationStyle, columns.Location.width), m_locationStyle);
            }
            GUI.Label(columns.Size, FormatSize(assetInfo.Size), m_sizeStyle);

            EditorGUIUtility.AddCursorRect(row, MouseCursor.Link);
            if (GUI.Button(row, new GUIContent(string.Empty, $"Locate in Project: {assetInfo.Path}"), GUIStyle.none))
            {
                Object asset = AssetDatabase.LoadMainAssetAtPath(assetInfo.Path);
                if (asset != null) EditorGUIUtility.PingObject(asset);
            }
        }
    }
}
