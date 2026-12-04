#if CORE_URP
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Sizzle.Toolkits.UI.RenderFeature
{
    /// <summary>
    /// UI Camera의 현재 컬러 버퍼(UI 렌더링 직전 화면)를 Dual Kawase 방식으로 블러하여
    /// <see cref="UIBlurSource"/>의 영속 텍스처에 기록하고 전역 셰이더 텍스처로 노출하는 RenderGraph 패스입니다.
    /// </summary>
    public sealed class UIBlurRenderPass : ScriptableRenderPass
    {
        private const int k_MaxIterations = 6;
        private const int k_PassDownsample = 0;
        private const int k_PassUpsample = 1;

        private static readonly Vector4 s_scaleBias = new Vector4(1f, 1f, 0f, 0f);

        private readonly TextureHandle[] m_levels = new TextureHandle[k_MaxIterations + 1];
        private readonly Vector2Int[] m_levelSizes = new Vector2Int[k_MaxIterations + 1];

        private UIBlurSource m_source;
        private UIBlurSettings m_settings;
        private Material m_material;
        private bool m_warnedBackBuffer;

        private sealed class BlitPassData
        {
            public TextureHandle Source;
            public Material Material;
            public int Pass;
            public Vector4 Parameters;
        }

        private sealed class GlobalPassData
        {
            public RTHandle Texture;
            public Color Tint;
            public Vector4 ColorParams;
        }

        public UIBlurRenderPass()
        {
            profilingSampler = new ProfilingSampler("Sizzle UI Blur");
            // 백버퍼에서 직접 샘플링할 수 없으므로 중간 텍스처 사용을 요청합니다.
            requiresIntermediateTexture = true;
        }

        internal void Setup(UIBlurSource source, UIBlurSettings settings, Material material, RenderPassEvent passEvent)
        {
            m_source = source;
            m_settings = settings;
            m_material = material;
            renderPassEvent = passEvent;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (m_source == null || m_settings == null || m_material == null)
                return;

            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();

            if (resourceData.isActiveTargetBackBuffer)
            {
                if (!m_warnedBackBuffer)
                {
                    m_warnedBackBuffer = true;
                    Debug.LogWarning("[UIBlurRenderPass] 카메라가 백버퍼에 직접 렌더링 중이라 블러 소스를 읽을 수 없습니다. " +
                                     "Renderer의 Intermediate Texture 설정을 'Always'로 변경하세요.");
                }
                return;
            }

            TextureHandle cameraColor = resourceData.activeColorTexture;
            if (!cameraColor.IsValid())
                return;

            RenderTextureDescriptor cameraDesc = cameraData.cameraTargetDescriptor;
            int downsample = Mathf.Max(1, m_settings.Downsample);
            int baseWidth = Mathf.Max(1, cameraDesc.width / downsample);
            int baseHeight = Mathf.Max(1, cameraDesc.height / downsample);

            GraphicsFormat format = cameraDesc.graphicsFormat;
            if (format == GraphicsFormat.None)
                format = SystemInfo.GetGraphicsFormat(DefaultFormat.LDR);

            m_source.EnsureBlurTexture(baseWidth, baseHeight, format);
            if (m_source.BlurTexture == null)
                return;

            TextureHandle blurTexture = renderGraph.ImportTexture(m_source.BlurTexture);

            int frame = Time.frameCount;
            if (!Application.isPlaying || m_source.ShouldUpdate(frame, m_settings.UpdateInterval))
            {
                RecordBlur(renderGraph, cameraColor, new Vector2Int(cameraDesc.width, cameraDesc.height), blurTexture, baseWidth, baseHeight, format);
                m_source.MarkUpdated(frame);
            }

            RecordGlobals(renderGraph, blurTexture);
        }

        private void RecordBlur(RenderGraph renderGraph, TextureHandle cameraColor, Vector2Int cameraSize,
                                TextureHandle destination, int baseWidth, int baseHeight, GraphicsFormat format)
        {
            int iterations = Mathf.Clamp(m_settings.Iterations, 1, k_MaxIterations);
            float offset = m_settings.Offset;

            // Level 0: 카메라 컬러 → 축소 (Downsample 필터)
            m_levelSizes[0] = new Vector2Int(baseWidth, baseHeight);
            m_levels[0] = CreateLevel(renderGraph, m_levelSizes[0], format, 0);
            AddBlitPass(renderGraph, "Sizzle UI Blur Down 0", cameraColor, m_levels[0], k_PassDownsample,
                        MakeParams(cameraSize, offset));

            // Downsample 체인
            for (int i = 1; i <= iterations; i++)
            {
                Vector2Int prev = m_levelSizes[i - 1];
                m_levelSizes[i] = new Vector2Int(Mathf.Max(1, prev.x / 2), Mathf.Max(1, prev.y / 2));
                m_levels[i] = CreateLevel(renderGraph, m_levelSizes[i], format, i);
                AddBlitPass(renderGraph, "Sizzle UI Blur Down", m_levels[i - 1], m_levels[i], k_PassDownsample,
                            MakeParams(prev, offset));
            }

            // Upsample 체인 (마지막은 영속 텍스처에 기록)
            for (int i = iterations - 1; i >= 0; i--)
            {
                TextureHandle target = i == 0 ? destination : m_levels[i];
                AddBlitPass(renderGraph, "Sizzle UI Blur Up", m_levels[i + 1], target, k_PassUpsample,
                            MakeParams(m_levelSizes[i + 1], offset));
            }
        }

        private void RecordGlobals(RenderGraph renderGraph, TextureHandle blurTexture)
        {
            using (var builder = renderGraph.AddUnsafePass<GlobalPassData>("Sizzle UI Blur Globals", out var passData, profilingSampler))
            {
                passData.Texture = m_source.BlurTexture;
                passData.Tint = m_settings.Tint;
                passData.ColorParams = new Vector4(m_settings.Saturation, m_settings.Brightness, 0f, 0f);

                builder.UseTexture(blurTexture, AccessFlags.Read);
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (GlobalPassData data, UnsafeGraphContext context) =>
                {
                    context.cmd.SetGlobalTexture(UIBlurShaderIDs.BlurTexture, data.Texture);
                    context.cmd.SetGlobalFloat(UIBlurShaderIDs.BlurAvailable, 1f);
                    context.cmd.SetGlobalColor(UIBlurShaderIDs.BlurTint, data.Tint);
                    context.cmd.SetGlobalVector(UIBlurShaderIDs.BlurColorParams, data.ColorParams);
                });
            }
        }

        private void AddBlitPass(RenderGraph renderGraph, string passName, TextureHandle source, TextureHandle destination,
                                 int shaderPass, Vector4 parameters)
        {
            using (var builder = renderGraph.AddRasterRenderPass<BlitPassData>(passName, out var passData, profilingSampler))
            {
                passData.Source = source;
                passData.Material = m_material;
                passData.Pass = shaderPass;
                passData.Parameters = parameters;

                builder.UseTexture(source, AccessFlags.Read);
                builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (BlitPassData data, RasterGraphContext context) =>
                {
                    // 동일 머티리얼로 여러 번 Blit하므로 패스별 파라미터는 커맨드 버퍼 순서가 보장되는 전역 값으로 전달합니다.
                    context.cmd.SetGlobalVector(UIBlurShaderIDs.KawaseParams, data.Parameters);
                    Blitter.BlitTexture(context.cmd, data.Source, s_scaleBias, data.Material, data.Pass);
                });
            }
        }

        private static TextureHandle CreateLevel(RenderGraph renderGraph, Vector2Int size, GraphicsFormat format, int index)
        {
            var desc = new TextureDesc(size.x, size.y)
            {
                format = format,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                clearBuffer = false,
                msaaSamples = MSAASamples.None,
                name = s_levelNames[index]
            };
            return renderGraph.CreateTexture(desc);
        }

        private static Vector4 MakeParams(Vector2Int sourceSize, float offset)
        {
            return new Vector4(1f / Mathf.Max(1, sourceSize.x), 1f / Mathf.Max(1, sourceSize.y), offset, 0f);
        }

        private static readonly string[] s_levelNames =
        {
            "_SizzleUIBlurLevel0", "_SizzleUIBlurLevel1", "_SizzleUIBlurLevel2", "_SizzleUIBlurLevel3",
            "_SizzleUIBlurLevel4", "_SizzleUIBlurLevel5", "_SizzleUIBlurLevel6"
        };
    }
}
#endif
