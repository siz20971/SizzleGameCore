#if CORE_URP
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sizzle.Toolkits.UI.RenderFeature
{
    /// <summary>
    /// UGUI 배경 블러용 ScriptableRendererFeature입니다.
    /// <para>
    /// UI Camera가 사용하는 Universal Renderer Data에 추가하세요.
    /// <see cref="UIBlurSource"/>가 붙은 Game 카메라에서, 활성 <see cref="UIBlurPanel"/>이 하나 이상 있을 때만 실행됩니다.
    /// </para>
    /// RenderGraph 전용입니다. (Compatibility Mode 미지원)
    /// </summary>
    [DisallowMultipleRendererFeature("Sizzle UI Blur")]
    public sealed class UIBlurRendererFeature : ScriptableRendererFeature
    {
        [Tooltip("블러 소스를 캡처하는 시점. UI(Screen Space - Camera)는 Transparent 큐에서 그려지므로 기본값 사용을 권장합니다.")]
        [SerializeField] private RenderPassEvent m_renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;

        private UIBlurRenderPass m_pass;
        private Material m_material;

        /// <summary> 블러 소스 캡처 시점 </summary>
        public RenderPassEvent RenderPassEvent
        {
            get => m_renderPassEvent;
            set => m_renderPassEvent = value;
        }

        public override void Create()
        {
            m_pass = new UIBlurRenderPass();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (UIBlurRegistry.ActivePanelCount == 0)
                return;

            Camera camera = renderingData.cameraData.camera;
            if (camera == null || camera.cameraType != CameraType.Game)
                return;

            if (!camera.TryGetComponent(out UIBlurSource source) || !source.isActiveAndEnabled)
                return;

            UIBlurSettings settings = UIBlurSettings.Instance;
            if (!EnsureMaterial(settings.BlurShader))
                return;

            m_pass.Setup(source, settings, m_material, m_renderPassEvent);
            renderer.EnqueuePass(m_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(m_material);
            m_material = null;
        }

        private bool EnsureMaterial(Shader shader)
        {
            if (shader == null)
                return false;

            if (m_material != null && m_material.shader == shader)
                return true;

            CoreUtils.Destroy(m_material);
            m_material = CoreUtils.CreateEngineMaterial(shader);
            return m_material != null;
        }
    }
}
#endif
