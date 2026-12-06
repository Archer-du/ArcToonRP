using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    public sealed class ArcToonCoreFeature : ScriptableRendererFeature
    {
        [SerializeField]
        private PerObjectShadowSettings m_PerObjectShadowSettings = new PerObjectShadowSettings();

        private DirectionalLightPass m_DirectionalLightPass;
        private MainLightShadowSplitPass m_MainLightShadowSplitPass;
        private PerObjectShadowPass m_PerObjectShadowPass;
        private TransparentDepthPass m_TransparentDepthPass;
        private FringeShadowDepthPass m_FringeShadowDepthPass;
        private ForwardCorePass m_ForwardCorePass;
        private GeometryOutlinePass m_OutlinePass;
        private TransparentPass m_TransparentPass;
        private DebugViewPass m_DebugViewPass;

        public PerObjectShadowSettings PerObjectShadowSettings => m_PerObjectShadowSettings;

        public override void Create()
        {
            m_PerObjectShadowSettings ??= new PerObjectShadowSettings();

            m_DirectionalLightPass = new DirectionalLightPass();
            m_MainLightShadowSplitPass = new MainLightShadowSplitPass(m_PerObjectShadowSettings);
            m_PerObjectShadowPass = new PerObjectShadowPass(m_PerObjectShadowSettings);
            m_TransparentDepthPass = new TransparentDepthPass();
            m_FringeShadowDepthPass = new FringeShadowDepthPass();
            m_ForwardCorePass = new ForwardCorePass();
            m_OutlinePass = new GeometryOutlinePass();
            m_TransparentPass = new TransparentPass();
            m_DebugViewPass = new DebugViewPass();

            DebugViewManager.Initialize();

            RenderPipelineManager.beginContextRendering -= OnBeginContextRendering;
            RenderPipelineManager.beginContextRendering += OnBeginContextRendering;
        }

        private void OnBeginContextRendering(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (isActive)
            {
                CharacterRenderContextManager.SyncAllContexts();
            }

            if (m_PerObjectShadowSettings == null)
            {
                return;
            }

            PerObjectShadowCasterManager.SyncCharacterLayers(
                isActive && m_PerObjectShadowSettings.enabled,
                m_PerObjectShadowSettings.autoAssignCharacterLayer,
                m_PerObjectShadowSettings.ResolveCharacterLayerMask());
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraType cameraType = renderingData.cameraData.cameraType;
            bool isDebugCamera = cameraType == CameraType.Game || cameraType == CameraType.SceneView;
            if (isDebugCamera && DebugViewManager.IsSurfaceDebugActive)
            {
                renderer.EnqueuePass(m_DebugViewPass);
                return;
            }

            renderer.EnqueuePass(m_DirectionalLightPass);
            renderer.EnqueuePass(m_MainLightShadowSplitPass);
            renderer.EnqueuePass(m_PerObjectShadowPass);
            renderer.EnqueuePass(m_TransparentDepthPass);
            renderer.EnqueuePass(m_FringeShadowDepthPass);
            renderer.EnqueuePass(m_ForwardCorePass);
            renderer.EnqueuePass(m_OutlinePass);
            renderer.EnqueuePass(m_TransparentPass);

            if (isDebugCamera && DebugViewManager.IsActive)
            {
                renderer.EnqueuePass(m_DebugViewPass);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RenderPipelineManager.beginContextRendering -= OnBeginContextRendering;
                PerObjectShadowCasterManager.SyncCharacterLayers(false, false, 0u);
                DebugViewManager.Cleanup();
                m_TransparentPass?.Dispose();
                m_DebugViewPass?.Dispose();
            }
        }
    }
}
