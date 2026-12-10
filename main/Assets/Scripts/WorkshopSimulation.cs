using System.Collections.Generic; // Храним список созданных действий Input System.
using Unity.XR.CoreUtils; // Собираем игровую систему координат XR Origin.
using UnityEngine; // Используем компоненты и геометрию Unity.
using UnityEngine.InputSystem; // Привязываем клавиши и виртуальные XR-устройства.
using UnityEngine.XR.Interaction.Toolkit; // Подключаем менеджер взаимодействий XR.
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers; // Передаём действия симулятору и лучу.
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation; // Создаём официальный XR Interaction Simulator.
using UnityEngine.XR.Interaction.Toolkit.Interactables; // Даём детали стандартный захват XRI.
using UnityEngine.XR.Interaction.Toolkit.Interactors; // Используем луч виртуальной правой руки.

namespace LastDescent // Отдельная учебная сцена использует ресурсы игры.
{ // Начинаем пространство проекта.
    public sealed class WorkshopSimulation : MonoBehaviour // Демонстрируем XR-ввод без физического шлема.
    { // Начинаем компонент сцены.
        readonly List<InputAction> actions = new(); // Храним действия, чтобы отключить их при выходе.
        XRInteractionManager manager; // Менеджер связывает луч и захватываемую деталь.
        XRRayInteractor ray; // Луч правого виртуального контроллера.
        XRGrabInteractable detail; // Деталь саней, которую можно захватить.
        Transform cameraPose, rightPose, leftPose, mount; // Трансформы головы, рук и крепления.
        XRInteractionSimulator simulator; // Выбираем активное виртуальное устройство.
        InputAction backToMenu, selectRight, headPosition, headRotation, rightPosition, rightRotation, leftPosition, leftRotation, mountInput; // Считываем виртуальные устройства.
        LineRenderer pointer; // Отображаем направление луча.
        TextMesh counter; // Показываем число собранных деталей на табличке.
        public bool Held => detail != null && detail.isSelected; // Проверяем захват через XRI.
        public bool Installed { get; private set; } // Фиксируем установку детали на верстаке.
        public Transform Head => cameraPose; // Открываем позу головы для проверки.

        void Awake() // Строим сцену из ресурсов учебной игры.
        { // Начинаем настройку мастерской.
            var art = new SetDesign(); // Получаем материалы основного проекта.
            manager = gameObject.AddComponent<XRInteractionManager>(); // Регистрируем менеджер взаимодействий XRI.
            var rig = new GameObject("XR Origin"); // Создаём корень системы координат XR.
            rig.transform.position = Vector3.up*1.55f; // Поднимаем виртуальную систему отсчёта на высоту глаз.
            rig.SetActive(false); // Подключаем камеру и руки до инициализации рига.
            var origin = rig.AddComponent<XROrigin>(); // Добавляем стандартный XR Origin.
            var tracking = new GameObject("Camera Offset").transform; // Объект хранит смещение высоты пола.
            tracking.SetParent(rig.transform,false); // Закрепляем систему отсчёта под ригом.
            cameraPose = new GameObject("XR Camera").transform; // Создаём трансформ виртуального шлема.
            cameraPose.SetParent(tracking,false); // Поза шлема будет локальной относительно системы отсчёта.
            cameraPose.gameObject.tag = "MainCamera"; // Помечаем камеру для редактора и XRI.
            var view = cameraPose.gameObject.AddComponent<Camera>(); // Выводим изображение виртуального шлема.
            view.fieldOfView = 72; // Оставляем верстак и сани в поле зрения.
            view.nearClipPlane = .035f; // Сохраняем изображение предмета рядом с камерой.
            view.stereoTargetEye = StereoTargetEyeMask.None; // В этой учебной сцене выводим кадр на монитор.
            cameraPose.gameObject.AddComponent<AudioListener>(); // Подключаем единственного слушателя сцены.
            origin.Camera = view; // Передаём камеру XR Origin.
            origin.CameraFloorOffsetObject = tracking.gameObject; // Передаём объект смещения.
            origin.CameraYOffset = 0; // Оставляем единственное смещение высоты на корне рига.
            leftPose = new GameObject("Левый виртуальный контроллер").transform; // Создаём позу левой руки.
            rightPose = new GameObject("Правый виртуальный контроллер").transform; // Создаём позу правой руки.
            leftPose.SetParent(tracking,false); // Применяем ту же систему отсчёта к левой руке.
            rightPose.SetParent(tracking,false); // Применяем ту же систему отсчёта к правой руке.
            ray = rightPose.gameObject.AddComponent<XRRayInteractor>(); // Подключаем штатный XR-луч.
            ray.maxRaycastDistance = 4; // Ограничиваем дистанцию захвата.
            ray.enableUIInteraction = false; // Оставляем луч для взаимодействия с трёхмерной деталью.
            ray.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Toggle; // Первый курок захватывает, второй отпускает.
            ray.selectInput = Button("Курок правой руки","<XRSimulatedController>{RightHand}/triggerButton"); // Берём событие с виртуального устройства.
            pointer = rightPose.gameObject.AddComponent<LineRenderer>(); // Рисуем видимый луч.
            pointer.positionCount = 2; // Луч соединяет две точки.
            pointer.widthMultiplier = .007f; // Настраиваем толщину луча.
            pointer.sharedMaterial = new Material(Shader.Find("Sprites/Default")); // Используем прозрачный материал Unity.
            headPosition = Bind("Позиция головы","<XRSimulatedHMD>/centerEyePosition"); // Считываем положение виртуального шлема.
            headRotation = Bind("Поворот головы","<XRSimulatedHMD>/centerEyeRotation"); // Считываем поворот виртуального шлема.
            rightPosition = Bind("Позиция правой руки","<XRSimulatedController>{RightHand}/devicePosition"); // Считываем положение правой руки.
            rightRotation = Bind("Поворот правой руки","<XRSimulatedController>{RightHand}/deviceRotation"); // Считываем поворот правой руки.
            leftPosition = Bind("Позиция левой руки","<XRSimulatedController>{LeftHand}/devicePosition"); // Считываем положение левой руки.
            leftRotation = Bind("Поворот левой руки","<XRSimulatedController>{LeftHand}/deviceRotation"); // Считываем поворот левой руки.
            mountInput = Bind("Установить","<XRSimulatedController>{RightHand}/primaryButton",InputActionType.Button); // Читаем виртуальную кнопку установки.
            BuildBench(art,view); // Собираем снег, верстак и деталь.
            rig.SetActive(true); // Инициализируем настроенный XR Origin.
            BuildSimulator(); // Запускаем симулятор после готовности камеры и рук.
        } // Завершаем настройку мастерской.

        void BuildBench(SetDesign art,Camera view) // Создаём узнаваемый участок «Снежных покатушек».
        { // Начинаем построение декораций.
            art.Light(view); // Настраиваем свет и зимний туман.
            art.Ridge(); // Расставляем дальние вершины.
            art.Box("Снежная площадка",new Vector3(0,-.25f,2),new Vector3(15,.5f,13),art.Snow,solid:true); // Создаём землю.
            ImportedModels.Place("Верстак","Survival/workbench",new Vector3(.35f,0,2.52f),Quaternion.identity,new Vector3(2.18f,.81f,2.35f),null,ImportedModels.Textured("Survival/Textures/colormap",.16f)); // Загружаем стол из основной игры.
            art.HolidayTree(new Vector3(3.4f,0,4.6f),4.1f); // Ставим зимнюю декорацию в стороне от луча.
            var sled = new GameObject("Сани на верстаке").transform; // Собираем те же сани, что используются на спуске.
            sled.SetPositionAndRotation(new Vector3(.36f,.82f,2.58f),Quaternion.Euler(0,67,0)); // Разворачиваем сани боком, чтобы было видно раму и полозья.
            sled.localScale = Vector3.one*.72f; // Подгоняем сани под размер верстака.
            for (var kind = SledPartKind.Frame; kind < SledPartKind.Strap; kind++) // Ставим раму и оба полоза.
                ExpeditionVisuals.Part(art,kind,sled,ExpeditionVisuals.Mount(kind)); // Сохраняем исходное положение каждой детали.
            mount = new GameObject("Место крепления стропы").transform; // Создаём точку фактического монтажа на санях.
            mount.SetParent(sled,false); // Точка монтажа повторяет поворот и масштаб саней.
            mount.localPosition = ExpeditionVisuals.Mount(SledPartKind.Strap); // Используем крепление из основной игры.
            var part = ExpeditionVisuals.Part(art,SledPartKind.Strap,null,new Vector3(.10f,1.49f,1.55f)); // Размещаем свободную стропу между игроком и санями.
            part.transform.rotation = Quaternion.Euler(20,0,0); // Показываем поверхность стропы игроку.
            part.name = "Ремень саней (XR Grab Interactable)"; // Даём детали узнаваемое имя в иерархии.
            part.transform.localScale = Vector3.one*.52f; // Делаем деталь удобной для испытания на столе.
            var hitbox = part.AddComponent<BoxCollider>(); // Определяем область захвата виртуальным лучом.
            hitbox.size = new Vector3(1.1f,.7f,.65f); // Даём запас по высоте и ширине для наведения.
            var body = part.AddComponent<Rigidbody>(); // Добавляем физическое тело для штатного XRGrabInteractable.
            body.useGravity = false; // Держим учебную деталь на начальной высоте до захвата.
            detail = part.AddComponent<XRGrabInteractable>(); // Позволяем лучу выбрать и перемещать деталь.
            detail.throwOnDetach = false; // Деталь не улетает при отпускании виртуальной кнопки.
            counter = new GameObject("Счётчик мастерской").AddComponent<TextMesh>(); // Делаем счётчик видимым в самой сцене.
            counter.transform.position = new Vector3(.30f,1.88f,3.25f); // Ставим счётчик за столом.
            counter.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Используем шрифт с кириллицей.
            counter.GetComponent<Renderer>().sharedMaterial = counter.font.material; // Сопоставляем шрифт и его материал.
            counter.fontSize = 42; // Выбираем чёткие символы.
            counter.characterSize = .023f; // Подгоняем размер текста под расстояние до камеры.
            counter.anchor = TextAnchor.MiddleCenter; // Центрируем положение подписи.
            counter.color = art.Deep.color; // Используем контрастный тёмный цвет.
            counter.text = "Установлено 0 из 1"; // Показываем начальный прогресс стенда.
            art.Box("Табличка",new Vector3(.30f,1.88f,3.33f),new Vector3(1.57f,.32f,.07f),art.White); // Добавляем светлый фон надписи.
        } // Завершаем создание объектов стенда.

        void BuildSimulator() // Настраиваем управление официальным симулятором.
        { // Начинаем настройку виртуальных устройств.
            var root = new GameObject("XR Interaction Simulator"); // Объект из штатного пакета Unity.
            root.SetActive(false); // Передаём ссылки до запуска симулятора.
            var sim = simulator = root.AddComponent<XRInteractionSimulator>(); // Создаём виртуальный HMD и контроллеры.
            sim.cameraTransform = cameraPose; // Связываем симулятор с камерой XR Origin.
            sim.leftControllerTransform = leftPose; // Передаём левый контроллер.
            sim.rightControllerTransform = rightPose; // Передаём правый контроллер.
            sim.leftHandAimTransform = leftPose; // Задаём резервную позу наведения для левой руки.
            sim.rightHandAimTransform = rightPose; // Задаём резервную позу наведения для правой руки.
            sim.usePointAndClick = false; // Оставляем прямое наведение виртуальным контроллером.
            backToMenu = Bind("Вернуться в меню","<Keyboard>/escape",InputActionType.Button); // Назначаем выход из стенда.
            selectRight = Bind("Правая рука","<Keyboard>/r",InputActionType.Button); // R выбирает правый контроллер.
            sim.toggleManipulateHeadInput = Button("Голова","<Keyboard>/h"); // H переключает управление головой.
            sim.toggleMouseInput = Button("Вращение мышью","<Mouse>/rightButton"); // Правая кнопка включает вращение.
            sim.mouseRotationDeltaInput = Value<Vector2>("Обзор","<Mouse>/delta"); // Мышь меняет углы виртуального устройства.
            sim.triggerInput = Button("Курок","<Keyboard>/t"); // T двигает курок виртуального контроллера.
            sim.primaryButtonInput = Button("Установка","<Keyboard>/e"); // E нажимает его основную кнопку.
            sim.translateXInput = Axis("Боковое смещение","a","d"); // A и D меняют координату по X.
            sim.translateYInput = Axis("Высота","q","space"); // Q и пробел меняют высоту устройства.
            sim.translateZInput = Axis("Глубина","s","w"); // S и W двигают устройство назад и вперёд.
            var unusedButton = new XRInputButtonReader("Без привязки",inputSourceMode:XRInputButtonReader.InputSourceMode.Unused); // Инициализируем незадействованные кнопки XRI.
            var unusedVector = new XRInputValueReader<Vector2>("Без привязки",XRInputValueReader.InputSourceMode.Unused); // Инициализируем незадействованные аналоговые входы.
            sim.toggleManipulateRightInput = unusedButton; // Выбираем правый контроллер без переключения на жесты.
            sim.toggleManipulateLeftInput = unusedButton; // Отключаем выбор левой руки в этом стенде.
            sim.leftDeviceActionsInput = unusedButton; // Отключаем кнопки левой руки в этом стенде.
            sim.cycleDevicesInput = unusedButton; // Отключаем перебор устройств в этом стенде.
            sim.gripInput = unusedButton; // Отключаем боковой хват в этом стенде.
            sim.secondaryButtonInput = unusedButton; // Отключаем дополнительную кнопку в этом стенде.
            sim.menuInput = unusedButton; // Отключаем кнопку меню контроллера в этом стенде.
            sim.primary2DAxisClickInput = unusedButton; // Отключаем нажатие основного стика в этом стенде.
            sim.secondary2DAxisClickInput = unusedButton; // Отключаем нажатие второго стика в этом стенде.
            sim.primary2DAxisTouchInput = unusedButton; // Отключаем касание основного стика в этом стенде.
            sim.secondary2DAxisTouchInput = unusedButton; // Отключаем касание второго стика в этом стенде.
            sim.primaryTouchInput = unusedButton; // Отключаем касание основной кнопки в этом стенде.
            sim.secondaryTouchInput = unusedButton; // Отключаем касание второй кнопки в этом стенде.
            sim.xConstraintInput = unusedButton; // Отключаем блокировку оси X в этом стенде.
            sim.yConstraintInput = unusedButton; // Отключаем блокировку оси Y в этом стенде.
            sim.zConstraintInput = unusedButton; // Отключаем блокировку оси Z в этом стенде.
            sim.resetInput = unusedButton; // Отключаем сброс виртуальной позы в этом стенде.
            sim.togglePrimary2DAxisTargetInput = unusedButton; // Отключаем переключение основного стика в этом стенде.
            sim.toggleSecondary2DAxisTargetInput = unusedButton; // Отключаем переключение второго стика в этом стенде.
            sim.cycleQuickActionInput = unusedButton; // Отключаем перебор жестов в этом стенде.
            sim.togglePerformQuickActionInput = unusedButton; // Отключаем вызов жеста в этом стенде.
            sim.mouseClickInput = unusedButton; // Отключаем наведение указателем в этом стенде.
            sim.mouseScrollInput = unusedVector; // Отключаем колесо мыши.
            sim.axis2DInput = unusedVector; // Отключаем виртуальные стики.
            sim.mousePointInput = unusedVector; // Отключаем позицию экранного указателя.
            root.SetActive(true); // Запускаем штатный XR Interaction Simulator.
            sim.targetedDeviceInput = TargetedDevices.RightDevice; // Даём сразу управлять правым контроллером.
        } // Завершаем настройку симулятора.

        InputAction Bind(string name,string path,InputActionType type=InputActionType.Value) // Создаём действие для входа с виртуального устройства.
        { // Начинаем создание действия.
            var action = new InputAction(name,type,path); // Настраиваем имя, тип и путь устройства.
            actions.Add(action); // Запоминаем действие для освобождения.
            action.Enable(); // Начинаем чтение входа.
            return action; // Возвращаем настроенное действие.
        } // Завершаем создание действия.

        XRInputButtonReader Button(string name,string path) // Создаём встроенные действия нажатия и значения кнопки.
        { // Начинаем настройку кнопки.
            var reader = new XRInputButtonReader(name,inputSourceMode:XRInputButtonReader.InputSourceMode.InputAction); // Выбираем встроенное действие.
            reader.inputActionPerformed.AddBinding(path); // Задаём путь для фронта нажатия.
            reader.inputActionValue.AddBinding(path); // Задаём путь для числового значения.
            reader.EnableDirectActionIfModeUsed(); // Включаем оба действия.
            actions.Add(reader.inputActionPerformed); // Сохраняем действие нажатия.
            actions.Add(reader.inputActionValue); // Сохраняем действие значения.
            return reader; // Возвращаем кнопку для XRI.
        } // Завершаем настройку кнопки.

        XRInputValueReader<T> Value<T>(string name,string path=null) where T:struct // Создаём вход аналогового значения.
        { // Начинаем настройку значения.
            var reader = new XRInputValueReader<T>(name,XRInputValueReader.InputSourceMode.InputAction); // Читаем встроенное действие.
            if (path != null) reader.inputAction.AddBinding(path); // При необходимости сразу назначаем путь.
            actions.Add(reader.inputAction); // Запоминаем действие для очистки.
            if (path != null) reader.EnableDirectActionIfModeUsed(); // Включаем вход после назначения пути.
            return reader; // Передаём вход симулятору.
        } // Завершаем настройку значения.

        XRInputValueReader<float> Axis(string name,string minus,string plus) // Собираем ось из двух противоположных клавиш.
        { // Начинаем настройку оси.
            var reader = Value<float>(name); // Создаём отложенное действие.
            reader.inputAction.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/"+minus).With("Positive","<Keyboard>/"+plus); // Назначаем клавиши двух направлений.
            reader.EnableDirectActionIfModeUsed(); // Начинаем чтение оси.
            return reader; // Возвращаем ось симулятору.
        } // Завершаем настройку оси.

        void Update() // Читаем виртуальные позы и обрабатываем установку.
        { // Начинаем обработку кадра.
            if (backToMenu.WasPressedThisFrame()) UnityEngine.SceneManagement.SceneManager.LoadScene("Menu"); // Возвращаемся в главное меню по Esc.
            if (selectRight.WasPressedThisFrame()) simulator.targetedDeviceInput = TargetedDevices.RightDevice; // Возвращаем управление правой руке.
            ApplyPose(cameraPose,headPosition,headRotation); // Двигаем камеру по данным виртуального шлема.
            ApplyPose(rightPose,rightPosition,rightRotation); // Направляем луч по данным правой руки.
            ApplyPose(leftPose,leftPosition,leftRotation); // Обновляем положение левой руки.
            if (!Installed && Held && mountInput.WasPressedThisFrame()) // Проверяем виртуальную кнопку, пока деталь удерживается.
            { // Начинаем установку детали.
                manager.SelectExit((IXRSelectInteractor)ray,(IXRSelectInteractable)detail); // Завершаем захват через менеджер XRI.
                detail.enabled = false; // Установленную деталь повторно захватывать нельзя.
                var body = detail.GetComponent<Rigidbody>(); // Получаем её физическое тело.
                body.isKinematic = true; // Фиксируем тело в слоте.
                detail.transform.SetPositionAndRotation(mount.position,mount.rotation); // Выравниваем стропу по креплению саней.
                detail.transform.localScale = mount.lossyScale; // Устанавливаем деталь в масштабе остальных частей саней.
                Installed = true; // Сохраняем успешную установку для проверки.
                counter.text = "Установлено 1 из 1"; // Обновляем счётчик в сцене.
            } // Завершаем установку.
            pointer.SetPosition(0,rightPose.position+rightPose.forward*.37f); // Рисуем луч виртуальной руки со смещением от ближней плоскости камеры.
            Vector3 tip = rightPose.position+rightPose.forward*4f; // Считаем точку конца луча без попадания.
            if (ray.TryGetCurrent3DRaycastHit(out RaycastHit hit)) tip = hit.point; // Останавливаем луч на первой поверхности.
            pointer.SetPosition(1,tip); // Обновляем видимый конец луча.
            pointer.startColor = pointer.endColor = Held ? Color.green : Color.yellow; // Меняем цвет во время захвата.
        } // Завершаем обработку кадра.

        static void ApplyPose(Transform target,InputAction position,InputAction rotation) // Применяем значения Input System к камере либо руке.
        { // Начинаем чтение позы.
            Quaternion orientation = rotation.ReadValue<Quaternion>(); // Получаем виртуальную ориентацию устройства.
            if (orientation.x==0 && orientation.y==0 && orientation.z==0 && orientation.w==0) return; // Ждём появление валидного устройства.
            target.SetLocalPositionAndRotation(position.ReadValue<Vector3>(),orientation); // Храним позу относительно XR Origin.
        } // Завершаем чтение позы.

        void OnGUI() // Показываем режим проверки и клавиши на записи экрана.
        { // Начинаем отрисовку интерфейса.
            GUI.Box(new Rect(18,18,385,82),"XR Interaction Simulator · Мастерская"); // Указываем точное название симулятора.
            GUI.Label(new Rect(30,46,360,22),Installed ? "Стропа закреплена на санях" : Held ? "Стропа захвачена виртуальным контроллером" : "Наведите луч на стропу саней"); // Отображаем фактический результат XRI.
            GUI.Label(new Rect(30,69,360,22),"T · захват / отпустить    E · установить"); // Подсказываем команды предмета.
            GUI.Box(new Rect(18,108,385,47),"WASD · движение    ПКМ + мышь · поворот"); // Подсказываем движение стенда.
            GUI.Label(new Rect(30,130,360,22),"R · правая рука    H · голова    Esc · меню"); // Подсказываем выбор виртуального устройства.
        } // Завершаем интерфейс.

        void OnDestroy() // Отключаем действия при выходе из сцены.
        { // Начинаем освобождение ресурсов.
            foreach (var action in actions) action.Disable(); // Прекращаем чтение всех созданных действий.
        } // Завершаем освобождение ресурсов.
    } // Завершаем компонент сцены.
} // Завершаем пространство проекта.
