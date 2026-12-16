// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace DmytroUdovychenko.PackageExporterTool.Tests
{
    [TestFixture]
    public class PackageExportSettingsTests
    {
        private PackageExportSettings m_settings;

        [SetUp]
        public void SetUp()
        {
            m_settings = ScriptableObject.CreateInstance<PackageExportSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            if (m_settings != null)
            {
                Object.DestroyImmediate(m_settings);
            }
        }

        [Test]
        public void Defaults_ExportOutsideAssets()
        {
            Assert.AreEqual("Exports", m_settings.FolderPath);
            Assert.AreEqual("package", m_settings.ExportFileName);
            Assert.AreEqual("Exports/package.unitypackage", m_settings.FullPath);
        }

        [Test]
        public void SetFolderPath_ProjectRoot_StoresDot()
        {
            m_settings.SetFolderPath(PackageExportSettings.GetProjectRootPath() + "/");

            Assert.AreEqual(".", m_settings.FolderPath);
        }

        [Test]
        public void SetFolderPath_ProjectChild_StoresNormalizedRelativePath()
        {
            string projectRoot = PackageExportSettings.GetProjectRootPath();
            string inputPath = projectRoot + "/Assets/../Exports/Nightly/";

            m_settings.SetFolderPath(inputPath);

            Assert.AreEqual("Exports/Nightly", m_settings.FolderPath);
        }

        [Test]
        public void SetFolderPath_Backslashes_StoresNormalizedRelativePath()
        {
            string inputPath =
                PackageExportSettings.GetProjectRootPath().Replace('/', '\\') + "\\Exports\\Windows\\";

            m_settings.SetFolderPath(inputPath);

            Assert.AreEqual("Exports/Windows", m_settings.FolderPath);
        }

        [Test]
        public void SetFolderPath_ExternalFolder_RemainsAbsolute()
        {
            string externalPath = Path.Combine(Path.GetTempPath(), "PackageExporterExternal");

            m_settings.SetFolderPath(externalPath);

            Assert.AreEqual(
                Path.GetFullPath(externalPath).Replace('\\', '/').TrimEnd('/'),
                m_settings.FolderPath);
        }

        [Test]
        public void SetExportFileName_UnityPackageExtension_IsRemoved()
        {
            m_settings.SetExportFileName(" Release.unitypackage ");

            Assert.AreEqual("Release", m_settings.ExportFileName);
            Assert.AreEqual("Exports/Release.unitypackage", m_settings.FullPath);
        }

        [Test]
        public void InspectorFileName_PreservesSpaceWhileTypingAndStripsPackageExtension()
        {
            using (SerializedObject serialized = new SerializedObject(m_settings))
            {
                SerializedProperty name = serialized.FindProperty("m_exportFileName");
                name.stringValue = "Level ";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual("Level ", m_settings.ExportFileName);
                Assert.IsFalse(m_settings.TryGetExportPath(out _, out _));

                name.stringValue += "Tools.unitypackage";
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            Assert.AreEqual("Level Tools", m_settings.ExportFileName);
            Assert.AreEqual("Exports/Level Tools.unitypackage", m_settings.FullPath);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("../Release")]
        [TestCase("Release/Debug")]
        [TestCase("Release:Debug")]
        [TestCase("Release.")]
        [TestCase("CON")]
        [TestCase("lpt1.log")]
        [TestCase("CON.foo.bar")]
        public void TryGetExportPath_InvalidFileName_ReturnsError(string fileName)
        {
            m_settings.SetExportFileName(fileName);

            bool isValid = m_settings.TryGetExportPath(
                out string unusedPath,
                out string validationError);

            Assert.IsFalse(isValid);
            Assert.IsNotEmpty(validationError);
        }

        [Test]
        public void TryGetExportPath_ForeignAbsoluteFolder_DoesNotRedirectOutput()
        {
            string foreignPath = Application.platform == RuntimePlatform.WindowsEditor
                ? "/Users/Example/Unity Exports"
                : @"C:\Unity Exports\Release";
            m_settings.SetFolderPath(foreignPath);

            Assert.IsFalse(m_settings.TryGetExportPath(out string output, out string error), output);
            Assert.IsNotEmpty(error);
            Assert.AreEqual(foreignPath.Replace('\\', '/'), m_settings.FolderPath);
        }

        [Test]
        public void TryGetExportPath_WindowsDriveRelativeFolder_IsInvalid()
        {
            m_settings.SetFolderPath("D:Relative/Packages");

            Assert.IsFalse(m_settings.TryGetExportPath(out string output, out string error), output);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryGetExportPath_ValidSettings_ReturnsAbsolutePath()
        {
            m_settings.SetFolderPath("Exports");
            m_settings.SetExportFileName("Release");

            bool isValid = m_settings.TryGetExportPath(
                out string absolutePath,
                out string validationError);

            Assert.IsTrue(isValid, validationError);
            Assert.AreEqual(
                Path.GetFullPath(Path.Combine(
                    PackageExportSettings.GetProjectRootPath(),
                    "Exports",
                    "Release.unitypackage")),
                absolutePath);
        }

        [Test]
        public void TryGetExportPath_LegacySerializedFolder_IsValidatedWithoutRewriting()
        {
            string foreignFolder = Application.platform == RuntimePlatform.WindowsEditor
                ? "/Users/Example/Unity Exports"
                : "C:/Unity Exports";
            using (SerializedObject serialized = new SerializedObject(m_settings))
            {
                serialized.FindProperty("m_folderPath").stringValue = foreignFolder;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            Assert.IsFalse(m_settings.TryGetExportPath(out string output, out string error), output);
            Assert.IsNotEmpty(error);
            Assert.AreEqual(foreignFolder, m_settings.FolderPath);
        }

        [Test]
        public void TryGetExportPath_PaddedForeignFolder_IsRejectedWithoutRewriting()
        {
            string folder = Application.platform == RuntimePlatform.WindowsEditor
                ? " /Users/Example/Unity Exports"
                : " C:/Unity Exports";
            using (SerializedObject serialized = new SerializedObject(m_settings))
            {
                serialized.FindProperty("m_folderPath").stringValue = folder;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            Assert.IsFalse(m_settings.TryGetExportPath(out string output, out string error), output);
            Assert.IsNotEmpty(error);
            Assert.AreEqual(folder, m_settings.FolderPath);
        }

        [Test]
        public void HasMissingAssets_ReportsEmptyOrMissingReferences()
        {
            Assert.IsTrue(m_settings.HasMissingAssets);
            SetAssets(m_settings, m_settings);
            Assert.IsFalse(m_settings.HasMissingAssets);
            SetAssets(m_settings, null, m_settings);
            Assert.IsTrue(m_settings.HasMissingAssets);
        }

        [TestCase(300, false)]
        [TestCase(330, false)]
        [TestCase(420, true)]
        [TestCase(560, true)]
        [TestCase(1200, true)]
        public void PreviewRow_KeepsIconAndColumnsOnOneLine(int width, bool hasLocation)
        {
            var row = new Rect(12, 37, width, PackageExportPreviewWindow.RowHeight);
            var layout = new PackageExportPreviewWindow.AssetRowLayout(row);

            Assert.LessOrEqual(row.height, 24);
            Assert.AreEqual(new Vector2(16, 16), layout.Icon.size);
            Assert.GreaterOrEqual(layout.Icon.yMin, row.yMin);
            Assert.LessOrEqual(layout.Icon.yMax, row.yMax);
            Assert.Less(layout.Icon.xMax, layout.Name.xMin);
            Assert.Greater(layout.Name.width, 100);
            Assert.LessOrEqual(layout.Name.xMax, layout.Location.xMin);
            Assert.AreEqual(hasLocation, layout.Location.width > 0);
            Assert.LessOrEqual(layout.Location.xMax, layout.Size.xMin);
            Assert.LessOrEqual(layout.Size.xMax, row.xMax);
            foreach (Rect column in new[] { layout.Icon, layout.Name, layout.Location, layout.Size })
                Assert.AreEqual(row.center.y, column.center.y);
        }

        [Test]
        public void ExportButton_ExplainsEmptyMissingAndInvalidDestination()
        {
            Assert.IsNotEmpty(PackageExportGUI.GetExportIssue(m_settings));
            SetAssets(m_settings, m_settings, null);
            Assert.IsNotEmpty(PackageExportGUI.GetExportIssue(m_settings));
            SetAssets(m_settings, m_settings);
            Assert.IsNull(PackageExportGUI.GetExportIssue(m_settings));
            m_settings.SetExportFileName("bad/name");
            Assert.IsNotEmpty(PackageExportGUI.GetExportIssue(m_settings));
            m_settings.SetExportFileName("valid");
            Assert.IsNull(PackageExportGUI.GetExportIssue(m_settings));
        }

        [Test]
        public void ExportButton_ProtectionRequiresNonInteractiveSingleExport()
        {
            SetAssets(m_settings, m_settings);
            SetExportOptions(m_settings, ExportPackageOptions.Interactive);
            Assert.IsNull(PackageExportGUI.GetExportIssue(m_settings));
            using (var data = new SerializedObject(m_settings))
            {
                data.FindProperty("m_protectExistingPackage").boolValue = true;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            Assert.IsNotEmpty(PackageExportGUI.GetExportIssue(m_settings));
            SetExportOptions(m_settings, ExportPackageOptions.Recurse);
            Assert.IsNull(PackageExportGUI.GetExportIssue(m_settings));
        }

        [Test]
        public void ProtectExistingPackage_IsOptInAndSurvivesDuplication()
        {
            Assert.IsFalse(m_settings.ProtectExistingPackage);
            using (SerializedObject serialized = new SerializedObject(m_settings))
            {
                serialized.FindProperty("m_protectExistingPackage").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            PackageExportSettings duplicate = m_settings.Duplicate();
            try
            {
                Assert.IsTrue(duplicate.ProtectExistingPackage);
            }
            finally
            {
                Object.DestroyImmediate(duplicate);
            }
        }

        [Test]
        public void Duplicate_CopiesAssetArrayWithoutSharingTheArray()
        {
            Texture2D asset = new Texture2D(1, 1);
            SetAssets(m_settings, asset);
            m_settings.SetFolderPath("Exports/Nightly");
            m_settings.SetExportFileName("Nightly");
            SetExportOptions(
                m_settings,
                ExportPackageOptions.Recurse |
                ExportPackageOptions.IncludeDependencies);
            PackageExportSettings duplicate = m_settings.Duplicate();

            try
            {
                Assert.AreNotSame(m_settings.AssetsToExport, duplicate.AssetsToExport);
                Assert.AreSame(asset, duplicate.AssetsToExport[0]);
                Assert.AreEqual("Exports/Nightly", duplicate.FolderPath);
                Assert.AreEqual("Nightly", duplicate.ExportFileName);
                Assert.AreEqual(
                    ExportPackageOptions.Recurse |
                    ExportPackageOptions.IncludeDependencies,
                    duplicate.ExportOptions);

                SetAssets(m_settings);

                Assert.AreEqual(0, m_settings.AssetsToExport.Length);
                Assert.AreSame(asset, duplicate.AssetsToExport[0]);
            }
            finally
            {
                Object.DestroyImmediate(duplicate);
                Object.DestroyImmediate(asset);
            }
        }

        private static void SetAssets(PackageExportSettings settings, params Object[] assets)
        {
            SerializedObject serializedSettings = new SerializedObject(settings);
            SerializedProperty assetsProperty =
                serializedSettings.FindProperty("m_assetsToExport");
            assetsProperty.arraySize = assets.Length;

            for (int i = 0; i < assets.Length; i++)
            {
                assetsProperty.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
            }

            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetExportOptions(
            PackageExportSettings settings,
            ExportPackageOptions options)
        {
            SerializedObject serializedSettings = new SerializedObject(settings);
            SerializedProperty optionsProperty =
                serializedSettings.FindProperty("m_exportOptions");
            optionsProperty.intValue = (int)options;
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    [TestFixture]
    public class PackageExporterTests
    {
        private string m_testAssetFolder;
        private string m_testAssetPath;
        private string m_outputFolder;
        private string m_outputPath;

        [SetUp]
        public void SetUp()
        {
            string testId = System.Guid.NewGuid().ToString("N");
            m_testAssetFolder = "Assets/PackageExporterTestsTemp_" + testId;
            m_testAssetPath = m_testAssetFolder + "/Asset.txt";
            m_outputFolder = Path.Combine(
                PackageExportSettings.GetProjectRootPath(),
                "Temp",
                "PackageExporterTests_" + testId);
            m_outputPath = Path.Combine(m_outputFolder, "Integration.unitypackage");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (AssetDatabase.IsValidFolder(m_testAssetFolder))
                {
                    AssetDatabase.DeleteAsset(m_testAssetFolder);
                }
            }
            finally
            {
                try
                {
                    if (Directory.Exists(m_outputFolder))
                    {
                        Directory.Delete(m_outputFolder, true);
                    }
                }
                finally
                {
                    AssetDatabase.Refresh();
                }
            }
        }

        [TestCase("-exportConfigs", "One, Two")]
        [TestCase("-exportConfigs", "One,")]
        [TestCase("-exportConfigs", "One,One")]
        [TestCase("-exportConfigs", "one")]
        [TestCase("-exportConfigs", "  ")]
        [TestCase("-exportConfigs", "-quit")]
        [TestCase("-exportConfigs")]
        [TestCase("-exportConfigs=")]
        [TestCase("-exportConfigs", "One", "-exportConfigs", "One")]
        [TestCase("-exportConfigs", "One,Same")]
        public void SelectConfigurations_BadSelectionFailsBeforeChangingList(params string[] args)
        {
            PackageExportSettings first = CreateSettings("One", null);
            PackageExportSettings second = CreateSettings("Same", null);
            PackageExportSettings third = CreateSettings("Same", null);
            try
            {
                List<PackageExportSettings> configs = new List<PackageExportSettings> { first, second, third };
                Assert.IsFalse(PackageExporter.TrySelectConfigurations(configs, args, out string error));
                Assert.IsNotEmpty(error);
                CollectionAssert.AreEqual(new[] { first, second, third }, configs);
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(third);
            }
        }

        [Test]
        public void SelectConfigurations_OnlyExportsSelectedPresetsInStableOrder()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings first = CreateSettings("First Config", asset, "One");
            PackageExportSettings second = CreateSettings("Second", asset, "Two");
            PackageExportSettings third = CreateSettings("Unselected", asset, "One");
            try
            {
                List<PackageExportSettings> configs = new List<PackageExportSettings> { first, second, third };
                Assert.IsTrue(PackageExporter.TrySelectConfigurations(
                    configs, new[] { "-batchmode", "-logFile", "build.log" }, out string error), error);
                Assert.AreEqual(3, configs.Count);
                Assert.IsTrue(PackageExporter.TrySelectConfigurations(
                    configs, new[] { "-exportConfigs", "Second, First Config" }, out error), error);
                CollectionAssert.AreEqual(new[] { first, second }, configs);
                Assert.AreEqual(0, PackageExporter.ExportAll(configs));
                AssertPackageContainsTestAsset(Path.Combine(m_outputFolder, "One.unitypackage"));
                AssertPackageContainsTestAsset(Path.Combine(m_outputFolder, "Two.unitypackage"));
                Assert.IsTrue(PackageExporter.TrySelectConfigurations(
                    configs, new[] { "--exportConfigs=Second" }, out error), error);
                CollectionAssert.AreEqual(new[] { second }, configs);
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(third);
            }
        }

        [Test]
        public void RemoveInteractiveOption_PreservesOtherFlags()
        {
            ExportPackageOptions options =
                ExportPackageOptions.Recurse |
                ExportPackageOptions.IncludeDependencies |
                ExportPackageOptions.Interactive;

            ExportPackageOptions result = PackageExporter.RemoveInteractiveOption(options);

            Assert.AreEqual(
                ExportPackageOptions.Recurse |
                ExportPackageOptions.IncludeDependencies,
                result);
        }

        [TestCase("Assets", true)]
        [TestCase("Assets/Folder/Asset.asset", true)]
        [TestCase("Packages/com.example/file.asset", false)]
        [TestCase("", false)]
        public void IsExportableAssetPath_OnlyAcceptsProjectAssets(
            string assetPath,
            bool expected)
        {
            Assert.AreEqual(
                expected,
                PackageExporter.IsExportableAssetPath(assetPath));
        }

        [Test]
        public void ExportAll_EmptyList_ReturnsFailure()
        {
            LogAssert.Expect(
                LogType.Error,
                "PackageExporter: There are no configurations to export.");

            int failedCount =
                PackageExporter.ExportAll(new List<PackageExportSettings>());

            Assert.AreEqual(1, failedCount);
        }

        [Test]
        public void ExportAll_CollidingOutputPaths_FailsBothWithoutWriting()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings first = CreateSettings("First", asset);
            PackageExportSettings second = CreateSettings("Second", asset);

            try
            {
                LogAssert.Expect(
                    LogType.Error,
                    new Regex(
                        "PackageExporter: Batch export skipped 2 configurations because they target the same file .*"));

                int failedCount = PackageExporter.ExportAll(
                    new List<PackageExportSettings> { first, second });

                Assert.AreEqual(2, failedCount);
                Assert.IsFalse(File.Exists(m_outputPath));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void ExportAll_ValidSettings_ExportsEveryConfiguration()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings first =
                CreateSettings("First", asset, "First");
            PackageExportSettings second =
                CreateSettings("Second", asset, "Second");

            try
            {
                int failedCount = PackageExporter.ExportAll(
                    new List<PackageExportSettings> { first, second });

                Assert.AreEqual(0, failedCount);
                Assert.IsTrue(
                    File.Exists(Path.Combine(m_outputFolder, "First.unitypackage")));
                Assert.IsTrue(
                    File.Exists(Path.Combine(m_outputFolder, "Second.unitypackage")));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void Drop_AppendsOnlyNewAssetsAndPreservesMissingSlots()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings settings = CreateSettings("Missing", null);
            try
            {
                using (SerializedObject serialized = new SerializedObject(settings))
                {
                    SerializedProperty assets = serialized.FindProperty("m_assetsToExport");
                    PackageExportSettingsEditor.AppendDroppedAssets(assets, new[] { asset, asset });
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                Assert.AreEqual(2, settings.AssetsToExport.Length);
                Assert.IsNull(settings.AssetsToExport[0]);
                Assert.AreSame(asset, settings.AssetsToExport[1]);
                Directory.CreateDirectory(m_outputFolder);
                File.WriteAllText(m_outputPath, "previous");
                LogAssert.Expect(LogType.Error, new Regex("Export of 'Missing' aborted, 1 invalid asset"));
                Assert.IsFalse(PackageExporter.ExportPackage(settings, false, true));
                Assert.AreEqual("previous", File.ReadAllText(m_outputPath));
                Assert.AreEqual(1, Directory.GetFiles(m_outputFolder).Length);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Drop_AssetTemporarilyRemoved_RestoresOriginalReferenceWhenItReturns()
        {
            Object asset = CreateTestAsset();
            string presetPath = m_testAssetFolder + "/Recover.asset";
            PackageExportSettings settings = CreateSettings("Recover", asset);
            AssetDatabase.CreateAsset(settings, presetPath);
            AssetDatabase.SaveAssets();

            Directory.CreateDirectory(m_outputFolder);
            string parked = Path.Combine(m_outputFolder, "Asset.txt");
            File.Move(m_testAssetPath, parked);
            File.Move(m_testAssetPath + ".meta", parked + ".meta");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Assert.IsTrue(settings.HasMissingAssets);

            Object folder = AssetDatabase.LoadMainAssetAtPath(m_testAssetFolder);
            using (SerializedObject serialized = new SerializedObject(settings))
            {
                PackageExportSettingsEditor.AppendDroppedAssets(
                    serialized.FindProperty("m_assetsToExport"), new[] { folder });
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            File.Move(parked, m_testAssetPath);
            File.Move(parked + ".meta", m_testAssetPath + ".meta");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(presetPath, ImportAssetOptions.ForceUpdate);

            settings = AssetDatabase.LoadAssetAtPath<PackageExportSettings>(presetPath);
            Assert.AreEqual(2, settings.AssetsToExport.Length);
            Assert.AreEqual(m_testAssetPath, AssetDatabase.GetAssetPath(settings.AssetsToExport[0]));
            Assert.AreEqual(m_testAssetFolder, AssetDatabase.GetAssetPath(settings.AssetsToExport[1]));
        }

        [Test]
        public void ExportPackage_PathWithSpacesAndUnicode_ContainsRequestedAsset()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings settings = CreateSettings("Spaced", asset, "Версия 1.0");
            string folder = Path.Combine(m_outputFolder, "Shared Builds");
            settings.SetFolderPath(folder);
            try
            {
                Assert.IsTrue(PackageExporter.ExportPackage(settings, false, true));
                AssertPackageContainsTestAsset(Path.Combine(folder, "Версия 1.0.unitypackage"));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ExportPackage_ValidAsset_CreatesFreshNonEmptyPackage()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings settings = CreateSettings("Integration", asset);

            try
            {
                bool succeeded = PackageExporter.ExportPackage(
                    settings,
                    false,
                    true);

                Assert.IsTrue(succeeded);
                Assert.IsTrue(File.Exists(m_outputPath));
                Assert.Greater(new FileInfo(m_outputPath).Length, 0);
                AssertPackageContainsTestAsset(m_outputPath);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ExportPackage_ProtectedPackageIsCreatedOnceAndRetainedOnRetry()
        {
            PackageExportSettings settings = CreateSettings("Protected", CreateTestAsset());
            try
            {
                using (SerializedObject serialized = new SerializedObject(settings))
                {
                    serialized.FindProperty("m_protectExistingPackage").boolValue = true;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                Assert.IsTrue(PackageExporter.ExportPackage(settings, false, true));
                AssertPackageContainsTestAsset(m_outputPath);
                byte[] original = File.ReadAllBytes(m_outputPath);
                LogAssert.Expect(LogType.Error, new Regex("Protected package already exists"));
                Assert.AreEqual(1, PackageExporter.ExportAll(new[] { settings }));
                CollectionAssert.AreEqual(original, File.ReadAllBytes(m_outputPath));
                Assert.AreEqual(1, Directory.GetFiles(m_outputFolder).Length);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void CommitOutputFile_ProtectedDestinationAppearedDuringExport_KeepsIt()
        {
            Directory.CreateDirectory(m_outputFolder);
            string pending = Path.Combine(m_outputFolder, "pending.tmp.unitypackage");
            File.WriteAllText(pending, "new");
            File.WriteAllText(m_outputPath, "previous");

            Assert.Throws<IOException>(() => PackageExporter.CommitOutputFile(pending, m_outputPath, true));
            Assert.AreEqual("previous", File.ReadAllText(m_outputPath));
        }

        [Test]
        public void CommitOutputFile_TwoProtectedWriters_OnlyOneSucceeds()
        {
            Directory.CreateDirectory(m_outputFolder);
            for (int i = 0; i < 12; i++)
            {
                string target = Path.Combine(m_outputFolder, i + ".unitypackage");
                string first = target + ".first";
                string second = target + ".second";
                File.WriteAllText(first, "first");
                File.WriteAllText(second, "second");

                using (Barrier start = new Barrier(2))
                {
                    Task<bool> other = Task.Run(() => TryCommitAtBarrier(start, second, target));
                    bool firstWon = TryCommitAtBarrier(start, first, target);
                    bool secondWon = other.GetAwaiter().GetResult();
                    Assert.AreNotEqual(firstWon, secondWon, "Exactly one protected write should succeed.");
                    Assert.AreEqual(firstWon ? "first" : "second", File.ReadAllText(target));
                    Assert.IsTrue(File.Exists(firstWon ? second : first));
                }
            }
        }

        private static bool TryCommitAtBarrier(Barrier start, string source, string target)
        {
            if (!start.SignalAndWait(5000))
            {
                throw new System.TimeoutException("Timed out waiting for the other package writer.");
            }

            try
            {
                PackageExporter.CommitOutputFile(source, target, true);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }

        [Test]
        public void ExportPackage_ExistingOutput_ReplacesItSafely()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings settings = CreateSettings("Overwrite", asset);
            Directory.CreateDirectory(m_outputFolder);
            File.WriteAllText(m_outputPath, "stale");

            try
            {
                bool succeeded = PackageExporter.ExportPackage(
                    settings,
                    false,
                    true);

                Assert.IsTrue(succeeded);
                Assert.Greater(new FileInfo(m_outputPath).Length, "stale".Length);
                AssertPackageContainsTestAsset(m_outputPath);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExportPackage_ForcedSynchronous_RemovesInteractiveAndExports(bool protectExisting)
        {
            Object asset = CreateTestAsset();
            PackageExportSettings settings = CreateSettings("Interactive", asset);
            SetExportOptions(
                settings,
                ExportPackageOptions.Recurse | ExportPackageOptions.Interactive);

            try
            {
                using (SerializedObject serialized = new SerializedObject(settings))
                {
                    serialized.FindProperty("m_protectExistingPackage").boolValue = protectExisting;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                LogAssert.Expect(
                    LogType.Warning,
                    "PackageExporter: The Interactive option was disabled for batch export of 'Interactive' so the operation can complete synchronously.");

                bool succeeded = PackageExporter.ExportPackage(
                    settings,
                    false,
                    true);

                Assert.IsTrue(succeeded);
                Assert.IsTrue(File.Exists(m_outputPath));
                Assert.Greater(new FileInfo(m_outputPath).Length, 0);
                AssertPackageContainsTestAsset(m_outputPath);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ExportPackage_DestinationIsDirectory_PreservesDirectoryAndCleansTemporaryFile()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings settings = CreateSettings("Blocked", asset);
            Directory.CreateDirectory(m_outputPath);

            try
            {
                LogAssert.Expect(
                    LogType.Error,
                    new Regex("PackageExporter: Export of 'Blocked' failed: .*"));

                bool succeeded = PackageExporter.ExportPackage(
                    settings,
                    false,
                    true);

                Assert.IsFalse(succeeded);
                Assert.IsTrue(Directory.Exists(m_outputPath));
                Assert.IsEmpty(
                    Directory.GetFiles(
                        m_outputFolder,
                        "*.tmp.unitypackage",
                        SearchOption.TopDirectoryOnly));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        private Object CreateTestAsset()
        {
            if (!AssetDatabase.IsValidFolder(m_testAssetFolder))
            {
                AssetDatabase.CreateFolder(
                    "Assets",
                    Path.GetFileName(m_testAssetFolder));
            }

            File.WriteAllText(
                Path.Combine(
                    PackageExportSettings.GetProjectRootPath(),
                    m_testAssetPath),
                "Package Exporter integration test");
            AssetDatabase.ImportAsset(
                m_testAssetPath,
                ImportAssetOptions.ForceSynchronousImport);
            Object asset = AssetDatabase.LoadMainAssetAtPath(m_testAssetPath);
            Assert.IsNotNull(asset);
            return asset;
        }

        private PackageExportSettings CreateSettings(
            string settingsName,
            Object asset,
            string exportFileName = "Integration")
        {
            PackageExportSettings settings =
                ScriptableObject.CreateInstance<PackageExportSettings>();
            settings.name = settingsName;
            settings.SetFolderPath(m_outputFolder);
            settings.SetExportFileName(exportFileName);

            SerializedObject serializedSettings = new SerializedObject(settings);
            SerializedProperty assetsProperty =
                serializedSettings.FindProperty("m_assetsToExport");
            assetsProperty.arraySize = 1;
            assetsProperty.GetArrayElementAtIndex(0).objectReferenceValue = asset;
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            return settings;
        }

        private static void SetExportOptions(
            PackageExportSettings settings,
            ExportPackageOptions options)
        {
            SerializedObject serializedSettings = new SerializedObject(settings);
            SerializedProperty optionsProperty =
                serializedSettings.FindProperty("m_exportOptions");
            optionsProperty.intValue = (int)options;
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AssertPackageContainsTestAsset(string packagePath)
        {
            string assetGuid = AssetDatabase.AssetPathToGUID(m_testAssetPath);

            using (FileStream packageStream = File.OpenRead(packagePath))
            using (GZipStream gzipStream =
                   new GZipStream(packageStream, CompressionMode.Decompress))
            using (MemoryStream tarStream = new MemoryStream())
            {
                gzipStream.CopyTo(tarStream);
                string tarContents = Encoding.UTF8.GetString(tarStream.ToArray());

                StringAssert.Contains(assetGuid, tarContents);
                StringAssert.Contains(m_testAssetPath, tarContents);
            }
        }
    }
}
