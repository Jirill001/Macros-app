using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using MacrosApp.Models;

namespace MacrosApp.Services
{
    public class MacroFileService
    {
        public void Save(string path, List<MacroAction> actions)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(actions, options);
            File.WriteAllText(path, json);
        }

        public List<MacroAction> Load(string path)
        {
            if (!File.Exists(path)) return new List<MacroAction>();

            try
            {
                string json = File.ReadAllText(path);
                var actions = JsonSerializer.Deserialize<List<MacroAction>>(json);
                return actions ?? new List<MacroAction>();
            }
            catch (JsonException)
            {
                throw new Exception("Файл поврежден или имеет неверный формат.");
            }
        }
    }
}