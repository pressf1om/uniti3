#if LAST_DESCENT_SMOKE // Включаем проверки только в специальной тестовой сборке.
using System; // Подключаем базовые типы и исключения .NET.
using System.Collections; // Подключаем IEnumerator для корутин Unity.
using System.IO; // Подключаем чтение и запись файлов и каталогов.
using System.Reflection; // Подключаем доступ к методам для проверочного сценария.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.
using UnityEngine.InputSystem; // Подключаем чтение клавиатуры и мыши через Input System.
using UnityEngine.InputSystem.LowLevel; // Подключаем низкоуровневые события виртуальной клавиатуры.
using UnityEngine.SceneManagement; // Подключаем переходы между сценами.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    sealed class PlaythroughVerification : MonoBehaviour // Проверочные сценарии, доступные в специальной сборке.
    { // Открываем блок PlaythroughVerification.
        const string Folder = "/tmp/lastdescent-verification"; // Инициализируем Folder (папка временных скриншотов проверки).
        string mode; // mode — выбранный режим или параметр запуска.
        bool failed; // failed — признак ошибки проверочного запуска.

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] // Просим Unity проверить аргументы после загрузки первой сцены.
        static void StartIfRequested() // Запускаем проверку только при переданном параметре процесса.
        { // Открываем блок StartIfRequested().
            string mode = Array.Find(Environment.GetCommandLineArgs(),a => a.StartsWith("-verify-")); // Читаем аргументы запуска программы и сохраняем в mode.
            if (mode == null || FindAnyObjectByType<PlaythroughVerification>() != null) return; // Проверяем условие mode == null || FindAnyObjectByType<PlaythroughVerification>() !=…. Если проверка проходит, выходим.
            var runner = new GameObject("CONTINUOUS PLAYTHROUGH").AddComponent<PlaythroughVerification>(); // Добавляем компонент PlaythroughVerification и сохраняем в runner.
            runner.mode = mode; // Обновляем runner.mode (выбранный режим или параметр запуска).
            DontDestroyOnLoad(runner); // Выполняем вызов DontDestroyOnLoad.
        } // Завершаем блок StartIfRequested().

        IEnumerator Start() // Выбираем и выполняем автоматический сценарий проверки.
        { // Открываем блок Start().
            Application.logMessageReceived += OnLog; // Изменяем Application.logMessageReceived на величину справа.
            Directory.CreateDirectory(Folder); // Создаём рабочую папку, если её ещё нет.
            float start = Time.realtimeSinceStartup; // Инициализируем start (начальная точка или момент запуска).
            if (mode == "-verify-solo") yield return Solo(); // Проверяем условие mode == "-verify-solo".
            else if (mode == "-verify-xr") yield return SimulatedWorkshop(); // Проверяем захват и сборку виртуальным контроллером.
            else yield return Cooperative(mode == "-verify-host"); // Исполняем действие для ветки, где условие не выполнено.
            Debug.Log("PLAYTHROUGH VERIFIED "+mode+" "+(Time.realtimeSinceStartup-start)); // Записываем диагностическое сообщение в журнал Unity.
            Application.Quit(failed ? 1 : 0); // Завершаем процесс и передаём код результата.
        } // Завершаем блок Start().

        void OnLog(string message,string stack,LogType kind) // Отмечаем ошибки Unity в результате проверки.
        { // Открываем блок OnLog().
            if (kind is not (LogType.Error or LogType.Exception or LogType.Assert)) return; // Проверяем условие kind is not (LogType.Error or LogType.Exception or LogType.Assert). Если проверка проходит, выходим.
            failed = true; // Включаем флаг failed.
            if (kind is LogType.Exception or LogType.Assert) Application.Quit(1); // Проверяем условие kind is LogType.Exception or LogType.Assert. Завершаем процесс и передаём код результата.
        } // Завершаем блок OnLog().

        IEnumerator Solo() // Проверяем одиночную цепочку от меню до финиша и мастерской.
        { // Открываем блок Solo().
            yield return new WaitForSeconds(.7f); // Ожидаем указанное время, не блокируя основной поток.
            yield return Capture("menu"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            Expedition.Begin(ExpeditionMode.Solo,""); // Выполняем вызов Expedition.Begin.
            yield return new WaitForSeconds(.8f); // Ожидаем указанное время, не блокируя основной поток.
            var game = FindAnyObjectByType<LastDescentGame>(); // Находим компонент LastDescentGame и сохраняем в game.
            var site = game.Crash; // Инициализируем site (компонент плато с доступом к деталям).
            yield return Capture("plateau"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            var drone = FindAnyObjectByType<SurveyDrone>(); // Находим компонент SurveyDrone и сохраняем в drone.
            var keyboard = InputSystem.AddDevice<Keyboard>(); // Инициализируем keyboard (активное устройство клавиатуры).
            Vector3 playerPosition = site.Player.transform.position; // Запоминаем позицию пилота до передачи управления дрону.
            yield return Tap(keyboard,Key.G); // Имитируем одно нажатие клавиши в проверке, прежде чем продолжить сценарий.
            Require(site.DronePiloted && game.View.transform.parent != site.Player.transform,"G takes control of the survey drone"); // Проверяем условие теста: site.DronePiloted && game.View.transform.parent != site.Player.transfo….
            float altitude = site.DroneAltitude; // Запоминаем исходную высоту перед тестом подъёма.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space)); // Отправляем тестовое состояние устройства ввода.
            yield return new WaitForSeconds(.4f); // Ожидаем указанное время, не блокируя основной поток.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); // Отправляем тестовое состояние устройства ввода.
            yield return null; // Приостанавливаем корутину до следующего кадра.
            Require(site.DroneAltitude > altitude+.5f,"drone ascends with Space"); // Проверяем условие теста: site.DroneAltitude > altitude+.5f.
            var pilot = site.Player.transform.Find("Пилот экспедиции"); // Инициализируем pilot (модель пилота, видимая с дрона).
            Require(pilot != null && pilot.gameObject.activeInHierarchy && pilot.GetComponentInChildren<Renderer>() != null, // Проверяем условие теста: pilot != null && pilot.gameObject.activeInHierarchy && pilot.GetCompon….
                "the player has a visible model in drone view"); // Выполняем вызов "the player has a visible model in drone view");.
            var airframe = game.View.transform.parent; // Находим корпус дрона, к которому привязана камера.
            airframe.SetPositionAndRotation(playerPosition+new Vector3(0,3.8f,-7.8f),Quaternion.identity); // Устанавливаем мировую позицию и поворот.
            yield return Capture("drone-pilot"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            Time.timeScale = 3; // Задаём масштаб игрового времени для Time.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space)); // Отправляем тестовое состояние устройства ввода.
            yield return WaitFor(() => site.DroneAltitude > 11,"drone climbs above the rocks at the plateau edge"); // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift)); // Отправляем тестовое состояние устройства ввода.
            yield return WaitFor(() => game.View.transform.position.z >= DescentRun.ScoutEntrance+32, // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
                "drone crosses the plateau edge into the real descent track"); // Выполняем вызов "drone crosses the plateau edge into the real descent….
            var course = GameObject.Find("Горный спуск").GetComponent<MeshCollider>(); // Получаем компонент MeshCollider и сохраняем в course.
            Require(course != null && course.bounds.max.z > DescentRun.ScoutEntrance+DescentRun.FinishDistance, // Проверяем условие теста: course != null && course.bounds.max.z > DescentRun.ScoutEntrance+Desce….
                "the full descent is present in the drone scene"); // Выполняем вызов "the full descent is present in the drone scene");.
            yield return Capture("drone-slope"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            yield return WaitFor(() => game.View.transform.position.z >= DescentRun.ScoutEntrance+DescentRun.FinishDistance, // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
                "drone can reach the weather station"); // Выполняем вызов "drone can reach the weather station");.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); // Отправляем тестовое состояние устройства ввода.
            Time.timeScale = 1; // Задаём масштаб игрового времени для Time.
            yield return null; // Приостанавливаем корутину до следующего кадра.
            yield return Tap(keyboard,Key.G); // Имитируем одно нажатие клавиши в проверке, прежде чем продолжить сценарий.
            Require(!site.DronePiloted && !pilot.gameObject.activeSelf && game.View.transform.parent == site.Player.transform // Проверяем условие теста: !site.DronePiloted && !pilot.gameObject.activeSelf && game.View.transf….
                && Vector3.Distance(site.Player.transform.position,playerPosition)<.1f,"G restores the player camera and position"); // Добавляем к проверке условие Vector3.Distance(site.Player.transform.position,playerPosit….
            Vector3 startingPosition = drone.transform.position; // Сохраняем положение агента для проверки, что патруль продолжился.
            var parts = FindObjectsByType<SledPart>(FindObjectsSortMode.None); // Находим объекты типа SledPart и сохраняем в parts.
            Require(parts.Length == 4,"four spawned parts"); // Проверяем условие теста: parts.Length == 4.
            foreach (var part in parts) // Берём очередной элемент part из parts.
            { // Открываем блок перебора элементов.
                MoveWalker(site,part.transform.position + new Vector3(.9f,0,-1.05f),part.transform.position); // Выполняем вызов MoveWalker.
                if (site.Focus != part) // Проверяем условие site.Focus != part.
                { // Открываем блок условия.
                    foreach (var ray in Physics.RaycastAll(site.View.transform.position,site.View.transform.forward,5)) // Берём очередной элемент ray из Physics.RaycastAll(site.View.transform.position….
                        Debug.Log("RAY "+ray.collider.name+" "+ray.distance); // Записываем диагностическое сообщение в журнал Unity.
                    Debug.Log("RAY FROM "+site.View.transform.position+" TO "+part.transform.position // Записываем диагностическое сообщение в журнал Unity.
                        +" FORWARD "+site.View.transform.forward+" BOUNDS "+part.GetComponent<Collider>().bounds); // Получаем компонент Collider.
                } // Завершаем блок условия.
                Require(site.Focus == part,"desktop ray found "+part.Label); // Проверяем условие теста: site.Focus == part.
                Use(site); // Исполняем доступное действие взаимодействия.
                Require(site.Held == part,"pickup "+part.Label); // Проверяем условие теста: site.Held == part.
                MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench); // Выполняем вызов MoveWalker.
                Use(site); // Исполняем доступное действие взаимодействия.
                Require(site.Held == null,"installed "+part.Label); // Проверяем условие теста: site.Held == null.
            } // Завершаем блок перебора элементов.
            Require(site.Complete,"all four parts installed"); // Проверяем условие теста: site.Complete.
            yield return new WaitForSeconds(1.35f); // Ожидаем указанное время, не блокируя основной поток.
            Require(Vector3.Distance(startingPosition,drone.transform.position) > .15f,"NavMesh drone moved"); // Проверяем условие теста: Vector3.Distance(startingPosition,drone.transform.position) > .15f.
            yield return Capture("assembled"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            Use(site); // Исполняем доступное действие взаимодействия.
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Descent"); // Читаем сведения о текущей активной сцене, прежде чем продолжить сценарий.
            game = FindAnyObjectByType<LastDescentGame>(); // Находим компонент LastDescentGame и сохраняем результат в game.
            Require(Expedition.Installed == Expedition.Complete,"assembly state transferred"); // Проверяем условие теста: Expedition.Installed == Expedition.Complete.
            var run = game.Descent; // Инициализируем run (компонент спуска с доступом к состоянию саней).
            Require(DescentRun.FinishDistance == 420,"extended course is 420 metres"); // Проверяем условие теста: DescentRun.FinishDistance == 420.
            Require(!run.FirstPerson,"chase camera is selected at the start"); // Проверяем условие теста: !run.FirstPerson.
            yield return Capture("descent"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            yield return Tap(keyboard,Key.V); // Имитируем одно нажатие клавиши в проверке, прежде чем продолжить сценарий.
            Require(run.FirstPerson && Mathf.Abs(game.View.transform.position.z-run.Distance)<.9f, // Проверяем условие теста: run.FirstPerson && Mathf.Abs(game.View.transform.position.z-run.Distan….
                "V switches to the rider camera during the run"); // Выполняем вызов "V switches to the rider camera during the run");.
            yield return Capture("descent-first-person"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            yield return Tap(keyboard,Key.V); // Имитируем одно нажатие клавиши в проверке, прежде чем продолжить сценарий.
            Require(!run.FirstPerson && run.Distance-game.View.transform.position.z>3, // Проверяем условие теста: !run.FirstPerson && run.Distance-game.View.transform.position.z>3,.
                "V switches back to the chase camera during the run"); // Выполняем вызов "V switches back to the chase camera during the run");.
            InputSystem.RemoveDevice(keyboard); // Выполняем вызов InputSystem.RemoveDevice.
            game.enabled = false; // Задаём флаг активности компонента для game.
            Time.timeScale = 2; // Задаём масштаб игрового времени для Time.
            float expires = Time.realtimeSinceStartup+45; // Инициализируем expires (крайний момент ожидания теста).
            bool reachedGorge = false; // Инициализируем reachedGorge (отметка прохождения участка ущелья).
            while (!run.Finished && !run.Crashed && Time.realtimeSinceStartup < expires) // Повторяем цикл, пока !run.Finished && !run.Crashed && Time.realtimeSinceStartup < exp….
            { // Открываем блок ожидания условия.
                run.Drive(true,run.Distance < 10 ? 1 : 0,false,true); // Принимаем команды управления и обновляем эффекты заезда.
                if (!reachedGorge && run.Distance >= 323) // Проверяем условие !reachedGorge && run.Distance >= 323.
                { // Открываем блок условия.
                    reachedGorge = true; // Включаем флаг reachedGorge.
                    run.ToggleCamera(); // Переключаем вид сзади и камеру от первого лица.
                    yield return Capture("descent-gorge"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
                } // Завершаем блок условия.
                yield return null; // Приостанавливаем корутину до следующего кадра.
            } // Завершаем блок ожидания условия.
            Time.timeScale = 1; // Задаём масштаб игрового времени для Time.
            Require(reachedGorge && run.Finished && !run.Crashed,"completed the extended course through the gorge to the weather station"); // Проверяем условие теста: reachedGorge && run.Finished && !run.Crashed.
            yield return Capture("arrival"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
            Expedition.Begin(ExpeditionMode.VR,""); // Выполняем вызов Expedition.Begin.
            yield return new WaitForSeconds(.7f); // Ожидаем указанное время, не блокируя основной поток.
            site = FindAnyObjectByType<CrashSite>(); // Находим компонент CrashSite и сохраняем результат в site.
            Require(site.IsVR && !string.IsNullOrEmpty(site.VrStatus),"VR workshop desktop fallback"); // Проверяем условие теста: site.IsVR && !string.IsNullOrEmpty(site.VrStatus).
            yield return Capture("workshop"); // Фиксируем состояние кадра для проверки, прежде чем продолжить сценарий.
        } // Завершаем блок Solo().

        IEnumerator SimulatedWorkshop() // Проверяем штатный XR Interaction Simulator без оборудования.
        { // Начинаем сценарий XR.
            SceneManager.LoadScene("WorkshopSimulation"); // Открываем отдельный учебный стенд.
            yield return null; // Даём Unity активировать сцену.
            var workshop = FindAnyObjectByType<WorkshopSimulation>(); // Находим стенд после загрузки.
            Require(workshop != null,"XR workshop loaded"); // Проверяем точку входа сцены.
            var keyboard = InputSystem.AddDevice<Keyboard>(); // Добавляем тестовую клавиатуру для симулятора.
            yield return new WaitForSeconds(.5f); // Даём XRI создать виртуальные устройства.
            int heads = 0, controllers = 0; // Считаем виртуальное оборудование в Input System.
            foreach (var device in InputSystem.devices) // Проверяем зарегистрированные устройства.
            { // Начинаем проверку типа устройства.
                if (device.layout == "XRSimulatedHMD") heads++; // Обнаруживаем виртуальный шлем.
                if (device.layout == "XRSimulatedController") controllers++; // Обнаруживаем виртуальный контроллер.
            } // Завершаем подсчёт устройств.
            Require(heads == 1 && controllers == 2,"one virtual HMD and two virtual controllers"); // Проверяем состав XR-устройств.
            yield return Tap(keyboard,Key.R); // Выбираем правую виртуальную руку.
            yield return Hold(keyboard,Key.T); // Нажимаем виртуальный курок.
            yield return WaitFor(() => workshop.Held,"right XR ray selected the sled strap"); // Ждём фактический выбор через XRI.
            yield return Capture("xr-simulator-grab"); // Сохраняем кадр захвата для отчёта.
            yield return Hold(keyboard,Key.E); // Нажимаем основную кнопку виртуального контроллера.
            yield return WaitFor(() => workshop.Installed && !workshop.Held,"virtual primary button installed the sled strap"); // Проверяем установку и освобождение луча.
            yield return Capture("xr-simulator-installed"); // Сохраняем кадр результата для отчёта.
            yield return Tap(keyboard,Key.H); // Переключаемся на виртуальный шлем.
            Vector3 position = workshop.Head.position; // Запоминаем исходную позу шлема.
            yield return Hold(keyboard,Key.W); // Смещаем виртуальный шлем вперёд.
            Require(Vector3.Distance(position,workshop.Head.position)>.05f,"virtual HMD drives the XR camera pose"); // Проверяем изменение камеры от виртуальной позы.
            InputSystem.RemoveDevice(keyboard); // Убираем тестовую клавиатуру.
        } // Завершаем сценарий XR.

        static IEnumerator Hold(Keyboard keyboard,Key key) // Удерживаем клавишу достаточно долго для обновления XR.
        { // Начинаем удержание клавиши.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key)); // Передаём состояние нажатия.
            yield return new WaitForSeconds(.25f); // Даём симулятору прочитать клавишу.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); // Отпускаем клавишу.
            yield return null; // Даём Input System обновить состояние.
        } // Завершаем удержание.

        static IEnumerator Tap(Keyboard keyboard,Key key) // Отправляем в Input System короткое нажатие клавиши.
        { // Открываем блок Tap().
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key)); // Отправляем тестовое состояние устройства ввода.
            yield return null; // Приостанавливаем корутину до следующего кадра.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); // Отправляем тестовое состояние устройства ввода.
            yield return null; // Приостанавливаем корутину до следующего кадра.
        } // Завершаем блок Tap().

        static void MoveWalker(CrashSite site,Vector3 position,Vector3 target) // Размещаем игрока и камеру для проверочного взаимодействия.
        { // Открываем блок MoveWalker().
            var controller = site.Player.GetComponent<CharacterController>(); // Получаем компонент CharacterController и сохраняем в controller.
            controller.enabled = false; // Задаём флаг активности компонента для controller.
            site.Player.transform.position = new Vector3(position.x,.08f,position.z); // Задаём позицию объекта в мировых координатах для site.Player.transform.
            controller.enabled = true; // Задаём флаг активности компонента для controller.
            site.View.transform.rotation = Quaternion.LookRotation(target-site.View.transform.position); // Задаём поворот объекта для site.View.transform.
            Physics.SyncTransforms(); // Обновляем положения коллайдеров перед проверочным лучом.
            site.Step(false); // Обновляем ввод, объекты и подсказки в текущем кадре.
        } // Завершаем блок MoveWalker().

        static void Use(CrashSite site) // Исполняем доступное действие взаимодействия.
            => typeof(CrashSite).GetMethod("Use",BindingFlags.Instance|BindingFlags.NonPublic) // Указываем вычисляемый результат выражения.
                .Invoke(site,new object[]{site.View.transform}); // Вызываем зарегистрированный обработчик события.

        IEnumerator Cooperative(bool host) // Проверяем подключение, общую сборку и старт обоих игроков.
        { // Открываем блок Cooperative().
            yield return new WaitForSeconds(.4f); // Ожидаем указанное время, не блокируя основной поток.
            Expedition.Begin(host ? ExpeditionMode.Host : ExpeditionMode.Guest,"127.0.0.1"); // Выполняем вызов Expedition.Begin.
            yield return new WaitForSeconds(.65f); // Ожидаем указанное время, не блокируя основной поток.
            var site = FindAnyObjectByType<CrashSite>(); // Находим компонент CrashSite и сохраняем в site.
            float expires = Time.realtimeSinceStartup+12; // Инициализируем expires (крайний момент ожидания теста).
            while (site.NetworkStatus != (host ? "Напарник подключён" : "Подключено · общая сборка")) // Повторяем цикл, пока site.NetworkStatus != (host ? "Напарник подключён" : "Подключено….
            { // Открываем блок ожидания условия.
                if (Time.realtimeSinceStartup >= expires) // Проверяем условие Time.realtimeSinceStartup >= expires.
                    throw new TimeoutException("KCP localhost: "+site.NetworkStatus); // Прерываем операцию исключением и сообщаем причину.
                yield return null; // Приостанавливаем корутину до следующего кадра.
            } // Завершаем блок ожидания условия.
            Debug.Log("PLAYTHROUGH OK KCP localhost connected"); // Записываем диагностическое сообщение в журнал Unity.
            if (host) // Выбираем ветку, которую исполняет ведущий.
            { // Открываем блок условия.
                foreach (var kind in new[] { SledPartKind.Frame,SledPartKind.LeftRunner,SledPartKind.RightRunner }) // Берём очередной элемент kind из new[] { SledPartKind.Frame,SledPartKind.LeftRun….
                    yield return InstallNetworkPart(site,kind); // Ждём завершения вложенной корутины.
            } // Завершаем блок условия.
            else // Выполняем запасной вариант при ложном условии.
            { // Открываем блок альтернативной ветки.
                yield return WaitFor(() => (site.Installed & 7) == 7,"guest received the three parts installed by host"); // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
                yield return InstallNetworkPart(site,SledPartKind.Strap); // Ждём завершения вложенной корутины.
            } // Завершаем блок альтернативной ветки.
            yield return WaitFor(() => site.Complete,"full assembly state reaches both players"); // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
            if (!host) // Выбираем ветку, которую исполняет гость.
                yield return WaitFor(() => site.NetworkStatus.StartsWith("Связь завершена"),"guest keeps assembled sled after host leaves"); // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
            MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench); // Выполняем вызов MoveWalker.
            Use(site); // Исполняем доступное действие взаимодействия.
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Descent", // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
                host ? "host starts a descent first" : "guest starts descent after host leaves"); // Выполняем вызов host ? "host starts a descent first" : "guest starts d….
        } // Завершаем блок Cooperative().

        static IEnumerator InstallNetworkPart(CrashSite site,SledPartKind kind) // Проверяем сетевой подбор и установку выбранной детали.
        { // Открываем блок InstallNetworkPart().
            var part = Array.Find(FindObjectsByType<SledPart>(FindObjectsSortMode.None),p => p.Kind == kind); // Находим объекты типа SledPart и сохраняем в part.
            MoveWalker(site,part.transform.position+new Vector3(.75f,0,-1),part.transform.position); // Выполняем вызов MoveWalker.
            Require(site.Focus == part,"player found network part "+kind); // Проверяем условие теста: site.Focus == part.
            Use(site); // Исполняем доступное действие взаимодействия.
            yield return WaitFor(() => site.Held == part,"pickup acknowledged by host "+kind); // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
            MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench); // Выполняем вызов MoveWalker.
            Use(site); // Исполняем доступное действие взаимодействия.
            yield return WaitFor(() => (site.Installed & 1 << (int)kind) != 0,"installation acknowledged by host "+kind); // Ждём выполнения условия в сценарии проверки, прежде чем продолжить сценарий.
        } // Завершаем блок InstallNetworkPart().

        static IEnumerator WaitFor(Func<bool> condition,string message) // Ждём нужного состояния до истечения лимита.
        { // Открываем блок WaitFor().
            float expires = Time.realtimeSinceStartup+12; // Инициализируем expires (крайний момент ожидания теста).
            while (!condition() && Time.realtimeSinceStartup < expires) yield return null; // Повторяем цикл, пока !condition() && Time.realtimeSinceStartup < expires) yield retur….
            Require(condition(),message); // Проверяем условие теста: condition(),message);.
        } // Завершаем блок WaitFor().

        static IEnumerator Capture(string name) // Сохраняем кадр Unity после окончания отрисовки.
        { // Открываем блок Capture().
            yield return new WaitForEndOfFrame(); // Ждём завершения отрисовки кадра.
            ScreenCapture.CaptureScreenshot(Path.Combine(Folder,name+".png")); // Сохраняем отрисованный кадр в PNG.
            yield return new WaitForSeconds(.24f); // Ожидаем указанное время, не блокируя основной поток.
        } // Завершаем блок Capture().

        static void Require(bool condition,string message) // Останавливаем проверку, если ожидаемое условие не выполняется.
        { // Открываем блок Require().
            if (!condition) throw new InvalidOperationException("PLAYTHROUGH FAILED "+message); // Проверяем условие !condition.
            Debug.Log("PLAYTHROUGH OK "+message); // Записываем диагностическое сообщение в журнал Unity.
        } // Завершаем блок Require().
    } // Завершаем блок PlaythroughVerification.
} // Завершаем пространство имён.
#endif // Завершаем условие компиляции.
