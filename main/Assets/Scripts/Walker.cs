using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.
using UnityEngine.InputSystem; // Подключаем чтение клавиатуры и мыши через Input System.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class Walker : MonoBehaviour // Контроллер ходьбы и взгляда от первого лица.
    { // Открываем блок Walker.
        public Camera View { get; private set; } // View — игровая камера.
        public float Stamina { get; private set; } = 1; // Stamina — текущая выносливость пилота.
        CharacterController controller; // controller — компонент управления перемещением.
        float vertical; // vertical — вертикальная скорость персонажа.
        float pitch; // pitch — наклон обзора или высота звука.
        float gait; // gait — фаза покачивания от шагов.
        bool tired; // tired — флаг истощения после бега.

        public void Setup(Camera view, Vector3 spawn, float yaw) // Настраиваем капсулу игрока, стартовую позицию и камеру.
        { // Открываем блок Setup().
            transform.SetPositionAndRotation(spawn,Quaternion.Euler(0,yaw,0)); // Устанавливаем мировую позицию и поворот.
            gameObject.layer = 2; // Игнорируем капсулу собственным лучом прицеливания.
            controller = gameObject.AddComponent<CharacterController>(); // Добавляем компонент CharacterController и сохраняем результат в controller.
            controller.center = new Vector3(0,.91f,0); // Задаём центр локальной области для controller.
            controller.height = 1.82f; // Задаём высоту капсулы персонажа в метрах.
            controller.radius = .34f; // Задаём радиус капсулы персонажа в метрах.
            controller.stepOffset = .33f; // Задаём максимальную высоту преодолеваемой ступени для controller.
            View = view; // Сохраняем камеру, которой управляет контроллер игрока.
            view.transform.SetParent(transform,false); // Меняем родителя объекта в иерархии Unity.
            view.transform.localPosition = new Vector3(0,1.66f,0); // Задаём позицию относительно родителя для view.transform.
        } // Завершаем блок Setup().

        public void Walk() // Обрабатываем обзор, ходьбу, бег и прыжок.
        { // Открываем блок Walk().
            var keyboard = Keyboard.current; // Получаем активную клавиатуру из Input System и сохраняем в keyboard.
            if (keyboard == null) return; // Проверяем, отсутствует ли keyboard. Если проверка проходит, выходим.
            Vector2 look = (Mouse.current?.delta.ReadValue() ?? Vector2.zero) * (.105f * Expedition.Sensitivity); // Читаем смещение мыши с учётом чувствительности и сохраняем в look.
            transform.Rotate(Vector3.up,look.x); // Поворачиваем тело персонажа вокруг вертикали по горизонтальному смещению мыши.
            pitch = Mathf.Clamp(pitch + look.y*(Expedition.InvertLook ? 1 : -1),-79,77); // Ограничиваем значение допустимым диапазоном и сохраняем результат в pitch.
            Vector2 axis = Controls.Move; // Инициализируем axis (нормализованное направление ввода).
            bool grounded = controller.isGrounded; // Инициализируем grounded (признак контакта персонажа с землёй).
            if (Stamina >= .25f) tired = false; // Разрешаем бег после восстановления выносливости хотя бы до четверти.
            bool running = !tired && keyboard.leftShiftKey.isPressed && axis.y > .1f; // Инициализируем running (признак запущенного процесса или бега).
            Stamina = Mathf.Clamp01(Stamina + (running ? -.31f : .21f)*Time.deltaTime); // Тратим выносливость при беге и восстанавливаем в остальных случаях.
            if (Stamina <= 0) tired = true; // Блокируем бег после полного истощения.
            if (grounded && vertical < 0) vertical = -2; // Слегка прижимаем капсулу к земле для устойчивого контакта.
            if (grounded && keyboard.spaceKey.wasPressedThisFrame) vertical = 4.4f; // Начинаем прыжок с земли, задавая скорость вверх.
            vertical -= 13f*Time.deltaTime; // Применяем ускорение свободного падения за текущий кадр.
            Vector3 horizontal = (transform.right*axis.x + transform.forward*axis.y)*(running ? 7f : 4.5f); // Инициализируем horizontal (смещение в плоскости земли).
            controller.Move((horizontal + Vector3.up*vertical)*Time.deltaTime); // Передаём контроллеру общее смещение с учётом прыжка и гравитации.
            float bob = 0; // В покое оставляем камеру на базовой высоте.
            if (grounded && axis.sqrMagnitude > .02f) // Проверяем условие grounded && axis.sqrMagnitude > .02f.
            { // Открываем блок условия.
                gait += Time.deltaTime*(running ? 14 : 9); // Изменяем gait на величину справа.
                bob = Mathf.Sin(gait)*.033f; // Обновляем bob (текущая величина покачивания камеры).
            } // Завершаем блок условия.
            View.transform.localPosition = new Vector3(0,1.66f,bob*.2f)+Vector3.up*bob; // Задаём позицию относительно родителя для View.transform.
            View.transform.localRotation = Quaternion.Euler(pitch,0,bob*-12); // Задаём поворот относительно родителя для View.transform.
            if (transform.position.y < -3) // Проверяем условие transform.position.y < -3.
            { // Открываем блок условия.
                controller.enabled = false; // Задаём флаг активности компонента для controller.
                transform.position = new Vector3(0,.2f,-12); // Задаём позицию объекта в мировых координатах для transform.
                controller.enabled = true; // Задаём флаг активности компонента для controller.
            } // Завершаем блок условия.
        } // Завершаем блок Walk().
    } // Завершаем блок Walker.

    public static class Controls // Общий перевод клавиш в направление движения.
    { // Открываем блок Controls.
        public static Vector2 Move // Объявляем Move для использования в этом блоке.
        { // Открываем тело блока.
            get // Открываем чтение свойства.
            { // Открываем блок аксессора get.
                var key = Keyboard.current; // Получаем активную клавиатуру из Input System и сохраняем в key.
                if (key == null) return Vector2.zero; // Проверяем, отсутствует ли key. Если проверка проходит, выходим.
                float x = Test(key.dKey.isPressed || key.rightArrowKey.isPressed) // Инициализируем x (поперечная или экранная координата).
                    - Test(key.aKey.isPressed || key.leftArrowKey.isPressed); // Вычитаем нажатие противоположного направления из этой оси.
                float y = Test(key.wKey.isPressed || key.upArrowKey.isPressed) // Инициализируем y (вертикальная или экранная координата).
                    - Test(key.sKey.isPressed || key.downArrowKey.isPressed); // Вычитаем нажатие противоположного направления из этой оси.
                return Vector2.ClampMagnitude(new Vector2(x,y),1); // Ограничиваем длину вектора и возвращаем результат.
            } // Завершаем блок аксессора get.
        } // Завершаем блок Controls.

        static int Test(bool pressed) => pressed ? 1 : 0; // Переводим состояние клавиши в единицу или ноль.
    } // Завершаем блок Controls.
} // Завершаем пространство имён.
