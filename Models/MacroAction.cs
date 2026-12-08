namespace MacrosApp.Models
{
    public enum MacroActionType
    {
        KeyDown,
        KeyUp,
        MouseDown,
        MouseUp,
        MouseWheel
    }

    public class MacroAction
    {
        public MacroActionType Type { get; set; }

        public int Code { get; set; }

        public int X { get; set; }
        public int Y { get; set; }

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