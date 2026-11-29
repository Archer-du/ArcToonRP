using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI.Controls
{
    public sealed class BitMask8Control : IPropertyControl
    {
        private const float BitButtonWidth = 15f;
        private const float BitButtonSpacing = 1f;
        private const float BitGroupWidth = BitButtonWidth + BitButtonSpacing;

        private static GUIStyle bitButtonStyle;

        public IEnumerable<string> GetConsumedPropertyNames(MaterialProperty property)
        {
            yield break;
        }

        public void Draw(MaterialEditor editor, MaterialProperty property, string label, ShaderGUIContext context)
        {
            int currentValue = (int)property.floatValue;

            Rect lineRect = EditorGUILayout.GetControlRect(true, EditorGUIUtility.singleLineHeight);
            Rect labelRect = new Rect(lineRect.x, lineRect.y, EditorGUIUtility.labelWidth, lineRect.height);
            EditorGUI.LabelField(labelRect, label);

            if (property.hasMixedValue)
            {
                Rect mixedRect = new Rect(
                    labelRect.xMax, lineRect.y,
                    lineRect.width - labelRect.width, lineRect.height);
                EditorGUI.LabelField(mixedRect, "— (mixed)");
                return;
            }

            GUIStyle style = GetBitButtonStyle();
            float startX = labelRect.xMax + 4f;

            EditorGUI.BeginChangeCheck();
            int newValue = currentValue;
            for (int bit = 7; bit >= 0; bit--)
            {
                float offsetX = startX + (7 - bit) * BitGroupWidth;
                Rect toggleRect = new Rect(offsetX, lineRect.y + 1f, BitButtonWidth, 14f);

                bool isOn = (currentValue & (1 << bit)) != 0;
                bool toggled = GUI.Toggle(toggleRect, isOn, isOn ? "1" : "0", style);
                if (toggled != isOn)
                {
                    if (toggled) newValue |= (1 << bit);
                    else newValue &= ~(1 << bit);
                }
            }

            float valueX = startX + 8 * BitGroupWidth + 8f;
            Rect valueRect = new Rect(valueX, lineRect.y, 50f, lineRect.height);
            EditorGUI.LabelField(valueRect, $"= {newValue}");

            if (EditorGUI.EndChangeCheck() && newValue != currentValue)
            {
                editor.RegisterPropertyChangeUndo(label);
                property.floatValue = newValue;
            }
        }

        private static GUIStyle GetBitButtonStyle()
        {
            if (bitButtonStyle == null)
            {
                bitButtonStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    fontSize = 9,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0),
                    fixedHeight = 14f,
                    fixedWidth = BitButtonWidth,
                    alignment = TextAnchor.MiddleCenter,
                };
            }

            return bitButtonStyle;
        }
    }
}
