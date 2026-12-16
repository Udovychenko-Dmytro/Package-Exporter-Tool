// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
#if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX
using System.Runtime.InteropServices;
#endif
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DmytroUdovychenko.PackageExporterTool
{
    public static class PackageExporter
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

            // += is required: assignment would discard delayed calls queued by Unity or other plugins
            EditorApplication.delayCall += () => ExportPackage(settings, true);
        }

        /// <summary>
        /// Schedules an export of every provided configuration as a single batch.
        /// </summary>
        /// <param name="settingsList">The configurations to export.</param>
        public static void ExportAllDelayed(IReadOnlyList<PackageExportSettings> settingsList)
        {
            if (settingsList == null || settingsList.Count == 0)
            {
                Debug.LogError("PackageExporter: There are no configurations to export.");
                return;
            }

            // Snapshot: the window may reload its list before the delayed call runs
            List<PackageExportSettings> settingsSnapshot = new List<PackageExportSettings>(settingsList);
            EditorApplication.delayCall += () => ExportAll(settingsSnapshot);
        }

        /// <summary>
        /// Exports all configurations, or just those named by -exportConfigs. Intended for CI:
        /// Unity -batchmode -projectPath &lt;path&gt; -executeMethod DmytroUdovychenko.PackageExporterTool.PackageExporter.ExportAllFromCommandLine
        /// In batch mode the editor exits with code 0 on success and 1 if any export failed.
        /// </summary>
        public static void ExportAllFromCommandLine()
        {
            List<PackageExportSettings> settingsList = new List<PackageExportSettings>();
            string[] guids = AssetDatabase.FindAssets("t:PackageExportSettings");

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                PackageExportSettings settings = AssetDatabase.LoadAssetAtPath<PackageExportSettings>(assetPath);

                if (settings != null)
                {
                    settingsList.Add(settings);
                }
            }

            settingsList.Sort((left, right) => string.Compare(
                AssetDatabase.GetAssetPath(left),
                AssetDatabase.GetAssetPath(right),
                StringComparison.Ordinal));

            int failedCount;
            if (TrySelectConfigurations(settingsList, Environment.GetCommandLineArgs(), out string error))
            {
                failedCount = ExportAll(settingsList);
            }
            else
            {
                Debug.LogError($"PackageExporter: {error}");
                failedCount = 1;
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(failedCount == 0 ? 0 : 1);
            }
        }

        // Validate the entire selection before exporting. A bad filter must never export all.
        internal static bool TrySelectConfigurations(
            List<PackageExportSettings> settingsList, string[] args, out string error)
        {
            error = string.Empty;
            string selection = null;
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (!argument.StartsWith("-", StringComparison.Ordinal))
                {
                    continue;
                }

                string option = argument.TrimStart('-');
                int equals = option.IndexOf('=');
                string key = equals < 0 ? option : option.Substring(0, equals);
                if (!string.Equals(key, "exportConfigs", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (selection != null)
                {
                    error = "Specify -exportConfigs only once, with a comma-separated list of configuration names.";
                    return false;
                }

                if (equals >= 0)
                {
                    selection = option.Substring(equals + 1);
                }
                else if (i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    selection = args[++i];
                }
                else
                {
                    error = "Missing configuration names after -exportConfigs.";
                    return false;
                }
            }

            if (selection == null)
            {
                return true;
            }

            ILookup<string, PackageExportSettings> byName =
                settingsList.ToLookup(settings => settings.name, StringComparer.Ordinal);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in selection.Split(','))
            {
                string name = item.Trim();
                if (name.Length == 0 || !names.Add(name))
                {
                    error = $"Empty or repeated configuration name '{name}' in -exportConfigs.";
                    return false;
                }

                int matches = byName[name].Count();
                if (matches != 1)
                {
                    error = matches == 0
                        ? $"Configuration '{name}' was not found. Check the spelling and case."
                        : $"Multiple configurations are named '{name}'. Give each a unique name.";
                    return false;
                }
            }

            settingsList.RemoveAll(settings => !names.Contains(settings.name));
            return true;
        }

        internal static int ExportAll(IReadOnlyList<PackageExportSettings> settingsList)
        {
            if (settingsList == null || settingsList.Count == 0)
            {
                Debug.LogError("PackageExporter: There are no configurations to export.");
                return 1;
            }

            int failedCount = 0;
            HashSet<PackageExportSettings> collidingSettings = FindOutputPathCollisions(settingsList);
            bool showProgress = !Application.isBatchMode;

            try
            {
                for (int i = 0; i < settingsList.Count; i++)
                {
                    PackageExportSettings settings = settingsList[i];

                    if (collidingSettings.Contains(settings))
                    {
                        failedCount++;
                        continue;
                    }

                    if (showProgress)
                    {
                        string settingsName = settings == null ? "<missing>" : settings.name;
                        EditorUtility.DisplayProgressBar(
                            "Package Exporter",
                            $"Exporting {i + 1}/{settingsList.Count}: {settingsName}",
                            (float)i / settingsList.Count);
                    }

                    if (!ExportPackage(settings, false, true))
                    {
                        failedCount++;
                    }
                }
            }
            finally
            {
                if (showProgress)
                {
                    EditorUtility.ClearProgressBar();
                }
            }

            Debug.Log($"PackageExporter: Batch export finished. Succeeded: {settingsList.Count - failedCount}, failed: {failedCount}.");
            return failedCount;
        }

        private static HashSet<PackageExportSettings> FindOutputPathCollisions(
            IReadOnlyList<PackageExportSettings> settingsList)
        {
            Dictionary<string, List<PackageExportSettings>> settingsByPath =
                new Dictionary<string, List<PackageExportSettings>>(GetOutputPathComparer());

            foreach (PackageExportSettings settings in settingsList)
            {
                if (settings == null ||
                    !settings.TryGetExportPath(out string absolutePath, out string unusedError))
                {
                    continue;
                }

                if (!settingsByPath.TryGetValue(absolutePath, out List<PackageExportSettings> matchingSettings))
                {
                    matchingSettings = new List<PackageExportSettings>();
                    settingsByPath.Add(absolutePath, matchingSettings);
                }

                matchingSettings.Add(settings);
            }

            HashSet<PackageExportSettings> collisions = new HashSet<PackageExportSettings>();

            foreach (KeyValuePair<string, List<PackageExportSettings>> entry in settingsByPath)
            {
                if (entry.Value.Count < 2)
                {
                    continue;
                }

                string configurationNames = string.Join(
                    ", ",
                    entry.Value.Select(settings => $"'{settings.name}'"));
                Debug.LogError(
                    $"PackageExporter: Batch export skipped {entry.Value.Count} configurations because they target the same file '{entry.Key}': {configurationNames}.");

                foreach (PackageExportSettings settings in entry.Value)
                {
                    collisions.Add(settings);
                }
            }

            return collisions;
        }

        internal static bool ExportPackage(
            PackageExportSettings settings,
            bool revealInFinder,
            bool forceNonInteractive = false)
        {
            if (settings == null || settings.AssetsToExport == null || settings.AssetsToExport.Length == 0)
            {
                Debug.LogError("PackageExporter: Export settings are not specified or there are no assets to export.");
                return false;
            }

            string configName = string.IsNullOrEmpty(settings.name) ? "<unnamed>" : settings.name;

            if (!settings.TryGetExportPath(out string exportPath, out string pathError))
            {
                Debug.LogError($"PackageExporter: Export of '{configName}' aborted. {pathError}");
                return false;
            }

            bool protectExisting = settings.ProtectExistingPackage;
            bool mustBeSynchronous = forceNonInteractive || Application.isBatchMode;
            ExportPackageOptions exportOptions = settings.ExportOptions;
            if (protectExisting && File.Exists(exportPath))
            {
                Debug.LogError($"PackageExporter: Export of '{configName}' aborted. Protected package already exists at '{exportPath}'.");
                return false;
            }

            if (protectExisting && !mustBeSynchronous && (exportOptions & ExportPackageOptions.Interactive) != 0)
            {
                Debug.LogError($"PackageExporter: Disable Interactive to protect existing packages for '{configName}'.");
                return false;
            }

            List<string> assetPaths = new List<string>();
            HashSet<string> uniqueAssetPaths = new HashSet<string>(StringComparer.Ordinal);
            List<string> problems = new List<string>();

            for (int i = 0; i < settings.AssetsToExport.Length; i++)
            {
                Object asset = settings.AssetsToExport[i];

                if (asset == null)
                {
                    problems.Add($"  - Element {i}: asset reference is missing.");
                    continue;
                }

                string assetPath = AssetDatabase.GetAssetPath(asset);

                if (string.IsNullOrEmpty(assetPath))
                {
                    problems.Add($"  - Element {i} ('{asset.name}'): not a project asset.");
                    continue;
                }

                if (!IsExportableAssetPath(assetPath))
                {
                    problems.Add(
                        $"  - Element {i} ('{asset.name}'): path '{assetPath}' is outside the project's Assets folder and cannot be exported to a .unitypackage.");
                    continue;
                }

                string absoluteAssetPath = Path.GetFullPath(
                    Path.Combine(PackageExportSettings.GetProjectRootPath(), assetPath));

                if (!File.Exists(absoluteAssetPath) && !Directory.Exists(absoluteAssetPath))
                {
                    problems.Add($"  - Element {i} ('{asset.name}'): path '{assetPath}' does not exist. The asset may have been deleted.");
                    continue;
                }

                if (uniqueAssetPaths.Add(assetPath))
                {
                    assetPaths.Add(assetPath);
                }
            }

            if (problems.Count > 0)
            {
                Debug.LogError($"PackageExporter: Export of '{configName}' aborted, {problems.Count} invalid asset(s):\n{string.Join("\n", problems)}");
                return false;
            }

            if (assetPaths.Count == 0)
            {
                Debug.LogError($"PackageExporter: Export of '{configName}' aborted because there are no unique assets to export.");
                return false;
            }

            // Ensure the export directory exists
            string exportDirectory = Path.GetDirectoryName(exportPath);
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
                    return false;
                }
            }

            if (mustBeSynchronous &&
                (exportOptions & ExportPackageOptions.Interactive) != 0)
            {
                exportOptions = RemoveInteractiveOption(exportOptions);
                Debug.LogWarning(
                    $"PackageExporter: The Interactive option was disabled for batch export of '{configName}' so the operation can complete synchronously.");
            }

            bool isInteractive = (exportOptions & ExportPackageOptions.Interactive) != 0;
            string temporaryExportPath = string.Empty;
            string exportTargetPath = exportPath;

            if (!isInteractive)
            {
                temporaryExportPath = Path.Combine(
                    exportDirectory,
                    $".{Guid.NewGuid():N}.tmp.unitypackage");
                exportTargetPath = temporaryExportPath;
            }

            try
            {
                AssetDatabase.ReleaseCachedFileHandles();
                AssetDatabase.Refresh();
                AssetDatabase.ExportPackage(assetPaths.ToArray(), exportTargetPath, exportOptions);

                if (isInteractive)
                {
                    Debug.Log($"PackageExporter: Interactive export opened for '{configName}'.");
                    return true;
                }

                if (!File.Exists(temporaryExportPath))
                {
                    Debug.LogError(
                        $"PackageExporter: Export of '{configName}' did not create a package file.");
                    return false;
                }

                FileInfo temporaryOutputFile = new FileInfo(temporaryExportPath);
                if (temporaryOutputFile.Length == 0)
                {
                    Debug.LogError(
                        $"PackageExporter: Export of '{configName}' produced an empty package file.");
                    return false;
                }

                CommitOutputFile(temporaryExportPath, exportPath, protectExisting);
                Debug.Log($"PackageExporter: Package export completed in: {exportPath}");

                // Open folder with exported file
                if (revealInFinder && !Application.isBatchMode)
                {
                    EditorUtility.RevealInFinder(exportPath);
                }

                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"PackageExporter: Export of '{configName}' failed: {ex.Message}");
                return false;
            }
            finally
            {
                AssetDatabase.ReleaseCachedFileHandles();

                if (!string.IsNullOrEmpty(temporaryExportPath) &&
                    File.Exists(temporaryExportPath))
                {
                    try
                    {
                        File.Delete(temporaryExportPath);
                    }
                    catch (Exception cleanupException)
                    {
                        Debug.LogWarning(
                            $"PackageExporter: Could not remove temporary export file '{temporaryExportPath}': {cleanupException.Message}");
                    }
                }

                AssetDatabase.Refresh();
            }
        }

        internal static void CommitOutputFile(string temporaryPath, string destinationPath, bool protectExisting)
        {
#if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX
            // Mono's Unix File.Move can check and rename in separate steps. link(2)
            // publishes the completed file only if the name is still available.
            // The exporter's finally block removes the temporary name in both cases.
            if (protectExisting)
            {
                if (LinkFile(temporaryPath, destinationPath) != 0)
                {
                    int error = Marshal.GetLastWin32Error();
                    throw new IOException(
                        $"Cannot create protected package '{destinationPath}' (errno {error}). " +
                        "Check that the name is free and the destination supports hard links.");
                }

                return;
            }
#endif
            if (!protectExisting && File.Exists(destinationPath))
            {
                File.Replace(temporaryPath, destinationPath, null);
            }
            else
            {
                File.Move(temporaryPath, destinationPath);
            }
        }

#if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX
        [DllImport("libc", EntryPoint = "link", SetLastError = true)]
        private static extern int LinkFile(string source, string destination);
#endif

        internal static bool IsExportableAssetPath(string assetPath)
        {
            return assetPath == "Assets" ||
                   (!string.IsNullOrEmpty(assetPath) &&
                    assetPath.StartsWith("Assets/", StringComparison.Ordinal));
        }

        internal static StringComparer GetOutputPathComparer()
        {
            // Windows and the default macOS volumes are case-insensitive. Linux paths
            // are case-sensitive, so Foo and foo must remain distinct destinations.
            return Application.platform == RuntimePlatform.LinuxEditor
                ? StringComparer.Ordinal
                : StringComparer.OrdinalIgnoreCase;
        }

        internal static ExportPackageOptions RemoveInteractiveOption(ExportPackageOptions options)
        {
            return options & ~ExportPackageOptions.Interactive;
        }
    }
}
