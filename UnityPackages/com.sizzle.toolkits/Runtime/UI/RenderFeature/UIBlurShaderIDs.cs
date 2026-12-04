using UnityEngine;

namespace Sizzle.Toolkits.UI.RenderFeature
{
    /// <summary>
    /// UI 배경 블러에서 사용하는 셰이더 프로퍼티 ID 상수 모음입니다.
    /// </summary>
    public static class UIBlurShaderIDs
    {
        /// <summary> 블러 결과 전역 텍스처 </summary>
        public static readonly int BlurTexture = Shader.PropertyToID("_SizzleUIBlurTexture");
        /// <summary> 블러 결과 사용 가능 여부 (0/1) </summary>
        public static readonly int BlurAvailable = Shader.PropertyToID("_SizzleUIBlurAvailable");
        /// <summary> 전역 Tint 색상 (Alpha = 적용 강도) </summary>
        public static readonly int BlurTint = Shader.PropertyToID("_SizzleUIBlurTint");
        /// <summary> 색상 파라미터 (x: Saturation, y: Brightness) </summary>
        public static readonly int BlurColorParams = Shader.PropertyToID("_SizzleUIBlurColorParams");
        /// <summary> Kawase 패스 파라미터 (xy: 소스 텍셀 크기, z: 오프셋) </summary>
        public static readonly int KawaseParams = Shader.PropertyToID("_SizzleKawaseParams");

        /// <summary>
        /// 블러 결과를 사용할 수 없음을 전역으로 알립니다. (패널은 Tint 단색 대체 표시)
        /// </summary>
        public static void ClearGlobals()
        {
            Shader.SetGlobalFloat(BlurAvailable, 0f);
            Shader.SetGlobalTexture(BlurTexture, Texture2D.grayTexture);
        }
    }
}
