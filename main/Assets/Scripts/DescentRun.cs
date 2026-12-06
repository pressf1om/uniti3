using System.Collections.Generic; // Подключаем типизированные коллекции C#.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class DescentRun : MonoBehaviour // Построение склона и симуляция заезда на санях.
    { // Открываем блок DescentRun.
        public const float FinishDistance = 420; // Инициализируем FinishDistance (полная длина спуска).
        internal const float ScoutEntrance = 28.5f; // Инициализируем ScoutEntrance (граница плато, где начинается трасса дрона).
        internal static Vector3 ScoutTarget(bool station) // Вычисляем положение подсказки дрона на трассе.
        { // Открываем блок ScoutTarget().
            float distance = station ? FinishDistance+7 : 2; // Инициализируем distance (расстояние, рассчитанное в этом блоке).
            return OnTrack(distance,0,1.2f)+ScoutOffset; // Переводим продольную координату и смещение в точку трассы и возвращаем результат.
        } // Завершаем блок ScoutTarget().
        static Vector3 ScoutOffset => new(0,-Height(0)-.02f,ScoutEntrance); // Инициализируем ScoutOffset (смещение трассы из координат заезда в координаты плато).
        const float Lane = 7.7f; // Инициализируем Lane (предельное боковое смещение саней).
        public float Distance { get; private set; } // Distance — пройденная дистанция.
        public float Speed { get; private set; } // Speed — скорость саней в метрах в секунду.
        public float Elapsed { get; private set; } // Elapsed — время заезда.
        public int Integrity { get; private set; } = 3; // Integrity — оставшаяся прочность саней.
        public bool Finished { get; private set; } // Finished — признак успешного финиша.
        public bool Crashed { get; private set; } // Crashed — признак поломки саней.
        public float Impact { get; private set; } // Impact — интенсивность недавнего удара.
        public bool FirstPerson { get; private set; } // FirstPerson — режим камеры от первого лица.
        public string RouteHint => Distance < 91 ? "Держитесь между флажками" // Инициализируем RouteHint (подсказка текущего участка).
            : Distance < 146 ? "Развилка · обходите скалу по любой стороне" // Выбираем текст «Развилка · обходите скалу по любой стороне» для этой ветки.
            : Distance < 227 ? "Камни впереди · держите проход в поле зрения" // Выбираем текст «Камни впереди · держите проход в поле зрения» для этой ветки.
            : Distance < 323 ? "Каменный слалом · сбросьте скорость в поворотах" // Выбираем текст «Каменный слалом · сбросьте скорость в поворотах» для этой ветки.
            : Distance < 397 ? "Ущелье · ищите просветы между скалами" // Выбираем текст «Ущелье · ищите просветы между скалами» для этой ветки.
            : "Вперёд к огням станции"; // Выбираем текст «Вперёд к огням станции» для этой ветки.

        static readonly Vector3[] Hazards = // Инициализируем Hazards (позиции и размеры камней на трассе).
        { // Открываем блок Hazards.
            new(-2.9f,1.05f,23), new(3.3f,1.45f,41), new(.15f,1.23f,57), // Задаём координаты очередной точки или препятствия.
            new(-3.6f,1.3f,77), new(3.7f,1.6f,96), new(0,2.07f,117), // Задаём координаты очередной точки или препятствия.
            new(-3.1f,1.3f,135), new(4.1f,1.1f,151), new(.09f,1.38f,164), // Задаём координаты очередной точки или препятствия.
            new(-4.4f,1.2f,185), new(3.6f,1.67f,198), new(-.62f,1.07f,211), // Задаём координаты очередной точки или препятствия.
            new(-2.5f,1.85f,233), new(-.2f,1.35f,237), new(3.5f,1.85f,253), // Задаём координаты очередной точки или препятствия.
            new(1.2f,1.2f,257), new(-.7f,1.6f,273), new(-4.4f,2.1f,285), // Задаём координаты очередной точки или препятствия.
            new(2.2f,1.65f,302), new(.7f,1.25f,306), new(-3.8f,2.2f,332), // Задаём координаты очередной точки или препятствия.
            new(3.65f,2.1f,334), new(.75f,1.6f,350), new(-2.4f,1.8f,368), // Задаём координаты очередной точки или препятствия.
            new(3.8f,1.6f,375), new(-.2f,1.4f,391) // Задаём координаты очередной точки или препятствия.
        }; // Завершаем список значений или инициализацию.
        readonly HashSet<int> touched = new(); // Инициализируем touched (индексы уже задетых препятствий).
        float lane; // lane — боковое смещение от оси трассы.
        float sideSpeed; // sideSpeed — скорость поперёк трассы.
        float wobble; // wobble — наклон корпуса саней.
        float noHit; // noHit — время защиты от повторного удара.
        float steering; // steering — направление руления.
        bool braking; // braking — состояние тормоза.
        bool tucking; // tucking — состояние разгона.
        public bool Driving; // Driving — разрешение на движение саней.
        Camera view; // view — игровая камера.
        Rigidbody body; // body — физическое тело объекта.
        Transform model; // model — видимая модель объекта.
        Renderer[] riderTorso; // riderTorso — сетки туловища, которые исключаются из кадра от первого лица.
        ParticleSystem trail; // trail — снежный след за санями.
        AudioSource wind; // wind — источник фонового ветра.
        AudioSource effects; // effects — источник звуковых сигналов.

        public void Build(Camera camera, SetDesign art) // Строим склон, создаём сани и настраиваем камеру заезда.
        { // Открываем блок Build().
            view = camera; // Обновляем view (игровая камера).
            art.Light(camera,true); // Выполняем вызов art.Light.
            MakeTerrain(art,Vector3.zero,-31f); // Генерируем рельеф, расставляем препятствия и метеостанцию.
            var snow = new GameObject("Траектория саней"); // Создаём объект «Траектория саней» и сохраняем ссылку.
            snow.transform.position = OnTrack(0,0,.09f); // Задаём позицию объекта в мировых координатах для snow.transform.
            body = snow.AddComponent<Rigidbody>(); // Добавляем компонент Rigidbody и сохраняем результат в body.
            body.isKinematic = true; // Задаём режим управления физическим телом для body.
            body.interpolation = RigidbodyInterpolation.Interpolate; // Сохраняем вычисленное значение в body.interpolation.
            model = ExpeditionVisuals.Sled(art,Vector3.zero,snow.transform).transform; // Обновляем model (видимая модель объекта).
            MakeRider(art); // Собираем фигуру пилота в позе для спуска.
            trail = ExpeditionVisuals.Snow(art,snow.transform,true); // Настраиваем снегопад либо след из-под полозьев и сохраняем результат в trail.
            wind = ExpeditionVisuals.Wind(gameObject); // Создаём зацикленный источник ветра и сохраняем результат в wind.
            effects = gameObject.AddComponent<AudioSource>(); // Добавляем компонент AudioSource и сохраняем результат в effects.
            ExpeditionVisuals.Snow(art,view.transform,false); // Настраиваем снегопад либо след из-под полозьев.
            ResetRun(); // Сбрасываем заезд и ставим сани на старт.
        } // Завершаем блок Build().

        static float Center(float z) => 6.4f*Mathf.Sin(z*.031f)+3.75f*Mathf.Sin(z*.061f); // Вычисляем поперечный изгиб оси трассы.
        internal static float Height(float z) // Вычисляем высоту спуска по продольной координате.
        { // Открываем блок Height().
            if (z < 0) return 34; // Проверяем условие z < 0. Если проверка проходит, выходим.
            z = Mathf.Min(z,FinishDistance); // Обновляем z (продольная координата).
            return 34-z*.217f+Mathf.Sin(z*.054f)*.96f; // Возвращаем 34-z*.217f+Mathf.Sin(z*.054f)*.96f.
        } // Завершаем блок Height().

        static Vector3 OnTrack(float z, float lateral, float height = 0) // Переводим продольную координату и смещение в точку трассы.
            => new(Center(z)+lateral,Height(z)+height,z); // Указываем вычисляемый результат выражения.

        internal static Collider BuildScoutTerrain(SetDesign art) => MakeTerrain(art,ScoutOffset,0,true); // Строим ту же трассу с привязкой к краю плато.

        static Collider MakeTerrain(SetDesign art,Vector3 offset,float terrainStart,bool scout=false) // Генерируем рельеф, расставляем препятствия и метеостанцию.
        { // Открываем блок MakeTerrain().
            var vertices = new List<Vector3>(); // Инициализируем vertices (список вершин меша).
            var main = new List<int>(); // Инициализируем main (треугольники основного полотна).
            var shoulders = new List<int>(); // Инициализируем shoulders (треугольники боковых склонов).
            const int columns = 13; // Задаём число вершин в одном поперечном ряду трассы.
            const float rowSpacing = 4.5f; // Инициализируем rowSpacing (расстояние между продольными рядами сетки).
            const float runout = 44f; // Инициализируем runout (запас рельефа за финишем).
            int rows = Mathf.CeilToInt((FinishDistance+runout-terrainStart)/rowSpacing); // Подбираем число рядов, чтобы меш заканчивался за финишем.
            for (int row = 0; row <= rows; row++) // Повторяем шаги цикла по row, пока row <= rows.
            { // Открываем блок цикла.
                float z = terrainStart+row*rowSpacing; // Инициализируем z (продольная координата).
                for (int col = 0; col < columns; col++) // Повторяем шаги цикла по col, пока col < columns.
                { // Открываем блок цикла.
                    float lateral = (col-6)*4.6f; // Инициализируем lateral (смещение поперёк трассы).
                    float flank = Mathf.Max(0,Mathf.Abs(lateral)-9.2f); // Инициализируем flank (расстояние от края основного полотна).
                    float lift = flank*(.24f+.19f*Mathf.Sin(z*.067f+col*1.34f)); // Инициализируем lift (приподнятие поверхности или команда набора высоты).
                    vertices.Add(offset+OnTrack(z,lateral,lift)); // Добавляем вершину с изгибом трассы и подъёмом обочины.
                    if (row == 0 || col == 0) continue; // Проверяем условие row == 0 || col == 0, при совпадении пропускаем элемент.
                    int d = vertices.Count-1, c = d-1, b = d-columns, a = b-1; // Находим четыре индекса вершин ячейки в текущем и предыдущем рядах.
                    var section = col >= 5 && col <= 8 ? main : shoulders; // Выбираем набор треугольников основного полотна либо бокового склона.
                    section.Add(a); // Добавляем элемент в коллекцию.
                    section.Add(c); // Добавляем элемент в коллекцию.
                    section.Add(b); // Добавляем элемент в коллекцию.
                    section.Add(b); // Добавляем элемент в коллекцию.
                    section.Add(c); // Добавляем элемент в коллекцию.
                    section.Add(d); // Добавляем элемент в коллекцию.
                } // Завершаем блок цикла.
            } // Завершаем блок цикла.
            var ground = art.GroundMesh("Горный спуск",vertices,new[] { main,shoulders },new[] { art.Snow,art.Shade },true); // Собираем меш, назначаем материалы и коллайдер и сохраняем в ground.
            int peakPairs = Mathf.CeilToInt((FinishDistance+90)/18); // Инициализируем peakPairs (число пар горных вершин).
            for (int i = 0; i < peakPairs; i++) // Повторяем шаги цикла по i, пока i < peakPairs.
            { // Открываем блок цикла.
                float z = i*18-23; // Инициализируем z (продольная координата).
                float y = Height(z); // Инициализируем y (вертикальная или экранная координата).
                art.Peak(offset+new Vector3(-64-(i%3)*14,y-8,z),26+i%5*4,30+i%4*11,i*.75f,art.Ice); // Строим треугольники отдельной горной вершины.
                art.Peak(offset+new Vector3(65+(i%3)*13,y-11,z+6),28+i%4*7,37+i%5*11,i*.59f,art.Shade); // Строим треугольники отдельной горной вершины.
            } // Завершаем блок цикла.
            for (int i = 0; i < Hazards.Length; ++i) // Повторяем шаги цикла по i, пока i < Hazards.Length.
            { // Открываем блок цикла.
                Vector3 hazard = Hazards[i]; // Читаем боковое положение, размер и дистанцию очередного препятствия.
                Vector3 p = offset+OnTrack(hazard.z,hazard.x,-.12f); // Переводим продольную координату и смещение в точку трассы и сохраняем в p.
                float r = hazard.y; // Инициализируем r (радиус или прямоугольная область).
                art.Rock("Камень на трассе",p,new Vector3(r,r*.86f,r*.87f),art.Slate,i*79,solid:scout); // Создаём элемент «Камень на трассе» нужной формы и размера.
                art.Rock("Снег на камне",p+Vector3.up*r*.34f,new Vector3(r*.67f,r*.55f,r*.64f),art.Snow,i*79); // Создаём элемент «Снег на камне» нужной формы и размера.
            } // Завершаем блок цикла.
            var random = new System.Random(375); // Создаём генератор для воспроизводимой расстановки и сохраняем в random.
            for (int i = 0; i < 160; i++) // Повторяем шаги цикла по i, пока i < 160.
            { // Открываем блок цикла.
                float z = random.Next(6,(int)FinishDistance+10); // Инициализируем z (продольная координата).
                bool gorge = z >= 322 && z < 399; // Инициализируем gorge (признак участка ущелья).
                float side = (i%2==0 ? -1 : 1)*(11f+(float)random.NextDouble()*(gorge ? 4 : 9)); // Инициализируем side (сторона трассы или направление отскока).
                if (z > FinishDistance-18 && side > 0) continue; // Проверяем условие z > FinishDistance-18 && side > 0, при совпадении пропускаем элемент.
                Vector3 p = offset+OnTrack(z,side,Mathf.Max(0,Mathf.Abs(side)-9)*.26f); // Переводим продольную координату и смещение в точку трассы и сохраняем в p.
                if (gorge) art.Rock("Скалы ущелья",p,new Vector3(2.8f,4.1f,3.4f),art.Slate,i*87,solid:scout); // Выполняем ветку при активном условии: признак участка ущелья. Создаём элемент «Скалы ущелья» нужной формы и размера.
                else if (i % 3 == 0 || z > 133) art.Tree(p,.8f+(float)random.NextDouble()*1.5f); // Проверяем условие i % 3 == 0 || z > 133. Ставим одну из готовых моделей хвойного дерева.
                else art.Rock("Камни у склона",p,new Vector3(1.3f,.9f,1.5f),art.Slate,i*87,solid:scout); // Создаём элемент «Камни у склона» нужной формы и размера.
            } // Завершаем блок цикла.
            for (int z = 4; z < FinishDistance; z += 13) // Повторяем шаги цикла по z, пока z < FinishDistance.
            { // Открываем блок цикла.
                art.Flag(offset+OnTrack(z,-8.45f),22); // Собираем стойку с сигнальным флажком.
                art.Flag(offset+OnTrack(z,8.45f),-20); // Собираем стойку с сигнальным флажком.
            } // Завершаем блок цикла.
            foreach(float side in new[] { -3.7f,3.7f }) // Берём очередной элемент side из new[] { -3.7f,3.7f }.
                art.Flag(offset+OnTrack(112,side),0,true); // Собираем стойку с сигнальным флажком.
            foreach (float side in new[] { -2.1f,2.1f }) // Берём очередной элемент side из new[] { -2.1f,2.1f }.
                art.Flag(offset+OnTrack(330,side),0,true); // Собираем стойку с сигнальным флажком.
            art.Station(offset+OnTrack(FinishDistance+7,0,.05f)); // Собираем корпус, окна, дверь и антенну метеостанции.
            art.HolidayTree(offset+OnTrack(FinishDistance+5,5.85f),4.6f); // Украшаем ель гирляндой, звездой и подарками.
            art.Flag(offset+OnTrack(FinishDistance,-3.3f),5,true); // Собираем стойку с сигнальным флажком.
            art.Flag(offset+OnTrack(FinishDistance,3.3f),-5,true); // Собираем стойку с сигнальным флажком.
            return ground.GetComponent<Collider>(); // Получаем компонент Collider и возвращаем результат.
        } // Завершаем блок MakeTerrain().

        void MakeRider(SetDesign art) // Собираем фигуру пилота в позе для спуска.
        { // Открываем блок MakeRider().
            var rider = new GameObject("Пилот").transform; // Создаём объект «Пилот» и сохраняем ссылку.
            rider.SetParent(model,false); // Меняем родителя объекта в иерархии Unity.
            var jacket = art.Box("Куртка",new Vector3(0,.70f,-.49f),new Vector3(.53f,.61f,.39f),art.Orange,rider); // Создаём элемент «Куртка» нужной формы и размера и сохраняем в jacket.
            var hood = art.Box("Капюшон",new Vector3(0,.99f,-.75f),new Vector3(.38f,.39f,.4f),art.Orange,rider); // Создаём элемент «Капюшон» нужной формы и размера и сохраняем в hood.
            var pack = art.Box("Рюкзак",new Vector3(0,.49f,-.74f),new Vector3(.39f,.42f,.19f),art.Deep,rider); // Создаём элемент «Рюкзак» нужной формы и размера и сохраняем в pack.
            jacket.transform.localRotation = pack.transform.localRotation = Quaternion.Euler(-43,0,0); // Задаём поворот относительно родителя для jacket.transform.
            riderTorso = new[] { jacket.GetComponent<Renderer>(),hood.GetComponent<Renderer>(),pack.GetComponent<Renderer>() }; // Получаем компонент Renderer и сохраняем результат в riderTorso.
            foreach (int sign in new[] {-1,1}) // Берём очередной элемент sign из new[] {-1,1}.
            { // Открываем блок перебора элементов.
                Vector3 hip = new Vector3(sign*.17f,.55f,-.31f); // Задаём точку крепления бедра на нужной стороне пилота.
                Vector3 knee = new Vector3(sign*.23f,.62f,.35f); // Вычисляем положение колена относительно корпуса саней.
                Vector3 ankle = new Vector3(sign*.23f,.49f,.81f); // Ставим лодыжку впереди колена, ближе к носу саней.
                art.Stretch("Бедро",hip,knee,.19f,art.Black,rider); // Создаём элемент «Бедро» нужной формы и размера.
                art.Stretch("Голень",knee,ankle,.18f,art.Deep,rider); // Создаём элемент «Голень» нужной формы и размера.
                art.Box("Ботинок",new Vector3(sign*.23f,.53f,.93f),new Vector3(.20f,.18f,.34f),art.Black,rider) // Создаём элемент «Ботинок» нужной формы и размера.
                    .transform.localRotation = Quaternion.Euler(-14,sign*6,0); // Задаём локальный наклон созданной детали.
                art.Stretch("Рукав",new Vector3(sign*.26f,.62f,-.44f),new Vector3(sign*.33f,.51f,.03f),.12f,art.Orange,rider); // Создаём элемент «Рукав» нужной формы и размера.
                art.Stretch("Перчатка",new Vector3(sign*.33f,.51f,.01f),new Vector3(sign*.34f,.49f,.22f),.10f,art.Deep,rider); // Создаём элемент «Перчатка» нужной формы и размера.
            } // Завершаем блок перебора элементов.
        } // Завершаем блок MakeRider().

        public void ResetRun() // Сбрасываем заезд и ставим сани на старт.
        { // Открываем блок ResetRun().
            Distance = lane = sideSpeed = Elapsed = Impact = wobble = noHit = 0; // Обновляем Distance (пройденная дистанция).
            Speed = 4.6f; // Обновляем Speed (скорость саней в метрах в секунду).
            Integrity = 3; // Обновляем Integrity (оставшаяся прочность саней).
            Finished = Crashed = false; // Обновляем Finished (признак успешного финиша).
            touched.Clear(); // Очищаем накопленные записи.
            body.position = OnTrack(0,0,.12f); // Задаём позицию объекта в мировых координатах для body.
            body.rotation = Quaternion.identity; // Задаём поворот объекта для body.
            model.localRotation = Quaternion.identity; // Задаём поворот относительно родителя для model.
            MoveCamera(true); // Выполняем вызов MoveCamera.
        } // Завершаем блок ResetRun().

        public void Drive(bool allowed, float axis, bool brake, bool tuck) // Принимаем команды управления и обновляем эффекты заезда.
        { // Открываем блок Drive().
            Driving = allowed && !Finished && !Crashed; // Обновляем Driving (разрешение на движение саней).
            steering = axis; // Обновляем steering (направление руления).
            braking = brake; // Обновляем braking (состояние тормоза).
            tucking = tuck; // Обновляем tucking (состояние разгона).
            wind.pitch = .89f+Speed*.023f; // Повышаем тон ветра с ростом скорости саней.
            wind.volume = Expedition.Volume*(.28f+Speed*.024f); // Меняем громкость ветра в зависимости от скорости и настройки игрока.
            var emission = trail.emission; // Инициализируем emission (модуль выпуска частиц).
            emission.rateOverTime = Driving ? Speed*(brake ? 6 : 3.1f) : 0; // Выбрасываем больше снега на скорости и при торможении, отключаем след вне движения.
        } // Завершаем блок Drive().

        void FixedUpdate() // Обновляем физику саней с фиксированным шагом Unity.
        { // Открываем блок FixedUpdate().
            if (!Driving) return; // Заезд остановлен, поэтому физику саней не обновляем. Если проверка проходит, выходим.
            float dt = Time.fixedDeltaTime; // Инициализируем dt (длительность текущего шага).
            Elapsed += dt; // Изменяем Elapsed на величину справа.
            Impact = Mathf.MoveTowards(Impact,0,dt*1.9f); // Приближаем значение к цели без скачка и сохраняем результат в Impact.
            noHit -= dt; // Изменяем noHit на величину справа.
            float target = braking ? 4.4f : tucking ? 21.6f : 15.1f; // Инициализируем target (целевая точка или скорость).
            Speed = Mathf.MoveTowards(Speed,target,dt*(braking ? 17 : 3.2f)); // Приближаем значение к цели без скачка и сохраняем результат в Speed.
            float oldDistance = Distance; // Инициализируем oldDistance (дистанция до текущего физического шага).
            Distance = Mathf.Min(FinishDistance,Distance+Speed*dt); // Двигаем сани вдоль трассы и не выходим за точку финиша.
            sideSpeed = Mathf.MoveTowards(sideSpeed,steering*(braking ? 8.4f : 7.35f),dt*(braking ? 16 : 13)); // Приближаем значение к цели без скачка и сохраняем результат в sideSpeed.
            lane = Mathf.Clamp(lane+sideSpeed*dt,-Lane,Lane); // Ограничиваем значение допустимым диапазоном и сохраняем результат в lane.
            if (Mathf.Abs(lane) >= Lane) Speed = Mathf.Min(Speed,10.5f); // Замедляем сани, когда они прижаты к боковой границе.
            CheckObstacles(oldDistance); // Выполняем вызов CheckObstacles.
            body.MovePosition(OnTrack(Distance,lane,.12f)); // Передаём Rigidbody новую позицию на физическом шаге.
            float turn = (Center(Distance+1)-Center(Distance))*.72f; // Инициализируем turn (поворот в текущем кадре).
            body.MoveRotation(Quaternion.Euler(10,turn*26+sideSpeed*2.05f,0)); // Передаём Rigidbody целевой поворот.
            wobble = Mathf.Lerp(wobble,-sideSpeed*(braking ? 2.8f : 2f),dt*9); // Плавно смешиваем два значения и сохраняем результат в wobble.
            model.localRotation = Quaternion.Euler(Mathf.Sin(Elapsed*22)*.8f,0,wobble); // Задаём поворот относительно родителя для model.
            if (Distance < FinishDistance || Crashed) return; // Проверяем условие Distance < FinishDistance || Crashed. Если проверка проходит, выходим.
            Finished = true; // Включаем флаг Finished.
            Speed = 0; // Обновляем Speed (скорость саней в метрах в секунду).
            ExpeditionVisuals.Chime(effects,true); // Синтезируем короткий сигнал и воспроизводим его.
        } // Завершаем блок FixedUpdate().

        void CheckObstacles(float oldDistance) // Проверяем столкновения на только что пройденном участке.
        { // Открываем блок CheckObstacles().
            float travel = Distance-oldDistance; // Инициализируем travel (длина текущего шага вдоль трассы).
            for (int i = 0; i < Hazards.Length; ++i) // Повторяем шаги цикла по i, пока i < Hazards.Length.
            { // Открываем блок цикла.
                Vector3 hazard = Hazards[i]; // Читаем боковое положение, размер и дистанцию очередного препятствия.
                if (touched.Contains(i) || noHit > 0 || // Начинаем проверку составного условия: touched.Contains(i) || noHit > 0 ||.
                    Mathf.Abs(hazard.z-Distance) > hazard.y*.75f+.32f+travel || // Продолжаем вычисление, начатое в строке выше.
                    Mathf.Abs(hazard.x-lane) > hazard.y*.77f+.44f) continue; // Продолжаем вычисление, начатое в строке выше.
                touched.Add(i); // Добавляем элемент в коллекцию.
                noHit = .55f; // Обновляем noHit (время защиты от повторного удара).
                if (Speed > 7.5f) Integrity--; // Снимаем деление прочности за удар на заметной скорости.
                Impact = 1; // Обновляем Impact (интенсивность недавнего удара).
                Speed *= .48f; // Гасим часть скорости после столкновения.
                float side = lane >= hazard.x ? 1 : -1; // Инициализируем side (сторона трассы или направление отскока).
                sideSpeed = side*6; // Обновляем sideSpeed (скорость поперёк трассы).
                lane = Mathf.Clamp(lane+side*.49f,-Lane,Lane); // Ограничиваем значение допустимым диапазоном и сохраняем результат в lane.
                ExpeditionVisuals.Chime(effects); // Синтезируем короткий сигнал и воспроизводим его.
                if (Integrity != 0) break; // Проверяем условие Integrity != 0, при совпадении выходим из цикла.
                Crashed = true; // Включаем флаг Crashed.
                Speed = 0; // Обновляем Speed (скорость саней в метрах в секунду).
                break; // Выходим из цикла или текущей ветки switch.
            } // Завершаем блок цикла.
        } // Завершаем блок CheckObstacles().

        public void ToggleCamera() // Переключаем вид сзади и камеру от первого лица.
        { // Открываем блок ToggleCamera().
            FirstPerson = !FirstPerson; // Обновляем FirstPerson (режим камеры от первого лица).
            foreach (var piece in riderTorso) // Берём очередной элемент piece из riderTorso.
                piece.shadowCastingMode = FirstPerson ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly // Задаём режим отбрасывания тени для piece.
                    : UnityEngine.Rendering.ShadowCastingMode.On; // Подставляем значение для альтернативной ветки: UnityEngine.Rendering.ShadowCastingMode.On.
            MoveCamera(true); // Выполняем вызов MoveCamera.
        } // Завершаем блок ToggleCamera().

        void LateUpdate() => MoveCamera(false); // Обновляем камеру после движения объектов в кадре.

        void MoveCamera(bool snap) // Ставим камеру на сани или позади них и рассчитываем обзор.
        { // Открываем блок MoveCamera().
            Vector3 point = FirstPerson // Инициализируем point (точка события или положение модели).
                ? body.transform.TransformPoint(0,1.21f,-.63f) // Подставляем значение при выполнении условия: body.transform.TransformPoint(0,1.21f,-.63f).
                : OnTrack(Distance-5,lane*.78f,2.68f+Speed*.042f); // Подставляем значение для альтернативной ветки: OnTrack(Distance-5,lane*.78f,2.68f+Speed*.042f).
            point.x += Mathf.Sin(Time.time*42)*Impact*(FirstPerson ? .05f : .18f); // Изменяем point.x на величину справа.
            Vector3 target = FirstPerson // Инициализируем target (целевая точка или скорость).
                ? OnTrack(Distance+12,lane+sideSpeed*.12f,.72f) // Подставляем значение при выполнении условия: OnTrack(Distance+12,lane+sideSpeed*.12f,.72f).
                : OnTrack(Distance+8,lane*.62f,1.06f); // Подставляем значение для альтернативной ветки: OnTrack(Distance+8,lane*.62f,1.06f).
            float dt = Time.unscaledDeltaTime; // Инициализируем dt (длительность текущего шага).
            Transform cameraRig = view.transform; // Получаем трансформ, в который записывается рассчитанная поза камеры.
            cameraRig.position = snap || FirstPerson ? point : Vector3.Lerp(cameraRig.position,point,1-Mathf.Exp(-10*dt)); // Задаём позицию объекта в мировых координатах для cameraRig.
            Quaternion facing = Quaternion.LookRotation(target-cameraRig.position); // Вычисляем поворот в направлении нужной точки и сохраняем в facing.
            cameraRig.rotation = snap ? facing : Quaternion.Slerp(cameraRig.rotation,facing,1-Mathf.Exp(-9*dt)); // Задаём поворот объекта для cameraRig.
            float fov = FirstPerson ? 69+Speed*.55f : 62+Speed*.59f; // Инициализируем fov (целевой угол обзора камеры).
            view.fieldOfView = snap ? fov : Mathf.Lerp(view.fieldOfView,fov,1-Mathf.Exp(-4*dt)); // Задаём угол обзора камеры для view.
        } // Завершаем блок MoveCamera().
    } // Завершаем блок DescentRun.
} // Завершаем пространство имён.
