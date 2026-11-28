using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
#if TL_URP
using System;
using System.Reflection;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace TapedLoaded.EditorTools
{
    /// <summary>
    /// 프로젝트를 URP(2D 렌더러)로 맞춘다.
    /// 1) URP 패키지가 없으면 Package Manager로 설치한다. 버전은 에디터가 고른다(코어 패키지라 에디터 버전에 고정).
    /// 2) 설치되면(TL_URP 정의) 파이프라인 에셋과 2D 렌더러를 URP API로 만들어 지정한다.
    /// URP가 없어도 이 파일은 컴파일된다. URP 코드는 TL_URP 안에만 있다.
    /// </summary>
    [InitializeOnLoad]
    public static class UrpSetup
    {
        private const string PackageName = "com.unity.render-pipelines.universal";
        private const string InstallTriedKey = "TapedLoaded.UrpInstallTried";
        private const string ParentFolder = "Assets";
        private const string FolderName = "Settings";
        private const string Folder = ParentFolder + "/" + FolderName;
        private const string PipelinePath = Folder + "/TapedLoaded_URP.asset";
        private const string RendererPath = Folder + "/TapedLoaded_URP_2DRenderer.asset";

        private static AddRequest _install;

        static UrpSetup()
        {
            // 도메인 리로드 도중에는 에셋을 만들지 않는다. 임포트가 끝난 뒤 한 번 확인한다.
            EditorApplication.delayCall += EnsureConfigured;
        }

        /// <summary>URP가 없으면 설치하고, 렌더 파이프라인이 비어 있으면 URP를 넣는다. 이미 정해진 파이프라인은 건드리지 않는다.</summary>
        public static void EnsureConfigured()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
#if TL_URP
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            Apply();
#else
            // 설치가 실패해도 리로드마다 다시 시도하지 않게 에디터 세션당 한 번만 자동으로 시도한다.
            if (SessionState.GetBool(InstallTriedKey, false)) return;
            SessionState.SetBool(InstallTriedKey, true);
            RequestInstall();
#endif
        }

        [MenuItem("Taped-Loaded/Setup URP", false, 20)]
        public static void ApplyFromMenu()
        {
#if TL_URP
            Apply();
#else
            RequestInstall();
#endif
        }

        private static void RequestInstall()
        {
            if (_install != null) return;
            Debug.Log("[Taped & Loaded] URP 패키지를 설치하고 있어요. 끝나면 스크립트를 다시 컴파일하고 URP를 켭니다.");
            _install = Client.Add(PackageName);
            EditorApplication.update += WatchInstall;
        }

        private static void WatchInstall()
        {
            if (_install == null || !_install.IsCompleted) return;
            EditorApplication.update -= WatchInstall;

            if (_install.Status == StatusCode.Success)
            {
                Debug.Log($"[Taped & Loaded] URP {_install.Result.version} 설치 완료.");
            }
            else
            {
                string reason = _install.Error != null ? _install.Error.message : "알 수 없는 오류";
                Debug.LogError($"[Taped & Loaded] URP 설치 실패: {reason}. Package Manager에서 Universal RP를 직접 설치한 뒤 Taped-Loaded > Setup URP를 누르세요.");
            }

            _install = null;
        }

#if TL_URP
        private static void Apply()
        {
            UniversalRenderPipelineAsset pipeline = LoadOrCreatePipeline();
            if (pipeline == null)
            {
                Debug.LogError("[Taped & Loaded] URP 에셋을 만들지 못했어요.");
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
            Debug.Log($"[Taped & Loaded] URP(2D 렌더러)를 켰어요: {PipelinePath}. Settings 폴더를 커밋하세요.");
        }

        private static UniversalRenderPipelineAsset LoadOrCreatePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline != null) return pipeline;

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(ParentFolder, FolderName);

            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = CreateRendererData();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            AssetDatabase.SaveAssets();
            return pipeline;
        }

        /// <summary>
        /// 2D 렌더러 데이터. URP 버전에 따라 2D 렌더러가 별도 어셈블리(Universal.2D.Runtime)에 있어서
        /// 컴파일 시점에 참조하지 않고 이름으로 찾는다. 없으면 기본(Universal) 렌더러로 대신한다.
        /// </summary>
        private static ScriptableRendererData CreateRendererData()
        {
            Type type = FindType("UnityEngine.Rendering.Universal.Renderer2DData");
            if (type != null && typeof(ScriptableRendererData).IsAssignableFrom(type))
            {
                return (ScriptableRendererData)ScriptableObject.CreateInstance(type);
            }

            Debug.LogWarning("[Taped & Loaded] 2D 렌더러를 찾지 못해 Universal 렌더러를 씁니다. 화면은 똑같이 보입니다.");
            return ScriptableObject.CreateInstance<UniversalRendererData>();
        }

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName, false);
                if (type != null) return type;
            }

            return null;
        }
#endif
    }
}
