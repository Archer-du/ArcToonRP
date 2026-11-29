using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public sealed class Vector2Control : IPropertyControl
    {
        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            Vector4 raw = property.vectorValue;
            var current = new Vector2(raw.x, raw.y);

            EditorGUI.showMixedValue = property.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            Vector2 next = EditorGUILayout.Vector2Field(new GUIContent(label), current);
            if (EditorGUI.EndChangeCheck())
            {
                property.vectorValue = new Vector4(next.x, next.y, 0f, 0f);
            }
            EditorGUI.showMixedValue = false;
        }
    }

    public sealed class Vector2SignControl : IPropertyControl
    {
        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            Vector4 raw = property.vectorValue;
            var current = new Vector2Int(raw.x < 0f ? -1 : 1, raw.y < 0f ? -1 : 1);

            EditorGUI.showMixedValue = property.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            Vector2Int next = EditorGUILayout.Vector2IntField(new GUIContent(label), current);
            if (EditorGUI.EndChangeCheck())
            {
                int signX = next.x < 0 ? -1 : 1;
                int signY = next.y < 0 ? -1 : 1;
                property.vectorValue = new Vector4(signX, signY, 0f, 0f);
            }
            EditorGUI.showMixedValue = false;
        }
    }

    public sealed class Vector3Control : IPropertyControl
    {
        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            Vector4 raw = property.vectorValue;
            var current = new Vector3(raw.x, raw.y, raw.z);

            EditorGUI.showMixedValue = property.hasMixedValue;
            EditorGUI.BeginChangeCheck();
            Vector3 next = EditorGUILayout.Vector3Field(label, current);
            if (EditorGUI.EndChangeCheck())
            {
                property.vectorValue = new Vector4(next.x, next.y, next.z, 0f);
            }
            EditorGUI.showMixedValue = false;
        }
    }
}
