using UnityEngine; // Подключаем компоненты, объекты и математические типы Unity.

namespace LastDescent // Объединяем классы проекта в общем пространстве имён.
{ // Открываем пространство имён.
    public abstract class Salvage : MonoBehaviour // Общий контракт подбираемой и устанавливаемой детали.
    { // Открываем блок Salvage.
        public abstract string Label { get; } // Объявляем свойство, которое обязана предоставить каждая конкретная деталь.
        public abstract bool Fit(CrashSite site); // Передаём установку этой детали сцене плато.
    } // Завершаем блок Salvage.
} // Завершаем пространство имён.
