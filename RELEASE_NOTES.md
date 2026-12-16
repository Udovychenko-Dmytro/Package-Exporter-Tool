# Package Exporter 1.2.0 - Release candidate

## Changes since 1.1.0

- Review selected assets and dependencies in compact rows with small icons. Hover for full paths and click to locate a file. The preview counts unique source files separately from selected entries.
- See selection counts or warnings next to preset names. Single export is disabled for empty lists, missing references, invalid paths and incompatible protection settings. **Export All** retains its batch behavior.
- Use **Choose Folder…** beside the output path. Narrow windows wrap preset actions and move the path to a separate line.

- Select presets by name with `-exportConfigs "Core,Level Tools"`. A bad selection fails before any package is written.
- Enable **Protect Existing Package** per preset to keep an existing archive. Duplicates inherit the setting.
- Identify empty presets and missing assets from the list. Dragging in more assets preserves unresolved references and their order.
- Export with the current file name even when clicking **Export Package** immediately after typing.
- Reject incompatible drive paths and saved folders with surrounding whitespace. Refresh the list on project changes and release the inspector on **Back** or when the edited preset disappears.

## Upgrade notes

Update the exporter before using the new command-line filter. Version 1.1.0 ignores the flag and may export all presets. Without a filter, the updated CLI keeps its previous behavior.

Existing presets keep protection off. For a protected single export, disable **Interactive**. Batch exports do this automatically. Protected exports on macOS and Linux require a destination that supports hard links.

---

# Package Exporter 1.1.0

Release date: July 24, 2026

Built and validated with Unity 2022.3.62f3.

## Highlights

- Added Export All for deterministic multi-preset batch exports.
- Added a headless command-line entry point with meaningful process exit codes.
- Added output collision detection and atomic replacement of completed packages.
- Added portable project-relative output paths and a safe project-root `Exports` default.
- Added dependency-aware preview with unique source-size calculation.
- Added cross-platform file-name validation and missing-asset checks.
- Added Editor assembly isolation and automated EditMode coverage.
- Preserved compatibility with the original `PackageExportWindow` type.

## Upgrade notes

Package Exporter production code now belongs to the
`DmytroUdovychenko.PackageExporter.Editor` assembly. Scripts in a custom
assembly definition that call Package Exporter APIs must add a reference to
that assembly.

The minimum supported Unity version for this Asset Store release is Unity
2022.3.

## Verification

- EditMode tests: 29 passed, 0 failed.
- Clean Unity 2022.3 import without Unity Test Framework: passed.
- Asset Store Validator (`Tools/Utilities`): 33 passed, 1 warning, 0 failed.
- The single warning reports that an Editor-only utility has no demo scene.
- Final archive: `PackageExporter-1.1.0.unitypackage`
- SHA-256:
  `b187f2a99f90ace55029ea78bc3da60afe1c69b582586df328c7f4339c7d6756`
