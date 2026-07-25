// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DmytroUdovychenko.PackageExporterTool
{
    /// <summary>
    /// ScriptableObject that stores configuration for exporting Unity packages.
    /// Each instance represents a reusable export preset.
    /// </summary>
    public class PackageExportSettings : ScriptableObject
    {
        private const string DefaultExportFolderPath = "Exports";
        private const string UnityPackageExtension = ".unitypackage";
        private const string CrossPlatformInvalidFileNameCharacters = "<>:\"/\\|?*";
        private static readonly string[] s_windowsReservedFileNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        [Tooltip("Project assets or folders to include in the package.")]
        [SerializeField] private Object[] m_assetsToExport = new Object[0];

        [Tooltip("Output file name without the .unitypackage extension.")]
        [SerializeField] private string m_exportFileName = "package";

        [Tooltip("Options passed to Unity's package exporter.")]
        [SerializeField] private ExportPackageOptions m_exportOptions = ExportPackageOptions.Recurse;

        [HideInInspector] [SerializeField] private string m_folderPath = DefaultExportFolderPath;

        /// <summary>
        /// Gets the array of Unity Objects to include in the exported package.
        /// </summary>
        public Object[] AssetsToExport => m_assetsToExport;

        /// <summary>
        /// Gets the Unity export package options (e.g., Recurse, IncludeDependencies).
        /// </summary>
        public ExportPackageOptions ExportOptions => m_exportOptions;

        /// <summary>
        /// Gets the configured export folder. Project-local folders are stored relative to
        /// the project root.
        /// </summary>
        public string FolderPath => m_folderPath;

        /// <summary>
        /// Gets the output file name without the .unitypackage extension.
        /// </summary>
        public string ExportFileName => m_exportFileName;

        /// <summary>
        /// Gets the full export path including folder, filename, and .unitypackage extension.
        /// </summary>
        public string FullPath
        {
            get
            {
                string fileName = (m_exportFileName ?? string.Empty) + UnityPackageExtension;

                if (string.IsNullOrWhiteSpace(m_folderPath))
                {
                    return fileName;
                }

                return NormalizeDirectorySeparators(Path.Combine(m_folderPath, fileName));
            }
        }
        
        /// <summary>
        /// Sets the folder path where the package will be exported.
        /// Paths inside the project are stored relative to the project root
        /// so configurations stay portable between machines.
        /// </summary>
        /// <param name="newFolderPath">The destination folder path.</param>
        public void SetFolderPath(string newFolderPath)
        {
            m_folderPath = MakeProjectRelative(newFolderPath);
        }

        internal static string MakeProjectRelative(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                return folderPath;
            }

            string normalizedPath = TrimTrailingDirectorySeparators(
                NormalizeDirectorySeparators(folderPath.Trim()));
            string projectRoot = GetProjectRootPath();

            try
            {
                string absolutePath = Path.IsPathRooted(normalizedPath)
                    ? Path.GetFullPath(normalizedPath)
                    : Path.GetFullPath(Path.Combine(projectRoot, normalizedPath));

                normalizedPath = TrimTrailingDirectorySeparators(
                    NormalizeDirectorySeparators(absolutePath));
            }
            catch (Exception)
            {
                // Preserve the user's value so validation can report it without losing data.
                return normalizedPath;
            }

            StringComparison pathComparison = Application.platform == RuntimePlatform.WindowsEditor
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            if (string.Equals(normalizedPath, projectRoot, pathComparison))
            {
                return ".";
            }

            if (normalizedPath.StartsWith(projectRoot + "/", pathComparison))
            {
                return normalizedPath.Substring(projectRoot.Length + 1);
            }

            return normalizedPath;
        }

        /// <summary>
        /// Sets the export file name (without extension).
        /// </summary>
        /// <param name="newExportFileName">The package file name.</param>
        public void SetExportFileName(string newExportFileName)
        {
            m_exportFileName = NormalizeExportFileName(newExportFileName);
        }

        /// <summary>
        /// Validates and resolves the output path for the current machine.
        /// </summary>
        /// <param name="absolutePath">The normalized absolute output path when valid.</param>
        /// <param name="error">A user-facing validation error when invalid.</param>
        /// <returns>True when the export path can be used.</returns>
        public bool TryGetExportPath(out string absolutePath, out string error)
        {
            absolutePath = string.Empty;

            if (string.IsNullOrWhiteSpace(m_folderPath))
            {
                error = "The export folder is empty.";
                return false;
            }

            if (!TryValidateExportFileName(m_exportFileName, out error))
            {
                return false;
            }

            try
            {
                string configuredPath = FullPath;
                absolutePath = Path.IsPathRooted(configuredPath)
                    ? Path.GetFullPath(configuredPath)
                    : Path.GetFullPath(Path.Combine(GetProjectRootPath(), configuredPath));
                error = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                error = $"The export path is invalid: {exception.Message}";
                return false;
            }
        }

        internal static bool TryValidateExportFileName(string fileName, out string error)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                error = "The export file name is empty.";
                return false;
            }

            if (!string.Equals(fileName, fileName.Trim(), StringComparison.Ordinal))
            {
                error = "The export file name cannot start or end with whitespace.";
                return false;
            }

            if (fileName.EndsWith(".", StringComparison.Ordinal))
            {
                error = "The export file name cannot end with a period.";
                return false;
            }

            if (fileName == "." || fileName == "..")
            {
                error = "The export file name is invalid.";
                return false;
            }

            foreach (char character in fileName)
            {
                if (char.IsControl(character) ||
                    CrossPlatformInvalidFileNameCharacters.IndexOf(character) >= 0 ||
                    Array.IndexOf(Path.GetInvalidFileNameChars(), character) >= 0)
                {
                    error = $"The export file name contains an invalid character: '{character}'.";
                    return false;
                }
            }

            int firstPeriodIndex = fileName.IndexOf('.');
            string deviceName = firstPeriodIndex < 0
                ? fileName
                : fileName.Substring(0, firstPeriodIndex);
            if (Array.Exists(
                    s_windowsReservedFileNames,
                    reservedName => string.Equals(
                        reservedName,
                        deviceName,
                        StringComparison.OrdinalIgnoreCase)))
            {
                error =
                    $"'{deviceName}' is a reserved file name on Windows.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        internal static string NormalizeExportFileName(string fileName)
        {
            if (fileName == null)
            {
                return string.Empty;
            }

            string normalizedFileName = fileName.Trim();

            if (normalizedFileName.EndsWith(UnityPackageExtension, StringComparison.OrdinalIgnoreCase))
            {
                normalizedFileName = normalizedFileName.Substring(
                    0,
                    normalizedFileName.Length - UnityPackageExtension.Length);
            }

            return normalizedFileName;
        }

        internal static string GetProjectRootPath()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            return TrimTrailingDirectorySeparators(NormalizeDirectorySeparators(projectRoot));
        }

        private static string NormalizeDirectorySeparators(string path)
        {
            return path == null ? string.Empty : path.Replace('\\', '/');
        }

        private static string TrimTrailingDirectorySeparators(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "/" ||
                (path.Length == 3 && path[1] == ':' && path[2] == '/'))
            {
                return path;
            }

            return path.TrimEnd('/');
        }

        private void OnValidate()
        {
            m_exportFileName = NormalizeExportFileName(m_exportFileName);
        }

        /// <summary>
        /// Creates a deep copy of this export settings configuration.
        /// Used when duplicating configurations in the UI.
        /// </summary>
        /// <returns>A new PackageExportSettings instance with copied values.</returns>
        public PackageExportSettings Duplicate()
        {
            PackageExportSettings newSettings = CreateInstance<PackageExportSettings>();
            
            // Copy all the properties from the current settings
            if (m_assetsToExport == null)
            {
                newSettings.m_assetsToExport = new Object[0];
            }
            else
            {
                newSettings.m_assetsToExport = new Object[m_assetsToExport.Length];
                Array.Copy(m_assetsToExport, newSettings.m_assetsToExport, m_assetsToExport.Length);
            }
            
            newSettings.m_exportFileName = m_exportFileName;
            newSettings.m_exportOptions = m_exportOptions;
            newSettings.m_folderPath = m_folderPath;
            
            return newSettings;
        }
    }
}
