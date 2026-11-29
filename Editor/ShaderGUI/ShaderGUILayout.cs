using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcToon.Rendering.Universal.Editor.ShaderGUI
{
    public static class ShaderGUILayout
    {
        public static Material[] GetTargetMaterials(UnityEngine.Object[] targets)
        {
            if (targets == null || targets.Length == 0) return Array.Empty<Material>();

            var materials = new List<Material>(targets.Length);
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] is Material material)
                {
                    materials.Add(material);
                }
            }

            return materials.ToArray();
        }

        public static void PredicateMaterialArrayBoolProperty(
            Material[] materials,
            Func<Material, bool> predicate,
            out bool hasMixedValue,
            out bool consistentValue)
        {
            hasMixedValue = false;
            bool firstOrOnlyValue = predicate(materials[0]);
            for (int i = 1; i < materials.Length; i++)
            {
                if (predicate(materials[i]) != firstOrOnlyValue)
                {
                    hasMixedValue = true;
                    break;
                }
            }

            consistentValue = !hasMixedValue && firstOrOnlyValue;
        }
    }
}
