using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public sealed class RegionPropertyControl : IPropertyControl
    {
        private const int MaxRegions = 8;

        private readonly bool appendRegionSuffix;

        public RegionPropertyControl(bool appendRegionSuffix)
        {
            this.appendRegionSuffix = appendRegionSuffix;
        }

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            if (!TryGetBaseName(property.name, out string baseName)) yield break;

            for (int i = 1; i < MaxRegions; i++)
            {
                yield return baseName + i;
            }
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            if (!TryGetBaseName(property.name, out string baseName)) return;

            int region = context != null ? Mathf.Clamp(context.SelectedRegion, 0, MaxRegions - 1) : 0;
            MaterialProperty target = context != null ? context.FindProperty(baseName + region) : property;
            if (target == null) return;

            string displayLabel = appendRegionSuffix ? $"{label} (Region {region})" : label;
            editor.BuiltinShaderPropertyDrawer(target, true, displayLabel);
        }

        private static bool TryGetBaseName(string propertyName, out string baseName)
        {
            if (propertyName.EndsWith("0", StringComparison.Ordinal))
            {
                baseName = propertyName.Substring(0, propertyName.Length - 1);
                return true;
            }

            baseName = null;
            return false;
        }
    }
}
