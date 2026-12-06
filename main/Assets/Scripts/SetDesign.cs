using System.Collections.Generic; // Подключаем типизированные коллекции C#.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class SetDesign // Фабрика материалов, освещения и декораций сцен.
    { // Открываем блок SetDesign.
        public readonly Material Snow = Paint("E4F1F4"); // Создаём материал из заданного цвета и сохраняем в Snow.
        public readonly Material Ice = Paint("9CBCCD"); // Создаём материал из заданного цвета и сохраняем в Ice.
        public readonly Material Shade = Paint("B0CBD5"); // Создаём материал из заданного цвета и сохраняем в Shade.
        public readonly Material Slate = Paint("405665"); // Создаём материал из заданного цвета и сохраняем в Slate.
        public readonly Material Deep = Paint("20343C"); // Создаём материал из заданного цвета и сохраняем в Deep.
        public readonly Material Black = Paint("17272B"); // Создаём материал из заданного цвета и сохраняем в Black.
        public readonly Material Metal = Paint("B4C6C7"); // Создаём материал из заданного цвета и сохраняем в Metal.
        public readonly Material White = Paint("E7E3D5"); // Создаём материал из заданного цвета и сохраняем в White.
        public readonly Material Orange = Paint("DE622C"); // Создаём материал из заданного цвета и сохраняем в Orange.
        public readonly Material Yellow = Paint("F6BC62"); // Создаём материал из заданного цвета и сохраняем в Yellow.
        public readonly Material Red = Paint("903D2D"); // Создаём материал из заданного цвета и сохраняем в Red.
        public readonly Material Pine = Paint("334D51"); // Создаём материал из заданного цвета и сохраняем в Pine.
        public readonly Material Glass = Paint("5A8E9F"); // Создаём материал из заданного цвета и сохраняем в Glass.
        public readonly Material Brown = Paint("624D41"); // Создаём материал из заданного цвета и сохраняем в Brown.


        public void Light(Camera camera, bool distant = false) // Настраиваем туман, цвет окружения, солнце и тени.
        { // Открываем блок Light().
            camera.clearFlags = CameraClearFlags.SolidColor; // Сохраняем вычисленное значение в camera.clearFlags.
            camera.backgroundColor = Hex("AEC7D5"); // Преобразуем шестнадцатеричный цвет в Color и сохраняем результат в camera.backgroundColor.
            camera.farClipPlane = distant ? 720 : 570; // Задаём границу видимости камеры для camera.
            RenderSettings.skybox = null; // Очищаем ссылку RenderSettings.skybox.
            RenderSettings.fog = true; // Задаём флаг включения тумана для RenderSettings.
            RenderSettings.fogMode = FogMode.Linear; // Задаём режим расчёта тумана для RenderSettings.
            RenderSettings.fogColor = Hex("AEC7D5"); // Задаём цвет тумана для RenderSettings.
            RenderSettings.fogStartDistance = distant ? 65 : 38; // Задаём дистанцию начала тумана для RenderSettings.
            RenderSettings.fogEndDistance = distant ? 420 : 260; // Задаём дистанцию максимальной плотности тумана для RenderSettings.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; // Сохраняем вычисленное значение в RenderSettings.ambientMode.
            RenderSettings.ambientSkyColor = Hex("B7CCD8"); // Задаём цвет света сверху для RenderSettings.
            RenderSettings.ambientEquatorColor = Hex("9FAEBD"); // Задаём цвет фонового света сбоку для RenderSettings.
            RenderSettings.ambientGroundColor = Hex("77848D"); // Задаём цвет фонового света снизу для RenderSettings.
            var sun = new GameObject("Морозное солнце").AddComponent<Light>(); // Добавляем компонент Light и сохраняем в sun.
            sun.type = LightType.Directional; // Сохраняем вычисленное значение в sun.type.
            sun.color = Hex("FFE3BF"); // Задаём цвет интерфейса, света или материала для sun.
            sun.intensity = 1.18f; // Задаём яркость источника света для sun.
            sun.shadows = LightShadows.Soft; // Сохраняем вычисленное значение в sun.shadows.
            sun.shadowStrength = .69f; // Сохраняем вычисленное значение в sun.shadowStrength.
            sun.transform.rotation = Quaternion.Euler(37, -38, 0); // Задаём поворот объекта для sun.transform.
            QualitySettings.shadowDistance = distant ? 95 : 66; // Сохраняем вычисленное значение в QualitySettings.shadowDistance.
            QualitySettings.antiAliasing = 4; // Сохраняем вычисленное значение в QualitySettings.antiAliasing.
        } // Завершаем блок Light().

        public static Color Hex(string value) // Преобразуем шестнадцатеричный цвет в Color.
        { // Открываем блок Hex().
            ColorUtility.TryParseHtmlString("#" + value, out Color color); // Выполняем вызов ColorUtility.TryParseHtmlString.
            return color; // Возвращаем color.
        } // Завершаем блок Hex().

        static Material Paint(string value) // Создаём материал или назначаем его мешам.
        { // Открываем блок Paint().
            var material = new Material(Shader.Find("Standard")) { color = Hex(value) }; // Преобразуем шестнадцатеричный цвет в Color и сохраняем в material.
            material.SetFloat("_Glossiness", .14f); // Меняем числовое свойство материала.
            return material; // Возвращаем material.
        } // Завершаем блок Paint().

        public GameObject Box(string name, Vector3 position, Vector3 size, Material material, // Создаём куб нужного размера и настраиваем его коллайдер.
            Transform parent = null, bool solid = false) // Вычисляем начальное значение parent из правой части.
        { // Открываем тело блока.
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); // Создаём стандартный геометрический примитив Unity и сохраняем в box.
            box.name = name; // Сохраняем вычисленное значение в box.name.
            if (parent != null) box.transform.SetParent(parent, false); // Проверяем, доступна ли ссылка на parent. Меняем родителя объекта в иерархии Unity.
            box.transform.localPosition = position; // Задаём позицию относительно родителя для box.transform.
            box.transform.localScale = size; // Задаём масштаб относительно родителя для box.transform.
            box.GetComponent<Renderer>().sharedMaterial = material; // Задаём общий материал рендера для box.GetComponent<Renderer>().
            box.GetComponent<Collider>().enabled = solid; // Задаём флаг активности компонента для box.GetComponent<Collider>().
            return box; // Возвращаем box.
        } // Завершаем блок SetDesign.

        public GameObject Stretch(string name, Vector3 a, Vector3 b, float width, Material material, // Располагаем вытянутый куб между двумя точками.
            Transform parent = null) // Вычисляем начальное значение parent из правой части.
        { // Открываем тело блока.
            var beam = Box(name, (a + b) * .5f, new Vector3(width, width, Vector3.Distance(a, b)), material, parent); // Вычисляем начальное значение beam из правой части.
            beam.transform.localRotation = Quaternion.LookRotation(b - a); // Задаём поворот относительно родителя для beam.transform.
            return beam; // Возвращаем beam.
        } // Завершаем блок SetDesign.

        public GameObject Rock(string name, Vector3 position, Vector3 size, Material material, // Выбираем модель камня и при необходимости добавляем коллайдер.
            float yaw, bool solid = false) // Сохраняем вычисленное значение в float yaw, bool solid.
        { // Открываем тело блока.
            string file = (Mathf.Abs((int)yaw) % 3) switch // Вычисляем начальное значение file из правой части.
            { // Открываем тело блока.
                0 => "rock_smallA", // Передаём очередное значение или аргумент: 0 => "rock_smallA".
                1 => "rock_smallD", // Передаём очередное значение или аргумент: 1 => "rock_smallD".
                _ => "rock_smallF" // Возвращаем значение по умолчанию.
            }; // Завершаем список значений или инициализацию.
            var obj = ImportedModels.Place(name,"Nature/"+file,position,Quaternion.Euler(0,yaw,0), // Размещаем готовую модель «Nature/» и сохраняем в obj.
                new Vector3(size.x*1.75f,size.y,size.z*1.75f),null,material); // Выполняем вызов new Vector3.
            if (solid) // Проверяем условие solid.
            { // Открываем блок условия.
                var collider = obj.AddComponent<BoxCollider>(); // Добавляем компонент BoxCollider и сохраняем в collider.
                collider.center = new Vector3(0,size.y*.35f,0); // Задаём центр локальной области для collider.
                collider.size = new Vector3(size.x*1.3f,size.y*.7f,size.z*1.3f); // Задаём размер объекта или области для collider.
            } // Завершаем блок условия.
            return obj; // Возвращаем obj.
        } // Завершаем блок SetDesign.

        public void Tree(Vector3 position,float size) // Ставим одну из готовых моделей хвойного дерева.
        { // Открываем блок Tree().
            bool alternate = (Mathf.RoundToInt(position.z) & 1) == 0; // Чередуем две модели дерева по чётности координаты Z.
            var id = alternate ? "tree_pineTallA_detailed" : "tree_pineTallC_detailed"; // Вычисляем начальное значение id из правой части.
            ImportedModels.Place("Хвойное дерево","Nature/"+id,position, // Размещаем готовую модель «Хвойное дерево».
                Quaternion.Euler(0,position.z*37,0),new Vector3(size*2.7f,0,0)); // Выполняем вызов Quaternion.Euler.
        } // Завершаем блок Tree().

        public void HolidayTree(Vector3 position,float height) // Украшаем ель гирляндой, звездой и подарками.
        { // Открываем блок HolidayTree().
            var tree = ImportedModels.Place("Новогодняя ёлка","Nature/tree_pineTallA_detailed", // Размещаем готовую модель «Новогодняя ёлка» и сохраняем в tree.
                position,Quaternion.identity,new Vector3(height,0,0)).transform; // Передаём мировой центр объекта, поворот и размер импортируемой модели.
            Material gold = HolidayLight("FFD28A"); // Создаём самосветящийся материал для лампочки и сохраняем в gold.
            Material red = HolidayLight("FF5662"); // Создаём самосветящийся материал для лампочки и сохраняем в red.
            Material mint = HolidayLight("81E4C9"); // Создаём самосветящийся материал для лампочки и сохраняем в mint.
            var lights = new[] { gold,red,mint,gold }; // Задаём повторяющийся порядок цветов лампочек.
            const int count = 54; // Задаём количество лампочек и точек провода.
            var wire = new GameObject("Провод гирлянды").AddComponent<LineRenderer>(); // Добавляем компонент LineRenderer и сохраняем в wire.
            wire.transform.SetParent(tree,false); // Меняем родителя объекта в иерархии Unity.
            wire.useWorldSpace = false; // Держим точки провода в локальных координатах ёлки.
            wire.widthMultiplier = .015f; // Задаём толщину линии для wire.
            wire.sharedMaterial = Deep; // Задаём общий материал рендера для wire.
            wire.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // Задаём режим отбрасывания тени для wire.
            wire.positionCount = count; // Задаём количество точек линии для wire.
            for (int i=0;i<count;i++) // Повторяем шаги цикла по i, пока i<count.
            { // Открываем блок цикла.
                float t = i/(count-1f); // Инициализируем t (положение по времени или доля отрезка).
                float angle = t*Mathf.PI*8; // Вычисляем угол точки на четырёх витках гирлянды.
                float radius = height*Mathf.Lerp(.158f,.038f,t); // Плавно смешиваем два значения и сохраняем в radius.
                var bulb = new Vector3(Mathf.Sin(angle)*radius,height*Mathf.Lerp(.43f,.93f,t),Mathf.Cos(angle)*radius); // Плавно смешиваем два значения и сохраняем в bulb.
                wire.SetPosition(i,bulb); // Задаём координату одной точки линии.
                var light = Box("Лампочка гирлянды",bulb,Vector3.one*height*.025f,lights[i%lights.Length],tree); // Создаём элемент «Лампочка гирлянды» нужной формы и размера и сохраняем в light.
                light.transform.localRotation = Quaternion.Euler(18,i*32,35); // Задаём поворот относительно родителя для light.transform.
                light.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // Задаём режим отбрасывания тени для light.GetComponent<Renderer>().
            } // Завершаем блок цикла.
            var star = new GameObject("Звезда на верхушке").transform; // Создаём объект «Звезда на верхушке» и сохраняем ссылку.
            star.SetParent(tree,false); // Меняем родителя объекта в иерархии Unity.
            star.localPosition = Vector3.up*height*1.035f; // Задаём позицию относительно родителя для star.
            Box("Вертикальные лучи",Vector3.zero,new Vector3(.04f,.40f,.045f),gold,star); // Создаём элемент «Вертикальные лучи» нужной формы и размера.
            Box("Поперечные лучи",Vector3.zero,new Vector3(.32f,.04f,.045f),gold,star); // Создаём элемент «Поперечные лучи» нужной формы и размера.
            foreach (int sign in new[] {-1,1}) // Берём очередной элемент sign из new[] {-1,1}.
                Box("Диагональные лучи",Vector3.zero,new Vector3(.035f,.28f,.045f),gold,star) // Создаём элемент «Диагональные лучи» нужной формы и размера.
                    .transform.localRotation = Quaternion.Euler(0,0,sign*45); // Задаём локальный наклон созданной детали.

            Gift(tree,new Vector3(-.43f,.14f,-.35f),new Vector3(.45f,.28f,.38f),Red,Yellow,-13); // Собираем коробку и две ленты для подарка.
            Gift(tree,new Vector3(.38f,.19f,-.27f),new Vector3(.35f,.38f,.35f),Glass,White,17); // Собираем коробку и две ленты для подарка.
        } // Завершаем блок HolidayTree().

        static Material HolidayLight(string hex) // Создаём самосветящийся материал для лампочки.
        { // Открываем блок HolidayLight().
            Material material = Paint(hex); // Создаём материал из заданного цвета и сохраняем в material.
            material.EnableKeyword("_EMISSION"); // Включаем самосвечение материала лампочки.
            material.SetColor("_EmissionColor",Hex(hex)*1.3f); // Назначаем цвет материала.
            return material; // Возвращаем material.
        } // Завершаем блок HolidayLight().

        void Gift(Transform tree,Vector3 position,Vector3 size,Material wrapping,Material ribbon,float yaw) // Собираем коробку и две ленты для подарка.
        { // Открываем блок Gift().
            var gift = Box("Подарок",position,size,wrapping,tree).transform; // Создаём элемент «Подарок» нужной формы и размера и сохраняем в gift.
            gift.localRotation = Quaternion.Euler(0,yaw,0); // Задаём поворот относительно родителя для gift.
            Box("Лента",Vector3.zero,new Vector3(.17f,1.015f,1.015f),ribbon,gift); // Создаём элемент «Лента» нужной формы и размера.
            Box("Лента",Vector3.zero,new Vector3(1.012f,1.019f,.18f),ribbon,gift); // Создаём элемент «Лента» нужной формы и размера.
        } // Завершаем блок Gift().

        public void Ridge(bool openDescent = false) // Расставляем фоновые вершины вокруг площадки.
        { // Открываем блок Ridge().
            var random = new System.Random(102); // Создаём генератор для воспроизводимой расстановки и сохраняем в random.
            for (int i = 0; i < 23; i++) // Повторяем шаги цикла по i, пока i < 23.
            { // Открываем блок цикла.
                float angle = i * Mathf.PI * 2 / 23; // Инициализируем angle (угол для поворота или обхода окружности).
                float r = 106 + random.Next(35); // Инициализируем r (радиус или прямоугольная область).
                var center = new Vector3(Mathf.Cos(angle) * r, -26, Mathf.Sin(angle) * r + 22); // Вычисляем начальное значение center из правой части.
                float width = 21 + random.Next(25); // Инициализируем width (ширина объекта или области).
                float height = 41 + random.Next(52); // Инициализируем height (значение высоты или размер по вертикали).
                if (openDescent && center.z > 0 && Mathf.Abs(center.x) <= width + 32f) continue; // Проверяем условие openDescent && center.z > 0 && Mathf.Abs(center.x) <= width + 32f, при совпадении пропускаем элемент.
                Peak(center, width, height, i * .91f, i % 2 == 0 ? Shade : Ice); // Строим треугольники отдельной горной вершины.
            } // Завершаем блок цикла.
        } // Завершаем блок Ridge().

        public void Peak(Vector3 center, float width, float height, float phase, Material stone) // Строим треугольники отдельной горной вершины.
        { // Открываем блок Peak().
            var vertices = new List<Vector3>(); // Инициализируем vertices (список вершин меша).
            var baseFaces = new List<int>(); // Вычисляем начальное значение baseFaces из правой части.
            var snowFaces = new List<int>(); // Вычисляем начальное значение snowFaces из правой части.
            Vector3 summit = center + new Vector3(width * .15f, height, width * -.18f); // Вычисляем начальное значение summit из правой части.
            for (int i = 0; i < 8; ++i) // Повторяем шаги цикла по i, пока i < 8.
            { // Открываем блок цикла.
                Vector3 a = Ring(i), b = Ring(i + 1); // Вычисляем начальное значение a из правой части.
                var topA = Vector3.Lerp(a, summit, .46f + .18f * Mathf.Sin(i * 4.2f + phase)); // Плавно смешиваем два значения и сохраняем в topA.
                var topB = Vector3.Lerp(b, summit, .46f + .18f * Mathf.Sin((i + 1) % 8 * 4.2f + phase)); // Плавно смешиваем два значения и сохраняем в topB.
                Face(a, topB, b, baseFaces); // Выполняем вызов Face.
                Face(a, topA, topB, baseFaces); // Выполняем вызов Face.
                Face(topA, summit, topB, snowFaces); // Выполняем вызов Face.
            } // Завершаем блок цикла.
            GroundMesh("Горный хребет", vertices, new[] { baseFaces, snowFaces }, new[] { stone, Snow }, false); // Собираем меш, назначаем материалы и коллайдер.

            Vector3 Ring(int i) // Вычисляем вершину основания горы по номеру сегмента.
            { // Открываем блок Ring().
                int step = i % 8; // Вычисляем начальное значение step из правой части.
                float a = step * Mathf.PI / 4f + phase; // Вычисляем начальное значение a из правой части.
                return center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (width * (step % 2 == 0 ? 1 : .72f)); // Возвращаем center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (width * (….
            } // Завершаем блок Ring().

            void Face(Vector3 a, Vector3 b, Vector3 c, List<int> faces) // Добавляем один треугольник с его вершинами.
            { // Открываем блок Face().
                for (int i = 0; i < 3; i++) faces.Add(vertices.Count + i); // Повторяем шаги цикла по i, пока i < 3.
                vertices.Add(a); // Добавляем элемент в коллекцию.
                vertices.Add(b); // Добавляем элемент в коллекцию.
                vertices.Add(c); // Добавляем элемент в коллекцию.
            } // Завершаем блок Face().
        } // Завершаем блок Peak().

        public GameObject GroundMesh(string name, List<Vector3> vertices, List<int>[] sections, // Собираем меш, назначаем материалы и коллайдер.
            Material[] materials, bool collision) // Продолжаем перечислять параметры метода.
        { // Открываем тело блока.
            var mesh = new Mesh { name = name, subMeshCount = sections.Length }; // Вычисляем начальное значение mesh из правой части.
            mesh.SetVertices(vertices); // Передаём вершины в меш.
            for (int i = 0; i < sections.Length; i++) mesh.SetTriangles(sections[i], i); // Повторяем шаги цикла по i, пока i < sections.Length.
            mesh.RecalculateNormals(); // Пересчитываем нормали для освещения поверхности.
            mesh.RecalculateBounds(); // Обновляем габариты построенного меша.
            var root = new GameObject(name); // Инициализируем root (контейнер созданного объекта).
            root.AddComponent<MeshFilter>().sharedMesh = mesh; // Сохраняем вычисленное значение в root.AddComponent<MeshFilter>().sharedMesh.
            root.AddComponent<MeshRenderer>().sharedMaterials = materials; // Задаём материалы секций рендера для root.AddComponent<MeshRenderer>().
            if (collision) root.AddComponent<MeshCollider>().sharedMesh = mesh; // Проверяем условие collision. При совпадении обновляем root.AddComponent<MeshCollider>().sharedMesh.
            return root; // Возвращаем root.
        } // Завершаем блок SetDesign.

        public GameObject Wreck(Vector3 origin) // Ставим модель Ан-2 и коллайдер фюзеляжа.
        { // Открываем блок Wreck().
            var root = ImportedModels.Place("Разбившийся Ан-2","Aircraft/an2_crashed",origin, // Размещаем готовую модель «Разбившийся Ан-2» и сохраняем в root.
                Quaternion.Euler(0,-19,0),new Vector3(14.3f,0,0),null, // Передаём очередное значение или аргумент: Quaternion.Euler(0,-19,0),new Vector3(14.3f,0,0),null.
                ImportedModels.Textured("Aircraft/An2_aeroflot_crashed",.20f)); // Загружаем и кэшируем материал с текстурой.
            var fuselage = root.AddComponent<CapsuleCollider>(); // Добавляем компонент CapsuleCollider и сохраняем в fuselage.
            fuselage.center = new Vector3(.18f,1.12f,-.15f); // Задаём центр локальной области для fuselage.
            fuselage.direction = 2; // Задаём ось цилиндрической части коллайдера для fuselage.
            fuselage.radius = .93f; // Задаём радиус коллайдера, агента или эмиттера для fuselage.
            fuselage.height = 7.2f; // Задаём высоту коллайдера или объекта для fuselage.
            return root; // Возвращаем root.
        } // Завершаем блок Wreck().

        public void Crate(Vector3 position, float yaw, bool tall = false) // Создаём грузовой ящик и его физическую форму.
        { // Открываем блок Crate().
            float height = tall ? 1.07f : .55f; // Инициализируем height (значение высоты или размер по вертикали).
            var root = ImportedModels.Place("Грузовой ящик","Survival/box-large",position, // Размещаем готовую модель «Грузовой ящик» и сохраняем в root.
                Quaternion.Euler(0,yaw,0),new Vector3(1.1f,height,.73f),null, // Передаём очередное значение или аргумент: Quaternion.Euler(0,yaw,0),new Vector3(1.1f,height,.73f),n….
                ImportedModels.Textured("Survival/Textures/colormap",.16f)); // Загружаем и кэшируем материал с текстурой.
            var box = root.AddComponent<BoxCollider>(); // Добавляем компонент BoxCollider и сохраняем в box.
            box.center = new Vector3(0,height*.48f,0); // Задаём центр локальной области для box.
            box.size = new Vector3(1.06f,height*.96f,.70f); // Задаём размер объекта или области для box.
        } // Завершаем блок Crate().

        public void Flag(Vector3 pos, float yaw, bool tall = false) // Собираем стойку с сигнальным флажком.
        { // Открываем блок Flag().
            var pole = new GameObject("Сигнальный флажок").transform; // Создаём объект «Сигнальный флажок» и сохраняем ссылку.
            pole.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); // Устанавливаем мировую позицию и поворот.
            float h = tall ? 2.45f : 1.05f; // Вычисляем начальное значение h из правой части.
            Box("Стойка", new Vector3(0,h/2,0), new Vector3(.045f,h,.045f), Deep,pole); // Создаём элемент «Стойка» нужной формы и размера.
            Box("Флажок", new Vector3(.19f,h-.13f,0), new Vector3(.38f,.24f,.045f), Orange,pole); // Создаём элемент «Флажок» нужной формы и размера.
        } // Завершаем блок Flag().

        public void Station(Vector3 pos) // Собираем корпус, окна, дверь и антенну метеостанции.
        { // Открываем блок Station().
            var root = new GameObject("Метеостанция").transform; // Создаём объект «Метеостанция» и сохраняем ссылку.
            root.position = pos; // Задаём позицию объекта в мировых координатах для root.
            Box("Фундамент", new Vector3(0,.22f,0),new Vector3(9,.45f,6),Deep,root); // Создаём элемент «Фундамент» нужной формы и размера.
            Box("Метеоблок",new Vector3(0,1.8f,0),new Vector3(8.3f,3,5.2f),White,root); // Создаём элемент «Метеоблок» нужной формы и размера.
            Box("Крыша",new Vector3(0,3.45f,0),new Vector3(9,.3f,5.8f),Deep,root); // Создаём элемент «Крыша» нужной формы и размера.
            Box("Панель двери",new Vector3(.2f,1.43f,-2.65f),new Vector3(1.1f,1.9f,.15f),Orange,root); // Создаём элемент «Панель двери» нужной формы и размера.
            Box("Габарит",new Vector3(.2f,2.6f,-2.73f),new Vector3(.6f,.15f,.08f),Yellow,root); // Создаём элемент «Габарит» нужной формы и размера.
            for (int i = -2; i <= 2; ++i) // Повторяем шаги цикла по i, пока i <= 2.
            { // Открываем блок цикла.
                if (i == 0) continue; // Проверяем условие i == 0, при совпадении пропускаем элемент.
                Box("Окно",new Vector3(i*1.37f,2,-2.64f),new Vector3(1.04f,.79f,.16f),Glass,root); // Создаём элемент «Окно» нужной формы и размера.
                Box("Свет",new Vector3(i*1.37f,2,-2.73f),new Vector3(.78f,.54f,.027f),Yellow,root); // Создаём элемент «Свет» нужной формы и размера.
            } // Завершаем блок цикла.
            Box("Антенна",new Vector3(2.8f,5.8f,.7f),new Vector3(.13f,4.4f,.13f),Deep,root); // Создаём элемент «Антенна» нужной формы и размера.
            Box("Траверс",new Vector3(2.8f,7,.7f),new Vector3(2.7f,.07f,.08f),Metal,root); // Создаём элемент «Траверс» нужной формы и размера.
            Box("Маяк",new Vector3(2.8f,8.1f,.7f),new Vector3(.2f,.22f,.2f),Orange,root); // Создаём элемент «Маяк» нужной формы и размера.
        } // Завершаем блок Station().
    } // Завершаем блок SetDesign.
} // Завершаем пространство имён.
