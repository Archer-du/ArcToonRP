using System.Collections.Generic;
using UnityEditor;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public sealed class RoughnessValueControl : IPropertyControl
    {
        private const int SmoothnessValue = 1;

        private readonly string roughnessSourcePropertyName;

        public RoughnessValueControl(string roughnessSourcePropertyName)
        {
            this.roughnessSourcePropertyName = roughnessSourcePropertyName;
        }

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            MaterialProperty source = context != null ? context.FindProperty(roughnessSourcePropertyName) : null;
            string valueLabel = source != null && !source.hasMixedValue && source.intValue == SmoothnessValue
                ? "Smoothness"
                : "Roughness";
            editor.DefaultShaderPropertyDrawer(property, true, valueLabel);
        }
    }
}
