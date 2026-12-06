using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.
using UnityEngine.InputSystem; // Подключаем чтение клавиатуры и мыши через Input System.
using UnityEngine.SceneManagement; // Подключаем переходы между сценами.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class LastDescentGame : MonoBehaviour // Точка входа в сцену и обработчик общего игрового цикла.
    { // Открываем блок LastDescentGame.
        public bool Paused { get; private set; } // Paused — признак открытой паузы.
        public CrashSite Crash { get; private set; } // Crash — компонент активного плато.
        public DescentRun Descent { get; private set; } // Descent — компонент активного спуска.
        public Camera View { get; private set; } // View — игровая камера.
        public bool Menu => Crash == null && Descent == null; // Инициализируем Menu (признак, что открыта сцена меню).
        public int MenuPage; // MenuPage — номер активной страницы меню.
        public string Address = "127.0.0.1"; // Инициализируем Address (адрес компьютера ведущего).
        Transform menuMotion; // Объявляем menuMotion для использования в этом блоке.
        Quaternion menuFacing; // menuFacing — исходный поворот камеры главного меню.
        AudioSource ambience; // Объявляем ambience для использования в этом блоке.

        void Awake() // Создаём камеру и запускаем сценарий активной сцены.
        { // Открываем блок Awake().
            Application.targetFrameRate = 60; // Сохраняем вычисленное значение в Application.targetFrameRate.
            Time.timeScale = 1; // Задаём масштаб игрового времени для Time.
            var viewObject = new GameObject("Камера экспедиции") { tag = "MainCamera" }; // Создаём объект «Камера экспедиции» и сохраняем ссылку.
            View = viewObject.AddComponent<Camera>(); // Добавляем компонент Camera и сохраняем результат в View.
            viewObject.AddComponent<AudioListener>(); // Добавляем компонент AudioListener.
            View.fieldOfView = 68; // Задаём угол обзора камеры для View.
            View.nearClipPlane = .035f; // Задаём минимальное расстояние от камеры для отрисовки для View.
            var art = new SetDesign(); // Инициализируем art (фабрика оформления сцены).
            switch (gameObject.scene.name) // Выбираем блок кода по значению выражения.
            { // Открываем блок выбора ветки.
                case "Crash": // Выбираем случай "Crash".
                    Crash = gameObject.AddComponent<CrashSite>(); // Добавляем компонент CrashSite и сохраняем результат в Crash.
                    Crash.Build(View,art,false); // Создаём необходимые объекты или запускаем сборку Unity.
                    break; // Выходим из цикла или текущей ветки switch.
                case "WorkshopVR": // Выбираем случай "WorkshopVR".
                    Crash = gameObject.AddComponent<CrashSite>(); // Добавляем компонент CrashSite и сохраняем результат в Crash.
                    Crash.Build(View,art,true); // Создаём необходимые объекты или запускаем сборку Unity.
                    break; // Выходим из цикла или текущей ветки switch.
                case "Descent": // Выбираем случай "Descent".
                    if (Expedition.Installed != Expedition.Complete) // Проверяем условие Expedition.Installed != Expedition.Complete.
                    { // Открываем блок условия.
                        SceneManager.LoadScene("Menu"); // Загружаем выбранную сцену.
                        return; // Завершаем текущее выполнение без возвращаемого значения.
                    } // Завершаем блок условия.
                    Descent = gameObject.AddComponent<DescentRun>(); // Добавляем компонент DescentRun и сохраняем результат в Descent.
                    Descent.Build(View,art); // Создаём необходимые объекты или запускаем сборку Unity.
                    break; // Выходим из цикла или текущей ветки switch.
                default: // Выполняем действие для остальных случаев.
                    CreateTitleVista(art); // Выполняем вызов CreateTitleVista.
                    break; // Выходим из цикла или текущей ветки switch.
            } // Завершаем блок выбора ветки.
            gameObject.AddComponent<ExpeditionHud>().Game = this; // Сохраняем вычисленное значение в gameObject.AddComponent<ExpeditionHud>().Game.
            SetCursor(); // Показываем курсор для кнопок или захватываем его для игры.
        } // Завершаем блок Awake().

        void CreateTitleVista(SetDesign art) // Собираем трёхмерный фон главного меню.
        { // Открываем блок CreateTitleVista().
            art.Light(View); // Выполняем вызов art.Light.
            art.Ridge(); // Расставляем фоновые вершины вокруг площадки.
            art.Box("Снежное плато",new Vector3(0,-.5f,1),new Vector3(54,1,55),art.Snow); // Создаём элемент «Снежное плато» нужной формы и размера.
            art.Wreck(new Vector3(6,0,4.4f)); // Ставим модель Ан-2 и коллайдер фюзеляжа.
            art.Crate(new Vector3(4.7f,0,-1.7f),-4); // Выполняем вызов art.Crate.
            art.Crate(new Vector3(8.15f,0,1.5f),23); // Выполняем вызов art.Crate.
            art.HolidayTree(new Vector3(9.5f,0,-.35f),4.6f); // Украшаем ель гирляндой, звездой и подарками.
            art.Flag(new Vector3(2.8f,0,1.2f),-5,true); // Собираем стойку с сигнальным флажком.
            art.Flag(new Vector3(10.4f,0,4.6f),23); // Собираем стойку с сигнальным флажком.
            for(int i=0;i<18;i++) // Повторяем шаги цикла по i, пока i<18.
                art.Rock("Горный откос",new Vector3(-21+i*2.2f,-.15f,23+(i%4)*2), // Создаём элемент «Горный откос» нужной формы и размера.
                    new Vector3(3.1f,2.9f,i%2==0 ? 4 : 2),art.Shade,i*58); // Выполняем вызов new Vector3.
            ExpeditionVisuals.Snow(art,View.transform,false); // Настраиваем снегопад либо след из-под полозьев.
            ambience = ExpeditionVisuals.Wind(gameObject); // Создаём зацикленный источник ветра и сохраняем результат в ambience.
            menuMotion = View.transform; // Сохраняем вычисленное значение в menuMotion.
            menuMotion.SetPositionAndRotation(new Vector3(.9f,3.25f,-10.6f),Quaternion.Euler(2,-2,0)); // Устанавливаем мировую позицию и поворот.
            menuFacing = menuMotion.rotation; // Обновляем menuFacing (исходный поворот камеры главного меню).
        } // Завершаем блок CreateTitleVista().

        void Update() // Обрабатываем обновление компонента в текущем кадре.
        { // Открываем блок Update().
            var keys = Keyboard.current; // Получаем активную клавиатуру из Input System и сохраняем в keys.
            if (keys?.escapeKey.wasPressedThisFrame == true) // Обрабатываем одиночное нажатие клавиши ESCAPE.
            { // Открываем блок условия.
                if (Menu) MenuPage = 0; // Выполняем ветку при активном условии: признак, что открыта сцена меню. При совпадении обновляем MenuPage.
                else if (Descent != null && (Descent.Finished || Descent.Crashed)) Home(); // Проверяем условие Descent != null && (Descent.Finished || Descent.Crashed). Возвращаем игру из текущего режима в меню.
                else Pause(!Paused); // Переключаем паузу, игровое время и курсор.
            } // Завершаем блок условия.
            if (Menu) // Выполняем ветку при активном условии: признак, что открыта сцена меню.
            { // Открываем блок условия.
                if (ambience != null) ambience.volume = Expedition.Volume*.42f; // Проверяем, доступна ли ссылка на ambience. При совпадении обновляем ambience.volume.
                if (menuMotion != null) // Проверяем, доступна ли ссылка на menuMotion.
                    menuMotion.rotation = menuFacing*Quaternion.Euler(Mathf.Sin(Time.time*.29f)*.48f,Mathf.Sin(Time.time*.22f)*1.25f,0); // Задаём поворот объекта для menuMotion.
                return; // Завершаем текущее выполнение без возвращаемого значения.
            } // Завершаем блок условия.
            if (Crash != null) Crash.Step(!Paused); // Проверяем, доступна ли ссылка на Crash. Обновляем ввод, объекты и подсказки в текущем кадре.
            if (Descent == null) return; // Проверяем, отсутствует ли Descent. Если проверка проходит, выходим.
            if (!Paused && !Descent.Finished && !Descent.Crashed && keys?.vKey.wasPressedThisFrame == true) // Обрабатываем одиночное нажатие клавиши V.
                Descent.ToggleCamera(); // Переключаем вид сзади и камеру от первого лица.
            Descent.Drive(!Paused,Controls.Move.x, // Принимаем команды управления и обновляем эффекты заезда.
                keys != null && (keys.spaceKey.isPressed || keys.sKey.isPressed || keys.downArrowKey.isPressed), // Передаём очередное значение или аргумент: keys != null && (keys.spaceKey.isPressed || keys.sKey.isP….
                Controls.Move.y > .1f); // Выполняем вызов Controls.Move.y > .1f);.
            if (Descent.Finished || Descent.Crashed) // Проверяем условие Descent.Finished || Descent.Crashed.
            { // Открываем блок условия.
                SetCursor(); // Показываем курсор для кнопок или захватываем его для игры.
                if (keys?.rKey.wasPressedThisFrame == true) Retry(); // Обрабатываем одиночное нажатие клавиши R. Начинаем заезд заново в той же сцене.
            } // Завершаем блок условия.
        } // Завершаем блок Update().

        public void Pause(bool value) // Переключаем паузу, игровое время и курсор.
        { // Открываем блок Pause().
            Paused = value; // Обновляем Paused (признак открытой паузы).
            // Сеть и отслеживание шлема продолжают работать, пока локально открыто меню паузы.
            if (Descent != null) Time.timeScale = value ? 0 : 1; // Проверяем, доступна ли ссылка на Descent. При совпадении обновляем Time.timeScale.
            SetCursor(); // Показываем курсор для кнопок или захватываем его для игры.
        } // Завершаем блок Pause().

        public void Retry() // Начинаем заезд заново в той же сцене.
        { // Открываем блок Retry().
            Descent?.ResetRun(); // Сбрасываем заезд и ставим сани на старт.
            Pause(false); // Переключаем паузу, игровое время и курсор.
        } // Завершаем блок Retry().

        void SetCursor() // Показываем курсор для кнопок или захватываем его для игры.
        { // Открываем блок SetCursor().
            bool pointer = Menu || Paused || Descent != null && (Descent.Finished || Descent.Crashed); // Вычисляем начальное значение pointer из правой части.
            Cursor.lockState = pointer ? CursorLockMode.None : CursorLockMode.Locked; // Сохраняем вычисленное значение в Cursor.lockState.
            Cursor.visible = pointer; // Сохраняем вычисленное значение в Cursor.visible.
        } // Завершаем блок SetCursor().

        public void Home() // Возвращаем игру из текущего режима в меню.
        { // Открываем блок Home().
            Time.timeScale = 1; // Задаём масштаб игрового времени для Time.
            SceneManager.LoadScene("Menu"); // Загружаем выбранную сцену.
        } // Завершаем блок Home().
    } // Завершаем блок LastDescentGame.
} // Завершаем пространство имён.
