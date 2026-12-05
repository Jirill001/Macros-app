using System;
using System.Collections.Generic;
using MacrosApp.Models;

namespace MacrosApp.Services
{
    public class MacroRecorder
    {
        private readonly List<MacroAction> _actions = new();
        private bool _isRecording;

        public bool IsRecording => _isRecording;

        public event Action? StateChanged;

        public void Start()
        {
            if (_isRecording) return; // защита от повторного запуска
            _actions.Clear();
            _isRecording = true;
            StateChanged?.Invoke();
        }

        public List<MacroAction> Stop()
        {
            if (!_isRecording) return new List<MacroAction>();
            _isRecording = false;
            StateChanged?.Invoke();
            return new List<MacroAction>(_actions);
        }
    }
}