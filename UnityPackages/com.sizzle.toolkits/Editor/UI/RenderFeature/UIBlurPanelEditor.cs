using Sizzle.Toolkits.UI.RenderFeature;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sizzle.Toolkits.Editor.UI.RenderFeature
{
    /// <summary>
    /// <see cref="UIBlurPanel"/>의 커스텀 인스펙터입니다. 블러가 동작하기 위한 구성 요건을 진단하고 빠른 수정 버튼을 제공합니다.
    /// </summary>
    [CustomEditor(typeof(UIBlurPanel))]
    [CanEditMultipleObjects]
    public class UIBlurPanelEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var panel = (UIBlurPanel)target;
            if (panel == null)
                return;

            EditorGUILayout.HelpBox(
                "Graphic의 Alpha(스프라이트 모양)가 블러 영역이 되며, Graphic Color가 패널별 Tint로 곱해집니다.\n" +
                "블러 강도와 전역 Tint는 Project Settings > Sizzle > UI Blur 에서 설정합니다.",
                MessageType.None);

            if (GUILayout.Button("Open UI Blur Settings"))
                SettingsService.OpenProjectSettings("Project/Sizzle/UI Blur");

            if (targets.Length > 1)
                return;

            EditorGUILayout.Space(6);
            DrawDiagnostics(panel);
        }

        private static void DrawDiagnostics(UIBlurPanel panel)
        {
            Graphic graphic = panel.Graphic;
            if (graphic == null)
                return;

            if (graphic.GetType().FullName != null && graphic.GetType().FullName.StartsWith("TMPro."))
            {
                EditorGUILayout.HelpBox("TextMeshPro 텍스트에는 UIBlurPanel을 사용할 수 없습니다. Image/RawImage를 사용하세요.", MessageType.Error);
                return;
            }

            if (!UIBlurSettings.Instance.IsPersistent)
            {
                EditorGUILayout.HelpBox("UI Blur 설정 에셋이 없습니다.", MessageType.Warning);
                if (GUILayout.Button("Create Settings Asset"))
                    UIBlurSettingsAutoCreator.EnsureSettingsAsset();
            }

            Canvas canvas = graphic.canvas != null ? graphic.canvas.rootCanvas : null;
            if (canvas == null)
            {
                EditorGUILayout.HelpBox("상위 Canvas가 없습니다.", MessageType.Warning);
                return;
            }

            Camera uiCamera = null;
            switch (canvas.renderMode)
            {
                case RenderMode.ScreenSpaceOverlay:
                    EditorGUILayout.HelpBox("Screen Space - Overlay Canvas는 지원하지 않습니다. Screen Space - Camera 모드와 UI Camera가 필요합니다.", MessageType.Error);
                    DrawSetupButton(canvas);
                    return;

                case RenderMode.ScreenSpaceCamera:
                case RenderMode.WorldSpace:
                    uiCamera = canvas.worldCamera;
                    break;
            }

            if (uiCamera == null)
            {
                EditorGUILayout.HelpBox("Canvas에 렌더링 카메라(UI Camera)가 연결되어 있지 않습니다.", MessageType.Error);
                DrawSetupButton(canvas);
                return;
            }

            if (!uiCamera.TryGetComponent(out UIBlurSource _))
            {
                EditorGUILayout.HelpBox($"'{uiCamera.name}' 카메라에 UIBlurSource 컴포넌트가 없습니다.", MessageType.Error);
                if (GUILayout.Button("Add UIBlurSource"))
                    Undo.AddComponent<UIBlurSource>(uiCamera.gameObject);
                return;
            }

#if CORE_URP
            UnityEngine.Rendering.Universal.ScriptableRendererData rendererData = UIBlurSetupUtility.GetRendererData(uiCamera);
            if (rendererData != null && !UIBlurSetupUtility.HasFeature(rendererData))
            {
                EditorGUILayout.HelpBox($"'{rendererData.name}' Renderer에 UIBlurRendererFeature가 없습니다.", MessageType.Error);
                if (GUILayout.Button("Add UIBlurRendererFeature"))
                    UIBlurSetupUtility.AddFeature(rendererData);
                return;
            }
#else
            EditorGUILayout.HelpBox("URP(com.unity.render-pipelines.universal)가 설치되어 있지 않아 블러가 동작하지 않습니다.", MessageType.Error);
            return;
#endif

            EditorGUILayout.HelpBox($"구성 정상 (UI Camera: {uiCamera.name})", MessageType.Info);
        }

        private static void DrawSetupButton(Canvas canvas)
        {
#if CORE_URP
            if (GUILayout.Button("Setup Canvas For UI Blur (UI Camera 자동 구성)"))
                UIBlurSetupUtility.SetupCanvas(canvas);
#endif
        }
    }
}
