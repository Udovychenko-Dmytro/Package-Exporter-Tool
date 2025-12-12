# Package Exporter for Unity

<p align="center">
  <strong>Streamline Your Unity Package Export Workflow</strong><br>
  Configuration-based package management for Unity developers
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity" alt="Unity Version" />
  <img src="https://img.shields.io/badge/License-MIT-green" alt="License" />
  <img src="https://img.shields.io/badge/Platform-Editor%20Only-blue" alt="Platform" />
</p>

---

## Why Package Exporter?

Tired of manually selecting assets every time you export a Unity package? **Package Exporter** transforms the tedious package export process into a simple one-click operation. Save your export configurations as reusable presets and never lose time re-selecting assets again.

**Perfect for:**
- 🔌 **Plugin Developers** - Export updates quickly with consistent configuration
- 🎨 **Asset Creators** - Streamline Asset Store submissions with preset workflows
- 👥 **Development Teams** - Share export configurations across the team via version control
- ⚡ **Power Users** - Manage multiple export presets for different package variants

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
- See all your export configurations at a glance
- One-click export directly from the list
- Quick access to Edit, Export, Duplicate, and Delete actions

**Edit Mode:**
- Detailed configuration editor with preview capabilities
- Drag-and-drop asset management with duplicate detection
- Real-time package size calculation

### 🚀 Export Features

- **One-Click Export** - Export packages instantly from any configuration
- **Preview Before Export** - Review included assets, individual sizes, and total package size
- **Drag-and-Drop Support** - Add assets naturally with automatic duplicate prevention
- **Full Export Control** - Configure all Unity ExportPackageOptions (Recurse, IncludeDependencies, etc.)
- **Custom File Naming** - Set unique names and paths for each export configuration

---

## 📸 Screenshots

The plugin features an intuitive interface with two modes:
Assets/DmytroUdovychenko/PackageExporter/Documentation

- **Screenshot_1.png** - List view showing all export configurations
- **Screenshot_2.png** - Edit mode with asset management and preview
- **Screenshot_3.png** - Export preview with detailed package information

---

## 🔧 Requirements

| Requirement | Version |
|-------------|---------|
| **Unity** | 2021.3 or newer (tested on 2021.3 LTS) |
| **Platform** | Editor-only (Windows, macOS, Linux) |
| **Dependencies** | None - uses Unity's built-in APIs |

---

## 📦 Installation

### Unity Asset Store
1. Import the package from the Unity Asset Store
2. The plugin will be available under `Tools > DmytroUdovychenko > Package Exporter`

### Manual Installation
1. Download the latest release
2. Copy `Assets/DmytroUdovychenko/PackageExporter` to your Unity project
3. Unity will automatically compile the assembly definitions

---

## 🚀 Quick Start Guide

### 1. Open the Plugin
Navigate to: **`Tools > DmytroUdovychenko > Package Exporter`**

### 2. Create Your First Export Configuration
1. Click **`Create New Configuration`** in the list view
2. Click **`Open`** to enter edit mode
3. Set your package name in the **`Config Name`** field

### 3. Add Assets to Export
Choose one of these methods:
- **Drag-and-drop** assets or folders into the designated drop zone
- Use the **`Assets To Export`** list field to manually add assets
- The plugin automatically prevents duplicates

### 4. Configure Export Settings
- Click **`Choose Package Export Path`** to select the destination folder
- Set a custom **`Export File Name`** (or use the default config name)
- Configure **`Export Options`**:
  - ✅ **Recurse** - Include subdirectories in folders
  - ✅ **IncludeDependencies** - Automatically include asset dependencies
  - ✅ **IncludeLibraryAssets** - Include assets from Library folder
  - ✅ **Interactive** - Show Unity's export dialog (for advanced control)

### 5. Preview and Export
**Option 1 - Quick Export:**
- Return to list view
- Click **`Export`** button next to your configuration

**Option 2 - Preview First:**
1. In edit mode, click **`Preview Export Details`**
2. Review the complete asset list with individual and total sizes
3. Click **`Export Package`** to proceed

### 6. Managing Configurations
- **Open** - Edit configuration in detail mode
- **Export** - Immediately export without opening
- **Duplicate** - Create a copy with `_duplicate` suffix (perfect for variants)
- **Delete** - Remove configuration (with confirmation dialog)

---

## 📂 Project Structure

```
Assets/DmytroUdovychenko/PackageExporter/
├── Scripts/
│   └── Editor/
│       ├── PackageExporterConfig.cs          # Global configuration constants
│       ├── PackageExportSettings.cs          # ScriptableObject preset class
│       ├── PackageExporterWindow.cs          # Main editor window (dual-mode)
│       ├── PackageExporter.cs                # Export orchestration logic
│       ├── PackageExportSettingsEditor.cs    # Custom inspector for settings
│       └── PackageExportPreviewWindow.cs     # Preview window for export details
└── Configs/                                  # Default location for export presets
```

---

## ⚙️ Advanced Configuration

### Export Package Options Explained

Each preset supports Unity's standard `ExportPackageOptions`:

| Option | Description |
|--------|-------------|
| **Recurse** | Include all subdirectories when exporting folders |
| **IncludeDependencies** | Automatically include dependencies of selected assets |
| **IncludeLibraryAssets** | Include assets from the Library folder (rarely needed) |
| **Interactive** | Show Unity's export dialog for fine-tuned control |
| **Default** | Unity's default export behavior |

### Customizing the Interface

You can modify visual settings in `PackageExporterConfig.cs`:

- **Button Colors** - Customize Open, Export, Duplicate, Delete, and Preview button colors
- **Drag-Drop Zone Colors** - Modify Normal, Hover, and Success state colors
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

## 🔍 Troubleshooting

### Configuration Not Appearing in List
- **Check Location** - Configurations must be in `Assets/DmytroUdovychenko/PackageExporter/Configs/`
- **Refresh Window** - Click the window or close and reopen to refresh
- **Reimport Asset** - Right-click the configuration and select "Reimport"

### Export Path Issues
- **Folder Creation** - The plugin automatically creates missing folders
- **Invalid Characters** - Avoid special characters in file names
- **Long Paths** - Windows has a 260-character path limit

---

## 🏗️ Technical Architecture

### Configuration-Based Pattern
The plugin uses a **ScriptableObject-based architecture** for persistent configuration:

- **PackageExportSettings** (ScriptableObject) - Stores export configuration as project assets
- **PackageExporterWindow** (EditorWindow) - Provides dual-mode UI (list + edit modes)
- **PackageExporter** (Static Utility) - Orchestrates exports using Unity's `AssetDatabase.ExportPackage()`

---

## 📄 License

**MIT License** © 2024 Dmytro Udovychenko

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
