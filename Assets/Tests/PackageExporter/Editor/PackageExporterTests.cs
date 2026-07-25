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

        [Test]
        public void ExportPackage_ForcedSynchronous_RemovesInteractiveAndExports()
        {
            Object asset = CreateTestAsset();
            PackageExportSettings settings = CreateSettings("Interactive", asset);
            SetExportOptions(
                settings,
                ExportPackageOptions.Recurse | ExportPackageOptions.Interactive);

            try
            {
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
