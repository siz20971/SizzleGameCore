using UnityEngine;

#if CORE_URP
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
#endif

namespace Sizzle.Toolkits.UI.RenderFeature
{
    /// <summary>
    /// UI 배경 블러의 소스 카메라(UI Camera)임을 지정하는 컴포넌트입니다.
    /// <para>
    /// <see cref="UIBlurRendererFeature"/>는 이 컴포넌트가 붙은 카메라에서만 실행되며,
    /// UI가 그려지기 직전의 화면(Base Camera 결과)을 블러하여 카메라별 영속 텍스처에 보관합니다.
    /// </para>
    /// 권장 구성: Base Camera의 Overlay 스택에 포함된 UI 전용 카메라 + <c>Screen Space - Camera</c> Canvas.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    [AddComponentMenu("Sizzle/UI/UI Blur Source")]
    public sealed class UIBlurSource : MonoBehaviour
    {
        private Camera m_camera;

        /// <summary> 소스 카메라 </summary>
        public Camera Camera
        {
            get
            {
                if (m_camera == null)
                    TryGetComponent(out m_camera);
                return m_camera;
            }
        }

#if CORE_URP
        private RenderTexture m_blurRT;
        private RTHandle m_blurTexture;
        private int m_lastUpdateFrame = -1;

        /// <summary> 블러 결과 영속 텍스처 (없으면 null) </summary>
        public RTHandle BlurTexture => m_blurTexture;

        /// <summary>
        /// 지정한 크기/포맷의 블러 텍스처를 확보합니다. 재할당이 발생하면 true를 반환합니다.
        /// </summary>
        internal bool EnsureBlurTexture(int width, int height, GraphicsFormat format)
        {
            if (m_blurRT != null && m_blurTexture != null &&
                m_blurRT.width == width && m_blurRT.height == height && m_blurRT.graphicsFormat == format)
                return false;

            ReleaseTexture();

            var desc = new RenderTextureDescriptor(width, height, format, GraphicsFormat.None)
            {
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false
            };

            m_blurRT = new RenderTexture(desc)
            {
                name = "_SizzleUIBlurTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            m_blurRT.Create();
            m_blurTexture = RTHandles.Alloc(m_blurRT);

            m_lastUpdateFrame = -1;
            return true;
        }

        /// <summary> 이번 프레임에 블러를 다시 계산해야 하는지 여부 </summary>
        internal bool ShouldUpdate(int frame, int interval)
        {
            return m_lastUpdateFrame < 0 || frame - m_lastUpdateFrame >= Mathf.Max(1, interval) || frame < m_lastUpdateFrame;
        }

        internal void MarkUpdated(int frame)
        {
            m_lastUpdateFrame = frame;
        }

        private void ReleaseTexture()
        {
            // 외부 RenderTexture를 감싼 핸들이므로 텍스처 수명은 직접 관리합니다.
            m_blurTexture = null;

            if (m_blurRT != null)
            {
                m_blurRT.Release();
                CoreUtils.Destroy(m_blurRT);
            }
            m_blurRT = null;
            m_lastUpdateFrame = -1;
        }
#endif

        private void OnDisable()
        {
#if CORE_URP
            ReleaseTexture();
#endif
            UIBlurShaderIDs.ClearGlobals();
        }
    }
}
