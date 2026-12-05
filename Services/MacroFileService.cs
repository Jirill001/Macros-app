using System.Collections.Generic;
using MacrosApp.Models;

namespace MacrosApp.Services
{
    public class MacroFileService
    {
        public void Save(string path, List<MacroAction> actions) { /* TODO Кирилл: JSON */ }
        public List<MacroAction> Load(string path) => new();  // TODO Кирилл
    }
}