using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ArcToon.Utils;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public sealed class ShadowControl : IPropertyControl
    {
        private const string DitherKeyword = "_SHADOWS_DITHER";
        private static readonly string[] CasterLabels = { "On", "Dither", "Off" };

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            int currentValue = Mathf.Clamp((int)property.floatValue, 0, 2);

            EditorGUI.showMixedValue = property.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            int newValue = EditorGUILayout.Popup(label, currentValue, CasterLabels);
            EditorGUI.showMixedValue = false;

            if (EditorGUI.EndChangeCheck())
            {
                property.floatValue = newValue;
                UpdateShadowCaster(editor, property, newValue);
            }
        }

        private static void UpdateShadowCaster(MaterialEditor editor, MaterialProperty property, int option)
        {
            editor.RegisterPropertyChangeUndo("Shadow Caster");
            Material[] materials = ShaderGUILayout.GetTargetMaterials(property.targets);

            foreach (Material material in materials)
            {
                bool enabled = option < 2;
                material.SetShaderPassEnabled(InternalShader.TagId.ShadowCaster.name, enabled);
                if (enabled)
                {
                    material.SetKeyword(DitherKeyword, option == 1);
                }
                EditorUtility.SetDirty(material);
            }
        }
    }
}
