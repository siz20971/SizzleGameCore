using UnityEngine;

namespace Sizzle.Toolkits.UI.RenderFeature
{
    /// <summary>
    /// UI 배경 블러의 전역 설정을 보관하는 싱글톤 ScriptableObject입니다.
    /// <para>
    /// <c>Resources/SizzleUIBlurSettings.asset</c> 경로에서 로드되며, 에디터에서는 에셋이 없을 경우
    /// <c>Assets/Settings/Resources/SizzleUIBlurSettings.asset</c>에 자동 생성됩니다.
    /// (Project Settings &gt; Sizzle &gt; UI Blur 에서 편집)
    /// </para>
    /// </summary>
    public sealed class UIBlurSettings : ScriptableObject
    {
        /// <summary> Resources.Load에 사용되는 경로 (확장자 제외) </summary>
        public const string ResourcesPath = "SizzleUIBlurSettings";
        /// <summary> 에디터 자동 생성 시 기본 에셋 경로 </summary>
        public const string DefaultAssetPath = "Assets/Settings/Resources/SizzleUIBlurSettings.asset";
        /// <summary> 블러 처리용 셰이더 이름 </summary>
        public const string BlurShaderName = "Hidden/Sizzle/UI/BlurKawase";
        /// <summary> 블러 패널(Graphic)용 셰이더 이름 </summary>
        public const string PanelShaderName = "Sizzle/UI/BlurPanel";

        [Header("Blur Strength")]
        [Tooltip("최초 축소 배율. 높을수록 저렴하고 더 흐려집니다.")]
        [SerializeField, Range(1, 8)] private int m_downsample = 2;

        [Tooltip("Dual Kawase 반복 횟수. 높을수록 블러 반경이 넓어집니다.")]
        [SerializeField, Range(1, 6)] private int m_iterations = 3;

        [Tooltip("샘플링 오프셋 배율. 블러 강도를 미세 조정합니다.")]
        [SerializeField, Range(0.5f, 4f)] private float m_offset = 1f;

        [Header("Color Style")]
        [Tooltip("블러 결과에 곱해지는 전역 Tint 색상. Alpha는 Tint 적용 강도(0=미적용, 1=완전 곱셈)입니다.")]
        [SerializeField] private Color m_tint = new Color(1f, 1f, 1f, 1f);

        [Tooltip("블러 결과의 채도 (0=흑백, 1=원본)")]
        [SerializeField, Range(0f, 2f)] private float m_saturation = 1f;

        [Tooltip("블러 결과의 밝기 배율")]
        [SerializeField, Range(0f, 2f)] private float m_brightness = 1f;

        [Header("Performance")]
        [Tooltip("블러 텍스처 갱신 간격(프레임). 1=매 프레임, 2=2프레임마다 1회 ...")]
        [SerializeField, Range(1, 10)] private int m_updateInterval = 1;

        [Header("Resources (자동 설정)")]
        [Tooltip("블러 처리용 셰이더 (빌드 포함 보장을 위해 참조)")]
        [SerializeField] private Shader m_blurShader;

        [Tooltip("UIBlurPanel이 Graphic에 할당하는 공유 머티리얼 (설정 에셋의 서브 에셋)")]
        [SerializeField] private Material m_panelMaterial;

        private static UIBlurSettings s_instance;
        private static bool s_warnedMissing;

        /// <summary> 최초 축소 배율 (1~8) </summary>
        public int Downsample { get => m_downsample; set => m_downsample = Mathf.Clamp(value, 1, 8); }
        /// <summary> Kawase 반복 횟수 (1~6) </summary>
        public int Iterations { get => m_iterations; set => m_iterations = Mathf.Clamp(value, 1, 6); }
        /// <summary> 샘플링 오프셋 배율 </summary>
        public float Offset { get => m_offset; set => m_offset = Mathf.Clamp(value, 0.5f, 4f); }
        /// <summary> 전역 Tint 색상 (Alpha = 적용 강도) </summary>
        public Color Tint { get => m_tint; set => m_tint = value; }
        /// <summary> 채도 </summary>
        public float Saturation { get => m_saturation; set => m_saturation = Mathf.Clamp(value, 0f, 2f); }
        /// <summary> 밝기 배율 </summary>
        public float Brightness { get => m_brightness; set => m_brightness = Mathf.Clamp(value, 0f, 2f); }
        /// <summary> 블러 갱신 간격(프레임) </summary>
        public int UpdateInterval { get => m_updateInterval; set => m_updateInterval = Mathf.Clamp(value, 1, 10); }

        /// <summary> 블러 처리용 셰이더 </summary>
        public Shader BlurShader
        {
            get
            {
                if (m_blurShader == null)
                    m_blurShader = Shader.Find(BlurShaderName);
                return m_blurShader;
            }
            internal set => m_blurShader = value;
        }

        /// <summary> 블러 패널 공유 머티리얼 </summary>
        public Material PanelMaterial
        {
            get
            {
                if (m_panelMaterial == null)
                {
                    Shader shader = Shader.Find(PanelShaderName);
                    if (shader != null)
                    {
                        m_panelMaterial = new Material(shader)
                        {
                            name = "SizzleUIBlurPanel (Runtime)",
                            hideFlags = HideFlags.DontSave
                        };
                    }
                }
                return m_panelMaterial;
            }
            internal set => m_panelMaterial = value;
        }

        /// <summary> 실제 에셋 파일에서 로드된 인스턴스인지 여부 (false면 임시 기본값 인스턴스) </summary>
        public bool IsPersistent { get; private set; }

        /// <summary>
        /// 전역 설정 인스턴스. 에셋이 없으면 기본값 임시 인스턴스를 반환하고 경고를 1회 출력합니다.
        /// </summary>
        public static UIBlurSettings Instance
        {
            get
            {
                if (s_instance != null)
                    return s_instance;

                s_instance = Resources.Load<UIBlurSettings>(ResourcesPath);
                if (s_instance != null)
                {
                    s_instance.IsPersistent = true;
                    return s_instance;
                }

                if (!s_warnedMissing)
                {
                    s_warnedMissing = true;
                    Debug.LogWarning($"[UIBlurSettings] 'Resources/{ResourcesPath}.asset'을 찾을 수 없어 기본값을 사용합니다. " +
                                     "빌드에서 셰이더가 누락될 수 있으므로 에디터에서 설정 에셋을 생성하세요.");
                }

                s_instance = CreateInstance<UIBlurSettings>();
                s_instance.name = "SizzleUIBlurSettings (Default)";
                s_instance.hideFlags = HideFlags.DontSave;
                s_instance.IsPersistent = false;
                return s_instance;
            }
        }

        /// <summary>
        /// 캐시된 인스턴스를 폐기하고 다음 접근 시 다시 로드하도록 합니다. (에디터 자동 생성 직후 사용)
        /// </summary>
        public static void ReloadInstance()
        {
            if (s_instance != null && !s_instance.IsPersistent)
            {
                if (s_instance.m_panelMaterial != null && s_instance.m_panelMaterial.hideFlags == HideFlags.DontSave)
                    DestroyImmediate(s_instance.m_panelMaterial);
                DestroyImmediate(s_instance);
            }
            s_instance = null;
            s_warnedMissing = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_instance = null;
            s_warnedMissing = false;
        }
    }
}
