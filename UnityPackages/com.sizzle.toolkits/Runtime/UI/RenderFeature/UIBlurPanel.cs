using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sizzle.Toolkits.UI.RenderFeature
{
    /// <summary>
    /// 같은 GameObject의 <see cref="Graphic"/> 영역 뒤편 화면을 블러 처리하도록 지정하는 컴포넌트입니다.
    /// <para>
    /// - Graphic의 Alpha(스프라이트 모양)가 블러 영역 마스크가 되며, <c>Graphic.color</c>가 패널별 Tint로 곱해집니다.<br/>
    /// - 블러 대상은 UI Camera(<see cref="UIBlurSource"/>) 이전에 렌더링된 화면(3D 월드 등)입니다. 같은 UI Camera의 다른 UI는 블러되지 않습니다.<br/>
    /// - Canvas는 <c>Screen Space - Camera</c> 모드로 UI Camera에 연결되어야 합니다.
    /// </para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    [AddComponentMenu("Sizzle/UI/UI Blur Panel")]
    public sealed class UIBlurPanel : UIBehaviour
    {
        [Tooltip("컴포넌트 추가 전 Graphic에 할당되어 있던 머티리얼 (비활성화/제거 시 복원)")]
        [SerializeField, HideInInspector] private Material m_originalMaterial;
        [SerializeField, HideInInspector] private bool m_hasOriginalMaterial;

        private Graphic m_graphic;

        /// <summary> 블러 영역으로 사용되는 Graphic </summary>
        public Graphic Graphic
        {
            get
            {
                if (m_graphic == null)
                    TryGetComponent(out m_graphic);
                return m_graphic;
            }
        }

        /// <summary> 패널별 Tint (Graphic.color 위임) </summary>
        public Color Tint
        {
            get => Graphic != null ? Graphic.color : Color.white;
            set { if (Graphic != null) Graphic.color = value; }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            UIBlurRegistry.Register(this);
            ApplyMaterial();
        }

        protected override void OnDisable()
        {
            UIBlurRegistry.Unregister(this);
            RestoreMaterial();
            base.OnDisable();
        }

        /// <summary>
        /// 설정 에셋의 공유 블러 머티리얼을 Graphic에 할당합니다.
        /// Mask/RectMask2D 스텐실·클리핑은 MaskableGraphic이 이 머티리얼을 기반으로 자동 처리합니다.
        /// </summary>
        public void ApplyMaterial()
        {
            Graphic graphic = Graphic;
            if (graphic == null)
                return;

            Material blurMaterial = UIBlurSettings.Instance.PanelMaterial;
            if (blurMaterial == null)
            {
                Debug.LogWarning($"[UIBlurPanel] '{UIBlurSettings.PanelShaderName}' 셰이더를 찾을 수 없습니다.", this);
                return;
            }

            Material current = graphic.material == graphic.defaultMaterial ? null : graphic.material;
            if (current == blurMaterial)
                return;

            if (!IsBlurMaterial(current))
            {
                m_originalMaterial = current;
                m_hasOriginalMaterial = true;
            }

            graphic.material = blurMaterial;
        }

        private void RestoreMaterial()
        {
            Graphic graphic = Graphic;
            if (graphic == null)
                return;

            if (IsBlurMaterial(graphic.material))
                graphic.material = m_hasOriginalMaterial ? m_originalMaterial : null;

            m_originalMaterial = null;
            m_hasOriginalMaterial = false;
        }

        private static bool IsBlurMaterial(Material material)
        {
            return material != null && material.shader != null && material.shader.name == UIBlurSettings.PanelShaderName;
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (isActiveAndEnabled)
                UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) ApplyMaterial(); };
        }
#endif
    }
}
