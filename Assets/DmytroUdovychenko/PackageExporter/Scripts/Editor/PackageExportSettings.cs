// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using UnityEditor;
using UnityEngine;

namespace DmytroUdovychenko.PackageExporterTool
{
    /// <summary>
    /// ScriptableObject that stores configuration for exporting Unity packages.
    /// Each instance represents a reusable export preset.
    /// </summary>
    public class PackageExportSettings : ScriptableObject
    {
        [SerializeField] private Object[] m_assetsToExport = new Object[0];
        [SerializeField] private string m_exportFileName = "package";
        [SerializeField] private ExportPackageOptions m_exportOptions = ExportPackageOptions.Recurse;

        [HideInInspector] [SerializeField] private string m_folderPath = "Assets";

        /// <summary>
        /// Gets the array of Unity Objects to include in the exported package.
        /// </summary>
        public Object[] AssetsToExport => m_assetsToExport;

        /// <summary>
        /// Gets the Unity export package options (e.g., Recurse, IncludeDependencies).
        /// </summary>
        public ExportPackageOptions ExportOptions => m_exportOptions;

        /// <summary>
        /// Gets the full export path including folder, filename, and .unitypackage extension.
        /// </summary>
        public string FullPath => m_folderPath + "/" + m_exportFileName + ".unitypackage";
        
        /// <summary>
        /// Sets the folder path where the package will be exported.
        /// </summary>
        /// <param name="newFolderPath">The destination folder path.</param>
        public void SetFolderPath(string newFolderPath)
        {
            m_folderPath = newFolderPath;
        }

        /// <summary>
        /// Sets the export file name (without extension).
        /// </summary>
        /// <param name="newExportFileName">The package file name.</param>
        public void SetExportFileName(string newExportFileName)
        {
            m_exportFileName = newExportFileName;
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
            newSettings.m_assetsToExport = new Object[this.m_assetsToExport.Length];
            System.Array.Copy(m_assetsToExport, newSettings.m_assetsToExport, this.m_assetsToExport.Length);
            
            newSettings.m_exportFileName = m_exportFileName;
            newSettings.m_exportOptions = m_exportOptions;
            newSettings.m_folderPath = m_folderPath;
            
            return newSettings;
        }
    }
}