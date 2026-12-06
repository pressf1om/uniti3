using System; // Подключаем базовые типы и исключения .NET.
using Unity.AI.Navigation; // Подключаем построение NavMeshSurface.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.
using UnityEngine.AI; // Подключаем агенты и навигационная сетка.
using UnityEngine.InputSystem; // Подключаем чтение клавиатуры и мыши через Input System.
using UnityEngine.SceneManagement; // Подключаем переходы между сценами.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class CrashSite : MonoBehaviour // Подбор деталей, верстак, дрон и связи сцены плато.
    { // Открываем блок CrashSite.
        public static readonly Vector3 Spawn = new(0,.09f,-13); // Инициализируем Spawn (стартовая точка пилота на плато).
        public static readonly Vector3 Bench = new(8,.62f,-1); // Инициализируем Bench (координаты верстака).
        static readonly Vector3[] StartParts = // Инициализируем StartParts (базовые точки деталей на плато).
        { // Открываем блок StartParts.
            new(-4.9f,.28f,-2.5f), new(-7.6f,.15f,4.4f), // Задаём координаты очередной точки или препятствия.
            new (2.3f,.21f,9.7f), new(6.8f,.28f,5.1f) // Задаём координаты очередной точки или препятствия.
        }; // Завершаем список значений или инициализацию.
        static readonly Vector3[] VrParts = // Инициализируем VrParts (фиксированные точки деталей в мастерской).
        { // Открываем блок VrParts.
            new(5.8f,.35f,-1.4f), new(6.2f,.30f,1.05f), // Задаём координаты очередной точки или препятствия.
            new(9.85f,.30f,1.25f), new(10.2f,.33f,-1.7f) // Задаём координаты очередной точки или препятствия.
        }; // Завершаем список значений или инициализацию.

        public Camera View { get; private set; } // View — игровая камера.
        public Walker Player { get; private set; } // Объявляем Player для использования в этом блоке.
        public SledPart Held { get; private set; } // Held — деталь, которую держит игрок.
        public SledPart Focus { get; private set; } // Focus — деталь под прицелом.
        public string Hint { get; private set; } = ""; // Hint — текущая подсказка взаимодействия.
        public string Toast { get; private set; } = ""; // Toast — временное уведомление.
        public string NetworkStatus => network != null && !network.Ready && Complete // Инициализируем NetworkStatus (текст состояния сетевой сессии).
            ? "Связь завершена · спуск доступен у верстака" : network?.Status; // Выбираем текст «Связь завершена · спуск доступен у верстака» для этой ветки.
        public string VrStatus => vr?.Status; // Инициализируем VrStatus (текст состояния XR-мастерской).
        public bool IsVR => vr != null; // Инициализируем IsVR (признак сцены мастерской).
        public bool HeadsetActive => vr != null && vr.Active; // Инициализируем HeadsetActive (признак активного шлема).
        public int Installed { get; private set; } // Installed — битовая маска установленных деталей.
        public Vector3 Objective { get; private set; } // Objective — мировая позиция цели.
        public string ObjectiveLabel { get; private set; } // ObjectiveLabel — подпись цели.
        public bool Complete => Installed == Expedition.Complete; // Инициализируем Complete (признак полной сборки или её битовая маска).
        public bool CanFlyDrone => drone != null && Expedition.Mode == ExpeditionMode.Solo; // Инициализируем CanFlyDrone (доступность ручного полёта).
        public bool DronePiloted => drone != null && drone.Piloted; // Инициализируем DronePiloted (признак ручного управления дроном).
        public float DroneAltitude => drone.Altitude; // Инициализируем DroneAltitude (высота дрона над поверхностью).

        readonly SledPart[] parts = new SledPart[4]; // Инициализируем parts (массив подбираемых деталей).
        readonly GameObject[] mounted = new GameObject[4]; // Инициализируем mounted (модели уже установленных деталей).
        readonly GameObject[] partnerCargo = new GameObject[4]; // Инициализируем partnerCargo (модели предметов в руках напарника).
        SetDesign art; // art — фабрика оформления сцены.
        CrashNetwork network; // network — сетевой компонент сессии.
        SurveyDrone drone; // drone — компонент разведывательного дрона.
        Collider scoutCourse; // scoutCourse — коллайдер трассы, по которому дрон измеряет высоту.
        Transform pilot; // pilot — модель пилота, видимая с дрона.
        VrHands vr; // vr — компонент управления мастерской.
        AudioSource wind; // wind — источник фонового ветра.
        AudioSource effects; // effects — источник звуковых сигналов.
        TextMesh workshopSign; // workshopSign — текст таблички у верстака.
        Transform display; // display — контейнер деталей на верстаке.
        Transform partner; // partner — видимая фигура напарника.
        Vector3 partnerPosition; // partnerPosition — последняя полученная точка напарника.
        Quaternion partnerRotation; // partnerRotation — последний полученный поворот напарника.
        float toastEnd; // toastEnd — время исчезновения уведомления.
        bool nearBench; // nearBench — результат проверки расстояния до верстака.
        bool lastHeadsetActive; // lastHeadsetActive — состояние шлема на предыдущем обновлении.
        int reserved; // reserved — маска занятых деталей.
        int pending = -1; // Инициализируем pending (номер детали в ожидающем подтверждения запросе).
        bool fitting; // fitting — признак, что ожидающий запрос относится к установке.
        float pendingUntil; // pendingUntil — срок ожидания сетевого подтверждения.

        public void Build(Camera camera, SetDesign design, bool workshop) // Строим плато, создаём игрока, детали и верстак.
        { // Открываем блок Build().
            art = design; // Обновляем art (фабрика оформления сцены).
            View = camera; // Обновляем View (игровая камера).
            art.Light(camera); // Выполняем вызов art.Light.
            art.Ridge(openDescent: !workshop && Expedition.Mode == ExpeditionMode.Solo); // Расставляем фоновые вершины вокруг площадки.
            art.Box("Снежное плато",new Vector3(0,-.52f,1),new Vector3(55,1,55),art.Snow,null,true); // Создаём элемент «Снежное плато» нужной формы и размера.
            art.Wreck(new Vector3(-3,0,4)); // Ставим модель Ан-2 и коллайдер фюзеляжа.
            var random = new System.Random(98); // Создаём генератор для воспроизводимой расстановки и сохраняем в random.
            for (int i = 0; i < 95; i++) // Повторяем шаги цикла по i, пока i < 95.
            { // Открываем блок цикла.
                float a = i*Mathf.PI*2/95; // Распределяем камни по кругу под разными углами.
                float r = 23 + random.Next(10); // Инициализируем r (радиус или прямоугольная область).
                var pos = new Vector3(Mathf.Cos(a)*r,-.65f,Mathf.Sin(a)*r); // Переводим радиус и угол в координаты камня у границы плато.
                float scale = 1.3f + (float)random.NextDouble()*3; // Инициализируем scale (коэффициент масштабирования).
                art.Rock("Край плато",pos,new Vector3(scale,scale*.85f,scale),i%4 == 0 ? art.Shade : art.Slate,i*29,true); // Создаём элемент «Край плато» нужной формы и размера.
                if (i % 3 == 0) art.Rock("Снежная шапка",pos+Vector3.up*scale*.37f,new Vector3(scale*.73f,scale*.58f,scale*.7f),art.Snow,i*29); // Проверяем условие i % 3 == 0. Создаём элемент «Снежная шапка» нужной формы и размера.
            } // Завершаем блок цикла.
            for (int i = 0; i < 28; i++) // Повторяем шаги цикла по i, пока i < 28.
            { // Открываем блок цикла.
                float x = (float)random.NextDouble()*30-15; // Инициализируем x (поперечная или экранная координата).
                float z = (float)random.NextDouble()*23-8; // Инициализируем z (продольная координата).
                if (Mathf.Abs(x) < 2 || Vector3.Distance(new Vector3(x,0,z),Bench) < 3) continue; // Проверяем условие Mathf.Abs(x) < 2 || Vector3.Distance(new Vector3(x,0,z),Bench) < 3, при совпадении пропускаем элемент.
                art.Rock("Мелкие обломки",new Vector3(x,-.04f,z),new Vector3(.28f,.26f,.29f),art.Ice,i*35); // Создаём элемент «Мелкие обломки» нужной формы и размера.
            } // Завершаем блок цикла.
            art.Crate(new Vector3(-6.7f,0,-5),-16); // Выполняем вызов art.Crate.
            art.Crate(new Vector3(4.7f,0,5.4f),14,true); // Выполняем вызов art.Crate.
            art.Crate(new Vector3(8.5f,0,5.7f),-25); // Выполняем вызов art.Crate.
            art.Crate(new Vector3(-8.7f,0,2.5f),37); // Выполняем вызов art.Crate.
            art.Flag(new Vector3(6.7f,0,-2.3f),-9,true); // Собираем стойку с сигнальным флажком.
            art.Flag(new Vector3(9.4f,0,-2.3f),-9,true); // Собираем стойку с сигнальным флажком.
            art.Flag(new Vector3(0,0,-8),39); // Собираем стойку с сигнальным флажком.
            MakeBench(); // Собираем верстак, слоты деталей и сигнал с анимацией.
            art.HolidayTree(new Vector3(11.35f,0,1.7f),4.1f); // Украшаем ель гирляндой, звездой и подарками.
            MakeParts(workshop); // Создаём четыре отдельные детали на плато или в мастерской.
            Vector3 start = workshop ? new Vector3(8,.09f,-4.6f) : Spawn; // Инициализируем start (начальная точка или момент запуска).
            Player = new GameObject("Контроллер экспедиции").AddComponent<Walker>(); // Добавляем компонент Walker и сохраняем результат в Player.
            Player.Setup(camera,start,workshop ? 0 : 5); // Выполняем вызов Player.Setup.
            if (workshop) // Проверяем условие workshop.
            { // Открываем блок условия.
                vr = new GameObject("XR Origin · мастерская").AddComponent<VrHands>(); // Добавляем компонент VrHands и сохраняем результат в vr.
                vr.Begin(camera,art,start); // Выполняем вызов vr.Begin.
                MakeVrSign(art); // Создаём табличку с прогрессом и подсказками мастерской.
            } // Завершаем блок условия.
            ExpeditionVisuals.Snow(art,camera.transform,false); // Настраиваем снегопад либо след из-под полозьев.
            wind = ExpeditionVisuals.Wind(gameObject); // Создаём зацикленный источник ветра и сохраняем результат в wind.
            effects = gameObject.AddComponent<AudioSource>(); // Добавляем компонент AudioSource и сохраняем результат в effects.
            MakeDrone(); // Строим локальный NavMesh и запускаем дрон на патруль.
            if (!workshop && Expedition.Mode is ExpeditionMode.Host or ExpeditionMode.Guest) // Проверяем условие !workshop && Expedition.Mode is ExpeditionMode.Host or Expedition….
            { // Открываем блок условия.
                network = gameObject.AddComponent<CrashNetwork>(); // Добавляем компонент CrashNetwork и сохраняем результат в network.
                network.OnCamp = ApplyCamp; // Обновляем network.OnCamp (обработчик принятых данных сборки).
                network.OnPartner = ApplyPartner; // Обновляем network.OnPartner (обработчик позы напарника).
                network.OnPartnerLeft = () => { if (partner != null) partner.gameObject.SetActive(false); }; // Меняем видимость и активность объекта и сохраняем результат в network.OnPartnerLeft.
                network.Open(Expedition.Mode == ExpeditionMode.Host,Expedition.Address); // Выполняем вызов network.Open.
            } // Завершаем блок условия.
        } // Завершаем блок Build().

        void MakeVrSign(SetDesign design) // Создаём табличку с прогрессом и подсказками мастерской.
        { // Открываем блок MakeVrSign().
            var text = new GameObject("Инструкция XR").AddComponent<TextMesh>(); // Добавляем компонент TextMesh и сохраняем в text.
            workshopSign = text; // Обновляем workshopSign (текст таблички у верстака).
            text.transform.SetPositionAndRotation(new Vector3(8,1.28f,1.05f),Quaternion.identity); // Устанавливаем мировую позицию и поворот.
            text.anchor = TextAnchor.MiddleCenter; // Задаём точку привязки надписи для text.
            text.alignment = TextAlignment.Center; // Задаём выравнивание надписи для text.
            text.fontSize = 52; // Задаём размер шрифта для text.
            text.characterSize = .032f; // Задаём мировой размер символов для text.
            text.color = SetDesign.Hex("19343E"); // Задаём цвет интерфейса, света или материала для text.
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Обновляем text.font (шрифт интерфейса).
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material; // Задаём общий материал рендера для text.GetComponent<MeshRenderer>().
            UpdateWorkshopSign(); // Выполняем вызов UpdateWorkshopSign.
            var rig = design.Box("Стойка мастерской",new Vector3(8,1.2f,1.14f),new Vector3(2.6f,1.24f,.08f),design.White); // Создаём элемент «Стойка мастерской» нужной формы и размера и сохраняем в rig.
            rig.transform.rotation = Quaternion.identity; // Задаём поворот объекта для rig.transform.
        } // Завершаем блок MakeVrSign().

        void MakeBench() // Собираем верстак, слоты деталей и сигнал с анимацией.
        { // Открываем блок MakeBench().
            var root = new GameObject("Сборочный стол").transform; // Создаём объект «Сборочный стол» и сохраняем ссылку.
            root.position = Bench; // Задаём позицию объекта в мировых координатах для root.
            ImportedModels.Place("Верстак","Survival/workbench",Bench-Vector3.up*.61f,Quaternion.identity, // Размещаем готовую модель «Верстак».
                new Vector3(2.22f,.63f,2.76f),null,ImportedModels.Textured("Survival/Textures/colormap",.16f)); // Загружаем и кэшируем материал с текстурой.
            var surface = root.gameObject.AddComponent<BoxCollider>(); // Добавляем компонент BoxCollider и сохраняем в surface.
            surface.center = new Vector3(0,-.04f,0); // Задаём центр локальной области для surface.
            surface.size = new Vector3(2.22f,.15f,2.76f); // Задаём размер объекта или области для surface.
            art.Box("Разметка",new Vector3(0,.025f,0),new Vector3(1.71f,.02f,2.55f),art.Glass,root); // Создаём элемент «Разметка» нужной формы и размера.
            for (int sign = -1; sign <= 1; sign += 2) // Повторяем шаги цикла по sign, пока sign <= 1.
            { // Открываем блок цикла.

                art.Box("Монтажная направляющая",new Vector3(sign*.67f,.075f,0),new Vector3(.035f,.055f,2.51f),art.Yellow,root); // Создаём элемент «Монтажная направляющая» нужной формы и размера.
            } // Завершаем блок цикла.
            display = new GameObject("Сборка саней").transform; // Создаём игровой объект «Сборка саней».
            display.SetParent(root,false); // Меняем родителя объекта в иерархии Unity.
            display.localPosition = new Vector3(0,.04f,0); // Задаём позицию относительно родителя для display.
            for (int i = 0; i < mounted.Length; i++) // Повторяем шаги цикла по i, пока i < mounted.Length.
            { // Открываем блок цикла.
                var part = (SledPartKind)i; // Инициализируем part (текущая деталь или её номер).
                mounted[i] = ExpeditionVisuals.Part(art,part,display,ExpeditionVisuals.Mount(part)); // Создаём один экземпляр модели детали и сохраняем результат в mounted[i].
                mounted[i].SetActive(false); // Меняем видимость и активность объекта.
            } // Завершаем блок цикла.
            var beacon = art.Box("Сигнал готовности", new Vector3(1.08f,.04f,-1.18f),new Vector3(.2f,.17f,.22f),art.Yellow,root); // Создаём элемент «Сигнал готовности» нужной формы и размера и сохраняем в beacon.
            var animator = beacon.AddComponent<Animator>(); // Добавляем компонент Animator и сохраняем в animator.
            animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("BenchBeacon"); // Задаём контроллер состояний Animator для animator.
        } // Завершаем блок MakeBench().

        void MakeParts(bool workshop) // Создаём четыре отдельные детали на плато или в мастерской.
        { // Открываем блок MakeParts().
            var random = new System.Random(Expedition.Seed); // Создаём генератор для воспроизводимой расстановки и сохраняем в random.
            for (int i = 0; i < parts.Length; i++) // Повторяем шаги цикла по i, пока i < parts.Length.
            { // Открываем блок цикла.
                var kind = (SledPartKind)i; // Получаем тип очередной детали по номеру слота.
                Vector3 point = workshop ? VrParts[i] // Инициализируем point (точка события или положение модели).
                    : StartParts[i] + new Vector3((float)random.NextDouble()-.5f,0,(float)random.NextDouble()-.5f)*1.38f; // Подставляем значение для альтернативной ветки: StartParts[i] + new Vector3((float)random.NextDouble()-.5f,0,(float….
                art.Box("Сигнальная подложка",point-Vector3.up*(point.y-.015f),new Vector3(1.38f,.028f,1.24f),art.Red); // Создаём элемент «Сигнальная подложка» нужной формы и размера.
                var obj = ExpeditionVisuals.Part(art,kind,null,point); // Создаём один экземпляр модели детали и сохраняем в obj.
                var part = obj.AddComponent<SledPart>(); // Добавляем компонент SledPart и сохраняем в part.
                part.Configure(kind,point); // Настраиваем компоненты или параметры сборки.
                part.ResetToOrigin(); // Возвращаем деталь к исходной точке.
                parts[i] = part; // Сохраняем вычисленное значение в parts[i].
            } // Завершаем блок цикла.
        } // Завершаем блок MakeParts().

        void MakeDrone() // Строим локальный NavMesh и запускаем дрон на патруль.
        { // Открываем блок MakeDrone().
            var nav = new GameObject("Навигация дрона").AddComponent<NavMeshSurface>(); // Добавляем компонент NavMeshSurface и сохраняем в nav.
            nav.collectObjects = CollectObjects.Volume; // Сохраняем вычисленное значение в nav.collectObjects.
            nav.center = Vector3.zero; // Задаём центр локальной области для nav.
            nav.size = new Vector3(35,5,34); // Задаём размер объекта или области для nav.
            nav.layerMask = Physics.DefaultRaycastLayers; // Сохраняем вычисленное значение в nav.layerMask.
            nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders; // Сохраняем вычисленное значение в nav.useGeometry.
            nav.BuildNavMesh(); // Запекаем навигационную сетку по коллайдерам сцены.
            drone = new GameObject("Дрон метеостанции").AddComponent<SurveyDrone>(); // Добавляем компонент SurveyDrone и сохраняем результат в drone.
            drone.transform.position = new Vector3(3,0,-8); // Задаём позицию объекта в мировых координатах для drone.transform.
            drone.Begin(art,new Vector3[] {new(9,0,-6),new(11,0,6),new(2,0,12),new(-11,0,3),new(-8,0,-8)}); // Выполняем вызов drone.Begin.
        } // Завершаем блок MakeDrone().

        public void Step(bool allowInput) // Обновляем ввод, объекты и подсказки в текущем кадре.
        { // Открываем блок Step().
            wind.volume = Expedition.Volume*.55f; // Задаём громкость источника для wind.
            if (Time.unscaledTime > toastEnd) Toast = ""; // Проверяем условие Time.unscaledTime > toastEnd. При совпадении обновляем Toast.
            if (pending >= 0 && Time.unscaledTime > pendingUntil) pending = -1; // Проверяем условие pending >= 0 && Time.unscaledTime > pendingUntil. При совпадении обновляем pending.
            if (allowInput && CanFlyDrone && Keyboard.current?.gKey.wasPressedThisFrame == true) // Обрабатываем одиночное нажатие клавиши G.
            { // Открываем блок условия.
                if (DronePiloted) // Выполняем ветку при активном условии: признак ручного управления дроном.
                { // Открываем блок условия.
                    drone.ReturnToPatrol(); // Возвращаем камеру игроку и запускаем патруль снова.
                    pilot.gameObject.SetActive(false); // Меняем видимость и активность объекта.
                } // Завершаем блок условия.
                else if (Held == null) // Проверяем, отсутствует ли Held.
                { // Открываем блок дополнительного условия.
                    if (scoutCourse == null) scoutCourse = DescentRun.BuildScoutTerrain(art); // При первом полёте достраиваем трассу за пределами плато.
                    if (pilot == null) // Проверяем, отсутствует ли pilot.
                    { // Открываем блок условия.
                        pilot = new GameObject("Пилот экспедиции").transform; // Создаём игровой объект «Пилот экспедиции».
                        pilot.SetParent(Player.transform,false); // Меняем родителя объекта в иерархии Unity.
                        MakePilotVisual(pilot); // Собираем фигуру игрока из геометрических примитивов.
                    } // Завершаем блок условия.
                    pilot.gameObject.SetActive(true); // Меняем видимость и активность объекта.
                    drone.TakeControl(View,scoutCourse); // Останавливаем патруль и переносим камеру на дрон.
                } // Завершаем блок дополнительного условия.
                else Notify("Положите деталь или установите её перед вылетом"); // Показываем сообщение «Положите деталь или установите её перед вылетом».
            } // Завершаем блок условия.
            if (DronePiloted) // Выполняем ветку при активном условии: признак ручного управления дроном.
            { // Открываем блок условия.
                if (allowInput) drone.Fly(); // Проверяем условие allowInput.
                return; // Завершаем текущее выполнение без возвращаемого значения.
            } // Завершаем блок условия.
            if (vr != null) // Проверяем, доступна ли ссылка на vr.
            { // Открываем блок условия.
                vr.Track(allowInput); // Выполняем вызов vr.Track.
                if (workshopSign != null && lastHeadsetActive != HeadsetActive) // Проверяем условие workshopSign != null && lastHeadsetActive != HeadsetActive.
                { // Открываем блок условия.
                    lastHeadsetActive = HeadsetActive; // Обновляем lastHeadsetActive (состояние шлема на предыдущем обновлении).
                    UpdateWorkshopSign(); // Выполняем вызов UpdateWorkshopSign.
                } // Завершаем блок условия.
            } // Завершаем блок условия.
            if (allowInput && !HeadsetActive) Player.Walk(); // Проверяем условие allowInput && !HeadsetActive.
            Transform hand = HeadsetActive ? vr.Hand : View.transform; // Инициализируем hand (источник прицеливания для камеры либо XR-контроллера).
            if (network != null) network.SharePose(Player.transform,Held); // Проверяем, доступна ли ссылка на network.
            if (partner != null && partner.gameObject.activeSelf) // Проверяем условие partner != null && partner.gameObject.activeSelf.
            { // Открываем блок условия.
                partner.position = Vector3.Lerp(partner.position,partnerPosition,Time.deltaTime*12); // Задаём позицию объекта в мировых координатах для partner.
                partner.rotation = Quaternion.Slerp(partner.rotation,partnerRotation,Time.deltaTime*12); // Задаём поворот объекта для partner.
            } // Завершаем блок условия.
            foreach (var part in parts) // Берём очередной элемент part из parts.
                if (part.gameObject.activeSelf && part != Held && part.transform.position.y < -.9f) // Проверяем условие part.gameObject.activeSelf && part != Held && part.transform.posi….
                    part.ResetToOrigin(); // Возвращаем деталь к исходной точке.

            // На компьютере луч идёт из камеры, а в XR из отслеживаемого контроллера.
            Focus = Physics.Raycast(hand.position,hand.forward,out RaycastHit hit,HeadsetActive ? 3.7f : 3.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) // Проверяем попадание луча из камеры или XR-контроллера в пределах досягаемости.
                ? hit.collider.GetComponentInParent<SledPart>() : null; // Ищем компонент детали у коллайдера или его родителя, иначе очищаем цель.
            Vector3 position = HeadsetActive ? vr.HeadPosition : Player.transform.position; // Инициализируем position (позиция в текущем расчёте).
            nearBench = Vector2.Distance(new Vector2(position.x,position.z),new Vector2(Bench.x,Bench.z)) < 2.72f; // Обновляем nearBench (результат проверки расстояния до верстака).
            UpdateHint(position); // Определяем доступное действие и следующую цель.
            if (!allowInput) return; // Ввод отключён, поэтому завершаем обработку этого кадра. Если проверка проходит, выходим.
            bool use = HeadsetActive ? vr.UsePressed : Keyboard.current?.eKey.wasPressedThisFrame == true; // Инициализируем use (срабатывание кнопки взять или установить).
            bool drop = HeadsetActive ? vr.DropPressed : Keyboard.current?.qKey.wasPressedThisFrame == true; // Инициализируем drop (срабатывание кнопки отпустить).
            if (use) Use(hand); // Выполняем ветку при активном условии: срабатывание кнопки взять или установить. Исполняем доступное действие взаимодействия.
            if (drop && Held != null && network == null) // Проверяем условие drop && Held != null && network == null.
            { // Открываем блок условия.
                var part = Held; // Инициализируем part (текущая деталь или её номер).
                Held = null; // Очищаем ссылку Held.
                part.Release(hand.position+hand.forward*.8f,hand.forward*1.9f); // Выполняем вызов part.Release.
            } // Завершаем блок условия.
        } // Завершаем блок Step().

        void UpdateHint(Vector3 position) // Определяем доступное действие и следующую цель.
        { // Открываем блок UpdateHint().
            Objective = Bench + Vector3.up*.55f; // Обновляем Objective (мировая позиция цели).
            ObjectiveLabel = Complete ? (IsVR ? "ГОТОВО" : "НА СКЛОН") : "СБОРКА"; // Обновляем ObjectiveLabel (подпись цели).
            Hint = ""; // Обновляем Hint (текущая подсказка взаимодействия).
            if (Held != null && nearBench) // Проверяем условие Held != null && nearBench.
                Hint = (HeadsetActive ? "Курок" : "E")+"  ·  установить "+Held.Label; // Обновляем Hint (текущая подсказка взаимодействия).
            else if (Complete && nearBench) // Проверяем условие Complete && nearBench.
                Hint = IsVR ? "Сани собраны" : "E  ·  выйти на склон"; // Обновляем Hint (текущая подсказка взаимодействия).
            else if (Held == null && Focus != null) // Проверяем условие Held == null && Focus != null.
                Hint = (HeadsetActive ? "Курок" : "E")+"  ·  взять "+Focus.Label; // Обновляем Hint (текущая подсказка взаимодействия).
            if (Held != null || Complete) return; // Проверяем условие Held != null || Complete. Если проверка проходит, выходим.
            float best = float.MaxValue; // Начинаем поиск ближайшей цели с расстояния больше любого игрового.
            foreach (var part in parts) // Берём очередной элемент part из parts.
            { // Открываем блок перебора элементов.
                if (!part.gameObject.activeSelf) continue; // Проверяем условие !part.gameObject.activeSelf, при совпадении пропускаем элемент.
                float distance = (position-part.transform.position).sqrMagnitude; // Инициализируем distance (расстояние, рассчитанное в этом блоке).
                if (distance >= best) continue; // Проверяем условие distance >= best, при совпадении пропускаем элемент.
                best = distance; // Сохраняем вычисленное значение в best.
                Objective = part.transform.position+Vector3.up*.49f; // Обновляем Objective (мировая позиция цели).
                ObjectiveLabel = part.Label.ToUpperInvariant(); // Обновляем ObjectiveLabel (подпись цели).
            } // Завершаем блок перебора элементов.
        } // Завершаем блок UpdateHint().

        void Use(Transform hand) // Исполняем доступное действие взаимодействия.
        { // Открываем блок Use().
            if (pending >= 0) return; // Проверяем условие pending >= 0. Если проверка проходит, выходим.
            if (Complete && nearBench && !IsVR) // В одиночной или сетевой игре разрешаем выход на склон после полной сборки у верстака.
            { // Открываем блок условия.
                Expedition.Installed = Installed; // Сохраняем маску сборки перед переходом на склон.
                SceneManager.LoadScene("Descent"); // Загружаем выбранную сцену.
                return; // Завершаем текущее выполнение без возвращаемого значения.
            } // Завершаем блок условия.
            if (network != null && !network.Ready) return; // Запрещаем сетевые операции с деталями при разорванном соединении.
            if (Held != null) // Проверяем, доступна ли ссылка на Held.
            { // Открываем блок условия.
                if (nearBench) Held.Fit(this); // Выполняем ветку при активном условии: результат проверки расстояния до верстака. Передаём установку этой детали сцене плато.
                return; // Завершаем текущее выполнение без возвращаемого значения.
            } // Завершаем блок условия.
            if (Focus == null) return; // Проверяем, отсутствует ли Focus. Если проверка проходит, выходим.
            if (network == null) Hold(Focus,hand); // Проверяем, отсутствует ли network. Закрепляем выбранную деталь в руках.
            else Send(Focus.Kind,false); // Отправляем сообщение по выбранному каналу.
        } // Завершаем блок Use().

        void Hold(SledPart part, Transform hand) // Закрепляем выбранную деталь в руках.
        { // Открываем блок Hold().
            Held = part; // Обновляем Held (деталь, которую держит игрок).
            part.gameObject.SetActive(true); // Меняем видимость и активность объекта.
            part.Hold(hand,HeadsetActive); // Закрепляем выбранную деталь в руках.
        } // Завершаем блок Hold().

        public bool Install(SledPart part) // Устанавливаем удерживаемую деталь на верстак.
        { // Открываем блок Install().
            if (part != Held) return false; // Проверяем условие part != Held. Если проверка проходит, выходим.
            if (network != null) // Проверяем, доступна ли ссылка на network.
            { // Открываем блок условия.
                Send(part.Kind,true); // Отправляем сообщение по выбранному каналу.
                return true; // Сообщаем, что действие успешно выполнено.
            } // Завершаем блок условия.
            int mask = Installed | 1 << (int)part.Kind; // Инициализируем mask (битовая маска деталей).
            FinishPart(part); // Убираем установленную деталь из рук и из мира.
            RenderState(mask,0); // Синхронизируем видимость деталей с масками состояния.
            return true; // Сообщаем, что действие успешно выполнено.
        } // Завершаем блок Install().

        void Send(SledPartKind kind, bool install) // Запоминаем ожидающий запрос и отправляем его по сети.
        { // Открываем блок Send().
            pending = (int)kind; // Запоминаем номер детали, ответ на которую ждём от сети.
            fitting = install; // Обновляем fitting (признак, что ожидающий запрос относится к установке).
            pendingUntil = Time.unscaledTime + 8; // Даём ведущему восемь секунд реального времени на ответ.
            network.Request(kind,install); // Выполняем вызов network.Request.
        } // Завершаем блок Send().

        void ApplyCamp(CampPacket message) // Применяем подтверждение и общее состояние сборки.
        { // Открываем блок ApplyCamp().
            int old = Installed; // Сохраняем прежнюю маску сборки для сравнения с сетевым состоянием.
            if (message.ReplyPart >= 0 && message.ReplyPart == pending) // Проверяем условие message.ReplyPart >= 0 && message.ReplyPart == pending.
            { // Открываем блок условия.
                var part = parts[pending]; // Инициализируем part (текущая деталь или её номер).
                pending = -1; // Обновляем pending (номер детали в ожидающем подтверждения запросе).
                if (!message.Accepted) Notify("Напарник уже взял эту деталь"); // Проверяем условие !message.Accepted. Показываем сообщение «Напарник уже взял эту деталь».
                else if (fitting) FinishPart(part); // Выполняем ветку при активном условии: признак, что ожидающий запрос относится к установке. Убираем установленную деталь из рук и из мира.
                else Hold(part,View.transform); // Закрепляем выбранную деталь в руках.
            } // Завершаем блок условия.
            RenderState(message.Installed,message.Reserved); // Синхронизируем видимость деталей с масками состояния.
            if (message.Installed != old && Held == null && Toast == "") // Проверяем условие message.Installed != old && Held == null && Toast == "".
                Notify(Complete ? "Сани готовы" : "Напарник установил деталь"); // Показываем сообщение «Сани готовы».
        } // Завершаем блок ApplyCamp().

        void FinishPart(SledPart part) // Убираем установленную деталь из рук и из мира.
        { // Открываем блок FinishPart().
            Held = null; // Очищаем ссылку Held.
            part.transform.SetParent(null); // Меняем родителя объекта в иерархии Unity.
            part.gameObject.SetActive(false); // Меняем видимость и активность объекта.
            Notify("Установлено: "+part.Label); // Показываем сообщение «Установлено:».
        } // Завершаем блок FinishPart().

        void RenderState(int mask, int taken) // Синхронизируем видимость деталей с масками состояния.
        { // Открываем блок RenderState().
            if (mask != Installed) // Проверяем условие mask != Installed.
                ExpeditionVisuals.Chime(effects,mask == Expedition.Complete); // Синтезируем короткий сигнал и воспроизводим его.
            Installed = mask; // Обновляем Installed (битовая маска установленных деталей).
            if (IsVR) // Выполняем ветку при активном условии: признак сцены мастерской.
            { // Открываем блок условия.
                UpdateWorkshopSign(); // Выполняем вызов UpdateWorkshopSign.
                if (Complete) Notify("Сани готовы · мастерская завершена"); // Выполняем ветку при активном условии: признак полной сборки или её битовая маска. Показываем сообщение «Сани готовы · мастерская завершена».
            } // Завершаем блок условия.
            int previouslyReserved = reserved; // Инициализируем previouslyReserved (маска занятых деталей до обновления).
            reserved = taken; // Обновляем reserved (маска занятых деталей).
            for (int i = 0; i < parts.Length; i++) // Повторяем шаги цикла по i, пока i < parts.Length.
            { // Открываем блок цикла.
                bool done = (mask & 1 << i) != 0; // Инициализируем done (признак установленной детали).
                bool busy = (reserved & 1 << i) != 0; // Инициализируем busy (признак детали в чужих руках).
                mounted[i].SetActive(done); // Меняем видимость и активность объекта.
                if (parts[i] == Held) continue; // Проверяем условие parts[i] == Held, при совпадении пропускаем элемент.
                if (!done && !busy && (previouslyReserved & 1 << i) != 0) parts[i].ResetToOrigin(); // Проверяем условие !done && !busy && (previouslyReserved & 1 << i) != 0. Возвращаем деталь к исходной точке.
                parts[i].gameObject.SetActive(!done && !busy); // Меняем видимость и активность объекта.
            } // Завершаем блок цикла.
        } // Завершаем блок RenderState().

        void UpdateWorkshopSign() // Перерисовываем счётчик деталей на табличке.
        { // Открываем блок UpdateWorkshopSign().
            int count = 0; // Вычисляем начальное значение count из правой части.
            for (int i=0;i<parts.Length;i++) // Повторяем шаги цикла по i, пока i<parts.Length.
                if ((Installed & 1 << i) != 0) count++; // Проверяем условие (Installed & 1 << i) != 0.
            workshopSign.text = Complete ? "САНИ СОБРАНЫ\nМастерская завершена" // Задаём текст надписи для workshopSign.
                : "МАСТЕРСКАЯ  /  "+count+" ИЗ 4\n"+(HeadsetActive // Выбираем текст «МАСТЕРСКАЯ /» для этой ветки.
                    ? "Курок: взять или установить\nХват: отпустить" // Выбираем текст «Курок: взять или установить Хват: отпустить» для этой ветки.
                    : "Возьмите деталь\nУстановите её на верстак"); // Выбираем текст «Возьмите деталь Установите её на верстак» для этой ветки.
        } // Завершаем блок UpdateWorkshopSign().

        void Notify(string text) // Показываем временное уведомление.
        { // Открываем блок Notify().
            Toast = text; // Обновляем Toast (временное уведомление).
            toastEnd = Time.unscaledTime + 2.6f; // Обновляем toastEnd (время исчезновения уведомления).
        } // Завершаем блок Notify().

        void MakePilotVisual(Transform figure) // Собираем фигуру игрока из геометрических примитивов.
        { // Открываем блок MakePilotVisual().
            art.Box("Куртка",new Vector3(0,1,0),new Vector3(.52f,.72f,.32f),art.Orange,figure); // Создаём элемент «Куртка» нужной формы и размера.
            art.Box("Капюшон",new Vector3(0,1.53f,0),new Vector3(.34f,.37f,.34f),art.Orange,figure); // Создаём элемент «Капюшон» нужной формы и размера.
            art.Box("Очки",new Vector3(0,1.55f,.17f),new Vector3(.31f,.13f,.09f),art.Deep,figure); // Создаём элемент «Очки» нужной формы и размера.
            art.Box("Штанины",new Vector3(0,.38f,0),new Vector3(.42f,.61f,.23f),art.Deep,figure); // Создаём элемент «Штанины» нужной формы и размера.
            foreach (int side in new[] { -1,1 }) // Берём очередной элемент side из new[] { -1,1 }.
            { // Открываем блок перебора элементов.
                art.Box("Рукав",new Vector3(side*.31f,.98f,.015f),new Vector3(.15f,.46f,.18f),art.Orange,figure) // Создаём элемент «Рукав» нужной формы и размера.
                    .transform.localRotation = Quaternion.Euler(0,0,side*8); // Задаём локальный наклон созданной детали.
                art.Box("Ботинок",new Vector3(side*.12f,.13f,.09f),new Vector3(.18f,.20f,.31f),art.Deep,figure); // Создаём элемент «Ботинок» нужной формы и размера.
            } // Завершаем блок перебора элементов.
        } // Завершаем блок MakePilotVisual().

        void ApplyPartner(PartnerPacket packet) // Создаём или обновляем видимую фигуру напарника.
        { // Открываем блок ApplyPartner().
            if (partner == null) // Проверяем, отсутствует ли partner.
            { // Открываем блок условия.
                partner = new GameObject("Напарник").transform; // Создаём игровой объект «Напарник».
                partner.position = packet.Position; // Задаём позицию объекта в мировых координатах для partner.
                MakePilotVisual(partner); // Собираем фигуру игрока из геометрических примитивов.
                for (int i = 0; i < partnerCargo.Length; i++) // Повторяем шаги цикла по i, пока i < partnerCargo.Length.
                    partnerCargo[i] = ExpeditionVisuals.Part(art,(SledPartKind)i,partner,new Vector3(.37f,1.1f,.64f)); // Создаём один экземпляр модели детали и сохраняем результат в partnerCargo[i].
            } // Завершаем блок условия.
            partner.gameObject.SetActive(true); // Меняем видимость и активность объекта.
            partnerPosition = packet.Position; // Обновляем partnerPosition (последняя полученная точка напарника).
            partnerRotation = Quaternion.Euler(0,packet.Yaw,0); // Обновляем partnerRotation (последний полученный поворот напарника).
            for (int i = 0; i < partnerCargo.Length; i++) partnerCargo[i].SetActive(packet.Carrying == i); // Повторяем шаги цикла по i, пока i < partnerCargo.Length.
        } // Завершаем блок ApplyPartner().
    } // Завершаем блок CrashSite.
} // Завершаем пространство имён.
