using System.Collections; // Подключаем IEnumerator для корутин Unity.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.
using UnityEngine.XR; // Подключаем ввод и отслеживание устройств XR.
using UnityEngine.XR.Management; // Подключаем управление загрузчиком и жизненным циклом XR.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class VrHands : MonoBehaviour // Отслеживание камеры и правого контроллера OpenXR.
    { // Открываем блок VrHands.
        public bool Active { get; private set; } // Active — признак активного OpenXR.
        public bool Loading { get; private set; } = true; // Loading — признак запуска XR-подсистем.
        public bool UsePressed { get; private set; } // UsePressed — однокадровое срабатывание правого курка.
        public bool DropPressed { get; private set; } // DropPressed — однокадровое срабатывание кнопки хвата.
        public Transform Hand { get; private set; } // Hand — объект отслеживаемой правой руки.
        public Vector3 HeadPosition => viewCamera.transform.position; // Инициализируем HeadPosition (мировая позиция головы игрока).
        public string Status { get; private set; } = "Запускаем OpenXR…"; // Status — строка состояния для интерфейса.
        XRManagerSettings manager; // Объявляем manager для использования в этом блоке.
        Camera viewCamera; // Объявляем viewCamera для использования в этом блоке.
        Transform tracking; // tracking — родитель камеры и руки в координатах OpenXR.
        UnityEngine.CharacterController controller; // controller — компонент управления перемещением.
        bool trigger; // trigger — состояние курка в прошлом кадре.
        bool grip; // grip — состояние хвата в прошлом кадре.
        bool turning; // turning — защёлка поворота до отпускания стика.
        bool ownsLoader; // ownsLoader — признак, что загрузчик XR был создан этим компонентом.
        bool startedSubsystems; // startedSubsystems — признак запущенных XR-подсистем.

        public void Begin(Camera view, SetDesign art, Vector3 position) // Создаём капсулу, систему отсчёта и правый XR-контроллер.
        { // Открываем блок Begin().
            viewCamera = view; // Сохраняем вычисленное значение в viewCamera.
            transform.position = position; // Задаём позицию объекта в мировых координатах для transform.
            gameObject.layer = 2; // Игнорируем капсулу собственным лучом прицеливания.
            controller = gameObject.AddComponent<UnityEngine.CharacterController>(); // Добавляем компонент UnityEngine.CharacterController и сохраняем результат в controller.
            controller.center = new Vector3(0,.88f,0); // Задаём центр локальной области для controller.
            controller.height = 1.76f; // Задаём высоту коллайдера или объекта для controller.
            controller.radius = .28f; // Задаём радиус коллайдера, агента или эмиттера для controller.
            tracking = new GameObject("XR Tracking Origin").transform; // Создаём игровой объект «XR Tracking Origin».
            tracking.SetParent(transform,false); // Меняем родителя объекта в иерархии Unity.
            Hand = new GameObject("Правый XR-контроллер").transform; // Создаём игровой объект «Правый XR-контроллер».
            Hand.SetParent(tracking,false); // Меняем родителя объекта в иерархии Unity.
            art.Box("Рукоятка",new Vector3(0,-.03f,0),new Vector3(.075f,.1f,.17f),art.Orange,Hand); // Создаём элемент «Рукоятка» нужной формы и размера.
            art.Box("Указатель",new Vector3(0,0,.69f),new Vector3(.009f,.009f,1.24f),art.Yellow,Hand); // Создаём элемент «Указатель» нужной формы и размера.
            Hand.gameObject.SetActive(false); // Меняем видимость и активность объекта.
            StartCoroutine(StartLoader()); // Выполняем вызов StartCoroutine.
        } // Завершаем блок Begin().

        IEnumerator StartLoader() // Запускаем OpenXR на Windows или выбираем настольное управление.
        { // Открываем блок StartLoader().
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN // Компилируем запуск OpenXR для редактора и сборки Windows.
            manager = XRGeneralSettings.Instance?.Manager; // Сохраняем вычисленное значение в manager.
            if (manager != null) // Проверяем, доступна ли ссылка на manager.
            { // Открываем блок условия.
                if (manager.activeLoader == null) // Проверяем, отсутствует ли manager.activeLoader.
                { // Открываем блок условия.
                    yield return manager.InitializeLoader(); // Ждём завершения вложенной корутины.
                    ownsLoader = manager.activeLoader != null; // Обновляем ownsLoader (признак, что загрузчик XR был создан этим компонентом).
                } // Завершаем блок условия.
                var loader = manager.activeLoader; // Инициализируем loader (загрузчик активной среды XR).
                var display = loader?.GetLoadedSubsystem<XRDisplaySubsystem>(); // Инициализируем display (контейнер деталей на верстаке).
                if (display != null) // Проверяем, доступна ли ссылка на display.
                { // Открываем блок условия.
                    manager.StartSubsystems(); // Запускаем загруженные подсистемы OpenXR.
                    startedSubsystems = true; // Включаем флаг startedSubsystems.
                    float deadline = Time.realtimeSinceStartup+4; // Инициализируем deadline (крайний момент ожидания).
                    while (!display.running && Time.realtimeSinceStartup < deadline) // Повторяем цикл, пока !display.running && Time.realtimeSinceStartup < deadline.
                        yield return null; // Приостанавливаем корутину до следующего кадра.
                    if (display.running) // Проверяем условие display.running.
                    { // Открываем блок условия.
                        var input = loader.GetLoadedSubsystem<XRInputSubsystem>(); // Получаем подсистему, которая сообщает позы шлема и контроллеров.
                        if (input != null && !input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor) && // Начинаем проверку составного условия: input != null && !input.TrySetTrackingOriginMode(TrackingOrig….
                            input.GetTrackingOriginMode() == TrackingOriginModeFlags.Device) // Продолжаем проверку, используя только режим отсчёта от устройства.
                            tracking.localPosition = Vector3.up*1.65f; // Задаём позицию относительно родителя для tracking.
                        Active = true; // Включаем флаг Active.
                        Status = "OpenXR · правый курок: взять / установить · хват: отпустить"; // Обновляем Status (строка состояния для интерфейса).
                        viewCamera.transform.SetParent(tracking,false); // Меняем родителя объекта в иерархии Unity.
                        viewCamera.stereoTargetEye = StereoTargetEyeMask.Both; // Задаём глаза, для которых камера выводит изображение для viewCamera.
                        Hand.gameObject.SetActive(true); // Меняем видимость и активность объекта.
                    } // Завершаем блок условия.
                } // Завершаем блок условия.
                if (!Active) ReleaseLoader(); // XR не запущен, отслеживать контроллеры пока нельзя. Останавливаем запущенные подсистемы и освобождаем загрузчик.
            } // Завершаем блок условия.
#else // Выбираем настольную ветку для остальных платформ.
            yield return null; // Приостанавливаем корутину до следующего кадра.
#endif // Завершаем условие компиляции.
            if (!Active) Status = "Тренировка без шлема · управление мышью и клавиатурой"; // XR не запущен, отслеживать контроллеры пока нельзя. При совпадении обновляем Status.
            Loading = false; // Выключаем флаг Loading.
        } // Завершаем блок StartLoader().

        public void Track(bool allowInput) // Читаем положение шлема, контроллеров и команды XR.
        { // Открываем блок Track().
            if (!Active) return; // XR не запущен, отслеживать контроллеры пока нельзя. Если проверка проходит, выходим.
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head); // Получаем устройство для указанного узла XR и сохраняем в head.
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand); // Получаем устройство для указанного узла XR и сохраняем в right.
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand); // Получаем устройство для указанного узла XR и сохраняем в left.
            float originHeight = tracking.localPosition.y; // Берём смещение XR Origin для резервной позы устройств.
            ApplyPose(head,viewCamera.transform,new Vector3(0,1.65f-originHeight,0)); // Назначаем положение и поворот из отслеживаемого устройства.
            ApplyPose(right,Hand,new Vector3(.28f,1.25f-originHeight,.44f)); // Назначаем положение и поворот из отслеживаемого устройства.
            UsePressed = DropPressed = false; // Обновляем UsePressed (однокадровое срабатывание правого курка).
            if (!allowInput) return; // Ввод отключён, поэтому завершаем обработку этого кадра. Если проверка проходит, выходим.
            left.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 move); // Считываем значение органа управления или данные XR-позы.
            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward,Vector3.up).normalized; // Инициализируем forward (направление движения вперёд).
            Vector3 rightward = Vector3.Cross(Vector3.up,forward); // Инициализируем rightward (перпендикуляр к направлению взгляда для бокового движения).
            controller.Move((forward*move.y+rightward*move.x)*Time.deltaTime*2.25f + Vector3.down*Time.deltaTime); // Передаём контроллеру смещение с проверкой столкновений.
            right.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 turn); // Считываем значение органа управления или данные XR-позы.
            bool wantsTurn = Mathf.Abs(turn.x) > .7f; // Проверяем, достаточно ли сильно отклонён правый стик для поворота.
            if (wantsTurn && !turning) // Обрабатываем только первое пересечение порога правого стика.
                transform.RotateAround(viewCamera.transform.position,Vector3.up,Mathf.Sign(turn.x)*30); // Поворачиваем объект вокруг заданной точки.
            turning = wantsTurn; // Обновляем turning (защёлка поворота до отпускания стика).
            if (!right.TryGetFeatureValue(CommonUsages.triggerButton,out bool pressed)) // Проверяем условие !right.TryGetFeatureValue(CommonUsages.triggerButton,out bool pre….
                right.TryGetFeatureValue(CommonUsages.primaryButton,out pressed); // Считываем значение органа управления или данные XR-позы.
            right.TryGetFeatureValue(CommonUsages.gripButton,out bool grabbed); // Считываем значение органа управления или данные XR-позы.
            UsePressed = pressed && !trigger; // Регистрируем только новый фронт нажатия курка.
            DropPressed = grabbed && !grip; // Регистрируем только новый фронт нажатия хвата.
            trigger = pressed; // Обновляем trigger (состояние курка в прошлом кадре).
            grip = grabbed; // Обновляем grip (состояние хвата в прошлом кадре).
        } // Завершаем блок Track().

        static void ApplyPose(InputDevice device, Transform pivot, Vector3 fallback) // Назначаем положение и поворот из отслеживаемого устройства.
        { // Открываем блок ApplyPose().
            pivot.localPosition = device.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 position) // Задаём позицию относительно родителя для pivot.
                ? position : fallback; // Подставляем значение при выполнении условия: position : fallback.
            pivot.localRotation = device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rotation) // Задаём поворот относительно родителя для pivot.
                ? rotation : Quaternion.identity; // Подставляем значение при выполнении условия: rotation : Quaternion.identity.
        } // Завершаем блок ApplyPose().

        void ReleaseLoader() // Останавливаем запущенные подсистемы и освобождаем загрузчик.
        { // Открываем блок ReleaseLoader().
            if (manager == null) return; // Проверяем, отсутствует ли manager. Если проверка проходит, выходим.
            if (startedSubsystems) manager.StopSubsystems(); // Выполняем ветку при активном условии: признак запущенных XR-подсистем. Останавливаем подсистемы OpenXR.
            if (ownsLoader) manager.DeinitializeLoader(); // Выполняем ветку при активном условии: признак, что загрузчик XR был создан этим компонентом. Освобождаем ресурсы XR-загрузчика.
            startedSubsystems = ownsLoader = false; // Обновляем startedSubsystems (признак запущенных XR-подсистем).
        } // Завершаем блок ReleaseLoader().

        void OnDestroy() => ReleaseLoader(); // Освобождаем ресурсы при уничтожении компонента.
    } // Завершаем блок VrHands.
} // Завершаем пространство имён.
