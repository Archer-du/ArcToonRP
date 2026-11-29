using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ArcToon.Utils;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public sealed class TransparencyControl : IPropertyControl
    {
        private static readonly string[] ModeLabels = { "Weighted Average", "Depth Peeling" };

        private readonly string srcBlendPropertyName;
        private readonly string dstBlendPropertyName;
        private readonly string cullPropertyName;

        public TransparencyControl(string srcBlendPropertyName, string dstBlendPropertyName, string cullPropertyName)
        {
            this.srcBlendPropertyName = srcBlendPropertyName;
            this.dstBlendPropertyName = dstBlendPropertyName;
            this.cullPropertyName = cullPropertyName;
        }

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            MaterialProperty srcBlend = context.FindProperty(srcBlendPropertyName);
            MaterialProperty dstBlend = context.FindProperty(dstBlendPropertyName);
            MaterialProperty cull = context.FindProperty(cullPropertyName);

            int currentValue = property.intValue;
            int displayIndex = currentValue == 1 ? 0 : 1;

            EditorGUI.showMixedValue = property.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            int newIndex = EditorGUILayout.Popup(label, displayIndex, ModeLabels);
            EditorGUI.showMixedValue = false;

            if (EditorGUI.EndChangeCheck())
            {
                int newValue = newIndex == 0 ? 1 : 2;
                property.intValue = newValue;
                UpdatePasses(editor, property, newValue);
            }

            if (srcBlend != null) srcBlend.floatValue = (float)BlendMode.SrcAlpha;
            if (dstBlend != null) dstBlend.floatValue = (float)BlendMode.OneMinusSrcAlpha;
            if (cull != null) cull.floatValue = 0f;
        }

        private static void UpdatePasses(MaterialEditor editor, MaterialProperty property, int mode)
        {
            editor.RegisterPropertyChangeUndo("Transparency Mode");
            Material[] materials = ShaderGUILayout.GetTargetMaterials(property.targets);

            foreach (Material material in materials)
            {
                material.SetShaderPassEnabled(InternalShader.TagId.ForwardTransparentBackFace.name, false);
                material.SetShaderPassEnabled(InternalShader.TagId.ForwardTransparentFrontFace.name, false);
                material.SetShaderPassEnabled(InternalShader.TagId.ForwardTransparentWeightedAverage.name, mode == 1);
                material.SetShaderPassEnabled(InternalShader.TagId.ForwardTransparentDepthPeeling.name, mode == 2);
                EditorUtility.SetDirty(material);
            }
        }
    }
}
