using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.
using UnityEngine.AI; // Подключаем агенты и навигационная сетка.
using UnityEngine.InputSystem; // Подключаем чтение клавиатуры и мыши через Input System.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public sealed class SurveyDrone : MonoBehaviour // Патрульный NPC с возможностью ручного полёта.
    { // Открываем блок SurveyDrone.
        public bool Piloted => flightView != null; // Инициализируем Piloted (признак ручного режима дрона).
        public float Altitude => visual.position.y-GroundAt(visual.position); // Инициализируем Altitude (высота дрона над расположенной под ним землёй).

        NavMeshAgent agent; // agent — агент навигационной сетки.
        Transform visual; // visual — видимая часть дрона.
        Transform[] rotors; // rotors — трансформы пропеллеров.
        Vector3[] waypoints; // waypoints — точки маршрута патруля.
        int current; // current — индекс текущей точки маршрута.
        Camera flightView; // flightView — камера, переданная дрону.
        Collider courseGround; // courseGround — коллайдер поверхности трассы.
        Transform savedParent; // savedParent — исходный родитель камеры игрока.
        Vector3 savedPosition; // savedPosition — исходная локальная позиция камеры.
        Quaternion savedRotation; // savedRotation — исходный локальный поворот камеры.
        float pitch; // pitch — наклон обзора или высота звука.

        public void Begin(SetDesign art, Vector3[] route) // Создаём модель дрона, пропеллеры и навигационного агента.
        { // Открываем блок Begin().
            waypoints = route; // Обновляем waypoints (точки маршрута патруля).
            agent = gameObject.AddComponent<NavMeshAgent>(); // Добавляем компонент NavMeshAgent и сохраняем результат в agent.
            agent.speed = 2.2f; // Задаём скорость навигационного агента для agent.
            agent.radius = .42f; // Задаём радиус коллайдера, агента или эмиттера для agent.
            agent.height = 1.7f; // Задаём высоту коллайдера или объекта для agent.
            agent.stoppingDistance = .37f; // Задаём дистанцию остановки у точки патруля для agent.
            visual = new GameObject("Разведывательный дрон").transform; // Создаём игровой объект «Разведывательный дрон».
            visual.SetParent(transform,false); // Меняем родителя объекта в иерархии Unity.
            art.Box("Корпус",Vector3.zero,new Vector3(.62f,.22f,.48f),art.Deep,visual); // Создаём элемент «Корпус» нужной формы и размера.
            art.Box("Бортовой огонь",new Vector3(0,0,.25f),new Vector3(.19f,.11f,.04f),art.Yellow,visual); // Создаём элемент «Бортовой огонь» нужной формы и размера.
            rotors = new Transform[4]; // Обновляем rotors (трансформы пропеллеров).
            for (int i = 0; i < rotors.Length; i++) // Повторяем шаги цикла по i, пока i < rotors.Length.
            { // Открываем блок цикла.
                float x = i % 2 == 0 ? -.48f : .48f; // Инициализируем x (поперечная или экранная координата).
                float z = i < 2 ? -.36f : .36f; // Инициализируем z (продольная координата).
                art.Stretch("Стрела",Vector3.zero,new Vector3(x,.09f,z),.085f,art.Orange,visual); // Создаём элемент «Стрела» нужной формы и размера.
                rotors[i] = art.Box("Пропеллер",new Vector3(x,.105f,z),new Vector3(.45f,.026f,.06f),art.Deep,visual).transform; // Создаём элемент «Пропеллер» нужной формы и размера и сохраняем результат в rotors[i].
            } // Завершаем блок цикла.
            if (agent.isOnNavMesh) agent.SetDestination(waypoints[0]); // Проверяем условие agent.isOnNavMesh. Задаём NavMeshAgent следующую точку маршрута.
        } // Завершаем блок Begin().

        public void TakeControl(Camera view,Collider ground) // Останавливаем патруль и переносим камеру на дрон.
        { // Открываем блок TakeControl().
            courseGround = ground; // Обновляем courseGround (коллайдер поверхности трассы).
            if (agent.isOnNavMesh) agent.isStopped = true; // Проверяем условие agent.isOnNavMesh. При совпадении обновляем agent.isStopped.
            flightView = view; // Обновляем flightView (камера, переданная дрону).
            Transform cameraRoot = view.transform; // Находим камеру, которую будем переносить с пилота на дрон.
            savedParent = cameraRoot.parent; // Обновляем savedParent (исходный родитель камеры игрока).
            savedPosition = cameraRoot.localPosition; // Обновляем savedPosition (исходная локальная позиция камеры).
            savedRotation = cameraRoot.localRotation; // Обновляем savedRotation (исходный локальный поворот камеры).
            visual.rotation = Quaternion.Euler(0,transform.eulerAngles.y,0); // Задаём поворот объекта для visual.
            Vector3 position = visual.position; // Инициализируем position (позиция в текущем расчёте).
            position.y = Mathf.Max(2.1f,position.y); // Обновляем position.y (вертикальная или экранная координата).
            visual.position = position; // Задаём позицию объекта в мировых координатах для visual.
            pitch = 16; // Обновляем pitch (наклон обзора или высота звука).
            cameraRoot.SetParent(visual,false); // Меняем родителя объекта в иерархии Unity.
            cameraRoot.localPosition = new Vector3(0,.19f,.32f); // Задаём позицию относительно родителя для cameraRoot.
            cameraRoot.localRotation = Quaternion.Euler(pitch,0,0); // Задаём поворот относительно родителя для cameraRoot.
        } // Завершаем блок TakeControl().

        public void Fly() // Двигаем дрон, ограничиваем высоту и проверяем препятствия.
        { // Открываем блок Fly().
            var keys = Keyboard.current; // Получаем активную клавиатуру из Input System и сохраняем в keys.
            if (keys == null) return; // Проверяем, отсутствует ли keys. Если проверка проходит, выходим.
            Vector2 look = (Mouse.current?.delta.ReadValue() ?? Vector2.zero)*(.105f*Expedition.Sensitivity); // Читаем смещение мыши с учётом чувствительности и сохраняем в look.
            visual.Rotate(0,look.x,0,Space.World); // Поворачиваем объект на заданный угол.
            pitch = Mathf.Clamp(pitch+look.y*(Expedition.InvertLook ? 1 : -1),-35,72); // Ограничиваем значение допустимым диапазоном и сохраняем результат в pitch.
            flightView.transform.localRotation = Quaternion.Euler(pitch,0,0); // Задаём поворот относительно родителя для flightView.transform.

            Vector2 move = Controls.Move; // Инициализируем move (направление движения).
            float lift = (keys.spaceKey.isPressed ? 1 : 0)-(keys.cKey.isPressed ? 1 : 0); // Инициализируем lift (приподнятие поверхности или команда набора высоты).
            float airspeed = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed ? 25f : 9f; // Инициализируем airspeed (скорость горизонтального полёта с учётом Shift).
            Vector3 position = visual.position; // Инициализируем position (позиция в текущем расчёте).
            Vector3 target = position+(visual.right*move.x+visual.forward*move.y)*(airspeed*Time.deltaTime); // Инициализируем target (целевая точка или скорость).
            target.x = Mathf.Clamp(target.x,-24,24); // Ограничиваем полёт по ширине исследуемой долины.
            target.z = Mathf.Clamp(target.z,-26,DescentRun.ScoutEntrance+DescentRun.FinishDistance+20); // Ограничиваем значение допустимым диапазоном и сохраняем результат в target.z.
            float clearance = Mathf.Clamp(Altitude+lift*5f*Time.deltaTime,1.65f,18f); // Ограничиваем значение допустимым диапазоном и сохраняем в clearance.
            target.y = GroundAt(target)+clearance; // Пересчитываем мировую высоту по рельефу в новой точке, сохраняя зазор.
            Vector3 displacement = target-position; // Получаем направление и длину запланированного шага полёта.
            float distance = displacement.magnitude; // Инициализируем distance (расстояние, рассчитанное в этом блоке).
            if (distance > .001f && Physics.SphereCast(position,.48f,displacement/distance,out RaycastHit hit,distance, // Начинаем проверку составного условия: distance > .001f && Physics.SphereCast(position,.48f,displace….
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) // Продолжаем вычисление, начатое в строке выше.
                target = position+displacement/distance*Mathf.Max(0,hit.distance-.035f); // Обновляем target (целевая точка или скорость).
            visual.position = target; // Задаём позицию объекта в мировых координатах для visual.
        } // Завершаем блок Fly().

        float GroundAt(Vector3 position) // Считываем высоту поверхности под дроном.
        { // Открываем блок GroundAt().
            float distance = position.z-DescentRun.ScoutEntrance; // Инициализируем distance (расстояние, рассчитанное в этом блоке).
            if (distance < 0 || courseGround == null) return 0; // Проверяем условие distance < 0 || courseGround == null. Если проверка проходит, выходим.
            var ray = new Ray(new Vector3(position.x,30f,position.z),Vector3.down); // Инициализируем ray (луч для проверки поверхности).
            return courseGround.Raycast(ray,out RaycastHit hit,150f) ? hit.point.y // Выпускаем луч и проверяем попадание в коллайдер и возвращаем результат.
                : DescentRun.Height(distance)-DescentRun.Height(0); // Подставляем значение для альтернативной ветки: DescentRun.Height(distance)-DescentRun.Height(0).
        } // Завершаем блок GroundAt().

        public void ReturnToPatrol() // Возвращаем камеру игроку и запускаем патруль снова.
        { // Открываем блок ReturnToPatrol().
            Transform cameraRoot = flightView.transform; // Находим камеру, которую нужно вернуть пилоту.
            cameraRoot.SetParent(savedParent,false); // Возвращаем камеру из дрона в исходную иерархию игрока.
            cameraRoot.localPosition = savedPosition; // Задаём позицию относительно родителя для cameraRoot.
            cameraRoot.localRotation = savedRotation; // Задаём поворот относительно родителя для cameraRoot.
            flightView = null; // Очищаем ссылку flightView.
            if (!agent.isOnNavMesh) return; // Сначала убеждаемся, что агент привязан к NavMesh. Если проверка проходит, выходим.
            Vector3 landing = new Vector3(visual.position.x,transform.position.y,visual.position.z); // Инициализируем landing (точка возврата к наземному маршруту).
            if (NavMesh.SamplePosition(landing,out NavMeshHit hit,2.5f,agent.areaMask)) agent.Warp(hit.position); // Проверяем условие NavMesh.SamplePosition(landing,out NavMeshHit hit,2.5f,agent.area…. Переставляем агента в найденную точку NavMesh.
            agent.isStopped = false; // Задаём флаг временной остановки агента для agent.
            agent.SetDestination(waypoints[current]); // Отправляем агента к текущей точке патруля.
        } // Завершаем блок ReturnToPatrol().

        void Update() // Обрабатываем обновление компонента в текущем кадре.
        { // Открываем блок Update().
            if (visual == null) return; // Проверяем, отсутствует ли visual. Если проверка проходит, выходим.
            foreach (var rotor in rotors) rotor.Rotate(0,1000*Time.deltaTime,0); // Берём очередной элемент rotor из rotors) rotor.Rotate(0,1000*Time.deltaTime,0.
            if (Piloted) return; // Выполняем ветку при активном условии: признак ручного режима дрона. Если проверка проходит, выходим.
            visual.localPosition = new Vector3(0,1.24f+Mathf.Sin(Time.time*3)*.12f,0); // Задаём позицию относительно родителя для visual.
            visual.localRotation = Quaternion.Euler(Mathf.Sin(Time.time*2)*7,0,Mathf.Cos(Time.time*2)*8); // Задаём поворот относительно родителя для visual.
            if (!agent.isOnNavMesh || agent.pathPending || agent.remainingDistance > .55f) return; // Проверяем условие !agent.isOnNavMesh || agent.pathPending || agent.remainingDistanc…. Если проверка проходит, выходим.
            current = (current+1)%waypoints.Length; // Переходим к следующей точке с возвратом к первой после последней.
            agent.SetDestination(waypoints[current]); // Отправляем агента к текущей точке патруля.
        } // Завершаем блок Update().
    } // Завершаем блок SurveyDrone.
} // Завершаем пространство имён.
