using System.IO;
using Sizzle.Toolkits.UI.RenderFeature;
using UnityEditor;
using UnityEngine;

namespace Sizzle.Toolkits.Editor.UI.RenderFeature
{
    /// <summary>
    /// <see cref="UIBlurSettings"/> 에셋이 없으면 자동 생성하고, 셰이더/패널 머티리얼 참조를 보정하는 에디터 유틸리티입니다.
    /// </summary>
    [InitializeOnLoad]
    public static class UIBlurSettingsAutoCreator
    {
        private const string k_PanelMaterialName = "SizzleUIBlurPanel";

        static UIBlurSettingsAutoCreator()
        {
            EditorApplication.delayCall += () => EnsureSettingsAsset();
        }

        /// <summary>
        /// 설정 에셋을 찾거나 생성하여 반환합니다. 컴파일/임포트 중에는 null을 반환할 수 있습니다.
        /// </summary>
        public static UIBlurSettings EnsureSettingsAsset()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return null;

            UIBlurSettings settings = Resources.Load<UIBlurSettings>(UIBlurSettings.ResourcesPath);
            if (settings == null)
                settings = AssetDatabase.LoadAssetAtPath<UIBlurSettings>(UIBlurSettings.DefaultAssetPath);

            bool created = false;
            if (settings == null)
            {
                string directory = Path.GetDirectoryName(UIBlurSettings.DefaultAssetPath);
                if (!string.IsNullOrEmpty(directory) && !AssetDatabase.IsValidFolder(directory))
                {
                    Directory.CreateDirectory(directory);
                    AssetDatabase.ImportAsset(directory);
                }

                settings = ScriptableObject.CreateInstance<UIBlurSettings>();
                AssetDatabase.CreateAsset(settings, UIBlurSettings.DefaultAssetPath);
                created = true;
                Debug.Log($"[UIBlurSettingsAutoCreator] UI Blur 설정 에셋을 생성했습니다: {UIBlurSettings.DefaultAssetPath}", settings);
            }

            bool fixedResources = EnsureResources(settings);

            if (created || fixedResources)
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssetIfDirty(settings);
                UIBlurSettings.ReloadInstance();
                UIBlurRegistry.RefreshAllPanels();
            }

            return settings;
        }

        /// <summary>
        /// 블러 셰이더 참조와 패널 머티리얼(서브 에셋)을 보정합니다. 변경이 있으면 true를 반환합니다.
        /// </summary>
        private static bool EnsureResources(UIBlurSettings settings)
        {
            bool changed = false;
            var so = new SerializedObject(settings);

            SerializedProperty blurShaderProp = so.FindProperty("m_blurShader");
            if (blurShaderProp.objectReferenceValue == null)
            {
                Shader blurShader = Shader.Find(UIBlurSettings.BlurShaderName);
                if (blurShader != null)
                {
                    blurShaderProp.objectReferenceValue = blurShader;
                    changed = true;
                }
            }

            SerializedProperty materialProp = so.FindProperty("m_panelMaterial");
            var material = materialProp.objectReferenceValue as Material;
            if (material == null || !AssetDatabase.Contains(material))
            {
                Shader panelShader = Shader.Find(UIBlurSettings.PanelShaderName);
                if (panelShader != null)
                {
                    var newMaterial = new Material(panelShader) { name = k_PanelMaterialName };
                    AssetDatabase.AddObjectToAsset(newMaterial, settings);
                    materialProp.objectReferenceValue = newMaterial;
                    changed = true;
                }
            }
            else if (material.shader == null || material.shader.name != UIBlurSettings.PanelShaderName)
            {
                Shader panelShader = Shader.Find(UIBlurSettings.PanelShaderName);
                if (panelShader != null)
                {
                    material.shader = panelShader;
                    EditorUtility.SetDirty(material);
                    changed = true;
                }
            }

            if (changed)
                so.ApplyModifiedPropertiesWithoutUndo();

            return changed;
        }

        [MenuItem("Tools/Sizzle/Toolkits/UI Blur/Select Settings Asset", priority = 101)]
        private static void SelectSettingsAsset()
        {
            UIBlurSettings settings = EnsureSettingsAsset();
            if (settings == null)
                return;

            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }
    }
}
