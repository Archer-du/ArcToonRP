using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcToon.Rendering.Universal
{
    // Central debug view state and Unity Rendering Debugger panel registration.
    // Panel registration is stripped in release builds; state remains at DebugViewMode.None.
    public static class DebugViewManager
    {
        private const string k_PanelName = "ArcToon";

        // Matches _RegionDebugColors in ShaderLibrary/RegionID.hlsl.
        public static readonly Color[] RegionDebugColors =
        {
            new Color(1.0f, 0.2f, 0.2f, 1.0f), // 0: red
            new Color(0.2f, 1.0f, 0.2f, 1.0f), // 1: green
            new Color(0.2f, 0.4f, 1.0f, 1.0f), // 2: blue
            new Color(1.0f, 1.0f, 0.2f, 1.0f), // 3: yellow
            new Color(1.0f, 0.2f, 1.0f, 1.0f), // 4: magenta
            new Color(0.2f, 1.0f, 1.0f, 1.0f), // 5: cyan
            new Color(1.0f, 0.6f, 0.2f, 1.0f), // 6: orange
            new Color(0.6f, 0.2f, 1.0f, 1.0f), // 7: purple
        };

        private static DebugViewMode s_Mode = DebugViewMode.None;
        private static bool s_Initialized;

        public static DebugViewMode Mode
        {
            get => s_Mode;
            set => s_Mode = value;
        }

        public static bool IsActive => s_Mode != DebugViewMode.None;

        public static bool IsSurfaceDebugActive => s_Mode != DebugViewMode.None;

        [Conditional("DEVELOPMENT_BUILD"), Conditional("UNITY_EDITOR")]
        public static void Initialize()
        {
            if (s_Initialized)
            {
                return;
            }

            DebugUI.Panel panel = DebugManager.instance.GetPanel(k_PanelName, createIfNull: true);
            panel.children.Clear();

            panel.children.Add(new DebugUI.EnumField
            {
                displayName = "Debug View Mode",
                tooltip = "Visualize surface geometry, normals, face proxy weights, or region IDs after post-processing.",
                autoEnum = typeof(DebugViewMode),
                getter = static () => (int)s_Mode,
                setter = static value => s_Mode = (DebugViewMode)value,
                getIndex = static () => (int)s_Mode,
                setIndex = static value => s_Mode = (DebugViewMode)value,
            });

            var legendFoldout = new DebugUI.Foldout
            {
                displayName = "Region ID Legend",
                opened = true,
                isHiddenCallback = static () => s_Mode != DebugViewMode.RegionID,
            };

            for (int i = 0; i < RegionDebugColors.Length; i++)
            {
                int index = i;
                Color swatchColor = RegionDebugColors[i];
                legendFoldout.children.Add(new DebugUI.ColorField
                {
                    displayName = $"Region {index}",
                    hdr = false,
                    showAlpha = false,
                    getter = () => swatchColor,
                    setter = static _ => { },
                });
            }

            panel.children.Add(legendFoldout);
            s_Initialized = true;
        }

        [Conditional("DEVELOPMENT_BUILD"), Conditional("UNITY_EDITOR")]
        public static void Cleanup()
        {
            if (!s_Initialized)
            {
                return;
            }

            DebugManager.instance.RemovePanel(k_PanelName);
            s_Initialized = false;
        }
    }
}
