using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.
using UnityEngine.SceneManagement; // Подключаем переходы между сценами.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public enum ExpeditionMode { Solo, Host, Guest, VR } // Режимы одиночной игры, ведущего, гостя и мастерской.
    public enum SledPartKind { Frame, LeftRunner, RightRunner, Strap } // Четыре типа деталей саней.

    public static class Expedition // Состояние сеанса, общее для разных сцен.
    { // Открываем блок Expedition.
        public const int Complete = 15; // Инициализируем Complete (признак полной сборки или её битовая маска).
        public static ExpeditionMode Mode; // Mode — выбранный игровой режим.
        public static string Address = "127.0.0.1"; // Инициализируем Address (адрес компьютера ведущего).
        public static int Installed; // Installed — битовая маска установленных деталей.
        public static int Seed; // Seed — начальное число генератора деталей.
        public static float Volume = 0.75f; // Инициализируем Volume (общая громкость).
        public static bool InvertLook; // InvertLook — признак инверсии вертикального обзора.
        public static float Sensitivity = 1f; // Инициализируем Sensitivity (чувствительность мыши).

        public static void Begin(ExpeditionMode mode, string address) // Фиксируем режим, сбрасываем сборку и переходим в игровую сцену.
        { // Открываем блок Begin().
            Mode = mode; // Обновляем Mode (выбранный игровой режим).
            Address = address; // Обновляем Address (адрес компьютера ведущего).
            Seed = mode is ExpeditionMode.Host or ExpeditionMode.Guest // Обновляем Seed (начальное число генератора деталей).
                ? 1432 : Random.Range(1, int.MaxValue); // Подставляем значение при выполнении условия: 1432 : Random.Range(1, int.MaxValue).
            Installed = 0; // Обновляем Installed (битовая маска установленных деталей).
            SceneManager.LoadScene(mode == ExpeditionMode.VR ? "WorkshopVR" : "Crash"); // Загружаем выбранную сцену.
        } // Завершаем блок Begin().

        public static string PartName(SledPartKind kind) => kind switch // Выбираем русскую подпись по типу детали.
        { // Открываем блок PartName().
            SledPartKind.Frame => "рама", // Возвращаем параметры для рамы.
            SledPartKind.LeftRunner => "левый полоз", // Возвращаем параметры для левого полоза.
            SledPartKind.RightRunner => "правый полоз", // Возвращаем параметры для правого полоза.
            _ => "ремень" // Возвращаем значение по умолчанию.
        }; // Завершаем список значений или инициализацию.
    } // Завершаем блок Expedition.
} // Завершаем пространство имён.
