using System.Collections.Generic; // Подключаем типизированные коллекции C#.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public static class ImportedModels // Загрузка, масштабирование и материал импортированных моделей.
    { // Открываем блок ImportedModels.
        readonly struct Model // Шаблон модели вместе с её исходными границами.
        { // Открываем блок Model.
            public readonly GameObject Prefab; // Prefab — загруженный шаблон модели.
            public readonly Bounds Bounds; // Bounds — габариты модели.
            public Model(GameObject prefab, Bounds bounds) // Сохраняем шаблон модели и рассчитанные границы.
            { // Открываем блок Model().
                Prefab = prefab; // Обновляем Prefab (загруженный шаблон модели).
                Bounds = bounds; // Обновляем Bounds (габариты модели).
            } // Завершаем блок Model().
        } // Завершаем блок Model.

        static readonly Dictionary<string,Model> Cache = new(); // Инициализируем Cache (кэш шаблонов моделей и их размеров).
        static readonly Dictionary<string,Material> Materials = new(); // Инициализируем Materials (кэш готовых материалов).
        const string Root = "Models/"; // Инициализируем Root (корневая папка игровых моделей в Resources).

        static Model Load(string id) // Достаём модель из ресурсов и измеряем её при первом обращении.
        { // Открываем блок Load().
            if (Cache.TryGetValue(id,out Model model)) return model; // Проверяем условие Cache.TryGetValue(id,out Model model). Если проверка проходит, выходим.
            var prefab = Resources.Load<GameObject>(Root+id); // Загружаем ресурс типа GameObject и сохраняем в prefab.
            if (prefab == null) throw new System.InvalidOperationException("Нет модели "+id); // Проверяем, отсутствует ли prefab.
            var instance = Object.Instantiate(prefab); // Создаём экземпляр загруженного шаблона и сохраняем в instance.
            var renderers = instance.GetComponentsInChildren<Renderer>(); // Находим все видимые части импортированной модели для измерения габаритов.
            Bounds bounds = renderers[0].bounds; // Инициализируем bounds (габариты модели).
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds); // Повторяем шаги цикла по i, пока i < renderers.Length.
            instance.SetActive(false); // Меняем видимость и активность объекта.
            Object.Destroy(instance); // Удаляем временный объект.
            model = new Model(prefab,bounds); // Обновляем model (видимая модель объекта).
            Cache.Add(id,model); // Добавляем элемент в коллекцию.
            return model; // Возвращаем model.
        } // Завершаем блок Load().

        public static GameObject Place(string label,string id,Vector3 point,Quaternion facing,Vector3 size, // Создаём экземпляр модели заданного размера и положения.
            Transform parent = null,Material material = null) // Разрешаем передать родителя и материал для экземпляра модели.
        { // Открываем тело блока.
            var model = Load(id); // Достаём модель из ресурсов и измеряем её при первом обращении и сохраняем в model.
            var root = new GameObject(label); // Инициализируем root (контейнер созданного объекта).
            root.transform.SetParent(parent,false); // Меняем родителя объекта в иерархии Unity.
            root.transform.SetLocalPositionAndRotation(point,facing); // Устанавливаем позицию и поворот относительно родителя.
            Vector3 bounds = model.Bounds.size; // Инициализируем bounds (габариты модели).
            Vector3 scale = size.y > 0 && size.z > 0 // Инициализируем scale (коэффициент масштабирования).
                ? new Vector3(size.x/bounds.x,size.y/bounds.y,size.z/bounds.z) // Подставляем значение при выполнении условия: new Vector3(size.x/bounds.x,size.y/bounds.y,size.z/bounds.z).
                : Vector3.one*(size.x/Mathf.Max(bounds.x,bounds.y,bounds.z)); // Подставляем значение для альтернативной ветки: Vector3.one*(size.x/Mathf.Max(bounds.x,bounds.y,bounds.z)).
            var instance = Object.Instantiate(model.Prefab,root.transform,false); // Создаём экземпляр загруженного шаблона и сохраняем в instance.
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale,scale); // Задаём масштаб относительно родителя для instance.transform.
            Vector3 bottom = new(model.Bounds.center.x,model.Bounds.min.y,model.Bounds.center.z); // Инициализируем bottom (центр нижней границы модели).
            instance.transform.localPosition -= Vector3.Scale(bottom,scale); // Изменяем instance.transform.localPosition на величину справа.
            if (material != null) Paint(instance,material); // Проверяем, доступна ли ссылка на material. Создаём материал из заданного цвета.
            return root; // Возвращаем root.
        } // Завершаем блок ImportedModels.

        public static void SledPiece(Transform root,SledPartKind part) // Подбираем ресурс нужной части саней и ставим его в сцену.
        { // Открываем блок SledPiece().
            string asset = part switch // Выбираем файл модели по типу детали саней.
            { // Открываем тело блока.
                SledPartKind.Frame => "frame", // Возвращаем параметры для рамы.
                SledPartKind.LeftRunner => "left-runner", // Возвращаем параметры для левого полоза.
                SledPartKind.RightRunner => "right-runner", // Возвращаем параметры для правого полоза.
                _ => "strap" // Возвращаем значение по умолчанию.
            }; // Завершаем список значений или инициализацию.
            var prefab = Resources.Load<GameObject>(Root+"Sled/"+asset); // Загружаем ресурс типа GameObject и сохраняем в prefab.
            Paint(Object.Instantiate(prefab,root,false),Textured("Sled/sled_body_basecolor",.22f)); // Создаём материал из заданного цвета.
        } // Завершаем блок SledPiece().

        static void Paint(GameObject model,Material material) // Создаём материал или назначаем его мешам.
        { // Открываем блок Paint().
            foreach(var renderer in model.GetComponentsInChildren<Renderer>()) // Берём очередной элемент renderer из model.GetComponentsInChildren<Renderer>().
            { // Открываем блок перебора элементов.
                Material[] slots = renderer.sharedMaterials; // Читаем материалы всех секций текущей сетки.
                for (int i = 0; i < slots.Length; i++) slots[i] = material; // Повторяем шаги цикла по i, пока i < slots.Length.
                renderer.sharedMaterials = slots; // Задаём материалы секций рендера для renderer.
            } // Завершаем блок перебора элементов.
        } // Завершаем блок Paint().

        public static Material Textured(string id,float gloss) // Загружаем и кэшируем материал с текстурой.
        { // Открываем блок Textured().
            if (Materials.TryGetValue(id,out Material material)) return material; // Проверяем условие Materials.TryGetValue(id,out Material material). Если проверка проходит, выходим.
            material = new Material(Shader.Find("Standard")) // Обновляем material (материал текущего объекта).
            { // Открываем блок инициализатор объекта.
                mainTexture = Resources.Load<Texture2D>(Root+id), // Загружаем ресурс типа Texture2D и сохраняем результат в mainTexture.
                name = id // Сохраняем вычисленное значение в name.
            }; // Завершаем список значений или инициализацию.
            material.SetFloat("_Glossiness",gloss); // Меняем числовое свойство материала.
            Materials.Add(id,material); // Добавляем элемент в коллекцию.
            return material; // Возвращаем material.
        } // Завершаем блок Textured().
    } // Завершаем блок ImportedModels.
} // Завершаем пространство имён.
