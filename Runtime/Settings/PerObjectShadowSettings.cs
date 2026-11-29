using System;
using UnityEngine;

namespace ArcToon.Rendering.Universal
{
    [Serializable]
    public sealed class PerObjectShadowSettings
    {
        public const int MaxSupportedCasters = 16;
        public const string DefaultCharacterLayerName = "Character";

        public enum AtlasResolution
        {
            _512 = 512,
            _1024 = 1024,
            _2048 = 2048,
            _4096 = 4096,
        }

        public bool enabled = true;

        public AtlasResolution atlasResolution = AtlasResolution._2048;

        [Range(1, MaxSupportedCasters)]
        public int maxCasters = MaxSupportedCasters;

        [Min(0.1f)]
        public float maxDistance = 50f;

        [Range(0f, 4f)]
        public float depthBiasScale = 1f;

        [Range(0f, 4f)]
        public float normalBiasScale = 1f;

        public RenderingLayerMask characterRenderingLayer = 1u << 8;

        public bool autoAssignCharacterLayer = true;

        public uint ResolveCharacterLayerMask()
        {
            uint mask = (uint)characterRenderingLayer;
            if (mask != 0u)
            {
                return mask;
            }

            int layerIndex = RenderingLayerMask.NameToRenderingLayer(DefaultCharacterLayerName);
            return layerIndex >= 0 ? (1u << layerIndex) : 0u;
        }
    }
}
