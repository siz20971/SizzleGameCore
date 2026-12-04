using System.Collections.Generic;
using UnityEngine;

namespace Sizzle.Toolkits.UI.RenderFeature
{
    /// <summary>
    /// 활성화된 <see cref="UIBlurPanel"/>을 추적하는 정적 등록부입니다.
    /// 활성 패널이 하나도 없으면 렌더 패스가 등록되지 않아 블러 비용이 발생하지 않습니다.
    /// </summary>
    public static class UIBlurRegistry
    {
        private static readonly HashSet<UIBlurPanel> s_panels = new HashSet<UIBlurPanel>();

        /// <summary> 현재 활성화된 블러 패널 수 </summary>
        public static int ActivePanelCount => s_panels.Count;

        /// <summary> 현재 활성화된 블러 패널 목록 (읽기 전용 순회용) </summary>
        public static IReadOnlyCollection<UIBlurPanel> Panels => s_panels;

        internal static void Register(UIBlurPanel panel)
        {
            if (panel != null)
                s_panels.Add(panel);
        }

        internal static void Unregister(UIBlurPanel panel)
        {
            s_panels.Remove(panel);
        }

        /// <summary>
        /// 모든 활성 패널의 머티리얼을 다시 적용합니다. (설정 에셋 재생성 시 호출)
        /// </summary>
        public static void RefreshAllPanels()
        {
            s_panels.RemoveWhere(p => p == null);
            foreach (UIBlurPanel panel in s_panels)
                panel.ApplyMaterial();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_panels.Clear();
        }
    }
}
