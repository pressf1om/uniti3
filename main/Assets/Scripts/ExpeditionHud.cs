using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class ExpeditionHud : MonoBehaviour // Построение меню, подсказок и показателей на экране.
    { // Открываем блок ExpeditionHud.
        public LastDescentGame Game; // Объявляем Game для использования в этом блоке.
        static readonly Color Ink = SetDesign.Hex("132833"); // Преобразуем шестнадцатеричный цвет в Color и сохраняем в Ink.
        static readonly Color Ice = SetDesign.Hex("EAF2F1"); // Преобразуем шестнадцатеричный цвет в Color и сохраняем в Ice.
        static readonly Color Muted = SetDesign.Hex("ACBFCA"); // Преобразуем шестнадцатеричный цвет в Color и сохраняем в Muted.
        static readonly Color Accent = SetDesign.Hex("FFB573"); // Преобразуем шестнадцатеричный цвет в Color и сохраняем в Accent.
        static readonly Color Panel = new(.046f,.10f,.13f,.91f); // Инициализируем Panel (цвет фона панели).
        GUIStyle textStyle; // textStyle — оформление надписей.
        GUIStyle textField; // textField — оформление поля ввода.
        Font font; // font — шрифт интерфейса.
        Texture2D fade; // fade — текстура плавного края панели.
        float width; // width — ширина объекта или области.
        float height; // height — значение высоты или размер по вертикали.

        void OnGUI() // Рисуем интерфейс Unity IMGUI для текущего режима.
        { // Открываем блок OnGUI().
            if (Game == null) return; // Проверяем, отсутствует ли Game. Если проверка проходит, выходим.
            font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Обновляем font (шрифт интерфейса).
            textStyle ??= new GUIStyle(GUI.skin.label) { font = font, richText = false, clipping = TextClipping.Clip }; // Обновляем textStyle (оформление надписей).
            textField ??= new GUIStyle(GUI.skin.textField) { font = font, fontSize = 22, padding = new RectOffset(12,12,8,8) }; // Обновляем textField (оформление поля ввода).
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f); // Масштабируем HUD пропорционально, чтобы он помещался на любом экране.
            width = Screen.width/scale; // Обновляем width (ширина объекта или области).
            height = Screen.height/scale; // Обновляем height (значение высоты или размер по вертикали).
            Matrix4x4 old = GUI.matrix; // Запоминаем матрицу IMGUI, чтобы вернуть исходный масштаб после интерфейса.
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1)); // Сохраняем вычисленное значение в GUI.matrix.
            if (Game.Menu) Title(); // Проверяем условие Game.Menu.
            else if (Game.Crash != null) CrashHud(Game.Crash); // Проверяем, доступна ли ссылка на Game.Crash.
            else if (Game.Descent != null) Downhill(Game.Descent); // Проверяем, доступна ли ссылка на Game.Descent.
            if (Game.Paused) PauseMenu(); // Поверх игрового интерфейса рисуем окно паузы, когда оно открыто.
            GUI.matrix = old; // Восстанавливаем матрицу IMGUI после отрисовки нашего HUD.
            GUI.color = Color.white; // Снимаем цветовой множитель после отрисовки интерфейса.
        } // Завершаем блок OnGUI().

        void Title() // Рисуем главное меню и его страницы.
        { // Открываем блок Title().
            Fill(new Rect(0,0,503,height),Panel); // Заливаем прямоугольную область интерфейса.
            if (fade == null) // Проверяем, отсутствует ли fade.
            { // Открываем блок условия.
                fade = new Texture2D(256,1,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp }; // Обновляем fade (текстура плавного края панели).
                for (int i = 0; i < 256; i++) // Повторяем шаги цикла по i, пока i < 256.
                    fade.SetPixel(i,0,new Color(1,1,1,1-i/255f)); // Выполняем вызов fade.SetPixel.
                fade.Apply(false,true); // Выполняем вызов fade.Apply.
            } // Завершаем блок условия.
            GUI.color = Panel; // Задаём цвет интерфейса, света или материала для GUI.
            GUI.DrawTexture(new Rect(503,0,218,height),fade); // Рисуем текстуру в прямоугольной области экрана.
            GUI.color = Color.white; // Снимаем цветовой множитель после отрисовки интерфейса.
            Fill(new Rect(64,70,46,4),Accent); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(64,83,428,26),"ГОРНАЯ ЭКСПЕДИЦИЯ",15,Accent,true); // Выводим надпись «ГОРНАЯ ЭКСПЕДИЦИЯ».
            Write(new Rect(61,111,540,83),"Снежные",70,Ice,true); // Выводим надпись «Снежные».
            Write(new Rect(61,180,540,83),"покатушки",70,Ice,true); // Выводим надпись «покатушки».
            switch(Game.MenuPage) // Выбираем блок кода по значению выражения.
            { // Открываем блок выбора ветки.
                case 1: // Выбираем случай 1.
                    Write(new Rect(65,293,420,33),"Совместная сборка",25,Ice,true); // Выводим надпись «Совместная сборка».
                    Write(new Rect(65,335,420,27),"IP-адрес компьютера ведущего",16,Muted); // Выводим надпись «IP-адрес компьютера ведущего».
                    AddressField(); // Выполняем вызов AddressField.
                    if (Button(new Rect(65,426,172,47),"Подключиться",true) && !string.IsNullOrWhiteSpace(Game.Address)) // Проверяем условие Button(new Rect(65,426,172,47),"Подключиться",true) && !string.Is….
                        Expedition.Begin(ExpeditionMode.Guest,Game.Address.Trim()); // Выполняем вызов Expedition.Begin.
                    if (Button(new Rect(248,426,167,47),"Создать сессию")) // Проверяем условие Button(new Rect(248,426,167,47),"Создать сессию").
                        Expedition.Begin(ExpeditionMode.Host,"127.0.0.1"); // Выполняем вызов Expedition.Begin.
                    Write(new Rect(65,489,458,29),"На одном компьютере · 127.0.0.1",15,Muted); // Выводим надпись «На одном компьютере · 127.0.0.1».
                    if (Button(new Rect(65,538,350,43),"Назад")) Game.MenuPage = 0; // Проверяем условие Button(new Rect(65,538,350,43),"Назад"). При совпадении обновляем Game.MenuPage.
                    break; // Выходим из цикла или текущей ветки switch.
                case 2: // Выбираем случай 2.
                    Settings(65,304); // Выполняем вызов Settings.
                    if (Button(new Rect(65,525,350,45),"Назад")) Game.MenuPage = 0; // Проверяем условие Button(new Rect(65,525,350,45),"Назад"). При совпадении обновляем Game.MenuPage.
                    break; // Выходим из цикла или текущей ветки switch.
                default: // Выполняем действие для остальных случаев.
                    Write(new Rect(65,276,492,27),"Соберите сани у верстака.",19,Ice); // Выводим надпись «Соберите сани у верстака.».
                    Write(new Rect(65,304,504,27),"Впереди спуск к метеостанции.",19,Muted); // Выводим надпись «Впереди спуск к метеостанции.».
                    if (Button(new Rect(65,365,350,55),"Начать экспедицию",true)) Expedition.Begin(ExpeditionMode.Solo,""); // Проверяем условие Button(new Rect(65,365,350,55),"Начать экспедицию",true).
                    if (Button(new Rect(65,430,350,47),"Совместная сборка")) Game.MenuPage = 1; // Проверяем условие Button(new Rect(65,430,350,47),"Совместная сборка"). При совпадении обновляем Game.MenuPage.
                    if (Button(new Rect(65,484,170,47),"Мастерская VR")) Expedition.Begin(ExpeditionMode.VR,""); // Проверяем условие Button(new Rect(65,484,170,47),"Мастерская VR").
                    if (Button(new Rect(245,484,170,47),"XR-симулятор")) UnityEngine.SceneManagement.SceneManager.LoadScene("WorkshopSimulation"); // Открываем учебный стенд из меню.
                    if (Button(new Rect(65,538,170,46),"Настройки")) Game.MenuPage = 2; // Проверяем условие Button(new Rect(65,538,170,46),"Настройки"). При совпадении обновляем Game.MenuPage.
                    if (Button(new Rect(245,538,170,46),"Выход")) Application.Quit(); // Проверяем условие Button(new Rect(245,538,170,46),"Выход"). Завершаем процесс и передаём код результата.
                    break; // Выходим из цикла или текущей ветки switch.
            } // Завершаем блок выбора ветки.
        } // Завершаем блок Title().

        void AddressField() // Рисуем поле адреса компьютера ведущего.
        { // Открываем блок AddressField().
            Game.Address = GUI.TextField(new Rect(65,366,350,45),Game.Address,253,textField); // Обновляем редактируемое поле ввода и сохраняем результат в Game.Address.
        } // Завершаем блок AddressField().

        void CrashHud(CrashSite site) // Рисуем показатели сборки, пилота или дрона.
        { // Открываем блок CrashHud().
            if (site.HeadsetActive && !Game.Paused) return; // Проверяем условие site.HeadsetActive && !Game.Paused. Если проверка проходит, выходим.
            if (site.DronePiloted && !Game.Paused) // Проверяем условие site.DronePiloted && !Game.Paused.
            { // Открываем блок условия.
                Fill(new Rect(28,25,265,69),Panel); // Заливаем прямоугольную область интерфейса.
                Write(new Rect(44,35,235,22),"ДРОН МЕТЕОСТАНЦИИ",14,Accent,true); // Выводим надпись «ДРОН МЕТЕОСТАНЦИИ».
                Write(new Rect(44,59,230,22),"Высота   "+site.DroneAltitude.ToString("0.0")+" м",16,Ice); // Выводим надпись «Высота».
                bool overCourse = site.View.transform.position.z >= DescentRun.ScoutEntrance-1f; // Инициализируем overCourse (признак полёта над трассой).
                TrackPoint(site.View,DescentRun.ScoutTarget(overCourse),overCourse ? "МЕТЕОСТАНЦИЯ" : "СТАРТ ТРАССЫ"); // Проецируем мировую цель на экран и рисуем подпись.
                Vector3 pilot = site.Player.transform.position+Vector3.up*2.12f; // Инициализируем pilot (модель пилота, видимая с дрона).
                if ((pilot-site.View.transform.position).sqrMagnitude < 32*32) // Проверяем условие (pilot-site.View.transform.position).sqrMagnitude < 32*32.
                    TrackPoint(site.View,pilot,"ВЫ",pinToEdge:false); // Проецируем мировую цель на экран и рисуем подпись.
                CenterTag("WASD полёт    Мышь обзор    Shift ускорение    Пробел вверх    C вниз    G вернуться", // Показываем подсказку «WASD полёт Мышь обзор Shift ускорение Пробел ввер…».
                    height-54,810,14); // Выполняем вызов height-54,810,14);.
                return; // Завершаем текущее выполнение без возвращаемого значения.
            } // Завершаем блок условия.
            Fill(new Rect(28,25,320,112),Panel); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(44,35,295,24),site.IsVR ? "МАСТЕРСКАЯ" : "МЕСТО КРУШЕНИЯ",14,Accent,true); // Выводим надпись «МАСТЕРСКАЯ».
            int installed = 0; // Начинаем подсчёт установленных деталей с нуля.
            for (int n=0;n<4;n++) if ((site.Installed & 1 << n) != 0) installed++; // Повторяем шаги цикла по n, пока n<4.
            Write(new Rect(44,61,296,29),site.Complete ? "Сани готовы" : "Соберите сани   "+installed+" / 4",22,Ice,true); // Выводим надпись «Сани готовы».
            for (int n = 0; n < 4; n++) // Повторяем шаги цикла по n, пока n < 4.
                Fill(new Rect(45+n*72,103,65,6),(site.Installed & 1 << n) != 0 ? Accent : new Color(.32f,.43f,.47f)); // Заливаем прямоугольную область интерфейса.
            Fill(new Rect(width-213,28,185,46),Panel); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(width-200,34,164,14),"ВЫНОСЛИВОСТЬ",11,Muted,true); // Выводим надпись «ВЫНОСЛИВОСТЬ».
            Fill(new Rect(width-200,55,159,4),Muted*.5f); // Заливаем прямоугольную область интерфейса.
            Fill(new Rect(width-200,55,159*site.Player.Stamina,4),Ice); // Заливаем прямоугольную область интерфейса.
            var status = site.NetworkStatus ?? site.VrStatus; // Инициализируем status (сообщение о текущем режиме).
            if (!string.IsNullOrEmpty(status)) // Проверяем условие !string.IsNullOrEmpty(status).
            { // Открываем блок условия.
                Fill(new Rect(28,146,393,31),Panel); // Заливаем прямоугольную область интерфейса.
                Write(new Rect(44,148,369,26),status,13,Ice); // Выводим строку текста в указанной области.
            } // Завершаем блок условия.
            if (Game.Paused) return; // Проверяем условие Game.Paused. Если проверка проходит, выходим.
            Fill(new Rect(width*.5f-5,height*.5f-.75f,10,1.5f),Ink); // Заливаем прямоугольную область интерфейса.
            Fill(new Rect(width*.5f-.75f,height*.5f-5,1.5f,10),Ink); // Заливаем прямоугольную область интерфейса.
            if (string.IsNullOrEmpty(site.Hint)) TrackObjective(site); // Проверяем условие string.IsNullOrEmpty(site.Hint). Передаём координаты текущей цели в отрисовку маркера.
            else CenterTag(site.Hint,height*.5f+31,276,16); // Размещаем подсказку по центру экрана.
            if (site.Held != null) // Проверяем, доступна ли ссылка на site.Held.
                CenterTag(site.Held.Label.ToUpperInvariant()+(site.NetworkStatus == null ? "   ·   Q отпустить" : ""),height-161,300,14); // Показываем подсказку «· Q отпустить».
            if (site.Toast != "") CenterTag(site.Toast,height-206,365,16); // Проверяем условие site.Toast != "". Размещаем подсказку по центру экрана.
            string controls = "WASD ходьба    Shift бег    E действие"; // Задаём основные подсказки управления пилотом.
            controls += site.CanFlyDrone ? "    G дрон    Esc пауза" : "    Esc пауза"; // Изменяем controls на величину справа.
            CenterTag(controls,height-54,550,14); // Размещаем подсказку по центру экрана.
        } // Завершаем блок CrashHud().

        void TrackObjective(CrashSite site) => TrackPoint(site.View,site.Objective,site.ObjectiveLabel); // Передаём координаты текущей цели в отрисовку маркера.

        void TrackPoint(Camera camera,Vector3 target,string label,bool pinToEdge=true) // Проецируем мировую цель на экран и рисуем подпись.
        { // Открываем блок TrackPoint().
            Vector3 pos = camera.WorldToViewportPoint(target); // Переводим мировую позицию цели в координаты видимой области камеры.
            if (!pinToEdge && (pos.z <= 0 || pos.x < 0 || pos.x > 1 || pos.y < 0 || pos.y > 1)) return; // Проверяем условие !pinToEdge && (pos.z <= 0 || pos.x < 0 || pos.x > 1 || pos.y < 0…. Если проверка проходит, выходим.
            float x = pos.x, y = pos.y; // Инициализируем x (поперечная или экранная координата).
            bool rear = pos.z <= 0; // Инициализируем rear (признак, что цель находится позади камеры).
            if (rear) // Выполняем ветку при активном условии: признак, что цель находится позади камеры.
            { // Открываем блок условия.
                x = x < .5f ? 1 : 0; // Обновляем x (поперечная или экранная координата).
                y = .49f; // Обновляем y (вертикальная или экранная координата).
            } // Завершаем блок условия.
            float cx = Mathf.Clamp(x*width,116,width-116); // Ограничиваем значение допустимым диапазоном и сохраняем в cx.
            float cy = Mathf.Clamp((1-y)*height,155,height-107); // Ограничиваем значение допустимым диапазоном и сохраняем в cy.
            string arrow = rear ? (x > .5f ? "› " : "‹ ") : ""; // Добавляем стрелку у цели позади игрока с нужной стороны.
            int distance = Mathf.RoundToInt(Vector3.Distance(camera.transform.position,target)); // Инициализируем distance (расстояние, рассчитанное в этом блоке).
            float tagWidth = pinToEdge ? 194 : 88; // Инициализируем tagWidth (ширина экранной подписи цели).
            Fill(new Rect(cx-2,cy-8,4,6),Accent); // Заливаем прямоугольную область интерфейса.
            Fill(new Rect(cx-tagWidth*.5f,cy,tagWidth,22),Panel); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(cx-tagWidth*.5f+2,cy,tagWidth-4,22),arrow+label+"   "+distance+" м",12,Ice,true,TextAnchor.MiddleCenter); // Выводим надпись «м».
        } // Завершаем блок TrackPoint().

        void Downhill(DescentRun run) // Рисуем HUD заезда и окно результата.
        { // Открываем блок Downhill().
            Fill(new Rect(28,25,326,98),Panel); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(44,34,292,24),"СПУСК К МЕТЕОСТАНЦИИ",14,Accent,true); // Выводим надпись «СПУСК К МЕТЕОСТАНЦИИ».
            Write(new Rect(44,59,280,27),Mathf.CeilToInt(DescentRun.FinishDistance-run.Distance)+" м до станции",22,Ice,true); // Выводим надпись «м до станции».
            Fill(new Rect(44,99,290,5),Muted*.57f); // Заливаем прямоугольную область интерфейса.
            Fill(new Rect(44,99,290*run.Distance/DescentRun.FinishDistance,5),Accent); // Заливаем прямоугольную область интерфейса.
            Fill(new Rect(width-214,25,186,98),Panel); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(width-197,38,161,39),Mathf.RoundToInt(run.Speed*3.6f)+" км/ч",29,Ice,true); // Выводим надпись «км/ч».
            for (int i = 0; i < 3; i++) // Повторяем шаги цикла по i, пока i < 3.
                Fill(new Rect(width-197+54*i,98,48,6),i<run.Integrity ? Accent : Muted*.5f); // Заливаем прямоугольную область интерфейса.
            if (!run.Finished && !run.Crashed) // Проверяем условие !run.Finished && !run.Crashed.
            { // Открываем блок условия.
                CenterTag(run.Impact > .22f ? "Удар! Сбросьте скорость" : run.RouteHint,run.FirstPerson ? 34 : height-94,548,15); // Показываем подсказку «Удар! Сбросьте скорость».
                string camera = run.FirstPerson ? "V · вид сзади" : "V · вид от первого лица"; // Подсказываем, на какой вид переключится камера по клавише V.
                CenterTag("A / D поворот    W разгон    Пробел тормоз    "+camera,height-54,654,14); // Показываем подсказку «A / D поворот W разгон Пробел тормоз».
                return; // Завершаем текущее выполнение без возвращаемого значения.
            } // Завершаем блок условия.
            Fill(new Rect(0,0,width,height),new Color(.04f,.08f,.10f,.63f)); // Заливаем прямоугольную область интерфейса.
            float x = width*.5f-240, y = height*.5f-142; // Инициализируем x (поперечная или экранная координата).
            Fill(new Rect(x,y,480,286),Panel); // Заливаем прямоугольную область интерфейса.
            Fill(new Rect(x+27,y+29,47,4),Accent); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(x+27,y+50,430,49),run.Finished ? "Станция достигнута" : "Сани разбиты",36,Ice,true); // Выводим надпись «Станция достигнута».
            Write(new Rect(x+27,y+115,430,36),run.Finished // Выводим строку текста в указанной области.
                ? "Время спуска   "+run.Elapsed.ToString("0.0")+" с" // Выбираем текст «Время спуска» для этой ветки.
                : "Тормозите перед камнями и держитесь в створе флажков.",15,Muted); // Выбираем текст «Тормозите перед камнями и держитесь в створе флажков.» для этой ветки.
            if (Button(new Rect(x+27,y+186,204,52),"Повторить спуск",true)) Game.Retry(); // Проверяем условие Button(new Rect(x+27,y+186,204,52),"Повторить спуск",true). Начинаем заезд заново в той же сцене.
            if (Button(new Rect(x+245,y+186,204,52),"Главное меню")) Game.Home(); // Проверяем условие Button(new Rect(x+245,y+186,204,52),"Главное меню"). Возвращаем игру из текущего режима в меню.
        } // Завершаем блок Downhill().

        void PauseMenu() // Рисуем окно паузы с настройками и кнопками.
        { // Открываем блок PauseMenu().
            Fill(new Rect(0,0,width,height),new Color(.04f,.08f,.10f,.71f)); // Заливаем прямоугольную область интерфейса.
            float x = width*.5f-220, y = height*.5f-185; // Инициализируем x (поперечная или экранная координата).
            Fill(new Rect(x,y,440,371),Panel); // Заливаем прямоугольную область интерфейса.
            Write(new Rect(x+28,y+19,386,59),"Пауза",38,Ice,true); // Выводим надпись «Пауза».
            Settings(x+28,y+88); // Выполняем вызов Settings.
            if (Button(new Rect(x+28,y+233,384,48),"Продолжить",true)) Game.Pause(false); // Проверяем условие Button(new Rect(x+28,y+233,384,48),"Продолжить",true). Переключаем паузу, игровое время и курсор.
            if (Button(new Rect(x+28,y+292,384,48),"Главное меню")) Game.Home(); // Проверяем условие Button(new Rect(x+28,y+292,384,48),"Главное меню"). Возвращаем игру из текущего режима в меню.
        } // Завершаем блок PauseMenu().

        void Settings(float x,float y) // Рисуем ползунки громкости, мыши и переключатель инверсии.
        { // Открываем блок Settings().
            Write(new Rect(x,y,330,25),"Громкость · "+Mathf.RoundToInt(Expedition.Volume*100)+"%",17,Ice,true); // Выводим надпись «Громкость ·».
            Expedition.Volume = GUI.HorizontalSlider(new Rect(x,y+33,350,21),Expedition.Volume,0,1); // Читаем изменённое значение ползунка и сохраняем результат в Expedition.Volume.
            Write(new Rect(x,y+61,330,25),"Чувствительность мыши",17,Ice); // Выводим надпись «Чувствительность мыши».
            Expedition.Sensitivity = GUI.HorizontalSlider(new Rect(x,y+94,350,21),Expedition.Sensitivity,.35f,2); // Читаем изменённое значение ползунка и сохраняем результат в Expedition.Sensitivity.
            Expedition.InvertLook = GUI.Toggle(new Rect(x,y+117,350,21),Expedition.InvertLook," Инвертировать вертикаль"); // Читаем новое состояние переключателя и сохраняем результат в Expedition.InvertLook.
        } // Завершаем блок Settings().

        void CenterTag(string caption,float y,float w,int size) // Рисуем центрированную подсказку на плашке.
        { // Открываем блок CenterTag().
            var r = new Rect((width-w)*.5f,y,w,33); // Инициализируем r (радиус или прямоугольная область).
            Fill(r,Panel); // Заливаем прямоугольную область интерфейса.
            Write(r,caption,size,Ice,false,TextAnchor.MiddleCenter); // Выводим строку текста в указанной области.
        } // Завершаем блок CenterTag().

        bool Button(Rect r,string caption,bool main = false) // Рисуем кнопку и возвращаем состояние её нажатия.
        { // Открываем блок Button().
            bool hovered = r.Contains(Event.current.mousePosition); // Проверяем наличие значения или попадание точки в прямоугольник и сохраняем в hovered.
            Fill(r,main ? (hovered ? Ice : Accent) : hovered ? new Color(.22f,.33f,.38f) : new Color(.15f,.24f,.29f)); // Заливаем прямоугольную область интерфейса.
            if (!main) Fill(new Rect(r.x,r.y,2,r.height),hovered ? Accent : new Color(.26f,.39f,.43f)); // Выполняем ветку при выключенном условии: треугольники основного полотна. Заливаем прямоугольную область интерфейса.
            bool pressed = GUI.Button(r,GUIContent.none,GUIStyle.none); // Обрабатываем кнопку в заданной области и сохраняем в pressed.
            Write(new Rect(r.x+15,r.y,r.width-24,r.height),caption,18,main ? Ink : Ice,true); // Выводим строку текста в указанной области.
            return pressed; // Возвращаем pressed.
        } // Завершаем блок Button().

        void Write(Rect r,string label,int size,Color color,bool bold = false,TextAnchor anchor = TextAnchor.MiddleLeft) // Рисуем текст заданного размера, цвета и выравнивания.
        { // Открываем блок Write().
            textStyle.fontSize = size; // Задаём размер шрифта для textStyle.
            textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; // Сохраняем вычисленное значение в textStyle.fontStyle.
            textStyle.normal.textColor = color; // Задаём цвет надписи для textStyle.normal.
            textStyle.alignment = anchor; // Задаём выравнивание надписи для textStyle.
            GUI.Label(r,label,textStyle); // Рисуем текстовую метку.
        } // Завершаем блок Write().

        static void Fill(Rect r,Color tint) // Заполняем прямоугольник одноцветной плашкой.
        { // Открываем блок Fill().
            Color old = GUI.color; // Запоминаем цвет IMGUI перед рисованием цветной плашки.
            GUI.color = tint; // Задаём цвет интерфейса, света или материала для GUI.
            GUI.DrawTexture(r,Texture2D.whiteTexture); // Рисуем текстуру в прямоугольной области экрана.
            GUI.color = old; // Задаём цвет интерфейса, света или материала для GUI.
        } // Завершаем блок Fill().
    } // Завершаем блок ExpeditionHud.
} // Завершаем пространство имён.
