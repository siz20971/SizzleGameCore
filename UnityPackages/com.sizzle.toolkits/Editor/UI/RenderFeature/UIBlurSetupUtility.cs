#if CORE_URP
using System.Linq;
using Sizzle.Toolkits.UI.RenderFeature;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sizzle.Toolkits.Editor.UI.RenderFeature
{
    /// <summary>
    /// UI 배경 블러 구성(UI Camera, Camera Stack, Canvas, Renderer Feature)을 자동화하는 에디터 유틸리티입니다.
    /// </summary>
    public static class UIBlurSetupUtility
    {
        private const string k_UICameraName = "UICamera";

        /// <summary> 카메라가 실제로 사용하는 Universal Renderer Data를 반환합니다. (현재 활성 파이프라인 에셋 기준) </summary>
        public static ScriptableRendererData GetRendererData(Camera camera)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null || camera == null)
                return null;

            var pipelineSO = new SerializedObject(pipeline);
            SerializedProperty list = pipelineSO.FindProperty("m_RendererDataList");
            SerializedProperty defaultIndexProp = pipelineSO.FindProperty("m_DefaultRendererIndex");
            if (list == null || list.arraySize == 0)
                return null;

            int index = -1;
            if (camera.TryGetComponent(out UniversalAdditionalCameraData cameraData))
            {
                SerializedProperty rendererIndexProp = new SerializedObject(cameraData).FindProperty("m_RendererIndex");
                if (rendererIndexProp != null)
                    index = rendererIndexProp.intValue;
            }

            if (index < 0 || index >= list.arraySize)
                index = defaultIndexProp != null ? defaultIndexProp.intValue : 0;

            index = Mathf.Clamp(index, 0, list.arraySize - 1);
            return list.GetArrayElementAtIndex(index).objectReferenceValue as ScriptableRendererData;
        }

        /// <summary> Renderer Data에 <see cref="UIBlurRendererFeature"/>가 있는지 확인합니다. </summary>
        public static bool HasFeature(ScriptableRendererData rendererData)
        {
            return rendererData != null && rendererData.rendererFeatures.Any(f => f is UIBlurRendererFeature);
        }

        /// <summary> Renderer Data에 <see cref="UIBlurRendererFeature"/>를 추가합니다. (이미 있으면 무시) </summary>
        public static bool AddFeature(ScriptableRendererData rendererData)
        {
            if (rendererData == null || HasFeature(rendererData))
                return false;

            var feature = ScriptableObject.CreateInstance<UIBlurRendererFeature>();
            feature.name = "SizzleUIBlur";

            AssetDatabase.AddObjectToAsset(feature, rendererData);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var so = new SerializedObject(rendererData);
            so.Update();
            SerializedProperty features = so.FindProperty("m_RendererFeatures");
            SerializedProperty featureMap = so.FindProperty("m_RendererFeatureMap");

            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;

            if (featureMap != null)
            {
                featureMap.arraySize++;
                featureMap.GetArrayElementAtIndex(featureMap.arraySize - 1).longValue = localId;
            }

            so.ApplyModifiedProperties();
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssetIfDirty(rendererData);

            Debug.Log($"[UIBlurSetupUtility] '{rendererData.name}'에 UIBlurRendererFeature를 추가했습니다.", rendererData);
            return true;
        }

        /// <summary>
        /// 지정한 Canvas를 UI 블러용으로 구성합니다.
        /// (UI Camera 생성/재사용 → Base 스택 등록 → Canvas 연결 → Renderer Feature 추가)
        /// </summary>
        public static Camera SetupCanvas(Canvas canvas)
        {
            if (canvas == null)
                return null;

            canvas = canvas.rootCanvas;
            Camera uiCamera = FindOrCreateUICamera(canvas);
            if (uiCamera == null)
                return null;

            int canvasLayer = canvas.gameObject.layer;

            // UI Camera는 Canvas 레이어만 렌더링
            Undo.RecordObject(uiCamera, "Setup UI Blur Camera");
            uiCamera.cullingMask |= 1 << canvasLayer;

            // Base Camera 스택 등록 및 Canvas 레이어 제외
            Camera baseCamera = FindBaseCamera(uiCamera);
            if (baseCamera != null)
            {
                UniversalAdditionalCameraData baseData = baseCamera.GetUniversalAdditionalCameraData();
                Undo.RecordObject(baseData, "Setup UI Blur Camera Stack");
                if (!baseData.cameraStack.Contains(uiCamera))
                    baseData.cameraStack.Add(uiCamera);
                EditorUtility.SetDirty(baseData);

                Undo.RecordObject(baseCamera, "Setup UI Blur Camera Stack");
                baseCamera.cullingMask &= ~(1 << canvasLayer);
            }
            else
            {
                Debug.LogWarning("[UIBlurSetupUtility] Base 카메라를 찾을 수 없습니다. UI Camera를 Base 카메라 스택에 직접 추가하세요.", uiCamera);
            }

            // Canvas 연결
            Undo.RecordObject(canvas, "Setup UI Blur Canvas");
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCamera;
            EditorUtility.SetDirty(canvas);

            // Renderer Feature
            ScriptableRendererData rendererData = GetRendererData(uiCamera);
            if (rendererData == null)
                Debug.LogWarning("[UIBlurSetupUtility] 활성 URP 에셋에서 Renderer Data를 찾을 수 없습니다.", uiCamera);
            else
                AddFeature(rendererData);

            UIBlurSettingsAutoCreator.EnsureSettingsAsset();
            return uiCamera;
        }

        private static Camera FindOrCreateUICamera(Canvas canvas)
        {
            // 1) Canvas에 이미 연결된 카메라
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceCamera ? canvas.worldCamera : null;

            // 2) 씬의 기존 UIBlurSource 카메라
            if (camera == null)
            {
                UIBlurSource existing = Object.FindObjectsByType<UIBlurSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                                              .FirstOrDefault(s => s.gameObject.scene == canvas.gameObject.scene);
                if (existing != null)
                    camera = existing.Camera;
            }

            // 3) 새로 생성
            if (camera == null)
            {
                var go = new GameObject(k_UICameraName);
                Undo.RegisterCreatedObjectUndo(go, "Create UI Camera");
                if (go.scene != canvas.gameObject.scene)
                    UnityEditor.SceneManagement.EditorSceneManager.MoveGameObjectToScene(go, canvas.gameObject.scene);

                camera = go.AddComponent<Camera>();
                camera.cullingMask = 0;
                camera.clearFlags = CameraClearFlags.Depth;
                camera.depth = 10;
            }

            // Overlay 설정
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            Undo.RecordObject(data, "Setup UI Camera");
            data.renderType = CameraRenderType.Overlay;
            data.renderPostProcessing = false;
            EditorUtility.SetDirty(data);

            if (!camera.TryGetComponent(out UIBlurSource _))
                Undo.AddComponent<UIBlurSource>(camera.gameObject);

            return camera;
        }

        private static Camera FindBaseCamera(Camera exclude)
        {
            Camera main = Camera.main;
            if (IsBaseCamera(main, exclude))
                return main;

            return Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                         .FirstOrDefault(c => IsBaseCamera(c, exclude));
        }

        private static bool IsBaseCamera(Camera camera, Camera exclude)
        {
            if (camera == null || camera == exclude)
                return false;

            return !camera.TryGetComponent(out UniversalAdditionalCameraData data) || data.renderType == CameraRenderType.Base;
        }

        [MenuItem("Tools/Sizzle/Toolkits/UI Blur/Setup Selected Canvas", priority = 0)]
        [MenuItem("GameObject/Sizzle/UI Blur/Setup Canvas For UI Blur", priority = 20)]
        private static void SetupSelectedCanvas()
        {
            Canvas[] canvases = Selection.gameObjects
                                         .Select(go => go.GetComponentInParent<Canvas>())
                                         .Where(c => c != null)
                                         .Select(c => c.rootCanvas)
                                         .Distinct()
                                         .ToArray();

            if (canvases.Length == 0)
            {
                EditorUtility.DisplayDialog("UI Blur", "Canvas(또는 그 하위 오브젝트)를 선택한 뒤 실행하세요.", "확인");
                return;
            }

            foreach (Canvas canvas in canvases)
                SetupCanvas(canvas);
        }

        [MenuItem("Tools/Sizzle/Toolkits/UI Blur/Setup Selected Canvas", true)]
        private static bool ValidateSetupSelectedCanvas()
        {
            return Selection.gameObjects.Any(go => go.GetComponentInParent<Canvas>() != null);
        }
    }
}
#endif
