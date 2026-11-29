using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ArcToon.Rendering.Universal.Editor;
using ArcToon.Rendering.Universal.Editor.ShaderGUI;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Sections
{
    public enum RegionIDMode
    {
        None = 0,
        Texture = 1,
        VertexColor = 2,
    }

    public class RegionIDSection
    {
        private const string RegionCountPropertyName = "_RegionCount";
        private const string RegionIDChannelPropertyName = "_RegionIDChannel";
        private const string RegionIDMapPropertyName = "_RegionIDMap";
        private const string RegionIDTextureKeyword = "_REGION_ID_TEXTURE";
        private const string RegionIDVertexColorKeyword = "_REGION_ID_VERTEX_COLOR";

        private static readonly GUIContent headerLabel = new GUIContent("Region ID");
        private static readonly GUIContent regionCountLabel = new GUIContent("Region Count");
        private static readonly GUIContent idModeLabel = new GUIContent("ID Source");
        private static readonly GUIContent idChannelLabel = new GUIContent("ID Channel");
        private static readonly GUIContent idMapLabel = new GUIContent("ID Map");
        private static readonly GUIContent regionSelectLabel = new GUIContent("Active Region");

        private MaterialProperty regionCountProperty;
        private MaterialProperty regionIDChannelProperty;
        private MaterialProperty regionIDMapProperty;
        private ShaderGUIContext context;
        private int selectedRegion;

        public void SetContext(ShaderGUIContext shaderGUIContext)
        {
            context = shaderGUIContext;
        }

        public IEnumerable<string> GetPropertyNames()
        {
            yield return RegionCountPropertyName;
            yield return RegionIDChannelPropertyName;
            yield return RegionIDMapPropertyName;
        }

        public void FindProperties()
        {
            regionCountProperty = context.FindProperty(RegionCountPropertyName);
            regionIDChannelProperty = context.FindProperty(RegionIDChannelPropertyName);
            regionIDMapProperty = context.FindProperty(RegionIDMapPropertyName);
        }

        public bool IsValid()
        {
            return regionCountProperty != null;
        }

        public void OnGUI(MaterialEditor editor, Material[] materials)
        {
            if (materials == null || materials.Length == 0) return;

            EditorGUILayout.BeginVertical(EditorGUILayoutUtils.GUIComponentBoxStyle);
            EditorGUILayout.LabelField(headerLabel, EditorStyles.boldLabel);
            EditorGUILayoutUtils.BeginGUIComponentIndent();

            EditorGUI.BeginChangeCheck();
            int count = regionCountProperty.intValue;
            count = EditorGUILayout.IntSlider(regionCountLabel, count, 1, 8);
            if (EditorGUI.EndChangeCheck())
            {
                regionCountProperty.intValue = count;
            }

            RegionIDMode currentMode = GetRegionIDMode(materials[0]);
            EditorGUI.BeginChangeCheck();
            RegionIDMode newMode = (RegionIDMode)EditorGUILayout.EnumPopup(idModeLabel, currentMode);
            if (EditorGUI.EndChangeCheck())
            {
                editor.RegisterPropertyChangeUndo("Region ID Source");
                foreach (var material in materials)
                {
                    if (material == null) continue;
                    material.SetKeyword(RegionIDTextureKeyword, newMode == RegionIDMode.Texture);
                    material.SetKeyword(RegionIDVertexColorKeyword, newMode == RegionIDMode.VertexColor);
                    EditorUtility.SetDirty(material);
                }
            }

            if (newMode != RegionIDMode.None && regionIDChannelProperty != null)
            {
                editor.BuiltinShaderPropertyDrawer(regionIDChannelProperty, true, idChannelLabel.text);
            }

            if (newMode == RegionIDMode.Texture && regionIDMapProperty != null)
            {
                editor.BuiltinShaderPropertyDrawer(regionIDMapProperty, true, idMapLabel.text);
            }

            if (count > 1)
            {
                string[] regionLabels = new string[count];
                for (int i = 0; i < count; i++)
                {
                    regionLabels[i] = $"Region {i}";
                }

                selectedRegion = Mathf.Clamp(selectedRegion, 0, count - 1);
                selectedRegion = EditorGUILayout.Popup(regionSelectLabel, selectedRegion, regionLabels);
            }
            else
            {
                selectedRegion = 0;
            }

            if (context != null)
            {
                context.SelectedRegion = selectedRegion;
            }

            EditorGUILayoutUtils.EndGUIComponentIndent();
            EditorGUILayout.EndVertical();
        }

        private static RegionIDMode GetRegionIDMode(Material material)
        {
            if (material == null) return RegionIDMode.None;
            if (material.IsKeywordEnabled(RegionIDTextureKeyword)) return RegionIDMode.Texture;
            if (material.IsKeywordEnabled(RegionIDVertexColorKeyword)) return RegionIDMode.VertexColor;
            return RegionIDMode.None;
        }
    }
}
