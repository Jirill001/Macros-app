using System.Collections.Generic;
using MacrosApp.Models;

namespace MacrosApp.Services
{
    public class MacroPlayer
    {
        private bool _isPlaying;
        public bool IsPlaying => _isPlaying;

        public void Play(List<MacroAction> actions) { _isPlaying = true; /* TODO Кирилл */ }
        public void Stop() { _isPlaying = false; /* TODO Кирилл */ }
    }
}