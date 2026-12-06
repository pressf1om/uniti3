using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastDescent.Editor
{
    public static class ExpeditionBuild
    {
        static readonly string[] Names = { "Menu","Crash","Descent","WorkshopVR" };
        const string Beacon = "Assets/Resources/BenchBeacon.controller";

        [MenuItem("Снежные покатушки/Подготовить сцены")]
        public static void Configure()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Resources");
            PlayerSettings.companyName = "Last Descent";
            PlayerSettings.productName = "Снежные покатушки";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.lastdescent.expedition");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var settingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settingsAsset.Length > 0)
            {
                var settings = new SerializedObject(settingsAsset[0]);
                var property = settings.FindProperty("activeInputHandler");
                if (property != null)
                {
                    property.intValue = 1;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var xr = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            if (xr != null) EditorBuildSettings.AddConfigObject("com.unity.xr.management.loader_settings",xr,true);
            var openXr = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/XR/Settings/OpenXR Package Settings.asset");
            if (openXr != null) EditorBuildSettings.AddConfigObject("com.unity.xr.openxr.settings4",openXr,true);
            MakeBeacon();
            var scenes = new EditorBuildSettingsScene[Names.Length];
            for (int i = 0; i < Names.Length; i++)
            {
                string path = "Assets/Scenes/"+Names[i]+".unity";
                if (!File.Exists(path))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    new GameObject("Снежные покатушки").AddComponent<LastDescentGame>();
                    EditorSceneManager.SaveScene(scene,path);
                }
                scenes[i] = new EditorBuildSettingsScene(path,true);
            }
            EditorBuildSettings.scenes = scenes;
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(scenes[0].path);
        }

        static void MakeBeacon()
        {
            if (File.Exists(Beacon)) return;
            var clip = new AnimationClip { name = "Пульсация сигнала" };
            var curve = new AnimationCurve(new Keyframe(0,.17f),new Keyframe(.66f,.235f),new Keyframe(1.32f,.17f));
            clip.SetCurve("",typeof(Transform),"localScale.y",curve);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,"Assets/Resources/BenchBeaconPulse.anim");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Beacon);
            controller.AddMotion(clip);
        }

        [MenuItem("Снежные покатушки/Собрать macOS")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX,"Builds/macOS/Снежные покатушки.app",false);

        [MenuItem("Снежные покатушки/Собрать Windows (OpenXR)")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/SnowRides.exe",false);

        public static void VerifyAndMac()
        {
            SmokeBuild();
            Mac();
        }

        public static void SmokeBuild() => Build(BuildTarget.StandaloneOSX,"/tmp/lastdescent-smoke/LastDescent.app",true);

        static void Build(BuildTarget target,string output,bool smoke)
        {
            Configure();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
                throw new System.InvalidOperationException("Установите модуль поддержки "+target+" через Unity Hub.");
            if (target == BuildTarget.StandaloneOSX)
                PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone,1);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(Names,name => "Assets/Scenes/"+name+".unity"),
                locationPathName = output,
                target = target,
                options = smoke ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = smoke ? new[] {"LAST_DESCENT_SMOKE"} : System.Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException("Ошибка сборки: "+report.summary.result);
        }
    }
}
