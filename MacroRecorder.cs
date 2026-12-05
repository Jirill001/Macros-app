using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace MacrosApp
{
    public class MacroRecorder
    {
        private List<MacroAction> _actions = new();
        private Stopwatch _stopwatch = new();
        private bool _isRecording;
        private IntPtr _keyboardHook = IntPtr.Zero;
        private IntPtr _mouseHook = IntPtr.Zero;

        public bool IsRecording => _isRecording;

        public void StartRecording()
        {
            if (_isRecording)
                throw new InvalidOperationException("Запись уже идёт.");

            _actions.Clear();
            _stopwatch.Restart();
            _isRecording = true;

        }

        public List<MacroAction> StopRecording()
        {
            if (!_isRecording)
                throw new InvalidOperationException("Запись не запущена.");

            _isRecording = false;
            _stopwatch.Stop();


            return new List<MacroAction>(_actions);
        }
    }
}
