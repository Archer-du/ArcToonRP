using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ArcToon.Rendering.Universal.Editor.ShaderGUI.Layout;
using ArcToon.Rendering.Universal.Editor.ShaderGUI.Sections;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI
{
    public class ArcToonShaderGUI : UnityEditor.ShaderGUI
    {
        private readonly Dictionary<string, bool> foldouts = new Dictionary<string, bool>();
        private readonly ShaderGUIContext shaderGUIContext = new ShaderGUIContext();
        private readonly RegionIDSection regionIDSection = new RegionIDSection();

        protected virtual bool UseRegionID => true;
        protected virtual bool CopyLightMappingOnChange => true;

        public override void OnGUI(MaterialEditor editor, MaterialProperty[] properties)
        {
            EditorGUI.BeginChangeCheck();
            shaderGUIContext.SetProperties(properties);
            shaderGUIContext.Reset();

            Material[] materials = ShaderGUILayout.GetTargetMaterials(editor.targets);
            if (materials.Length == 0 || materials[0].shader == null) return;

            if (UseRegionID)
            {
                regionIDSection.SetContext(shaderGUIContext);
                regionIDSection.FindProperties();
                if (regionIDSection.IsValid())
                {
                    regionIDSection.OnGUI(editor, materials);
                }
            }

            IEnumerable<string> regionPropertyNames = UseRegionID
                ? regionIDSection.GetPropertyNames()
                : Array.Empty<string>();

            List<GroupData> groups = ShaderLayoutParser.Parse(
                materials[0].shader,
                properties,
                regionPropertyNames,
                out HashSet<string> consumedPropertyNames);

            DrawGroups(editor, materials, groups, consumedPropertyNames);

            if (EditorGUI.EndChangeCheck() && CopyLightMappingOnChange)
            {
                CopyLightMappingProperties();
            }
        }

        private void DrawGroups(
            MaterialEditor editor,
            Material[] materials,
            List<GroupData> groups,
            HashSet<string> consumedPropertyNames)
        {
            foreach (GroupData group in groups)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                if (!foldouts.TryGetValue(group.Name, out bool expanded))
                {
                    expanded = true;
                }

                expanded = EditorGUILayoutUtils.DrawGUIComponentFoldoutGroup(expanded, group.Name);
                foldouts[group.Name] = expanded;

                if (expanded)
                {
                    foreach (SectionData section in group.Sections)
                    {
                        EditorGUILayout.BeginVertical(EditorGUILayoutUtils.GUIComponentBoxStyle);
                        DrawSection(editor, materials, section, consumedPropertyNames);
                        EditorGUILayout.EndVertical();
                    }

                    if (group.Name == "Engine")
                    {
                        DrawEngineFooter(editor);
                    }
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(6);
            }
        }

        private void DrawSection(
            MaterialEditor editor,
            Material[] materials,
            SectionData section,
            HashSet<string> consumedPropertyNames)
        {
            ToggleGroupData activeToggleGroup = null;

            foreach (PropertyEntry entry in section.Entries)
            {
                if (consumedPropertyNames.Contains(entry.Property.name)) continue;

                if (activeToggleGroup != null && entry.MemberOfToggleGroup != activeToggleGroup)
                {
                    EditorGUILayoutUtils.EndGUIComponentIndent();
                    EditorGUILayoutUtils.EndTogglePropertyGroup();
                    activeToggleGroup = null;
                }

                if (entry.StartsToggleGroup != null)
                {
                    if (HasAnyVisibleEntry(entry.StartsToggleGroup, consumedPropertyNames))
                    {
                        DrawToggleGroupHeader(editor, materials, entry.StartsToggleGroup);
                        EditorGUILayoutUtils.BeginGUIComponentIndent();
                        activeToggleGroup = entry.StartsToggleGroup;
                    }
                }

                if (entry.MemberOfToggleGroup != null && activeToggleGroup != entry.MemberOfToggleGroup)
                {
                    continue;
                }

                bool conditionMet = EditConditionEvaluator.EvaluateAll(entry.EditConditions, shaderGUIContext);
                if (!conditionMet && entry.EditConditionHides) continue;

                if (!string.IsNullOrEmpty(entry.HeaderLabel))
                {
                    EditorGUILayout.LabelField(entry.HeaderLabel, EditorStyles.label);
                }

                for (int i = 0; i < entry.Indent; i++)
                {
                    EditorGUILayoutUtils.BeginGUIComponentIndent();
                }

                bool needsDisable = !conditionMet && !entry.EditConditionHides;
                if (needsDisable) EditorGUI.BeginDisabledGroup(true);

                string displayLabel = string.IsNullOrEmpty(entry.LabelOverride)
                    ? entry.Property.displayName
                    : entry.LabelOverride;

                EditorGUI.BeginChangeCheck();
                if (entry.Control != null)
                {
                    entry.Control.Draw(editor, entry.Property, displayLabel, shaderGUIContext);
                }
                else
                {
                    editor.BuiltinShaderPropertyDrawer(entry.Property, true, displayLabel);
                }

                if (EditorGUI.EndChangeCheck())
                {
                    SyncKeywordsOnChange(editor, materials, entry);
                }

                if (needsDisable) EditorGUI.EndDisabledGroup();

                for (int i = 0; i < entry.Indent; i++)
                {
                    EditorGUILayoutUtils.EndGUIComponentIndent();
                }
            }

            if (activeToggleGroup != null)
            {
                EditorGUILayoutUtils.EndGUIComponentIndent();
                EditorGUILayoutUtils.EndTogglePropertyGroup();
            }
        }

        private bool HasAnyVisibleEntry(ToggleGroupData toggleGroup, HashSet<string> consumedPropertyNames)
        {
            foreach (PropertyEntry entry in toggleGroup.Entries)
            {
                if (consumedPropertyNames.Contains(entry.Property.name)) continue;
                if (!entry.EditConditionHides) return true;
                if (EditConditionEvaluator.EvaluateAll(entry.EditConditions, shaderGUIContext)) return true;
            }

            return false;
        }

        private static void DrawToggleGroupHeader(MaterialEditor editor, Material[] materials, ToggleGroupData group)
        {
            Func<Material, bool> predicate = group.Kind == ToggleGroupKind.Pass
                ? (Func<Material, bool>)(m => m.GetShaderPassEnabled(group.EnablePassName))
                : (m => m.IsKeywordEnabled(group.Keyword));

            ShaderGUILayout.PredicateMaterialArrayBoolProperty(materials, predicate, out bool hasMixedValue, out bool enabled);

            EditorGUI.showMixedValue = hasMixedValue;
            EditorGUI.BeginChangeCheck();
            bool next = EditorGUILayoutUtils.BeginTogglePropertyGroup(
                new GUIContent(group.Title),
                enabled,
                EditorStyles.label);
            EditorGUI.showMixedValue = false;

            if (EditorGUI.EndChangeCheck())
            {
                editor.RegisterPropertyChangeUndo(group.Title);

                foreach (Material material in materials)
                {
                    if (!string.IsNullOrEmpty(group.EnablePassName))
                    {
                        material.SetShaderPassEnabled(group.EnablePassName, next);
                    }

                    if (!string.IsNullOrEmpty(group.Keyword))
                    {
                        material.SetKeyword(group.Keyword, next);
                    }

                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static void SyncKeywordsOnChange(MaterialEditor editor, Material[] materials, PropertyEntry entry)
        {
            if (!string.IsNullOrEmpty(entry.TextureKeyword))
            {
                editor.RegisterPropertyChangeUndo(entry.Property.displayName);
                foreach (Material material in materials)
                {
                    bool hasTexture = material.GetTexture(entry.Property.name) != null;
                    material.SetKeyword(entry.TextureKeyword, hasTexture);
                    EditorUtility.SetDirty(material);
                }
            }

            if (entry.EnumKeywords != null && entry.EnumKeywords.Length > 0)
            {
                int selected = entry.Property.propertyType == ShaderPropertyType.Int
                    ? entry.Property.intValue
                    : (int)entry.Property.floatValue;
                string selectedKeyword = selected >= 0 && selected < entry.EnumKeywords.Length
                    ? entry.EnumKeywords[selected]
                    : null;
                if (selectedKeyword == "_") selectedKeyword = null;

                editor.RegisterPropertyChangeUndo(entry.Property.displayName);
                foreach (Material material in materials)
                {
                    for (int i = 0; i < entry.EnumKeywords.Length; i++)
                    {
                        string keyword = entry.EnumKeywords[i];
                        if (string.IsNullOrEmpty(keyword) || keyword == "_") continue;
                        material.SetKeyword(keyword, keyword == selectedKeyword);
                    }
                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static void DrawEngineFooter(MaterialEditor editor)
        {
            EditorGUILayout.BeginVertical(EditorGUILayoutUtils.GUIComponentBoxStyle);

            if (SupportedRenderingFeatures.active.editableMaterialRenderQueue)
            {
                editor.RenderQueueField();
            }

            editor.EnableInstancingField();
            editor.DoubleSidedGIField();

            EditorGUILayout.EndVertical();
        }

        private void CopyLightMappingProperties()
        {
            MaterialProperty mainTex = shaderGUIContext.FindProperty("_MainTex");
            MaterialProperty baseMap = shaderGUIContext.FindProperty("_BaseMap");
            if (mainTex != null && baseMap != null)
            {
                mainTex.textureValue = baseMap.textureValue;
                mainTex.textureScaleAndOffset = baseMap.textureScaleAndOffset;
            }

            MaterialProperty color = shaderGUIContext.FindProperty("_Color");
            MaterialProperty baseColor = shaderGUIContext.FindProperty("_BaseColor");
            if (color != null && baseColor != null)
            {
                color.colorValue = baseColor.colorValue;
            }
        }
    }
}
