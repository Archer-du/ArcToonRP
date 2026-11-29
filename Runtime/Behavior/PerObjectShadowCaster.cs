using System;
using System.Collections.Generic;
using ArcToon.Rendering.Universal;
using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcToon.Behavior
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("ArcToon/Per Object Shadow Caster")]
    public sealed class PerObjectShadowCaster : MonoBehaviour
    {
        public readonly struct DrawCallEntry
        {
            public readonly Material Material;
            public readonly int SubMeshIndex;
            public readonly int PassIndex;

            public DrawCallEntry(Material material, int subMeshIndex, int passIndex)
            {
                Material = material;
                SubMeshIndex = subMeshIndex;
                PassIndex = passIndex;
            }
        }

        public sealed class CasterRendererEntry
        {
            public readonly Renderer Renderer;
            public readonly List<DrawCallEntry> DrawCalls;

            public CasterRendererEntry(Renderer renderer)
            {
                Renderer = renderer;
                DrawCalls = new List<DrawCallEntry>(4);
            }
        }

        private static readonly List<Material> s_SharedMaterialsScratch = new List<Material>(8);
        private static readonly Dictionary<Shader, int> s_ShadowCasterPassIndexCache = new Dictionary<Shader, int>(16);

        private readonly List<Renderer> m_AllRenderers = new List<Renderer>(16);
        private readonly List<CasterRendererEntry> m_ShadowRenderers = new List<CasterRendererEntry>(16);
        private readonly Dictionary<Renderer, uint> m_OriginalRenderingLayerMasks = new Dictionary<Renderer, uint>(16);

        private MaterialPropertyBlock m_PropertyBlock;
        private bool m_RenderersDirty = true;
        private bool m_HasCharacterLayerOverride;
        private uint m_AppliedCharacterLayerMask;

        public int CasterID { get; internal set; } = -1;

        public List<CasterRendererEntry> ShadowRenderers => m_ShadowRenderers;

        public Bounds WorldBounds { get; private set; }

        private void OnEnable()
        {
            m_RenderersDirty = true;
            PerObjectShadowCasterManager.Register(this);
            RefreshRenderersIfNeeded(force: true);
        }

        private void OnDisable()
        {
            RestoreCharacterLayerOverride();
            ClearCasterIdPropertyBlocks();
            PerObjectShadowCasterManager.Unregister(this);
            m_AllRenderers.Clear();
            m_ShadowRenderers.Clear();
            m_OriginalRenderingLayerMasks.Clear();
            m_RenderersDirty = true;
        }

        private void OnTransformChildrenChanged()
        {
            m_RenderersDirty = true;
        }

        public void MarkRenderersDirty()
        {
            m_RenderersDirty = true;
        }

        public bool PrepareForRendering(bool applyCharacterLayer, uint characterLayerMask)
        {
            RefreshRenderersIfNeeded(force: false);
            SyncCharacterLayerOverride(applyCharacterLayer, characterLayerMask);
            return RebuildShadowDrawListAndBounds();
        }

        internal void SyncCharacterLayerOverride(bool applyCharacterLayer, uint characterLayerMask)
        {
            if (!applyCharacterLayer || characterLayerMask == 0u)
            {
                if (m_HasCharacterLayerOverride)
                {
                    RestoreCharacterLayerOverride();
                }

                return;
            }

            if (m_HasCharacterLayerOverride && m_AppliedCharacterLayerMask == characterLayerMask)
            {
                // Ensure newly added renderers also receive the layer override.
                for (int i = 0; i < m_AllRenderers.Count; i++)
                {
                    ApplyLayerToRenderer(m_AllRenderers[i], characterLayerMask);
                }

                return;
            }

            if (m_HasCharacterLayerOverride)
            {
                RestoreCharacterLayerOverride();
            }

            for (int i = 0; i < m_AllRenderers.Count; i++)
            {
                ApplyLayerToRenderer(m_AllRenderers[i], characterLayerMask);
            }

            m_HasCharacterLayerOverride = true;
            m_AppliedCharacterLayerMask = characterLayerMask;
        }

        private void ApplyLayerToRenderer(Renderer renderer, uint characterLayerMask)
        {
            if (renderer == null)
            {
                return;
            }

            uint currentMask = renderer.renderingLayerMask;
            // Replace Default bit (bit 0) with the Character layer bit while preserving other custom layers.
            uint targetMask = (currentMask & ~1u) | characterLayerMask;
            if (currentMask == targetMask)
            {
                return;
            }

            if (!m_OriginalRenderingLayerMasks.ContainsKey(renderer))
            {
                m_OriginalRenderingLayerMasks.Add(renderer, currentMask);
            }

            renderer.renderingLayerMask = targetMask;
        }

        private void RestoreCharacterLayerOverride()
        {
            if (!m_HasCharacterLayerOverride)
            {
                return;
            }

            foreach (var pair in m_OriginalRenderingLayerMasks)
            {
                if (pair.Key != null)
                {
                    pair.Key.renderingLayerMask = pair.Value;
                }
            }

            m_OriginalRenderingLayerMasks.Clear();
            m_HasCharacterLayerOverride = false;
            m_AppliedCharacterLayerMask = 0u;
        }

        private void RefreshRenderersIfNeeded(bool force)
        {
            if (!force && !m_RenderersDirty)
            {
                for (int i = 0; i < m_AllRenderers.Count; i++)
                {
                    if (m_AllRenderers[i] == null)
                    {
                        m_RenderersDirty = true;
                        break;
                    }
                }
            }

            if (!m_RenderersDirty)
            {
                return;
            }

            m_AllRenderers.Clear();
            GetComponentsInChildren(true, m_AllRenderers);
            ApplyCasterIdPropertyBlocks();
            m_RenderersDirty = false;
        }

        private void ApplyCasterIdPropertyBlocks()
        {
            m_PropertyBlock ??= new MaterialPropertyBlock();

            for (int i = 0; i < m_AllRenderers.Count; i++)
            {
                Renderer renderer = m_AllRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                renderer.GetPropertyBlock(m_PropertyBlock);
                m_PropertyBlock.SetFloat(InternalShader.PropertyID.PerObjectShadowCasterID, CasterID);
                renderer.SetPropertyBlock(m_PropertyBlock);
            }
        }

        private void ClearCasterIdPropertyBlocks()
        {
            if (m_AllRenderers.Count == 0)
            {
                return;
            }

            m_PropertyBlock ??= new MaterialPropertyBlock();
            for (int i = 0; i < m_AllRenderers.Count; i++)
            {
                Renderer renderer = m_AllRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                renderer.GetPropertyBlock(m_PropertyBlock);
                m_PropertyBlock.SetFloat(InternalShader.PropertyID.PerObjectShadowCasterID, -1f);
                renderer.SetPropertyBlock(m_PropertyBlock);
            }
        }

        private bool RebuildShadowDrawListAndBounds()
        {
            m_ShadowRenderers.Clear();
            bool hasBounds = false;
            Bounds combinedBounds = default;

            for (int i = 0; i < m_AllRenderers.Count; i++)
            {
                Renderer renderer = m_AllRenderers[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy ||
                    renderer.shadowCastingMode == ShadowCastingMode.Off)
                {
                    continue;
                }

                s_SharedMaterialsScratch.Clear();
                renderer.GetSharedMaterials(s_SharedMaterialsScratch);

                CasterRendererEntry entry = null;
                for (int subMesh = 0; subMesh < s_SharedMaterialsScratch.Count; subMesh++)
                {
                    Material material = s_SharedMaterialsScratch[subMesh];
                    if (material == null || !material.GetShaderPassEnabled("ShadowCaster"))
                    {
                        continue;
                    }

                    int passIndex = FindShadowCasterPassIndex(material.shader);
                    if (passIndex < 0)
                    {
                        continue;
                    }

                    entry ??= new CasterRendererEntry(renderer);
                    entry.DrawCalls.Add(new DrawCallEntry(material, subMesh, passIndex));
                }

                if (entry == null)
                {
                    continue;
                }

                m_ShadowRenderers.Add(entry);

                if (!hasBounds)
                {
                    combinedBounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(renderer.bounds);
                }
            }

            WorldBounds = combinedBounds;
            return hasBounds;
        }

        private static int FindShadowCasterPassIndex(Shader shader)
        {
            if (shader == null)
            {
                return -1;
            }

            if (s_ShadowCasterPassIndexCache.TryGetValue(shader, out int cachedIndex))
            {
                return cachedIndex;
            }

            int foundIndex = -1;
            int passCount = shader.passCount;
            for (int i = 0; i < passCount; i++)
            {
                if (shader.FindPassTagValue(i, InternalShader.TagId.LightMode) == InternalShader.TagId.ShadowCaster)
                {
                    foundIndex = i;
                    break;
                }
            }

            s_ShadowCasterPassIndexCache[shader] = foundIndex;
            return foundIndex;
        }
    }
}
