namespace MacrosApp.Models
{
    public enum MacroActionType
    {
        KeyDown,
        KeyUp,
        MouseDown,
        MouseUp,
        MouseWheel   // опционально, легко выкинуть
    }

    public class MacroAction
    {
        public MacroActionType Type { get; set; }

        // Для клавиатуры — VirtualKeyCode.
        // Для мыши: 0 = левая, 1 = правая, 2 = средняя.
        // Для колеса: delta (положительная / отрицательная).
        public int Code { get; set; }

        // Экранные координаты (только для мышиных действий)
        public int X { get; set; }
        public int Y { get; set; }

        // Задержка ПЕРЕД этим действием (в мс)
        public int DelayMs { get; set; }

        public override string ToString()
        {
            return Type switch
            {
                MacroActionType.KeyDown or MacroActionType.KeyUp
                    => $"{Type} VK={Code} +{DelayMs}ms",
                MacroActionType.MouseDown or MacroActionType.MouseUp
                    => $"{Type} btn={Code} ({X},{Y}) +{DelayMs}ms",
                MacroActionType.MouseWheel
                    => $"Wheel delta={Code} ({X},{Y}) +{DelayMs}ms",
                _ => $"{Type} +{DelayMs}ms"
            };
        }
    }
}