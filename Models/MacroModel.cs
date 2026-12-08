using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MacrosApp.Models
{
    public class MacroModel : INotifyPropertyChanged
    {
        private string _name = "Без названия";
        public string Name
        {
            get => _name;
            set { if (_name != value) { _name = value; OnPropertyChanged(); } }
        }

        private List<MacroAction> _actions = new();
        public List<MacroAction> Actions
        {
            get => _actions;
            set { if (_actions != value) { _actions = value; OnPropertyChanged(); } }
        }

        // ДОБАВЛЕНО: Дата создания макроса
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? p = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));
    }
}