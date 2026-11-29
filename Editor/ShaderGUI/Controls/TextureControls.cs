using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public sealed class TextureWithColorControl : IPropertyControl
    {
        private readonly bool isHDR;

        public TextureWithColorControl(bool isHDR)
        {
            this.isHDR = isHDR;
        }

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            if (TryGetLinkedColorName(property.name, out string colorName))
            {
                yield return colorName;
            }
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            if (!TryGetLinkedColorName(property.name, out string colorName)) return;
            MaterialProperty color = context.FindProperty(colorName);
            if (color == null) return;

            editor.TexturePropertyWithColorProperty(new GUIContent(label), property, color, isHDR);
            TextureControlHelpers.DrawScaleOffsetIfAllowed(editor, property);
        }

        private static bool TryGetLinkedColorName(string mapName, out string colorName)
        {
            if (mapName.EndsWith("Map", StringComparison.Ordinal))
            {
                colorName = mapName.Substring(0, mapName.Length - 3) + "Color";
                return true;
            }

            colorName = null;
            return false;
        }
    }

    public sealed class TextureWithUVControl : IPropertyControl
    {
        private readonly string[] uvLabels;

        public TextureWithUVControl(int uvCount)
        {
            int count = Mathf.Clamp(uvCount, 1, 8);
            uvLabels = new string[count];
            for (int i = 0; i < count; i++)
            {
                uvLabels[i] = "UV" + i;
            }
        }

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield return property.name + "UV";
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            MaterialProperty uv = context.FindProperty(property.name + "UV");
            Rect lineRect = editor.TexturePropertySingleLine(new GUIContent(label), property);

            if (property.textureValue != null && uv != null)
            {
                int savedIndent = EditorGUI.indentLevel;
                EditorGUI.indentLevel = 0;

                Rect fieldRect = new Rect(
                    lineRect.x + EditorGUIUtility.labelWidth,
                    lineRect.y,
                    Mathf.Max(0f, lineRect.width - EditorGUIUtility.labelWidth),
                    lineRect.height);

                EditorGUI.showMixedValue = uv.hasMixedValue;
                EditorGUI.BeginChangeCheck();
                int current = Mathf.Clamp(uv.intValue, 0, uvLabels.Length - 1);
                int next = EditorGUI.Popup(fieldRect, current, uvLabels);
                if (EditorGUI.EndChangeCheck())
                {
                    uv.intValue = next;
                }
                EditorGUI.showMixedValue = false;
                EditorGUI.indentLevel = savedIndent;
            }

            TextureControlHelpers.DrawScaleOffsetIfAllowed(editor, property);
        }
    }

    public sealed class TextureWithScaleControl : IPropertyControl
    {
        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield return GetLinkedScaleName(property.name);
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            MaterialProperty scale = context.FindProperty(GetLinkedScaleName(property.name));
            var content = new GUIContent(label);

            if (property.textureValue != null && scale != null)
            {
                editor.TexturePropertySingleLine(content, property, scale);
            }
            else
            {
                editor.TexturePropertySingleLine(content, property);
            }

            TextureControlHelpers.DrawScaleOffsetIfAllowed(editor, property);
        }

        private static string GetLinkedScaleName(string mapName)
        {
            if (mapName.EndsWith("Map", StringComparison.Ordinal))
            {
                return mapName.Substring(0, mapName.Length - 3) + "Scale";
            }

            return mapName + "Scale";
        }
    }

    public sealed class TextureSingleLineControl : IPropertyControl
    {
        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            editor.TexturePropertySingleLine(new GUIContent(label), property);
            TextureControlHelpers.DrawScaleOffsetIfAllowed(editor, property);
        }
    }

    public sealed class TextureChannelControl : IPropertyControl
    {
        private static readonly string[] VectorChannels = { "RGB", "R", "G", "B", "A" };
        private static readonly string[] ScalarChannels = { "R", "G", "B", "A" };

        private readonly string[] labels;

        public TextureChannelControl(bool isVector)
        {
            labels = isVector ? VectorChannels : ScalarChannels;
        }

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            EditorGUI.showMixedValue = property.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            int current = Mathf.Clamp(property.intValue, 0, labels.Length - 1);
            int next = EditorGUILayout.Popup(label, current, labels);
            if (EditorGUI.EndChangeCheck())
            {
                property.intValue = next;
            }
            EditorGUI.showMixedValue = false;
        }
    }

    internal static class TextureControlHelpers
    {
        public static void DrawScaleOffsetIfAllowed(MaterialEditor editor, MaterialProperty property)
        {
            bool hasScaleOffset = (property.propertyFlags & ShaderPropertyFlags.NoScaleOffset) == 0;
            if (hasScaleOffset && property.textureValue != null)
            {
                EditorGUILayoutUtils.BeginGUIComponentIndent();
                editor.TextureScaleOffsetProperty(property);
                EditorGUILayoutUtils.EndGUIComponentIndent();
            }
        }
    }
}
