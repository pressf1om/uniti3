using System; // Подключаем базовые типы и исключения .NET.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public static class ExpeditionVisuals // Общие визуальные и звуковые фабрики.
    { // Открываем блок ExpeditionVisuals.
        public static GameObject Sled(SetDesign art, Vector3 position, Transform parent = null) // Собираем внешний вид саней из четырёх моделей.
        { // Открываем блок Sled().
            var sled = new GameObject("Сани"); // Создаём объект «Сани» и сохраняем ссылку.
            sled.transform.SetParent(parent, false); // Меняем родителя объекта в иерархии Unity.
            sled.transform.localPosition = position; // Задаём позицию относительно родителя для sled.transform.
            for (int i = 0; i < 4; i++) Part(art, (SledPartKind)i, sled.transform, Mount((SledPartKind)i)); // Повторяем шаги цикла по i, пока i < 4.
            return sled; // Возвращаем sled.
        } // Завершаем блок Sled().

        public static Vector3 Mount(SledPartKind kind) => kind switch // Возвращаем точку крепления детали относительно центра саней.
        { // Открываем блок Mount().
            SledPartKind.LeftRunner => new Vector3(-.475f,0,0), // Возвращаем параметры для левого полоза.
            SledPartKind.RightRunner => new Vector3(.475f,0,0), // Возвращаем параметры для правого полоза.
            SledPartKind.Strap => new Vector3(0,.485f,-.15f), // Возвращаем параметры для стропы.
            _ => new Vector3(0,.42f,0) // Возвращаем значение по умолчанию.
        }; // Завершаем список значений или инициализацию.

        public static GameObject Part(SetDesign art, SledPartKind kind, Transform parent, Vector3 local) // Создаём один экземпляр модели детали.
        { // Открываем блок Part().
            var root = new GameObject(Expedition.PartName(kind)); // Инициализируем root (контейнер созданного объекта).
            root.transform.SetParent(parent, false); // Меняем родителя объекта в иерархии Unity.
            root.transform.localPosition = local; // Задаём позицию относительно родителя для root.transform.
            ImportedModels.SledPiece(root.transform,kind); // Выполняем вызов ImportedModels.SledPiece.
            return root; // Возвращаем root.
        } // Завершаем блок Part().

        public static ParticleSystem Snow(SetDesign art, Transform target, bool trail) // Настраиваем снегопад либо след из-под полозьев.
        { // Открываем блок Snow().
            var obj = new GameObject(trail ? "Снег из-под полозьев" : "Ветер и снег"); // Создаём объект «Снег из-под полозьев» и сохраняем ссылку.
            obj.transform.SetParent(target, false); // Меняем родителя объекта в иерархии Unity.
            obj.transform.localPosition = trail ? new Vector3(0,.15f,-.8f) : new Vector3(0,5,9); // Задаём позицию относительно родителя для obj.transform.
            obj.transform.localRotation = Quaternion.Euler(trail ? -35 : 68,trail ? 180 : -30,0); // Задаём поворот относительно родителя для obj.transform.
            var particles = obj.AddComponent<ParticleSystem>(); // Добавляем компонент ParticleSystem и сохраняем в particles.
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear); // Останавливаем систему перед изменением параметров.
            var config = particles.main; // Инициализируем config (модуль основных параметров системы частиц).
            config.loop = true; // Задаём зацикливание для config.
            config.startLifetime = trail ? .49f : 3.9f; // Задаём время жизни частицы для config.
            config.startSpeed = trail ? 4f : 2.4f; // Задаём начальную скорость частицы для config.
            config.startSize = trail ? new ParticleSystem.MinMaxCurve(.06f,.21f) : new ParticleSystem.MinMaxCurve(.021f,.055f); // Задаём начальный размер частицы для config.
            config.startColor = new Color(.91f,.98f,1,.82f); // Задаём начальный цвет частицы для config.
            config.maxParticles = trail ? 170 : 250; // Задаём максимальное число живых частиц для config.
            config.simulationSpace = ParticleSystemSimulationSpace.World; // Оставляем выпущенные частицы в мире при движении камеры или саней.
            var emission = particles.emission; // Инициализируем emission (модуль выпуска частиц).
            emission.rateOverTime = trail ? 0 : 47; // Задаём частоту появления частиц в секунду для emission.
            var shape = particles.shape; // Инициализируем shape (модуль формы выпуска частиц).
            shape.shapeType = trail ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Box; // Задаём форму области выпуска частиц для shape.
            shape.angle = 31; // Обновляем shape.angle (угол для поворота или обхода окружности).
            shape.radius = .38f; // Задаём радиус коллайдера, агента или эмиттера для shape.
            shape.scale = trail ? Vector3.one : new Vector3(21,17,1); // Обновляем shape.scale (коэффициент масштабирования).
            var renderer = obj.GetComponent<ParticleSystemRenderer>(); // Получаем компонент ParticleSystemRenderer и сохраняем в renderer.
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("Shaders/Snow")); // Задаём общий материал рендера для renderer.
            particles.Play(); // Запускаем воспроизведение или выпуск частиц.
            return particles; // Возвращаем particles.
        } // Завершаем блок Snow().

        public static AudioSource Wind(GameObject owner) // Создаём зацикленный источник ветра.
        { // Открываем блок Wind().
            var source = owner.AddComponent<AudioSource>(); // Добавляем компонент AudioSource и сохраняем в source.
            source.loop = true; // Задаём зацикливание для source.
            source.clip = Resources.Load<AudioClip>("Audio/Wind"); // Загружаем ресурс типа AudioClip и сохраняем результат в source.clip.
            source.volume = .35f; // Задаём громкость источника для source.
            source.Play(); // Запускаем воспроизведение или выпуск частиц.
            return source; // Возвращаем source.
        } // Завершаем блок Wind().

        public static void Chime(AudioSource source, bool success = false) // Синтезируем короткий сигнал и воспроизводим его.
        { // Открываем блок Chime().
            const int rate = 22050; // Задаём частоту дискретизации синтезируемого сигнала в герцах.
            int length = success ? 17500 : 7800; // Инициализируем length (длина выборки или отрезка).
            var clip = AudioClip.Create(success ? "Сигнал станции" : "Защёлка",length,1,rate,false); // Инициализируем clip (звуковой или анимационный клип).
            var samples = new float[length]; // Инициализируем samples (массив отсчётов синтезируемого звука).
            for(int i=0;i<length;i++) // Повторяем шаги цикла по i, пока i<length.
            { // Открываем тело блока.
                float t = (float)i/rate; // Инициализируем t (положение по времени или доля отрезка).
                float hz = success ? (t < .19f ? 440 : t < .38f ? 554 : 659) : 520; // Инициализируем hz (частота текущего тона в герцах).
                samples[i] = Mathf.Sin(2*Mathf.PI*hz*t)*Mathf.Exp(-4*t)*.28f*Mathf.Clamp01(i/100f); // Ограничиваем значение интервалом от нуля до единицы и сохраняем результат в samples[i].
            } // Завершаем блок Chime().
            clip.SetData(samples,0); // Записываем рассчитанные отсчёты в звуковой клип.
            source.PlayOneShot(clip,Expedition.Volume); // Воспроизводим короткий сигнал поверх фона.
        } // Завершаем блок Chime().
    } // Завершаем блок ExpeditionVisuals.
} // Завершаем пространство имён.
