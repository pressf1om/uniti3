using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class SledPart : Salvage // Конкретная деталь саней с физическим телом и коллайдером.
    { // Открываем блок SledPart.
        public SledPartKind Kind { get; private set; } // Kind — тип детали.
        public Vector3 Origin { get; private set; } // Origin — сохранённая позиция появления детали.
        public override string Label => Expedition.PartName(Kind); // Выполняем вызов public override string Label => Expedition.PartName.
        Rigidbody body; // body — физическое тело объекта.
        Collider hitbox; // hitbox — коллайдер переносимой детали.

        public void Configure(SledPartKind kind, Vector3 position) // Запоминаем тип и точку появления, добавляем физические компоненты.
        { // Открываем блок Configure().
            Kind = kind; // Обновляем Kind (тип детали).
            Origin = position; // Обновляем Origin (сохранённая позиция появления детали).
            body = gameObject.AddComponent<Rigidbody>(); // Добавляем компонент Rigidbody и сохраняем результат в body.
            body.mass = kind == SledPartKind.Frame ? 3 : 1; // Задаём массу физического тела для body.
            body.isKinematic = true; // Задаём режим управления физическим телом для body.
            hitbox = gameObject.AddComponent<BoxCollider>(); // Добавляем компонент BoxCollider и сохраняем результат в hitbox.
            var box = (BoxCollider)hitbox; // Получаем прямоугольный коллайдер для выбора размеров по типу детали.
            box.size = kind switch // Задаём размер объекта или области для box.
            { // Открываем тело блока.
                SledPartKind.Frame => new Vector3(1.4f,.43f,1.9f), // Возвращаем параметры для рамы.
                SledPartKind.Strap => new Vector3(1.2f,.29f,.43f), // Возвращаем параметры для стропы.
                _ => new Vector3(.4f,.37f,2.35f) // Возвращаем значение по умолчанию.
            }; // Завершаем список значений или инициализацию.
        } // Завершаем блок Configure().

        public override bool Fit(CrashSite site) => site.Install(this); // Передаём установку этой детали сцене плато.

        public void Hold(Transform hand, bool faceForward = false) // Закрепляем выбранную деталь в руках.
        { // Открываем блок Hold().
            body.isKinematic = true; // Задаём режим управления физическим телом для body.
            hitbox.enabled = false; // Отключаем коллайдер предмета, чтобы он не мешал во время переноски.
            transform.SetParent(hand,false); // Меняем родителя объекта в иерархии Unity.
            transform.localPosition = faceForward ? Vector3.zero : new Vector3(.41f,-.43f,1.08f); // Задаём позицию относительно родителя для transform.
            transform.localRotation = Quaternion.Euler(15,Kind == SledPartKind.Frame ? 65 : 10,14); // Задаём поворот относительно родителя для transform.
        } // Завершаем блок Hold().

        public void Release(Vector3 position, Vector3 impulse) // Отсоединяем предмет и возвращаем ему обычную физику.
        { // Открываем блок Release().
            transform.SetParent(null); // Меняем родителя объекта в иерархии Unity.
            transform.position = position; // Задаём позицию объекта в мировых координатах для transform.
            hitbox.enabled = true; // Задаём флаг активности компонента для hitbox.
            body.isKinematic = false; // Передаём движение отпущенной детали физическому движку.
            body.linearVelocity = impulse; // Задаём отпущенной детали начальную скорость броска.
        } // Завершаем блок Release().

        public void ResetToOrigin() // Возвращаем деталь к исходной точке.
        { // Открываем блок ResetToOrigin().
            transform.SetParent(null); // Меняем родителя объекта в иерархии Unity.
            transform.SetPositionAndRotation(Origin,Quaternion.Euler(0,35 + 47*(int)Kind,0)); // Устанавливаем мировую позицию и поворот.
            body.isKinematic = true; // Задаём режим управления физическим телом для body.
            hitbox.enabled = true; // Задаём флаг активности компонента для hitbox.
        } // Завершаем блок ResetToOrigin().
    } // Завершаем блок SledPart.
} // Завершаем пространство имён.
