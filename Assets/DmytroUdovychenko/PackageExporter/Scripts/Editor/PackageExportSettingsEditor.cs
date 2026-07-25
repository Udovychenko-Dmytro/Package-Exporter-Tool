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
    [CustomEditor(typeof(PackageExportSettings))]
    public class PackageExportSettingsEditor : Editor
    {
        private GUIStyle m_dropAreaStyle;
        private GUIStyle m_labelStyle;
        private GUIStyle m_exportButtonStyle;
        private GUIStyle m_openButtonStyle;
        private GUIStyle m_previewButtonStyle;

        private void CreateButtonStyles()
        {
            m_exportButtonStyle = new GUIStyle(GUI.skin.button);
            m_exportButtonStyle.fontStyle = FontStyle.Bold;

            m_openButtonStyle = new GUIStyle(GUI.skin.button);
            m_openButtonStyle.fontStyle = FontStyle.Bold;

            m_previewButtonStyle = new GUIStyle(GUI.skin.button);
            m_previewButtonStyle.fontStyle = FontStyle.Bold;
        }

        public override void OnInspectorGUI()
        {
            if (m_exportButtonStyle == null)
            {
                CreateButtonStyles();
            }

            serializedObject.Update();

            PackageExportSettings settings = (PackageExportSettings)target;

            Color originalBackgroundColor = GUI.backgroundColor;

            GUI.backgroundColor = PackageExporterConfig.ExportButtonColor;
            if (GUILayout.Button("Export Package", m_exportButtonStyle))
            {
                PackageExporter.ExportPackageDelayed(settings);
            }
            
            GUI.backgroundColor = originalBackgroundColor;
            GUILayout.Space(5);

            GUI.backgroundColor = PackageExporterConfig.OpenButtonColor;
            if (GUILayout.Button("Choose Package Export Path", m_openButtonStyle))
            {
                string path = EditorUtility.SaveFolderPanel("Choose Package Export Path", "", "");

                if (!string.IsNullOrEmpty(path))
                {
                    Undo.RecordObject(settings, "Change Package Export Path");
                    settings.SetFolderPath(path);
                    EditorUtility.SetDirty(settings);
                }
            }
            
            GUI.backgroundColor = originalBackgroundColor;
            GUILayout.Space(5);
            
            EditorGUILayout.LabelField("Export Path:", EditorStyles.miniBoldLabel);
            EditorGUILayout.SelectableLabel(settings.FullPath, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            GUILayout.Space(5);

            GUI.backgroundColor = PackageExporterConfig.PreviewButtonColor;
            if (GUILayout.Button("Preview Export Details", m_previewButtonStyle))
            {
                PackageExportPreviewWindow.ShowWindow(settings);
            }
            GUI.backgroundColor = originalBackgroundColor;

            GUILayout.Space(5);
            SerializedProperty exportFileNameProperty = serializedObject.FindProperty("m_exportFileName");
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(exportFileNameProperty, true);
            if (EditorGUI.EndChangeCheck())
            {
                exportFileNameProperty.stringValue =
                    PackageExportSettings.NormalizeExportFileName(exportFileNameProperty.stringValue);
            }

            if (!PackageExportSettings.TryValidateExportFileName(
                    exportFileNameProperty.stringValue,
                    out string fileNameError))
            {
                EditorGUILayout.HelpBox(fileNameError, MessageType.Error);
            }

            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_exportOptions"), true);
            
            DrawDragAndDropZone(settings);

            GUILayout.Space(5);
            DrawMissingAssetsWarning();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_assetsToExport"), true);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawMissingAssetsWarning()
        {
            SerializedProperty assetsProperty = serializedObject.FindProperty("m_assetsToExport");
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
                $"{missingCount} asset reference(s) in the export list are missing or empty. The export will be aborted until they are fixed or removed.",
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

        private void DrawDragAndDropZone(PackageExportSettings settings)
        {
            GUILayout.Space(10);
            
            if (m_dropAreaStyle == null)
            {
                m_dropAreaStyle = new GUIStyle();
                m_dropAreaStyle.normal.background = EditorGUIUtility.whiteTexture;
                m_dropAreaStyle.alignment = TextAnchor.MiddleCenter;
                m_dropAreaStyle.border = new RectOffset(3, 3, 3, 3);
            }

            if (m_labelStyle == null)
            {
                m_labelStyle = new GUIStyle(EditorStyles.label);
                m_labelStyle.alignment = TextAnchor.MiddleCenter;
                m_labelStyle.fontStyle = FontStyle.Bold;
            }
            
            Rect dropArea = GUILayoutUtility.GetRect(0, 60, GUILayout.ExpandWidth(true));
            
            Color originalColor = GUI.color;
            Color originalBackgroundColor = GUI.backgroundColor;
            
            bool isDragging = Event.current.type == EventType.DragUpdated || Event.current.type == EventType.DragPerform;
            bool isOverDropArea = dropArea.Contains(Event.current.mousePosition);

            if (isDragging && isOverDropArea)
            {
                GUI.color = PackageExporterConfig.DragDropHoverColor;
                GUI.backgroundColor = PackageExporterConfig.DragDropHoverBackgroundColor;
            }
            else
            {
                GUI.color = PackageExporterConfig.DragDropNormalColor;
                GUI.backgroundColor = PackageExporterConfig.DragDropNormalBackgroundColor;
            }
            
            m_dropAreaStyle.normal.textColor = GUI.color;
            m_labelStyle.normal.textColor = GUI.color;

            // Draw the drop area background
            GUI.Box(dropArea, "", m_dropAreaStyle);
            
            Handles.color = GUI.color;
            Handles.DrawSolidRectangleWithOutline(new Rect(dropArea.x - 1, dropArea.y - 1, dropArea.width + 2, dropArea.height + 2),
                new Color(0, 0, 0, 0), GUI.color);
            Handles.color = Color.white;
            
            string labelText = isDragging && isOverDropArea ? "Drop to add to export list" : "Drag & Drop Assets Here";
            EditorGUI.LabelField(dropArea, labelText, m_labelStyle);
            
            GUI.color = originalColor;
            GUI.backgroundColor = originalBackgroundColor;

            // Handle drag and drop events
            Event eventData = Event.current;
            if (eventData.type is EventType.DragUpdated or EventType.DragPerform)
            {
                if (dropArea.Contains(eventData.mousePosition))
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

                    if (eventData.type == EventType.DragPerform)
                    {
                        DragAndDrop.AcceptDrag();
                        
                        SerializedProperty assetsProperty = serializedObject.FindProperty("m_assetsToExport");
                        
                        System.Collections.Generic.List<Object> allAssets = new System.Collections.Generic.List<Object>();
                        
                        for (int i = 0; i < assetsProperty.arraySize; i++)
                        {
                            Object existingAsset = assetsProperty.GetArrayElementAtIndex(i).objectReferenceValue;
                            if (existingAsset != null && !allAssets.Contains(existingAsset))
                            {
                                allAssets.Add(existingAsset);
                            }
                        }

                        // Track how many new assets were added
                        int newAssetsCount = 0;
                        
                        foreach (Object draggedObject in DragAndDrop.objectReferences)
                        {
                            if (draggedObject == null || allAssets.Contains(draggedObject))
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

                            allAssets.Add(draggedObject);
                            newAssetsCount++;
                        }

                        if (newAssetsCount > 0)
                        {
                            Debug.Log($"PackageExporter: Successfully added {newAssetsCount} asset(s) to export list via drag and drop.");
                        }
                        
                        assetsProperty.ClearArray();

                        for (int i = 0; i < allAssets.Count; i++)
                        {
                            assetsProperty.InsertArrayElementAtIndex(i);
                            assetsProperty.GetArrayElementAtIndex(i).objectReferenceValue = allAssets[i];
                        }
                        
                        serializedObject.ApplyModifiedProperties();
                        EditorUtility.SetDirty(settings);
                    }
                    eventData.Use();
                }
            }
        }
    }
}
