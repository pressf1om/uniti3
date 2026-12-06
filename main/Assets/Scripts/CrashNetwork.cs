using System; // Подключаем базовые типы и исключения .NET.
using kcp2k; // Подключаем транспорт KCP для обмена пакетами по UDP.
using Mirror; // Подключаем сетевые сообщения, сервер и клиент Mirror.
using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public struct SalvagePacket : NetworkMessage // Запрос гостя на подбор или установку детали.
    { // Открываем блок SalvagePacket.
        public byte Part; // Part — идентификатор детали в пакете.
        public bool Install; // Install — флаг установки вместо подбора.
    } // Завершаем блок SalvagePacket.

    public struct CampPacket : NetworkMessage // Подтверждение операции и снимок общего состояния.
    { // Открываем блок CampPacket.
        public byte Installed; // Installed — битовая маска установленных деталей.
        public byte Reserved; // Reserved — маска занятых деталей в пакете.
        public sbyte ReplyPart; // ReplyPart — номер детали, на которую отвечает ведущий.
        public bool Accepted; // Accepted — признак, что ведущий принял запрос.
    } // Завершаем блок CampPacket.

    public struct PartnerPacket : NetworkMessage // Координаты, поворот и деталь другого игрока.
    { // Открываем блок PartnerPacket.
        public Vector3 Position; // Position — позиция напарника.
        public float Yaw; // Yaw — поворот напарника вокруг вертикали.
        public sbyte Carrying; // Carrying — номер переносимой детали или минус один.
    } // Завершаем блок PartnerPacket.

    public sealed class CrashNetwork : MonoBehaviour // Ведение сессии Mirror и обмен состоянием сборки.
    { // Открываем блок CrashNetwork.
        public const ushort Port = 7777; // Инициализируем Port (порт прямого соединения по UDP).
        public Action<CampPacket> OnCamp; // OnCamp — обработчик принятых данных сборки.
        public Action<PartnerPacket> OnPartner; // OnPartner — обработчик позы напарника.
        public Action OnPartnerLeft; // OnPartnerLeft — обработчик отключения напарника.
        public string Status { get; private set; } // Status — строка состояния для интерфейса.
        public bool Ready => host || NetworkClient.isConnected; // Инициализируем Ready (признак готовности сети к запросам).

        readonly int[] owners = { -1,-1,-1,-1 }; // Инициализируем owners (идентификаторы владельцев каждой детали).
        KcpTransport transport; // transport — транспорт Mirror поверх KCP.
        NetworkConnectionToClient guest; // guest — соединение единственного гостя.
        bool host; // host — признак ведущего.
        bool running; // running — признак запущенного процесса или бега.
        int installed; // Объявляем installed для использования в этом блоке.
        float nextPose; // nextPose — момент следующей отправки позы.

        public void Open(bool asHost, string address) // Запускаем ведущего или подключаем гостя по KCP.
        { // Открываем блок Open().
            host = asHost; // Обновляем host (признак ведущего).
            transport = gameObject.AddComponent<KcpTransport>(); // Добавляем компонент KcpTransport и сохраняем результат в transport.
            transport.Port = Port; // Обновляем transport.Port (порт прямого соединения по UDP).
            Transport.active = transport; // Сохраняем вычисленное значение в Transport.active.
            try // Запускаем операцию с обработкой ошибок.
            { // Открываем блок обработки операции.
                if (host) // Выбираем ветку, которую исполняет ведущий.
                { // Открываем блок условия.
                    NetworkServer.Listen(1); // Открываем сервер для входящих подключений.
                    NetworkServer.RegisterHandler<SalvagePacket>(ReceiveSalvage,false); // Регистрируем обработчик сообщения SalvagePacket.
                    NetworkServer.RegisterHandler<PartnerPacket>(ReceivePartner,false); // Регистрируем обработчик сообщения PartnerPacket.
                    NetworkServer.OnConnectedEvent += Join; // Подписываем обработчик Join.
                    NetworkServer.OnDisconnectedEvent += Leave; // Подписываем обработчик Leave.
                    Status = "Сессия открыта · UDP 7777"; // Обновляем Status (строка состояния для интерфейса).
                } // Завершаем блок условия.
                else // Выполняем запасной вариант при ложном условии.
                { // Открываем блок альтернативной ветки.
                    Status = "Подключение к " + address; // Обновляем Status (строка состояния для интерфейса).
                    NetworkClient.OnConnectedEvent += Connected; // Подписываем обработчик Connected.
                    NetworkClient.OnDisconnectedEvent += Disconnected; // Подписываем обработчик Disconnected.
                    NetworkClient.Connect(address); // Запускаем подключение к ведущему.
                    NetworkClient.RegisterHandler<CampPacket>(ReceiveCamp,false); // Регистрируем обработчик сообщения CampPacket.
                    NetworkClient.RegisterHandler<PartnerPacket>(ReceiveGuestPose,false); // Регистрируем обработчик сообщения PartnerPacket.
                } // Завершаем блок альтернативной ветки.
                running = true; // Включаем флаг running.
            } // Завершаем блок обработки операции.
            catch (Exception error) // Перехватываем ошибку этой операции.
            { // Открываем блок обработки исключения.
                Debug.LogWarning(error.Message); // Записываем диагностическое сообщение в журнал Unity.
                Close(); // Отключаем сетевые обработчики и останавливаем транспорт.
                Status = "Не удалось открыть сессию · проверьте адрес и порт"; // Обновляем Status (строка состояния для интерфейса).
                host = false; // Выключаем флаг host.
            } // Завершаем блок обработки исключения.
        } // Завершаем блок Open().

        void Join(NetworkConnectionToClient connection) // Регистрируем подключённого гостя и передаём ему состояние.
        { // Открываем блок Join().
            guest = connection; // Обновляем guest (соединение единственного гостя).
            Status = "Напарник подключён"; // Обновляем Status (строка состояния для интерфейса).
            connection.Send(State(-1,false),Channels.Reliable); // Отправляем сообщение по выбранному каналу.
        } // Завершаем блок Join().

        void Leave(NetworkConnectionToClient connection) // Освобождаем детали вышедшего гостя и скрываем его фигуру.
        { // Открываем блок Leave().
            if (connection != guest) return; // Проверяем условие connection != guest. Если проверка проходит, выходим.
            for (int i = 0; i < owners.Length; i++) // Повторяем шаги цикла по i, пока i < owners.Length.
                if (owners[i] == connection.connectionId) owners[i] = -1; // Проверяем условие owners[i] == connection.connectionId. При совпадении обновляем owners[i].
            guest = null; // Очищаем ссылку guest.
            OnCamp?.Invoke(State(-1,false)); // Вызываем зарегистрированный обработчик события.
            Status = "Напарник вышел · UDP 7777"; // Обновляем Status (строка состояния для интерфейса).
            OnPartnerLeft?.Invoke(); // Вызываем зарегистрированный обработчик события.
        } // Завершаем блок Leave().

        void Connected() => Status = "Подключено · общая сборка"; // Сообщаем об успешном подключении к ведущему.
        void Disconnected() // Отображаем разрыв связи и убираем напарника.
        { // Открываем блок Disconnected().
            Status = "Связь потеряна · Esc для выхода"; // Обновляем Status (строка состояния для интерфейса).
            OnPartnerLeft?.Invoke(); // Вызываем зарегистрированный обработчик события.
        } // Завершаем блок Disconnected().

        public void Request(SledPartKind kind, bool install) // Формируем запрос на подбор или установку детали.
        { // Открываем блок Request().
            var packet = new SalvagePacket { Part = (byte)kind, Install = install }; // Инициализируем packet (сообщение для передачи по сети).
            if (host) // Выбираем ветку, которую исполняет ведущий.
                Resolve(packet,0,null); // Проверяем право на деталь и подтверждаем результат.
            else if (NetworkClient.isConnected) // Проверяем условие NetworkClient.isConnected.
                NetworkClient.Send(packet,Channels.Reliable); // Отправляем сообщение по выбранному каналу.
        } // Завершаем блок Request().

        void ReceiveSalvage(NetworkConnectionToClient connection, SalvagePacket packet) // Обрабатываем запрос детали, пришедший от гостя.
        { // Открываем блок ReceiveSalvage().
            if (connection == guest) Resolve(packet,connection.connectionId,connection); // Проверяем условие connection == guest. Проверяем право на деталь и подтверждаем результат.
        } // Завершаем блок ReceiveSalvage().

        void Resolve(SalvagePacket packet, int id, NetworkConnectionToClient requester) // Проверяем право на деталь и подтверждаем результат.
        { // Открываем блок Resolve().
            int part = packet.Part; // Извлекаем номер детали из пользовательского сообщения.
            if (part >= owners.Length) return; // Отбрасываем сообщение с несуществующим номером детали. Если проверка проходит, выходим.
            int bit = 1 << part; // Преобразуем номер детали в один бит маски.
            bool accepted = (installed & bit) == 0 && (packet.Install // Инициализируем accepted (результат проверки запроса).
                ? owners[part] == id : owners[part] == -1 && Array.IndexOf(owners,id) < 0); // Подставляем значение при выполнении условия: owners[part] == id : owners[part] == -1 && Array.IndexOf(owners,id)….
            if (accepted) // Выполняем ветку при активном условии: результат проверки запроса.
            { // Открываем блок условия.
                owners[part] = packet.Install ? -1 : id; // После установки снимаем резерв, а после подбора закрепляем деталь за игроком.
                if (packet.Install) installed |= bit; // Проверяем условие packet.Install. При совпадении обновляем installed.
            } // Завершаем блок условия.
            OnCamp?.Invoke(State(id == 0 ? part : -1, accepted && id == 0)); // Применяем состояние у ведущего и подтверждаем его собственный запрос.
            guest?.Send(State(requester == guest ? part : -1,accepted && requester == guest),Channels.Reliable); // Надёжно отправляем гостю состояние, а при ответе на его запрос добавляем подтверждение.
        } // Завершаем блок Resolve().

        CampPacket State(int reply, bool accepted) // Упаковываем маски, номер детали и результат в CampPacket.
        { // Открываем блок State().
            int reserved = 0; // Инициализируем reserved (маска занятых деталей).
            for (int i = 0; i < owners.Length; i++) // Повторяем шаги цикла по i, пока i < owners.Length.
                if (owners[i] != -1) reserved |= 1 << i; // Проверяем условие owners[i] != -1. При совпадении обновляем reserved.
            return new CampPacket // Создаём и возвращаем CampPacket.
            { // Открываем блок создание возвращаемого объекта.
                Installed = (byte)installed, Reserved = (byte)reserved, // Обновляем Installed (битовая маска установленных деталей).
                ReplyPart = (sbyte)reply, Accepted = accepted // Обновляем ReplyPart (номер детали, на которую отвечает ведущий).
            }; // Завершаем список значений или инициализацию.
        } // Завершаем блок State().

        void ReceiveCamp(CampPacket packet) => OnCamp?.Invoke(packet); // Передаём принятый снимок сборки в игровую сцену.
        void ReceiveGuestPose(PartnerPacket packet) => OnPartner?.Invoke(packet); // Передаём положение напарника в игровой код.
        void ReceivePartner(NetworkConnectionToClient connection, PartnerPacket packet) // Проверяем и применяем полученную позу гостя.
        { // Открываем блок ReceivePartner().
            if (connection == guest && packet.Position.sqrMagnitude < 2600) OnPartner?.Invoke(packet); // Принимаем позу только от текущего гостя и в допустимом радиусе.
        } // Завершаем блок ReceivePartner().

        public void SharePose(Transform player, SledPart part) // Периодически отправляем положение и переносимую деталь.
        { // Открываем блок SharePose().
            if (!running || !Ready || Time.unscaledTime < nextPose) return; // Проверяем условие !running || !Ready || Time.unscaledTime < nextPose. Если проверка проходит, выходим.
            nextPose = Time.unscaledTime + .075f; // Назначаем следующий обмен позой примерно через 75 мс.
            var packet = new PartnerPacket // Инициализируем packet (сообщение для передачи по сети).
            { // Открываем блок инициализатор объекта.
                Position = player.position, // Обновляем Position (позиция напарника).
                Yaw = player.eulerAngles.y, // Обновляем Yaw (поворот напарника вокруг вертикали).
                Carrying = part == null ? (sbyte)-1 : (sbyte)part.Kind // Обновляем Carrying (номер переносимой детали или минус один).
            }; // Завершаем список значений или инициализацию.
            if (host) guest?.Send(packet,Channels.Unreliable); // Выбираем ветку, которую исполняет ведущий. Отправляем сообщение по выбранному каналу.
            else NetworkClient.Send(packet,Channels.Unreliable); // Отправляем сообщение по выбранному каналу.
        } // Завершаем блок SharePose().

        void Close() // Отключаем сетевые обработчики и останавливаем транспорт.
        { // Открываем блок Close().
            running = false; // Выключаем флаг running.
            if (host) // Выбираем ветку, которую исполняет ведущий.
            { // Открываем блок условия.
                NetworkServer.OnConnectedEvent -= Join; // Снимаем подписку обработчика Join.
                NetworkServer.OnDisconnectedEvent -= Leave; // Снимаем подписку обработчика Leave.
                NetworkServer.Shutdown(); // Отключаем сетевую подсистему.
            } // Завершаем блок условия.
            else // Выполняем запасной вариант при ложном условии.
            { // Открываем блок альтернативной ветки.
                NetworkClient.OnConnectedEvent -= Connected; // Снимаем подписку обработчика Connected.
                NetworkClient.OnDisconnectedEvent -= Disconnected; // Снимаем подписку обработчика Disconnected.
                NetworkClient.Shutdown(); // Отключаем сетевую подсистему.
            } // Завершаем блок альтернативной ветки.
            if (Transport.active == transport) Transport.active = null; // Проверяем условие Transport.active == transport. При совпадении обновляем Transport.active.
        } // Завершаем блок Close().

        void OnDestroy() // Освобождаем ресурсы при уничтожении компонента.
        { // Открываем блок OnDestroy().
            if (running) Close(); // Выполняем ветку при активном условии: признак запущенного процесса или бега. Отключаем сетевые обработчики и останавливаем транспорт.
        } // Завершаем блок OnDestroy().
    } // Завершаем блок CrashNetwork.
} // Завершаем пространство имён.
