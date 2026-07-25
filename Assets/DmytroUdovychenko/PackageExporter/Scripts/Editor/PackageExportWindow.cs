// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using System;
using UnityEngine.Scripting.APIUpdating;

namespace DmytroUdovychenko.PackageExporterTool
{
    /// <summary>
    /// Compatibility alias for integrations that used the original window class name.
    /// </summary>
    [Obsolete("PackageExportWindow has been renamed. Use PackageExporterWindow instead.")]
    [MovedFrom(
        true,
        sourceNamespace: "DmytroUdovychenko.PackageExporterTool",
        sourceAssembly: "Assembly-CSharp-Editor",
        sourceClassName: "PackageExportWindow")]
    public class PackageExportWindow : PackageExporterWindow
    {
    }
}
