// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using UnityEngine;

namespace DmytroUdovychenko.PackageExporterTool
{
    /// <summary>
    /// Configuration constants for the Package Exporter plugin.
    /// </summary>
    public static class PackageExporterConfig
    {
        /// <summary>
        /// The main plugin folder path in the Unity project.
        /// </summary>
        public const string PluginFolderPath = "Assets/DmytroUdovychenko/PackageExporter";

        /// <summary>
        /// The folder path where export configurations are stored.
        /// </summary>
        public const string ConfigFolderPath = PluginFolderPath + "/Configs";
        
        /// <summary>
        /// The path where you can see the button in the editor.
        /// </summary>
        public const string ButtonPath = "Tools/DmytroUdovychenko/Package Exporter";

        // Button colors and size
        public static readonly int   MenuButtonSize = 80;
        public static readonly Color OpenButtonColor = new Color(0.7f, 0.8f, 1.0f);
        public static readonly Color ExportButtonColor = new Color(0.7f, 1.00f, 0.7f);
        public static readonly Color DuplicateButtonColor = new Color(1.0f, 0.9f, 0.6f);
        public static readonly Color DeleteButtonColor = new Color(1.0f, 0.7f, 0.7f);
        public static readonly Color PreviewButtonColor = new Color(0.95f, 0.85f, 1.0f);

        // Drag and drop zone colors
        public static readonly Color DragDropNormalColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        public static readonly Color DragDropNormalBackgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.15f);
        public static readonly Color DragDropHoverColor = new Color(0.4f, 0.8f, 0.4f, 1f);
        public static readonly Color DragDropHoverBackgroundColor = new Color(0.3f, 0.7f, 0.3f, 0.2f);
        public static readonly Color DragDropSuccessColor = new Color(0.3f, 0.9f, 0.3f, 1f);
        public static readonly Color DragDropSuccessBackgroundColor = new Color(0.2f, 0.8f, 0.2f, 0.3f);
    }
}