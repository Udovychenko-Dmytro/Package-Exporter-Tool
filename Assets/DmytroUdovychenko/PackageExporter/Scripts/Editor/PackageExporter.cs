// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using UnityEditor;
using UnityEngine;
using System.IO;

namespace DmytroUdovychenko.PackageExporterTool
{
    public class PackageExporter
    {
        /// <summary>
        /// Schedules a package export using Unity's delay call mechanism.
        /// </summary>
        /// <param name="settings">The export settings configuration.</param>
        public static void ExportPackageDelayed(PackageExportSettings settings)
        {
            if (settings == null)
            {
                Debug.LogError("PackageExporter: Export settings are null.");
                return;
            }

            EditorApplication.delayCall = () => ExportPackage(settings);
        }
        
        private static void ExportPackage(PackageExportSettings settings)
        {
            EditorApplication.delayCall -= () => ExportPackage(settings);

            if (settings == null || settings.AssetsToExport == null || settings.AssetsToExport.Length == 0)
            {
                Debug.LogError("PackageExporter: Export settings are not specified or there are no assets to export.");
                return;
            }

            string[] assetPaths = new string[settings.AssetsToExport.Length];
            bool validAssets = true;

            for (int i = 0; i < settings.AssetsToExport.Length; i++)
            {
                Object asset = settings.AssetsToExport[i];

                if (asset == null)
                {
                    Debug.LogError($"PackageExporter: Asset at index {i} is null.");
                    validAssets = false;
                    break;
                }

                string assetPath = AssetDatabase.GetAssetPath(asset);

                if (string.IsNullOrEmpty(assetPath))
                {
                    Debug.LogError($"PackageExporter: Asset '{asset.name}' at index {i} has invalid path.");
                    validAssets = false;
                    break;
                }

                if (!File.Exists(assetPath) && !Directory.Exists(assetPath))
                {
                    Debug.LogError($"PackageExporter: Asset path '{assetPath}' does not exist. The asset may have been deleted.");
                    validAssets = false;
                    break;
                }

                assetPaths[i] = assetPath;
            }

            if (!validAssets)
            {
                Debug.LogError("PackageExporter: Export operation aborted due to invalid assets.");
                return;
            }

            // Ensure the export directory exists
            string exportDirectory = Path.GetDirectoryName(settings.FullPath);
            if (!string.IsNullOrEmpty(exportDirectory) && !Directory.Exists(exportDirectory))
            {
                try
                {
                    Directory.CreateDirectory(exportDirectory);
                    Debug.Log($"PackageExporter: Created export directory: {exportDirectory}");
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"PackageExporter: Failed to create export directory '{exportDirectory}': {ex.Message}");
                    return;
                }
            }

            try
            {
                AssetDatabase.ReleaseCachedFileHandles();
                AssetDatabase.Refresh();
                AssetDatabase.ExportPackage(assetPaths, settings.FullPath, settings.ExportOptions);

                Debug.Log($"PackageExporter: Package export completed in: {settings.FullPath}");

                // Open folder with exported file
                if (File.Exists(settings.FullPath))
                {
                    EditorUtility.RevealInFinder(settings.FullPath);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"PackageExporter: Export failed: {ex.Message}");
            }
            finally
            {
                AssetDatabase.ReleaseCachedFileHandles();
                AssetDatabase.Refresh();
            }
        }
    }
}