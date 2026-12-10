using System.IO; // Подключаем чтение и запись файлов и каталогов.
using UnityEditor; // Подключаем редакторские меню, ресурсы и параметры проекта.
using UnityEditor.Animations; // Подключаем создание контроллера Animator.
using UnityEditor.Build.Reporting; // Подключаем отчёт о сборке Unity.
using UnityEditor.SceneManagement; // Подключаем создание, открытие и сохранение сцен в редакторе.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent.Editor // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public static class ExpeditionBuild // Команды редактора для подготовки сцен и сборок.
    { // Открываем блок ExpeditionBuild.
        static readonly string[] Names = { "Menu","Crash","Descent","WorkshopVR","WorkshopSimulation" }; // Инициализируем Names (сцены, включаемые в сборку по порядку).
        const string Beacon = "Assets/Resources/BenchBeacon.controller"; // Инициализируем Beacon (путь к контроллеру анимации верстака).

        [MenuItem("Снежные покатушки/Подготовить сцены")] // Добавляем в меню редактора команду «Подготовить сцены».
        public static void Configure() // Настраиваем Unity, сцены и OpenXR перед сборкой.
        { // Открываем блок Configure().
            Directory.CreateDirectory("Assets/Scenes"); // Создаём рабочую папку, если её ещё нет.
            Directory.CreateDirectory("Assets/Resources"); // Создаём рабочую папку, если её ещё нет.
            PlayerSettings.companyName = "Last Descent"; // Сохраняем вычисленное значение в PlayerSettings.companyName.
            PlayerSettings.productName = "Снежные покатушки"; // Сохраняем вычисленное значение в PlayerSettings.productName.
            PlayerSettings.bundleVersion = "1.0.0"; // Сохраняем вычисленное значение в PlayerSettings.bundleVersion.
            PlayerSettings.colorSpace = ColorSpace.Linear; // Сохраняем вычисленное значение в PlayerSettings.colorSpace.
            PlayerSettings.resizableWindow = true; // Включаем флаг PlayerSettings.resizableWindow.
            PlayerSettings.defaultScreenWidth = 1280; // Сохраняем вычисленное значение в PlayerSettings.defaultScreenWidth.
            PlayerSettings.defaultScreenHeight = 720; // Сохраняем вычисленное значение в PlayerSettings.defaultScreenHeight.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; // Сохраняем вычисленное значение в PlayerSettings.fullScreenMode.
            PlayerSettings.runInBackground = true; // Включаем флаг PlayerSettings.runInBackground.
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.lastdescent.expedition"); // Задаём идентификатор настольного приложения.
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x); // Выбираем Mono для настольных сборок.
            var settingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); // Читаем объект и вложенные ресурсы файла Unity.
            if (settingsAsset.Length > 0) // Проверяем условие settingsAsset.Length > 0.
            { // Открываем блок условия.
                var settings = new SerializedObject(settingsAsset[0]); // Открываем первый объект настроек игры для изменения через сериализацию Unity.
                var property = settings.FindProperty("activeInputHandler"); // Находим настройку, которая выбирает систему ввода.
                if (property != null) // Проверяем, доступна ли ссылка на property.
                { // Открываем блок условия.
                    property.intValue = 1; // Сохраняем вычисленное значение в property.intValue.
                    settings.ApplyModifiedPropertiesWithoutUndo(); // Записываем изменения сериализованных настроек без истории отмены.
                } // Завершаем блок условия.
            } // Завершаем блок условия.
            var xr = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset"); // Загружаем настройки XR Plug-in Management для платформ сборки.
            if (xr != null) EditorBuildSettings.AddConfigObject("com.unity.xr.management.loader_settings",xr,true); // Проверяем, доступна ли ссылка на xr. Регистрируем настройки для включения в сборку.
            var openXr = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/XR/Settings/OpenXR Package Settings.asset"); // Загружаем настройки OpenXR для включения в приложение.
            if (openXr != null) EditorBuildSettings.AddConfigObject("com.unity.xr.openxr.settings4",openXr,true); // Проверяем, доступна ли ссылка на openXr. Регистрируем настройки для включения в сборку.
            MakeBeacon(); // Создаём ключевой клип и контроллер сигнала верстака.
            var scenes = new EditorBuildSettingsScene[Names.Length]; // Выделяем по одной записи сборки для каждой игровой сцены.
            for (int i = 0; i < Names.Length; i++) // Повторяем шаги цикла по i, пока i < Names.Length.
            { // Открываем блок цикла.
                string path = "Assets/Scenes/"+Names[i]+".unity"; // Формируем путь к очередному файлу сцены по её имени.
                if (!File.Exists(path)) // Проверяем условие !File.Exists(path).
                { // Открываем блок условия.
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); // Создаём пустую сцену, если её ещё нет на диске.
                    if (Names[i] == "WorkshopSimulation") new GameObject("XR-стенд (ПР5)").AddComponent<WorkshopSimulation>(); // Создаём точку входа отдельного XR-стенда.
                    else new GameObject("Снежные покатушки").AddComponent<LastDescentGame>(); // Добавляем компонент LastDescentGame.
                    EditorSceneManager.SaveScene(scene,path); // Сохраняем новую сцену.
                } // Завершаем блок условия.
                scenes[i] = new EditorBuildSettingsScene(path,true); // Создаём и присваиваем новое значение для scenes[i].
            } // Завершаем блок цикла.
            EditorBuildSettings.scenes = scenes; // Сохраняем вычисленное значение в EditorBuildSettings.scenes.
            AssetDatabase.SaveAssets(); // Сохраняем изменённые ресурсы редактора.
            EditorSceneManager.OpenScene(scenes[0].path); // Открываем сцену в редакторе Unity.
        } // Завершаем блок Configure().

        static void MakeBeacon() // Создаём ключевой клип и контроллер сигнала верстака.
        { // Открываем блок MakeBeacon().
            if (File.Exists(Beacon)) return; // Проверяем условие File.Exists(Beacon). Если проверка проходит, выходим.
            var clip = new AnimationClip { name = "Пульсация сигнала" }; // Инициализируем clip (звуковой или анимационный клип).
            var curve = new AnimationCurve(new Keyframe(0,.17f),new Keyframe(.66f,.235f),new Keyframe(1.32f,.17f)); // Задаём три ключа пульсации сигнала верстака.
            clip.SetCurve("",typeof(Transform),"localScale.y",curve); // Записываем ключевую кривую для свойства анимации.
            var settings = AnimationUtility.GetAnimationClipSettings(clip); // Читаем настройки клипа, чтобы включить повтор.
            settings.loopTime = true; // Включаем флаг settings.loopTime.
            AnimationUtility.SetAnimationClipSettings(clip,settings); // Сохраняем параметры воспроизведения клипа.
            AssetDatabase.CreateAsset(clip,"Assets/Resources/BenchBeaconPulse.anim"); // Сохраняем ключевой клип среди ресурсов, доступных игре.
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Beacon); // Инициализируем controller (компонент управления перемещением).
            controller.AddMotion(clip); // Добавляем клип в контроллер анимации сигнала верстака.
        } // Завершаем блок MakeBeacon().

        [MenuItem("Снежные покатушки/Собрать macOS")] // Добавляем в меню редактора команду «Собрать macOS».
        public static void Mac() => Build(BuildTarget.StandaloneOSX,"Builds/macOS/Снежные покатушки.app",false); // Собираем настольное приложение для macOS.

        [MenuItem("Снежные покатушки/Собрать Windows (OpenXR)")] // Добавляем в меню редактора команду «Собрать Windows (OpenXR)».
        public static void Windows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/SnowRides.exe",false); // Собираем исполняемый файл Windows с OpenXR.

        public static void VerifyAndMac() // Собираем проверочную и обычную версии для macOS.
        { // Открываем блок VerifyAndMac().
            SmokeBuild(); // Собираем специальную версию с автоматическими сценариями.
            Mac(); // Собираем настольное приложение для macOS.
        } // Завершаем блок VerifyAndMac().

        public static void SmokeBuild() => Build(BuildTarget.StandaloneOSX,"/tmp/lastdescent-smoke/LastDescent.app",true); // Собираем специальную версию с автоматическими сценариями.

        static void Build(BuildTarget target,string output,bool smoke) // Создаём необходимые объекты или запускаем сборку Unity.
        { // Открываем блок Build().
            Configure(); // Настраиваем компоненты или параметры сборки.
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target)) // Проверяем условие !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone….
                throw new System.InvalidOperationException("Установите модуль поддержки "+target+" через Unity Hub."); // Прерываем операцию исключением и сообщаем причину.
            if (target == BuildTarget.StandaloneOSX) // Проверяем условие target == BuildTarget.StandaloneOSX.
                PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone,1); // Выбираем архитектуру настольного приложения macOS.
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions // Запускаем сборку для заданной платформы и сохраняем в report.
            { // Открываем блок инициализатор объекта.
                scenes = System.Array.ConvertAll(Names,name => "Assets/Scenes/"+name+".unity"), // Сохраняем вычисленное значение в scenes.
                locationPathName = output, // Сохраняем вычисленное значение в locationPathName.
                target = target, // Обновляем target (целевая точка или скорость).
                options = smoke ? BuildOptions.Development : BuildOptions.None, // Задаём параметр запуска сборки Unity.
                extraScriptingDefines = smoke ? new[] {"LAST_DESCENT_SMOKE"} : System.Array.Empty<string>() // Задаём параметр запуска сборки Unity.
            }); // Закрываем вызов после передачи всех аргументов.
            if (report.summary.result != BuildResult.Succeeded) // Проверяем условие report.summary.result != BuildResult.Succeeded.
                throw new System.InvalidOperationException("Ошибка сборки: "+report.summary.result); // Прерываем операцию исключением и сообщаем причину.
        } // Завершаем блок Build().
    } // Завершаем блок ExpeditionBuild.
} // Завершаем пространство имён.
