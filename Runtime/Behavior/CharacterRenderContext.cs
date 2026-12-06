using System.Collections.Generic;
using ArcToon.Rendering.Universal;
using UnityEngine;

namespace ArcToon.Behavior
{
    // Per-character rendering context hub. Owns child renderer discovery and unified
    // MaterialPropertyBlock updates synchronized once per render via beginContextRendering.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("ArcToon/Character Render Context")]
    public sealed class CharacterRenderContext : MonoBehaviour
    {
        [SerializeField]
        private HeadReferenceSettings m_HeadReference = new HeadReferenceSettings();

        private readonly List<Renderer> m_Renderers = new List<Renderer>(16);
        private MaterialPropertyBlock m_PropertyBlock;
        private bool m_RenderersDirty = true;

        public HeadReferenceSettings HeadReference => m_HeadReference;

        public bool TryGetHeadWorldFrame(out HeadFrameData frame)
        {
            if (m_HeadReference == null)
            {
                frame = default;
                return false;
            }

            return m_HeadReference.TryResolveWorldFrame(out frame);
        }

        private void OnEnable()
        {
            m_HeadReference ??= new HeadReferenceSettings();
            m_RenderersDirty = true;
            CharacterRenderContextManager.Register(this);
        }

        private void OnDisable()
        {
            ApplyHeadFrame(default);
            CharacterRenderContextManager.Unregister(this);
            m_Renderers.Clear();
            m_RenderersDirty = true;
        }

        private void OnTransformChildrenChanged()
        {
            m_RenderersDirty = true;
        }

        private void OnValidate()
        {
            if (m_HeadReference != null)
            {
                m_HeadReference.ellipsoidRadii = new Vector3(
                    Mathf.Max(m_HeadReference.ellipsoidRadii.x, HeadReferenceSettings.MinEllipsoidRadius),
                    Mathf.Max(m_HeadReference.ellipsoidRadii.y, HeadReferenceSettings.MinEllipsoidRadius),
                    Mathf.Max(m_HeadReference.ellipsoidRadii.z, HeadReferenceSettings.MinEllipsoidRadius));
            }
        }

        public void SyncForRendering()
        {
            RefreshRenderersIfNeeded();

            HeadFrameData headFrame = default;
            if (m_HeadReference != null)
            {
                m_HeadReference.TryResolveWorldFrame(out headFrame);
            }

            ApplyHeadFrame(headFrame);
        }

        private void ApplyHeadFrame(HeadFrameData frame)
        {
            if (m_Renderers.Count == 0)
            {
                return;
            }

            m_PropertyBlock ??= new MaterialPropertyBlock();
            for (int i = 0; i < m_Renderers.Count; i++)
            {
                Renderer renderer = m_Renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                // Read-modify-write preserves properties owned by other components (e.g. PerObjectShadowCaster).
                renderer.GetPropertyBlock(m_PropertyBlock);
                frame.WriteToPropertyBlock(m_PropertyBlock);
                renderer.SetPropertyBlock(m_PropertyBlock);
            }
        }

        private void RefreshRenderersIfNeeded()
        {
            if (!m_RenderersDirty)
            {
                for (int i = 0; i < m_Renderers.Count; i++)
                {
                    if (m_Renderers[i] == null)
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

            m_Renderers.Clear();
            GetComponentsInChildren(true, m_Renderers);
            m_RenderersDirty = false;
        }
    }
}
