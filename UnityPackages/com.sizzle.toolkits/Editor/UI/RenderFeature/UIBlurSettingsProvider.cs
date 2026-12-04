using System.Collections.Generic;
using Sizzle.Toolkits.UI.RenderFeature;
using UnityEditor;
using UnityEngine;

namespace Sizzle.Toolkits.Editor.UI.RenderFeature
{
    /// <summary>
    /// Project Settings &gt; Sizzle &gt; UI Blur 페이지에서 <see cref="UIBlurSettings"/>를 편집하도록 제공합니다.
    /// </summary>
    internal static class UIBlurSettingsProvider
    {
        private const string k_SettingsPath = "Project/Sizzle/UI Blur";

        private static UnityEditor.Editor s_cachedEditor;

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new SettingsProvider(k_SettingsPath, SettingsScope.Project)
            {
                label = "UI Blur",
                guiHandler = _ => DrawGUI(),
                keywords = new HashSet<string> { "Sizzle", "UI", "Blur", "Tint", "Kawase", "Background" }
            };
        }

        [MenuItem("Tools/Sizzle/Toolkits/UI Blur/Open Project Settings", priority = 100)]
        private static void OpenSettings()
        {
            SettingsService.OpenProjectSettings(k_SettingsPath);
        }

        private static void DrawGUI()
        {
            UIBlurSettings settings = UIBlurSettingsAutoCreator.EnsureSettingsAsset();
            if (settings == null)
            {
                EditorGUILayout.HelpBox("설정 에셋을 준비 중입니다...", MessageType.Info);
                return;
            }

            EditorGUILayout.Space(4);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Settings Asset", settings, typeof(UIBlurSettings), false);

            EditorGUILayout.Space(4);

            UnityEditor.Editor.CreateCachedEditor(settings, null, ref s_cachedEditor);
            s_cachedEditor.OnInspectorGUI();

            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox(
                "구성 요구사항\n" +
                "• UI 전용 Overlay 카메라(Base 카메라 스택에 포함) + UIBlurSource 컴포넌트\n" +
                "• Canvas: Screen Space - Camera, UI 카메라 연결\n" +
                "• UI 카메라 Renderer에 UIBlurRendererFeature 추가\n" +
                "• 블러할 Graphic에 UIBlurPanel 컴포넌트 추가\n" +
                "Tools > Sizzle > Toolkits > UI Blur > Setup Selected Canvas 메뉴로 자동 구성할 수 있습니다.",
                MessageType.Info);
        }
    }
}
