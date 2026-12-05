namespace MacrosApp.Models
{
    public enum MacroActionType { KeyDown, KeyUp, MouseClick }
    public class MacroAction
    {
        public MacroActionType Type { get; set; }
        public int Code { get; set; }
        public int DelayMs { get; set; }
        public override string ToString() => $"{Type} [{Code}] +{DelayMs}ms";
    }
}