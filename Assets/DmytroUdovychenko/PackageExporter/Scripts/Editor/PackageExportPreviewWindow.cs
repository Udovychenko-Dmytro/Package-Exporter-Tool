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
        private PackageExportSettings m_settings;
        private Vector2 m_scrollPosition;
        private long m_totalSize = 0;
        
        private readonly List<AssetInfo> m_assetInfoList = new List<AssetInfo>();

        private class AssetInfo
        {
            public string Path;
            public long Size;
            public Object Asset;
        }

        public static void ShowWindow(PackageExportSettings settings)
        {
            PackageExportPreviewWindow window = GetWindow<PackageExportPreviewWindow>("Export Preview");
            window.m_settings = settings;
            window.CalculateAssetInfo();
            window.minSize = new Vector2(500, 400);
            window.Show();
        }

        private void CalculateAssetInfo()
        {
            m_assetInfoList.Clear();
            m_totalSize = 0;

            if (m_settings == null || m_settings.AssetsToExport == null)
            {
                return;
            }

            foreach (Object asset in m_settings.AssetsToExport)
            {
                if (asset != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(asset);
                    long size = GetAssetSize(assetPath);

                    m_assetInfoList.Add(new AssetInfo
                    {
                        Path = assetPath,
                        Size = size,
                        Asset = asset
                    });

                    m_totalSize += size;
                }
            }
        }

        private long GetAssetSize(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return 0;
            }

            // Check if it's a folder
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return GetFolderSize(assetPath);
            }

            // Get file size
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            if (File.Exists(fullPath))
            {
                FileInfo fileInfo = new FileInfo(fullPath);
                return fileInfo.Length;
            }

            return 0;
        }

        private long GetFolderSize(string folderPath)
        {
            long totalSize = 0;
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), folderPath);

            if (!Directory.Exists(fullPath))
            {
                return 0;
            }
            
            string[] files = Directory.GetFiles(fullPath, "*", SearchOption.AllDirectories);
            foreach (string file in files)
            {
                if (!file.EndsWith(".meta"))
                {
                    FileInfo fileInfo = new FileInfo(file);
                    totalSize += fileInfo.Length;
                }
            }

            return totalSize;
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
            EditorGUILayout.LabelField($"Total Assets: {m_assetInfoList.Count}", EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField($"Total Size: {FormatSize(m_totalSize)}", EditorStyles.miniBoldLabel);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(5);

            // Assets list with sizes
            if (m_assetInfoList.Count == 0)
            {
                EditorGUILayout.LabelField("No assets selected", EditorStyles.centeredGreyMiniLabel);
            }
            else
            {
                EditorGUILayout.LabelField("Assets:", EditorStyles.boldLabel);

                m_scrollPosition = EditorGUILayout.BeginScrollView(m_scrollPosition);

                foreach (AssetInfo assetInfo in m_assetInfoList)
                {
                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

                    // Asset reference (clickable)
                    EditorGUILayout.ObjectField(assetInfo.Asset, typeof(Object), false, GUILayout.Width(200));
                    
                    EditorGUILayout.LabelField(assetInfo.Path, EditorStyles.miniLabel);
                    
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.LabelField(FormatSize(assetInfo.Size), EditorStyles.miniBoldLabel, GUILayout.Width(80));

                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.Space(5);

            // Refresh button
            Color originalBackgroundColor = GUI.backgroundColor;
            GUI.backgroundColor = PackageExporterConfig.PreviewButtonColor;
            if (GUILayout.Button("Refresh", GUILayout.Height(25)))
            {
                CalculateAssetInfo();
            }
            GUI.backgroundColor = originalBackgroundColor;
        }
    }
}