using UnityEditor;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI
{
    public class ShaderGUIContext
    {
        private MaterialProperty[] properties;

        public MaterialProperty[] Properties => properties;
        public int SelectedRegion;

        public void SetProperties(MaterialProperty[] properties)
        {
            this.properties = properties;
        }

        public MaterialProperty FindProperty(string name)
        {
            if (properties == null) return null;

            foreach (var property in properties)
            {
                if (property != null && property.name == name) return property;
            }
            return null;
        }

        public void Reset()
        {
            SelectedRegion = 0;
        }
    }
}
