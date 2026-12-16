# Package Exporter for Unity

<p align="center">
  <strong>Streamline Your Unity Package Export Workflow</strong><br>
  Configuration-based package management for Unity developers
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-2022.3%2B-black?logo=unity" alt="Unity Version" />
  <img src="https://img.shields.io/badge/Version-1.2.0-blue" alt="Version 1.2.0" />
  <img src="https://img.shields.io/badge/License-MIT-green" alt="License" />
  <img src="https://img.shields.io/badge/Platform-Editor%20Only-blue" alt="Platform" />
</p>

<p align="center">
  <a href="https://github.com/Udovychenko-Dmytro/Package-Exporter-Tool/releases/download/v1.1.0/PackageExporter-1.1.0.unitypackage">
    <img src="https://img.shields.io/badge/Download-Package%20Exporter%201.1.0-2ea44f?style=for-the-badge&logo=unity" alt="Download Package Exporter 1.1.0" />
  </a>
</p>

---

[Illustrated PDF guide](Assets/DmytroUdovychenko/PackageExporter/Documentation/Package%20Exporter.pdf) · [Quick start](#quick-start) · [Command-line export](#command-line-export-ci) · [Troubleshooting](#troubleshooting)

## What's new since 1.1.0

This guide covers 1.2.0. The published 1.1.0 package does not include these changes.

| If you want to... | Use this feature |
|---|---|
| Check the contents before export | Open **Preview Export Details**. Each asset or dependency takes one row. Hover to see its full path or click to locate it in the Project window. |
| Export only two presets in CI | Pass `-exportConfigs "Core,Level Tools"`. The exporter checks every requested name before writing any packages. |
| Keep the archive you sent to a tester | Enable **Protect Existing Package** on that preset. A repeat export fails if the file already exists. |
| Recover an asset that disappeared | Open the row with the warning icon. Adding other assets now preserves missing references and their positions. |
| Export immediately after typing a new file name | Click **Export Package** without pressing Enter. The exporter uses the current name, including internal spaces. |
| Share a preset across machines | Use a folder inside the project. A foreign drive path or a saved folder with surrounding whitespace is rejected before export. |

> **Before changing your CI command**, update Package Exporter in the project. Version 1.1.0 ignores `-exportConfigs` and can export every preset.

---

## ✨ Key Features

### 📋 Configuration-Based Workflow
Stop manually selecting assets for every export. Create reusable export presets stored as ScriptableObject assets that persist in your project.

- **Save Once, Export Forever** - Configure your package contents once, export unlimited times
- **Version Control Ready** - Commit presets alongside your code for team collaboration
- **Multiple Presets** - Manage different export configurations for various use cases
- **Asset Protection** - Configurations are regular Unity assets, easy to back up and organize

### 🎯 Intuitive Dual-Mode Interface

**List View Mode:**
- See presets stored under the plugin’s `Configs/` folder
- One-click export directly from the list
- Open, export, duplicate or delete a preset from its row

**Edit Mode:**
- Detailed configuration editor with preview capabilities
- Drag-and-drop asset management with duplicate detection
- Estimated source size in the preview

### 🚀 Export Features

- **One-Click Export** - Export packages instantly from any configuration
- **Export All** - Export every configuration in a validated batch
- **CI-Friendly** - Headless batch export via the Unity command line
- **Preview Before Export** - Review selected assets, dependencies and estimated source size
- **Drag-and-Drop Support** - Add assets naturally with automatic duplicate prevention
- **Full Export Control** - Configure all Unity ExportPackageOptions (Recurse, IncludeDependencies, etc.)
- **Custom File Naming** - Set unique names and paths for each export configuration
- **Portable Paths** - Project-local destinations are stored relative to the project root
- **Safe Output** - Batch exports skip conflicting destinations. Non-interactive exports check the temporary package before replacing a file

---

## 📸 Screenshots

The example uses three presets. **Core** and **Level Tools** are ready. The warning on **Samples** marks an empty asset list. Hover over the preset name for details. Click the name to locate its asset or **Open** to edit it.

![List view with Export All](Assets/DmytroUdovychenko/PackageExporter/Documentation/Screenshot_1.png)

![Level Tools preset with Protect Existing Package enabled](Assets/DmytroUdovychenko/PackageExporter/Documentation/Screenshot_2.png)

The three entries in **Level Tools** represent four files. **Presets** contains two JSON files. **Starter.json** and **Guide.txt** are selected individually. With **Recurse** enabled, the estimated source size is 153 bytes.

![Compact preview with three entries, their locations and source sizes](Assets/DmytroUdovychenko/PackageExporter/Documentation/Screenshot_3.png)

---

## 🔧 Requirements

| Requirement | Version |
|-------------|---------|
| **Unity** | 2022.3 LTS or newer. Tested on macOS with 2022.3.62f3, 6000.0.58f2 and 6000.3.25f1 |
| **Platform** | Editor-only (Windows, macOS, Linux) |
| **Dependencies** | No extra Unity packages. Protected exports on macOS and Linux require hard links |

---

## Installation

Import the `.unitypackage` into your Unity project, or copy `Assets/DmytroUdovychenko/PackageExporter` with its `.meta` files from the source tree. When updating an existing installation, keep your custom presets and their `.meta` files. Wait for Unity to finish compiling.

## Quick start

1. Open **Tools > DmytroUdovychenko > Package Exporter**.
2. Click **Create New Configuration**, then **Open** on the new row. Enter `Level Tools` in **Config Name** and press Enter. This renames the preset asset.
3. Drag files or folders from the Project window into **Drag & Drop Assets Here**. Only items under `Assets/` can be selected directly. Enable **Recurse** to include folder contents.
4. Set **Export File Name** to `LevelKit-Tools`. Check **Export Path**. By default the result is `Exports/LevelKit-Tools.unitypackage` under the project root. Use **Choose Folder…** to change folders.
5. To keep an existing archive, enable **Protect Existing Package** and turn off **Interactive**.
6. Click **Preview Export Details**. Click a row to locate the asset in the Project window. Hover for the full path, even when **Location** is hidden in a narrow window. Click **Refresh** after changing the selection. Click **Export Package** when ready.

For another export, click **Back** and use **Export** on the row. **Export All** processes every listed preset. An invalid row can cause a batch failure even when other packages export successfully. **Duplicate** copies the asset list, options, destination folder and protection setting, then gives the copy a new output name. **Delete** asks for confirmation before removing the preset.

### Keep an existing archive

Protection is off by default for new presets and for presets saved by older versions. A non-interactive export writes a temporary package and checks that it is non-empty before replacing the old file.

- With protection enabled, an existing destination causes an error. To keep both files, choose a different name or folder and retry.
- If two protected runs try to create the same file, only the first can succeed. On macOS and Linux, choose a destination that supports hard links. Otherwise the protected export fails without replacing the file.
- For a single protected export, disable **Interactive**. **Export All** and command-line runs disable it automatically for that run.

---

## 📂 Project Structure

```
Assets/DmytroUdovychenko/PackageExporter/
├── LICENSE.md
├── Documentation/                            # PDF guide, README and screenshots
├── Scripts/
│   └── Editor/
│       ├── DmytroUdovychenko.PackageExporter.Editor.asmdef
│       ├── PackageExporterConfig.cs          # Global configuration constants
│       ├── PackageExportSettings.cs          # ScriptableObject preset class
│       ├── PackageExporterWindow.cs          # Main editor window (dual-mode)
│       ├── PackageExporter.cs                # Export orchestration logic
│       ├── PackageExportSettingsEditor.cs    # Custom inspector for settings
│       └── PackageExportPreviewWindow.cs     # Preview window for export details
└── Configs/                                  # Default location for export presets
```

Repository-only EditMode tests live under `Assets/Tests/PackageExporter/Editor` and are intentionally excluded from the Asset Store package.

---

## ⚙️ Advanced Configuration

### Export Package Options Explained

Each preset supports Unity's standard `ExportPackageOptions`:

| Option | Description |
|--------|-------------|
| **Recurse** | Include all subdirectories when exporting folders |
| **IncludeDependencies** | Automatically include dependencies of selected assets |
| **IncludeLibraryAssets** | Include assets from the Library folder (rarely needed) |
| **Interactive** | Show Unity's asynchronous export dialog for a single export; automatically removed from Export All and CI |
| **Default** | Unity's default export behavior |

The preview sums unique source files under `Assets` and labels the result as an estimate. Unity may also embed generated Library data or package dependencies that cannot be measured reliably before export.

### Command-Line Export (CI)

**Upgrade first.** Version 1.1.0 ignores `-exportConfigs`. Save your presets and run the following examples with the updated exporter. Replace `Unity` with the path to your Editor executable.

Without a filter, the CLI searches the entire project, including presets outside the window's `Configs/` folder.

```bash
Unity -batchmode -projectPath "/path/to/My Project" \
  -executeMethod DmytroUdovychenko.PackageExporterTool.PackageExporter.ExportAllFromCommandLine
```

To export only **Core** and **Level Tools**, pass their **Config Name** values without the `.asset` extension. In the example, `Level Tools` writes `LevelKit-Tools.unitypackage`. The empty **Samples** preset is left out.

```bash
Unity -batchmode -projectPath "/path/to/My Project" \
  -executeMethod DmytroUdovychenko.PackageExporterTool.PackageExporter.ExportAllFromCommandLine \
  -exportConfigs "Core,Level Tools"
```

- Pass `-exportConfigs` once. Quote the comma-separated list, match case and avoid commas in preset names.
- Empty, repeated, unknown or ambiguous names stop the entire run before writing. If two presets share a name, rename one even if only one is visible in the window.
- Selected presets run in asset path order. When two or more target the same file, all presets in that conflict are skipped. Other independent exports continue, even if an individual preset fails.

The Unity Editor exits with **0** when every selected preset produces a fresh, non-empty package. It exits with **1** if there are no presets, the selection is invalid or any export fails. Check the Unity log before retrying a protected batch. Some archives may already have been created.

### Customizing the Interface

You can modify visual settings in `PackageExporterConfig.cs`:

- **Button Colors** - Customize Open, Export, Duplicate, Delete, and Preview button colors
- **Drag-Drop Zone Colors** - Modify normal and hover colors
- **Button Sizes** - Adjust button dimensions to fit your workflow
- **Paths** - Change default configuration save location

---

## 💡 Best Practices

### Version Control
✅ **DO:** Commit export configurations to Git for team consistency
✅ **DO:** Use descriptive names like `MyPlugin_v1.0` or `CoreAssets_Production`
✅ **DO:** Keep configurations in the default `Configs/` folder for easy discovery

### Asset Management
✅ **DO:** Use the Preview feature before exporting critical packages
✅ **DO:** Enable `Recurse` option when exporting folders
✅ **DO:** Test exports in a clean project to verify dependencies

### Organization
✅ **DO:** Create separate configurations for different package variants
✅ **DO:** Use the Duplicate feature to create similar configurations quickly
✅ **DO:** Keep backup copies of important configurations outside the project

---

## Troubleshooting

| Symptom | What to check |
|---|---|
| Warning beside a preset | Hover over the row for the reason. For **Check setup**, verify the output path and options. For **Empty** or **Missing**, open **Assets To Export**. Add assets if the list is empty. Restore a missing file and its original `.meta` file or assign a replacement. **Remove Missing References** removes all missing and empty entries. |
| Preset missing from the window | Store it under `Assets/DmytroUdovychenko/PackageExporter/Configs/`. The list refreshes when project assets change. Click **Back** if you are editing a preset. |
| Unexpected file name | **Config Name** identifies the preset. Check **Export File Name** and **Export Path** separately. The exporter adds `.unitypackage`. |
| Invalid file name | Avoid path separators, leading or trailing spaces, trailing periods and reserved device names such as `CON` and `NUL`. |
| Folder rejected after moving a project | Choose a folder again on this machine. A Windows drive path on macOS or Linux, a drive-relative path such as `D:Builds`, or a saved path with surrounding spaces can stop the export. |
| Existing package is protected | Use a new output name or folder. Turn protection off only if you intend to replace the old file. |

---

## 🏗️ Technical Architecture

### Configuration-Based Pattern
The plugin uses a **ScriptableObject-based architecture** for persistent configuration:

- **PackageExportSettings** (ScriptableObject) - Stores export configuration as project assets
- **PackageExporterWindow** (EditorWindow) - Provides dual-mode UI (list + edit modes)
- **PackageExporter** (Static Utility) - Orchestrates exports using Unity's `AssetDatabase.ExportPackage()`

---

## 📄 License

**MIT License** © 2024 Dmytro Udovychenko. See [`LICENSE.md`](Assets/DmytroUdovychenko/PackageExporter/LICENSE.md).

This plugin is provided "as-is" without warranty. You are free to use, modify, and distribute it in your projects, including commercial projects.

---

## 👤 Author

**Dmytro Udovychenko**

- LinkedIn: [dmytro-udovychenko](https://www.linkedin.com/in/dmytro-udovychenko/)
- Unity Asset Store: [Publisher Profile](https://assetstore.unity.com/publishers/94856)

---

## 🙏 Support & Feedback

If you find this plugin useful, please:
- ⭐ **Rate it** on the Unity Asset Store
- 📧 **Report issues** via the Asset Store support system
- 💬 **Share feedback** to help improve future versions

Your feedback drives development and helps other developers discover this tool!

---

## 📝 Changelog

### Version 1.2.0
- Select presets with `-exportConfigs` and protect existing packages.
- Inspect unique files in a compact preview and spot preset problems before export.

### Version 1.1.0 (2026-07-24)
- Added Export All and headless CI export with meaningful exit codes
- Added output collision detection and atomic replacement of completed packages
- Added portable project-relative export paths and a safe `Exports` default
- Added dependency-aware preview with unique size calculation
- Added file-name and missing-asset validation
- Added Editor/test assembly definitions and automated EditMode coverage
- Added a compatibility alias for the original `PackageExportWindow` API

> Integration note: scripts in a custom assembly definition that call Package Exporter APIs must reference `DmytroUdovychenko.PackageExporter.Editor`.

### Version 1.0.0 (Initial Release)
- Configuration-based export preset system
- Dual-mode interface (List View + Edit Mode)
- Drag-and-drop asset management
- Export preview with size calculation
- One-click export from list view
- Configuration duplication and deletion
- Automatic folder creation
- Full ExportPackageOptions support
- File handle management for stability
- Comprehensive error logging

---

<p align="center">
  <strong>Streamline your Unity package exports today!</strong><br>
  Made with ❤️ for the Unity development community
</p>
