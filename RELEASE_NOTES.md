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
  `dc973a4506e4cf45e853050a40b0a52e4659664ea2966f44b6b0d0a5689ee488`
