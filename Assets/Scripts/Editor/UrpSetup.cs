using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TapedLoaded.EditorTools
{
    /// <summary>
    /// 프로젝트를 URP(2D 렌더러)로 맞춘다. 파이프라인 에셋은 GUID가 박힌 YAML이라 손으로 쓰지 않고,
    /// 처음 열 때 URP API로 만든다. 만들어진 에셋은 커밋해서 모두가 같은 것을 쓴다.
    /// </summary>
    [InitializeOnLoad]
    public static class UrpSetup
    {
        private const string ParentFolder = "Assets/_Project";
        private const string FolderName = "Settings";
        private const string Folder = ParentFolder + "/" + FolderName;
        private const string PipelinePath = Folder + "/TapedLoaded_URP.asset";
        private const string RendererPath = Folder + "/TapedLoaded_URP_2DRenderer.asset";

        static UrpSetup()
        {
            // 도메인 리로드 도중에는 에셋을 만들지 않는다. 임포트가 끝난 뒤 한 번 확인한다.
            EditorApplication.delayCall += EnsureConfigured;
        }

        /// <summary>렌더 파이프라인이 비어 있을 때만 URP를 넣는다. 이미 누가 정한 파이프라인은 건드리지 않는다.</summary>
        public static void EnsureConfigured()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            Apply();
        }

        [MenuItem("Taped-Loaded/Setup URP", false, 20)]
        public static void ApplyFromMenu()
        {
            Apply();
        }

        private static void Apply()
        {
            UniversalRenderPipelineAsset pipeline = LoadOrCreatePipeline();
            if (pipeline == null)
            {
                Debug.LogError("[Taped & Loaded] URP 에셋을 만들지 못했어요. Universal RP 패키지가 설치됐는지 확인하세요.");
                return;
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;

            // 품질 단계마다 다른 파이프라인이 지정돼 있으면 기본값이 무시되므로 같이 맞춘다.
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                if (QualitySettings.renderPipeline != null) QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Taped & Loaded] URP(2D 렌더러)를 켰어요: {PipelinePath}. 이 폴더를 커밋하세요.");
        }

        private static UniversalRenderPipelineAsset LoadOrCreatePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline != null) return pipeline;

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(ParentFolder, FolderName);

            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            AssetDatabase.SaveAssets();
            return pipeline;
        }
    }
}
