using System.Collections.Generic;
using UnityEditor;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public interface IPropertyControl
    {
        IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property);

        void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context);
    }
}
