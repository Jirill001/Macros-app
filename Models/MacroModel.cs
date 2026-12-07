using System.Collections.Generic;

namespace MacrosApp.Models
{
    public class MacroModel
    {
        public string Name { get; set; } = "Без названия";
        public List<MacroAction> Actions { get; set; } = new();
    }
}