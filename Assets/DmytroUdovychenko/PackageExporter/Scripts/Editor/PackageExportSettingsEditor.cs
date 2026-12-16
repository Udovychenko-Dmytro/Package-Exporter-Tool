// ====================================================
// Package Exporter - Unity Plugin
// Author: Dmytro Udovychenko
// Contact: https://www.linkedin.com/in/dmytro-udovychenko/
// License: MIT
// © 2024 Dmytro Udovychenko. All rights reserved.
// ====================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DmytroUdovychenko.PackageExporterTool
{
    internal static class PackageExportGUI
    {
        internal static string GetExportIssue(PackageExportSettings settings)
        {
            if (settings.AssetsToExport == null || settings.AssetsToExport.Length == 0)
                return "Add a file or folder from the Project window to export this preset.";
            if (settings.HasMissingAssets)
                return "Restore or remove missing asset references before exporting.";
            if (!settings.TryGetExportPath(out _, out string error)) return error;
            if (settings.ProtectExistingPackage && (settings.ExportOptions & ExportPackageOptions.Interactive) != 0)
                return "Disable Interactive for a protected single export. Export All and CI do this automatically.";
            return null;
        }

        internal static string Fit(string text, GUIStyle style, float width)
        {
            if (width <= 0) return string.Empty;
            var content = new GUIContent(text);
            if (style.CalcSize(content).x <= width) return text;
            var bounds = new Rect(0, 0, width, EditorGUIUtility.singleLineHeight);
            int length = style.GetCursorStringIndex(bounds, content, new Vector2(Mathf.Max(0, width - 18), bounds.center.y));
            if (length > 0 && char.IsHighSurrogate(text[length - 1])) length--;
            return text.Substring(0, length) + "…";
        }

        internal static void DrawPath(Rect rect, string path)
        {
            EditorGUI.SelectableLabel(rect, path, EditorStyles.textField);
            GUI.Label(rect, new GUIContent(string.Empty, path), GUIStyle.none);
        }

        internal static bool Button(string text, Color color, params GUILayoutOption[] options)
        {
            Color previous = GUI.backgroundColor;
            try
            {
                GUI.backgroundColor = color;
                return GUILayout.Button(text, options);
            }
            finally
            {
                GUI.backgroundColor = previous;
            }
        }
    }

    [CustomEditor(typeof(PackageExportSettings))]
    public class PackageExportSettingsEditor : Editor
    {
        private GUIStyle m_labelStyle;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            PackageExportSettings settings = (PackageExportSettings)target;
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_exportFileName"));
            serializedObject.ApplyModifiedProperties();

            bool narrow = EditorGUIUtility.currentViewWidth < 415;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (narrow)
                {
                    GUILayout.Label("Export Path");
                    GUILayout.FlexibleSpace();
                }
                else
                {
                    Rect row = EditorGUILayout.GetControlRect();
                    float labelWidth = EditorGUIUtility.currentViewWidth < 510 ? 82 : EditorGUIUtility.labelWidth;
                    GUI.Label(new Rect(row.x, row.y, labelWidth, row.height), "Export Path");
                    row.xMin += labelWidth;
                    PackageExportGUI.DrawPath(row, settings.FullPath);
                }
                if (PackageExportGUI.Button("Choose Folder…", PackageExporterConfig.OpenButtonColor, GUILayout.Width(110)))
                {
                    string path = EditorUtility.SaveFolderPanel("Choose Package Export Path", "", "");
                    if (!string.IsNullOrEmpty(path))
                    {
                        Undo.RecordObject(settings, "Change Package Export Path");
                        settings.SetFolderPath(path);
                        EditorUtility.SetDirty(settings);
                        GUIUtility.ExitGUI();
                    }
                }
            }

            if (narrow)
            {
                PackageExportGUI.DrawPath(EditorGUILayout.GetControlRect(), settings.FullPath);
            }

            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_exportOptions"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_protectExistingPackage"));
            serializedObject.ApplyModifiedProperties();

            string issue = PackageExportGUI.GetExportIssue(settings);
            if (!settings.TryGetExportPath(out _, out string pathError))
            {
                EditorGUILayout.HelpBox(pathError, MessageType.Error);
            }
            else if (issue != null && !settings.HasMissingAssets)
            {
                EditorGUILayout.HelpBox(issue, MessageType.Warning);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (PackageExportGUI.Button("Preview Export Details", PackageExporterConfig.PreviewButtonColor, GUILayout.Height(23)))
                {
                    PackageExportPreviewWindow.ShowWindow(settings);
                }
                using (new EditorGUI.DisabledScope(issue != null))
                {
                    if (PackageExportGUI.Button("Export Package", PackageExporterConfig.ExportButtonColor, GUILayout.Height(23)))
                    {
                        PackageExporter.ExportPackageDelayed(settings);
                    }
                }
            }

            DrawDragAndDropZone();
            DrawMissingAssetsWarning();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_assetsToExport"), true);
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawMissingAssetsWarning()
        {
            SerializedProperty assetsProperty = serializedObject.FindProperty("m_assetsToExport");
            if (assetsProperty.arraySize == 0)
            {
                EditorGUILayout.HelpBox("Add a file or folder from the Project window to export this preset.", MessageType.Info);
                return;
            }
            int missingCount = 0;

            for (int i = 0; i < assetsProperty.arraySize; i++)
            {
                if (assetsProperty.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    missingCount++;
                }
            }

            if (missingCount == 0)
            {
                return;
            }

            EditorGUILayout.HelpBox(
                $"Missing or empty references: {missingCount}. Restore or remove them before exporting.",
                MessageType.Warning);

            if (GUILayout.Button("Remove Missing References"))
            {
                for (int i = assetsProperty.arraySize - 1; i >= 0; i--)
                {
                    if (assetsProperty.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    {
                        assetsProperty.DeleteArrayElementAtIndex(i);
                    }
                }

                serializedObject.ApplyModifiedProperties();
            }

            GUILayout.Space(5);
        }

        internal static void AppendDroppedAssets(SerializedProperty assetsProperty, Object[] draggedObjects)
        {
            HashSet<Object> existing = new HashSet<Object>();

            for (int i = 0; i < assetsProperty.arraySize; i++)
            {
                existing.Add(assetsProperty.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            int newAssetsCount = 0;

            foreach (Object draggedObject in draggedObjects)
            {
                if (draggedObject == null || !existing.Add(draggedObject))
                {
                    continue;
                }

                string draggedAssetPath = AssetDatabase.GetAssetPath(draggedObject);

                // Scene objects and immutable package assets cannot be included
                // in a legacy .unitypackage export.
                if (!AssetDatabase.Contains(draggedObject) ||
                    !PackageExporter.IsExportableAssetPath(draggedAssetPath))
                {
                    Debug.LogWarning(
                        $"PackageExporter: '{draggedObject.name}' is not an exportable asset under the project's Assets folder and was skipped.");
                    continue;
                }

                // Rebuilding the array would silently discard unresolved GUIDs.
                int index = assetsProperty.arraySize;
                assetsProperty.arraySize = index + 1;
                assetsProperty.GetArrayElementAtIndex(index).objectReferenceValue = draggedObject;
                newAssetsCount++;
            }

            if (newAssetsCount > 0)
            {
                Debug.Log($"PackageExporter: Successfully added {newAssetsCount} asset(s) to export list via drag and drop.");
            }
        }

        private void DrawDragAndDropZone()
        {
            GUILayout.Space(5);
            m_labelStyle ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };
            Rect dropArea = GUILayoutUtility.GetRect(0, 36, GUILayout.ExpandWidth(true));
            Event eventData = Event.current;
            bool over = dropArea.Contains(eventData.mousePosition) && DragAndDrop.objectReferences.Length > 0;
            Color outline = over ? PackageExporterConfig.DragDropHoverColor : PackageExporterConfig.DragDropNormalColor;
            Color fill = over ? PackageExporterConfig.DragDropHoverBackgroundColor : PackageExporterConfig.DragDropNormalBackgroundColor;

            if (eventData.type == EventType.Repaint)
            {
                Handles.DrawSolidRectangleWithOutline(dropArea, fill, outline);
                GUI.Label(dropArea, over ? "Drop to add to export list" : "Drag & Drop Assets Here", m_labelStyle);
            }

            if (over && eventData.type is EventType.DragUpdated or EventType.DragPerform)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (eventData.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    AppendDroppedAssets(serializedObject.FindProperty("m_assetsToExport"), DragAndDrop.objectReferences);
                }
                eventData.Use();
            }
            GUILayout.Space(4);
        }
    }
}
